using CoffeManagement.DTOs.User;
using CoffeManagement.Exceptions;
using CoffeManagement.Interfaces.Profile;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Transactions.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services
{
	public class ProfileService : IProfileService
	{
		private readonly IUnitOfWork _uow;
		public ProfileService(IUnitOfWork uow)
		{
			_uow = uow;
		}



		/// <summary>
		/// Lấy thông tin user
		/// </summary>
		/// <param name="username"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		public Task<UserDTO> GetUserProfileAsync(string username, CancellationToken cancellationToken)
		{
			var user = _uow.GenericRepository<NhanVien>().Query().Include(x=> x.MaChucVuNavigation).FirstOrDefault(x => x.TenDangNhap == username);
			if (user == null) return null;
			var role = user.MaChucVuNavigation?.TenChucVu ?? user.MaChucVu;
			var salary = user.MaChucVuNavigation?.Luong;
			var dto = new UserDTO
			{
				FullName = user.HoVaTen,
				Address = user.DiaChi,
				PhoneNumber = user.SoDienThoai,
				RoleId = user.MaChucVu,
				Role = role,
				Salary = salary,
				Username = user.TenDangNhap,
				RowVersion = user.RowVersion
			};
			return Task.FromResult(dto);
		}







		/// <summary>
		/// Cập nhật thông tin user
		/// </summary>
		/// <param name="username"></param>
		/// <param name="updateUserDTO"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		/// <exception cref="KeyNotFoundException"></exception>
		public async Task<UpdateUserDTO?> UpdateUserProfileAsync(string username, UpdateUserDTO updateUserDTO, CancellationToken cancellationToken)
		{
			var user = await _uow.GenericRepository<NhanVien>()
								.Query()
								.Include(x => x.MaChucVuNavigation)
								.FirstOrDefaultAsync(x => x.TenDangNhap == username, cancellationToken);
			if (user == null) return null;

			// Kiểm tra khóa lạc quan (Optimistic Concurrency)
			if (updateUserDTO.RowVersion == null || updateUserDTO.RowVersion.Length == 0)
			{
				throw new InvalidOperationException("Thiếu thông tin phiên bản dữ liệu. Vui lòng tải lại trang và thử lại.");
			}

			if (user.RowVersion == null || !user.RowVersion.SequenceEqual(updateUserDTO.RowVersion))
			{
				throw new ConcurrencyConflictException("Thông tin tài khoản vừa được người khác cập nhật trước đó. Vui lòng tải lại trang và thử lại.");
			}

			user.HoVaTen = updateUserDTO.FullName ?? user.HoVaTen;
			user.DiaChi = updateUserDTO.Address;
			user.SoDienThoai = updateUserDTO.PhoneNumber;

			var roleId = updateUserDTO.RoleId?.Trim().ToLower();
			var roleName = updateUserDTO.Role?.Trim().ToLower();
			var currentRoleId = user.MaChucVu?.Trim().ToLower();
			var currentRoleName = user.MaChucVuNavigation?.TenChucVu?.Trim().ToLower();

			ChucVu? chucVu;
			if (!string.IsNullOrEmpty(roleId) && roleId != currentRoleId)
			{
				chucVu = await _uow.GenericRepository<ChucVu>()
					.Query()
					.FirstOrDefaultAsync(x => x.MaChucVu.ToLower() == roleId, cancellationToken);
			}
			else if (!string.IsNullOrEmpty(roleName) && roleName != currentRoleName)
			{
				chucVu = await _uow.GenericRepository<ChucVu>()
					.Query()
					.FirstOrDefaultAsync(x => x.TenChucVu.ToLower() == roleName, cancellationToken);
			}
			else
			{
				chucVu = await _uow.GenericRepository<ChucVu>()
					.Query()
					.FirstOrDefaultAsync(x =>
						(!string.IsNullOrEmpty(roleId) && x.MaChucVu.ToLower() == roleId) ||
						(!string.IsNullOrEmpty(roleName) && x.TenChucVu.ToLower() == roleName),
						cancellationToken);
			}

			if (chucVu == null)
			{
				throw new KeyNotFoundException("Mã chức vụ hoặc tên chức vụ không tồn tại.");
			}

			user.MaChucVu = chucVu.MaChucVu;

			_uow.GenericRepository<NhanVien>().Update(user);
			_uow.GenericRepository<NhanVien>().SetOriginalRowVersion(user, updateUserDTO.RowVersion);

			try
			{
				await _uow.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException ex)
			{
				throw new ConcurrencyConflictException("Thông tin tài khoản vừa được người khác cập nhật trước đó. Vui lòng tải lại trang và thử lại.", ex);
			}

			updateUserDTO.RoleId = chucVu.MaChucVu;
			updateUserDTO.Role = chucVu.TenChucVu;
			updateUserDTO.Salary = chucVu.Luong;
			updateUserDTO.RowVersion = user.RowVersion;
			return updateUserDTO;
		}
	}
}

		