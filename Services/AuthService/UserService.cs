using CoffeManagement.DTOs.Auth;
using CoffeManagement.Interfaces.Users;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Transactions.Interfaces;
using Microsoft.EntityFrameworkCore;
using static CoffeManagement.Models.Entities.Enum.UserEnum;

namespace CoffeManagement.Services.AuthService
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
		public string? LoginResult(string? message)
		{
			return message;
		}

		/// <summary>
		/// Đăng nhập (có kiểm tra khóa tài khoản tạm thời và xử lý xung đột đồng thời RowVersion)
		/// </summary>
		public async Task<LoginResultDTO> LoginAsync(AccountRequestDTO request, NhanVien users, CancellationToken cancellationToken)
		{
			// 1. Validate Username and Password
			if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
			{
				return LoginResultDTO.Fail("Vui lòng nhập đầy đủ tài khoản và mật khẩu.");
			}

			var username = request.Username.Trim();

			const int maxRetries = 3;
			for (var attempt = 0; attempt < maxRetries; attempt++)
			{
				var user = await _uow.GenericRepository<NhanVien>()
					.Query()
					.Include(x => x.MaChucVuNavigation)
					.FirstOrDefaultAsync(x => x.TenDangNhap == username, cancellationToken);

				// Chống User Enumeration
				if (user == null)
				{
					return LoginResultDTO.Fail("Tài khoản hoặc mật khẩu không chính xác.");
				}

				if (user.IsActive == ISActive.Inactive)
				{
					return LoginResultDTO.Fail("Tài khoản đã bị khóa, vui lòng liên hệ Admin!!!");
				}

				// Kiểm tra tài khoản đang bị tạm khóa do nhập sai nhiều lần
				if (user.KhoaDenLuc.HasValue && user.KhoaDenLuc.Value > DateTime.Now)
				{
					var remainingMinutes = (int)Math.Ceiling((user.KhoaDenLuc.Value - DateTime.Now).TotalMinutes);
					return LoginResultDTO.Fail($"Tài khoản đang bị tạm khóa. Vui lòng thử lại sau {remainingMinutes} phút.");
				}

				// Chống Brute force và xử lý xung đột đồng thời khi cập nhật số lần sai
				if (request.Password != user.MatKhau)
				{
					user.SoLanDangNhapSai++;
					var isNowLocked = user.SoLanDangNhapSai >= 5;
					if (isNowLocked)
					{
						user.KhoaDenLuc = DateTime.Now.AddMinutes(15);
					}

					try
					{
						await _uow.SaveChangesAsync(cancellationToken);
					}
					catch (DbUpdateConcurrencyException ex)
					{
						// Nạp lại phiên bản mới nhất từ DB và thử cộng lại bộ đếm nếu xảy ra đăng nhập sai đồng thời
						foreach (var entry in ex.Entries)
						{
							await entry.ReloadAsync(cancellationToken);
						}

						if (attempt < maxRetries - 1)
						{
							continue;
						}
					}

					if (isNowLocked)
					{
						return LoginResultDTO.Fail("Tài khoản bị khóa 15 phút do nhập sai mật khẩu quá nhiều lần.");
					}

					return LoginResultDTO.Fail("Tài khoản hoặc mật khẩu không chính xác.");
				}

				// Reset bộ đếm và thời gian khóa nếu đăng nhập thành công
				if (user.SoLanDangNhapSai > 0 || user.KhoaDenLuc.HasValue)
				{
					user.SoLanDangNhapSai = 0;
					user.KhoaDenLuc = null;
					try
					{
						await _uow.SaveChangesAsync(cancellationToken);
					}
					catch (DbUpdateConcurrencyException ex)
					{
						foreach (var entry in ex.Entries)
						{
							await entry.ReloadAsync(cancellationToken);
						}

						if (attempt < maxRetries - 1)
						{
							continue;
						}
					}
				}

				var role = user.MaChucVuNavigation?.TenChucVu ?? user.MaChucVu;
				return LoginResultDTO.Success("Đăng nhập thành công.", user.TenDangNhap, user.HoVaTen, role);
			}

			return LoginResultDTO.Fail("Hệ thống đang bận, vui lòng thử đăng nhập lại.");
		}
	}
}
