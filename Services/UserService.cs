using CoffeManagement.DTOs.Auth;
using CoffeManagement.Interfaces.Users;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Transactions.Interfaces;
using Microsoft.EntityFrameworkCore;
using static CoffeManagement.Models.Entities.Enum.UserEnum;

namespace CoffeManagement.Services
{
	public class UserService : IUserServices
	{
		private readonly IUnitOfWork _uow;

		public UserService(IUnitOfWork uow)
		{
			_uow = uow;
		}

		
		/// <summary>
		/// Thông báo về tài khoản
		/// </summary>
		/// <param name="message"></param>
		/// <returns></returns>
		public string? LoginResult(string? message)
		{
			return message;
		}



		/// <summary>
		/// Đăng nhập
		/// </summary>
		/// <param name="request"></param>
		/// <param name="users"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		public async Task<LoginResultDTO> LoginAsync(AccountRequestDTO request,NhanVien users,CancellationToken cancellationToken)
		{
			var user = await _uow.GenericRepository<NhanVien>().Query().Include(x=>x.MaChucVuNavigation).FirstOrDefaultAsync(x => x.TenDangNhap == request.Username, cancellationToken);
			// 1. Validate Username and Password
			if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
			{
				return LoginResultDTO.Fail("Vui lòng nhập đầy đủ tài khoản và mật khẩu.");
			}




			// chống user Enumeration
			if (user == null)
			{
				return LoginResultDTO.Fail("Tài Khoản hoặc mật khẩu không chính xác");
			}

			if (user.IsActive == ISActive.Inactive)
			{
				return LoginResultDTO.Fail("Tài khoản đã bị khóa, vui lòng liên hệ Admin!!!");
			}


			// Chống Brute force và implement Race condition
			if (request.Username == user.TenDangNhap && request.Password != user.MatKhau)
			{
				user.SoLanDangNhapSai++;
				if (user.SoLanDangNhapSai >=5)
				{
					var lockedUser = await _uow.GenericRepository<NhanVien>().GetByIdAsync(users.MaNhanVien, cancellationToken);
					if(lockedUser != null)
					{
						lockedUser.KhoaDenLuc = DateTime.Now.AddMinutes(15);
						await _uow.SaveChangesAsync(cancellationToken);
					}
					return LoginResultDTO.Fail("Tài khoản bị khóa 15 phút do nhập sai mật khẩu quá nhiều lần.");
				}
				await _uow.SaveChangesAsync(cancellationToken);
				return LoginResultDTO.Fail($"Tài khoản hoặc mật khẩu không chính xác.");
			}



			// Reset bộ đếm và thời gian khóa nếu đăng nhập thành công
			if (user.SoLanDangNhapSai > 0 || user.KhoaDenLuc.HasValue)
			{
				user.SoLanDangNhapSai = 0;
				user.KhoaDenLuc = null;
				await _uow.SaveChangesAsync(cancellationToken);
			}



			var role = user.MaChucVuNavigation?.TenChucVu??user.MaChucVu;
			// Kiểm tra trạng thái tài khoản
			return LoginResultDTO.Success("Đăng nhập thành công.",user.TenDangNhap,user.HoVaTen,role);
		}
	}
}
