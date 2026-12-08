using CoffeManagement.DTOs;
using CoffeManagement.Interfaces.Users;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Transactions.Interfaces;
using static CoffeManagement.Models.Entities.Enum.UserEnum;

namespace CoffeManagement.Services
{
	public class AccountService : IUserServices
	{
		private readonly IUnitOfWork _uow;
		private readonly IUserServices _accountService;

		public AccountService(IUnitOfWork uow, IUserServices accountService)
		{
			_uow = uow;
			_accountService = accountService;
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
		public async Task<bool> LoginAsync(AccountRequestDTO request,NhanVien users,CancellationToken cancellationToken)
		{
			var user = await _uow.Repository<NhanVien>().GetByUserNameAsync(x => x.TenDangNhap == request.Username, cancellationToken);
			// 1. Validate Username and Password
			if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
			{
				LoginResult("Vui lòng nhập đầy đủ tài khoản và mật khẩu.");
				return false;
			}




			if(user.IsActive == ISActive.Inactive)
			{
				LoginResult("Tài khoản đã bị khóa, vui lòng liên hệ Admin!!!");
				return false;
			}



			// chống user Enumeration
			if (user == null)
			{
				LoginResult("Tài Khoản hoặc mật khẩu không chính xác");
				return false;
			}


			// Chống Brute force và implement Race condition
			if (request.Username == user.TenDangNhap && request.Password != user.MatKhau)
			{
				user.SoLanDangNhapSai++;
				if (user.SoLanDangNhapSai >=5)
				{
					var lockedUser = await _uow.Repository<NhanVien>().GetByIdAsync(users.MaNhanVien, cancellationToken);
					if(lockedUser != null)
					{
						lockedUser.KhoaDenLuc = DateTime.Now.AddMinutes(15);
						await _uow.SaveChangesAsync(cancellationToken);
					}
					LoginResult("Tài khoản bị khóa 15 phút do nhập sai mật khẩu quá nhiều lần.");
					return false;
				}
				await _uow.SaveChangesAsync(cancellationToken);
				LoginResult($"Tài khoản hoặc mật khẩu không chính xác.");
				return false;
			}



			// Reset bộ đếm và thời gian khóa nếu đăng nhập thành công
			if (user.SoLanDangNhapSai > 0 || user.KhoaDenLuc.HasValue)
			{
				user.SoLanDangNhapSai = 0;
				user.KhoaDenLuc = null;
				await _uow.SaveChangesAsync(cancellationToken);
			}
			// Kiểm tra trạng thái tài khoản
			LoginResult("Đăng nhập thành công.");
			return true;
		}
	}
}
