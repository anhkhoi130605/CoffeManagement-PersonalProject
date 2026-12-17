using CoffeManagement.DTOs.User;
using CoffeManagement.Interfaces.Photo;
using CoffeManagement.Interfaces.Profile;
using CoffeManagement.Interfaces.Users;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Transactions.Interfaces;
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
			var user = await _unitOfWork.GenericRepository<NhanVien>()
			.GetAllAsync(cancellationToken, x => x.MaChucVuNavigation);
			var dto = user.Select(x => new UserDTO
			{
				FullName = x.HoVaTen,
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
			await _unitOfWork.SaveChangesAsync(cancellationToken);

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

		
	}
}