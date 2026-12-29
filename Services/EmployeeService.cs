using CoffeManagement.DTOs.User;
using CoffeManagement.Exceptions;
using CoffeManagement.Interfaces.Photo;
using CoffeManagement.Interfaces.Profile;
using CoffeManagement.Interfaces.Users;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Transactions.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using static CoffeManagement.Models.Entities.Enum.UserEnum;

namespace CoffeManagement.Interfaces.Employees
{
	public class EmployeeService : IEmployeeService
	{
		private readonly IUnitOfWork _unitOfWork;
		private readonly IPhotoService _photoService;
		private readonly IRoleServices _roleServices;
		public EmployeeService(IUnitOfWork unitOfWork, IPhotoService photoService, IRoleServices roleServices)
		{
			_unitOfWork = unitOfWork;
			_photoService = photoService;
			_roleServices = roleServices;
		}

		/// <summary>
		/// Lấy tất cả danh sách user
		/// </summary>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		public async Task<List<UserDTO>> GetAllUserProfileAsync(CancellationToken cancellationToken)
		{
			var existinguser = await _unitOfWork.GenericRepository<NhanVien>()
				.GetAllAsync(cancellationToken, x => x.MaChucVuNavigation!);
			var dto = existinguser.Select(x => new UserDTO
			{
				FullName = x.HoVaTen,
				Address = x.DiaChi,
				PhoneNumber = x.SoDienThoai,
				Username = x.TenDangNhap,
				RoleId = x.MaChucVu,
				Role = x.MaChucVuNavigation?.TenChucVu ?? x.MaChucVu,
				Salary = x.MaChucVuNavigation?.Luong,
				IsActive = x.IsActive
			}).ToList();
			return dto;
		}






		/// <summary>
		/// Thêm mới User
		/// </summary>
		/// <param name="user"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		/// <exception cref="Exception"></exception>
		/// <exception cref="KeyNotFoundException"></exception>
		public async Task<UserDTO> AddUser(CreateUserDTO user, CancellationToken cancellationToken)
		{

			string? avatarUrl = null;
			string? avatarPublicId = null;

			var existingUser = await _unitOfWork.GenericRepository<NhanVien>().GetByUserNameAsync(x => x.TenDangNhap == user.Username, cancellationToken);
			if (existingUser != null)
			{
				throw new Exception("Tên đăng nhập đã tồn tại");
			}

			var chucVu = await _unitOfWork.GenericRepository<ChucVu>()
			.Query()
			.FirstOrDefaultAsync(x => x.MaChucVu == user.Role || x.TenChucVu == user.Role,cancellationToken);


			if (chucVu == null)
			{
				throw new KeyNotFoundException("Chức vụ không tồn tại.");
			}

			// Lấy thông số avatarUrl avatarPublicId đẩy lên cloudinary nếu có ảnh được gửi lên
			if (user.Avatar != null && user.Avatar.Length > 0)
			{
				var uploadResult = await _photoService.UploadPhotoAsync(user.Avatar, "employees", cancellationToken);
				avatarUrl = uploadResult.Url;
				avatarPublicId = uploadResult.PublicId;
			}

			var newUser = new NhanVien
			{
				MaNhanVien = Guid.NewGuid(),
				HoVaTen = user.FullName,
				DiaChi = user.Address,
				SoDienThoai = user.PhoneNumber,
				TenDangNhap = user.Username!,
				MatKhau = user.Password!,
				MaChucVu = chucVu.MaChucVu,
				AvatarUrl = avatarUrl,
				AvatarPublicId = avatarPublicId,
				IsActive = ISActive.Active,
				SoLanDangNhapSai = 0
			};


			await _unitOfWork.GenericRepository<NhanVien>().AddAsync(newUser, cancellationToken);
			try
			{
				await _unitOfWork.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
			{
				if (!string.IsNullOrWhiteSpace(avatarPublicId))
				{
					await _photoService.DeleteImageAsync(avatarPublicId);
				}

				throw new ConcurrencyConflictException("Tên đăng nhập vừa được người khác tạo cùng lúc. Vui lòng chọn tên đăng nhập khác.", ex);
			}

			return new UserDTO
			{
				FullName = newUser.HoVaTen,
				Address = newUser.DiaChi,
				PhoneNumber = newUser.SoDienThoai,
				Username = newUser.TenDangNhap,
				RoleId = chucVu.MaChucVu,
				Role = chucVu.TenChucVu,
				Salary = chucVu.Luong,
				IsActive = newUser.IsActive
			};
		}






		/// <summary>
		/// Lấy thông tin chi tiết 1 user theo UserName để chỉnh sửa
		/// </summary>
		/// <param name="userName"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		public async Task<UpdateUserDTO?> GetUserByUserNameAsync(string userName, CancellationToken cancellationToken)
		{
			if (string.IsNullOrWhiteSpace(userName)) return null;
			userName = userName.Trim();
			var existingUser = await _unitOfWork.GenericRepository<NhanVien>()
				.Query()
				.Include(x => x.MaChucVuNavigation)
				.FirstOrDefaultAsync(x => x.TenDangNhap == userName, cancellationToken);

			if (existingUser == null)
			{
				return null;
			}

			return new UpdateUserDTO
			{
				FullName = existingUser.HoVaTen,
				RoleId = existingUser.MaChucVu,
				Role = existingUser.MaChucVu,
				Address = existingUser.DiaChi,
				PhoneNumber = existingUser.SoDienThoai,
				Username = existingUser.TenDangNhap,
				Salary = existingUser.MaChucVuNavigation?.Luong,
				AvatarUrl = existingUser.AvatarUrl,
				IsActive = existingUser.IsActive,
				RowVersion = existingUser.RowVersion
			};
		}






		/// <summary>
		/// Cập nhật thông tin user
		/// </summary>
		/// <param name="userName"></param>
		/// <param name="userDto"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		/// <exception cref="ArgumentException"></exception>
		/// <exception cref="KeyNotFoundException"></exception>
		/// <exception cref="InvalidOperationException"></exception>
		public async Task<UpdateUserDTO> UpdateUser(string userName, UpdateUserDTO userDto, CancellationToken cancellationToken)
		{
			if (string.IsNullOrWhiteSpace(userName))
			{
				throw new ArgumentException("Tên đăng nhập không hợp lệ.", nameof(userName));
			}

			userName = userName.Trim();

			var existingUser = await _unitOfWork.GenericRepository<NhanVien>()
				.GetByUserNameAsync(x => x.TenDangNhap == userName, cancellationToken);

			if (existingUser == null)
			{
				throw new KeyNotFoundException("Nhân viên không tồn tại.");
			}

			// Kiểm tra khóa lạc quan (Optimistic Concurrency) sớm trước khi xử lý upload ảnh
			if (userDto.RowVersion == null || userDto.RowVersion.Length == 0)
			{
				throw new InvalidOperationException("Thiếu thông tin phiên bản dữ liệu. Vui lòng tải lại trang và thử lại.");
			}

			if (existingUser.RowVersion == null || !existingUser.RowVersion.SequenceEqual(userDto.RowVersion))
			{
				throw new ConcurrencyConflictException("Dữ liệu nhân viên đã được người khác cập nhật trước đó. Vui lòng tải lại trang và thử lại.");
			}

			var chucVu = await _unitOfWork.GenericRepository<ChucVu>()
				.Query()
				.FirstOrDefaultAsync(x =>
					x.MaChucVu == userDto.Role ||
					x.TenChucVu == userDto.Role ||
					(!string.IsNullOrWhiteSpace(userDto.RoleId) && x.MaChucVu == userDto.RoleId),
					cancellationToken);

			if (chucVu == null)
			{
				throw new KeyNotFoundException("Chức vụ không tồn tại.");
			}

			// Kiểm tra trùng tên đăng nhập nếu có thay đổi
			if (!string.IsNullOrWhiteSpace(userDto.Username))
			{
				var newUsername = userDto.Username.Trim();
				if (!string.Equals(newUsername, existingUser.TenDangNhap, StringComparison.OrdinalIgnoreCase))
				{
					var duplicateUser = await _unitOfWork.GenericRepository<NhanVien>()
						.GetByUserNameAsync(x => x.TenDangNhap == newUsername && x.MaNhanVien != existingUser.MaNhanVien, cancellationToken);

					if (duplicateUser != null)
					{
						throw new InvalidOperationException("Tên đăng nhập đã tồn tại.");
					}

					existingUser.TenDangNhap = newUsername;
				}
			}

			// Đổi mật khẩu nếu có nhập mật khẩu mới
			if (!string.IsNullOrWhiteSpace(userDto.NewPassword))
			{
				if (!string.IsNullOrWhiteSpace(userDto.Password) && existingUser.MatKhau != userDto.Password)
				{
					throw new InvalidOperationException("Mật khẩu hiện tại không chính xác.");
				}

				existingUser.MatKhau = userDto.NewPassword;
			}

			// Cập nhật avatar lên Cloudinary nếu có ảnh mới
			string? oldAvatarPublicId = null;
			string? newAvatarPublicId = null;
			if (userDto.Avatar != null && userDto.Avatar.Length > 0)
			{
				oldAvatarPublicId = existingUser.AvatarPublicId;
				var uploadResult = await _photoService.UploadPhotoAsync(userDto.Avatar, "employees", cancellationToken);
				existingUser.AvatarUrl = uploadResult.Url;
				existingUser.AvatarPublicId = uploadResult.PublicId;
				newAvatarPublicId = uploadResult.PublicId;
			}

			existingUser.HoVaTen = userDto.FullName?.Trim() ?? existingUser.HoVaTen;
			existingUser.DiaChi = userDto.Address?.Trim();
			existingUser.SoDienThoai = userDto.PhoneNumber?.Trim();
			existingUser.MaChucVu = chucVu.MaChucVu;

			if (userDto.IsActive.HasValue)
			{
				existingUser.IsActive = userDto.IsActive.Value;
			}

			_unitOfWork.GenericRepository<NhanVien>().Update(existingUser);
			_unitOfWork.GenericRepository<NhanVien>().SetOriginalRowVersion(existingUser, userDto.RowVersion);

			try
			{
				await _unitOfWork.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException ex)
			{
				// Dọn ảnh mới đã upload nếu lưu DB thất bại do xung đột dữ liệu
				if (!string.IsNullOrWhiteSpace(newAvatarPublicId))
				{
					await _photoService.DeleteImageAsync(newAvatarPublicId);
				}

				throw new ConcurrencyConflictException("Dữ liệu nhân viên đã được người khác cập nhật trước đó. Vui lòng tải lại trang và thử lại.", ex);
			}

			// Xóa ảnh cũ trên Cloudinary sau khi đã lưu DB thành công
			if (!string.IsNullOrWhiteSpace(oldAvatarPublicId))
			{
				await _photoService.DeleteImageAsync(oldAvatarPublicId);
			}

			return new UpdateUserDTO
			{
				FullName = existingUser.HoVaTen,
				RoleId = chucVu.MaChucVu,
				Role = chucVu.TenChucVu,
				Address = existingUser.DiaChi,
				PhoneNumber = existingUser.SoDienThoai,
				Username = existingUser.TenDangNhap,
				Salary = chucVu.Luong,
				AvatarUrl = existingUser.AvatarUrl,
				IsActive = existingUser.IsActive,
				RowVersion = existingUser.RowVersion
			};
		}








		/// <summary>
		/// Xóa 1 nhân viên (có kiểm soát đồng thời RowVersion)
		/// </summary>
		/// <param name="userName"></param>
		/// <param name="rowVersion"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		public async Task<DeleteUserDTO> DeleteUser(string userName, byte[]? rowVersion = null, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(userName))
			{
				throw new ArgumentException("Tên đăng nhập không hợp lệ.", nameof(userName));
			}

			userName = userName.Trim();

			var user = await _unitOfWork.GenericRepository<NhanVien>()
				.Query()
				.Include(x => x.MaChucVuNavigation)
				.FirstOrDefaultAsync(x => x.TenDangNhap == userName, cancellationToken);

			if (user == null)
			{
				throw new KeyNotFoundException("Người dùng không tồn tại.");
			}

			// Kiểm tra khóa lạc quan (Optimistic Concurrency)
			if (rowVersion == null || rowVersion.Length == 0)
			{
				throw new InvalidOperationException("Thiếu thông tin phiên bản dữ liệu. Vui lòng tải lại trang và thử lại.");
			}

			if (user.RowVersion == null || !user.RowVersion.SequenceEqual(rowVersion))
			{
				throw new ConcurrencyConflictException("Dữ liệu nhân viên đã được người khác cập nhật trước đó. Vui lòng tải lại trang và thử lại.");
			}

			var avatarPublicId = user.AvatarPublicId;
			var result = new DeleteUserDTO
			{
				FullName = user.HoVaTen,
				Salary = user.MaChucVuNavigation?.Luong,
				Username = user.TenDangNhap,
				IsActive = user.IsActive,
				RowVersion = user.RowVersion
			};

			_unitOfWork.GenericRepository<NhanVien>().SetOriginalRowVersion(user, rowVersion);
			_unitOfWork.GenericRepository<NhanVien>().Delete(user);

			try
			{
				await _unitOfWork.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException ex)
			{
				throw new ConcurrencyConflictException("Dữ liệu nhân viên đã bị thay đổi hoặc xóa bởi người khác. Vui lòng tải lại trang và thử lại.", ex);
			}
			catch (DbUpdateException)
			{
				throw new InvalidOperationException("Không thể xóa nhân viên này vì đang có dữ liệu liên quan (đơn hàng, thu chi...).");
			}

			// Dọn ảnh trên Cloudinary sau khi đã xóa thành công khỏi DB
			if (!string.IsNullOrWhiteSpace(avatarPublicId))
			{
				await _photoService.DeleteImageAsync(avatarPublicId);
			}

			return result;
		}
	}
}