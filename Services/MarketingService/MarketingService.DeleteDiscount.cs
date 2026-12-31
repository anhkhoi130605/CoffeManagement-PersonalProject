using CoffeManagement.DTOs.Marketing;
using CoffeManagement.Exceptions;
using CoffeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.MarketingService
{
	public partial class MarketingService
	{
		/// <summary>
		/// 6.9.4 Xóa chương trình khuyến mãi (kiểm tra ràng buộc áp dụng đơn hàng, khóa lạc quan RowVersion và xóa kèm chi tiết khuyến mãi con)
		/// </summary>
		public async Task<DeleteDiscountDTO> DeleteDiscountAsync(DeleteDiscountDTO discount, byte[]? rowVersion = null, CancellationToken cancellationToken = default)
		{
			if (discount == null)
			{
				throw new ArgumentNullException(nameof(discount));
			}

			var id = discount.MaKhuyenMai?.Trim();
			var name = discount.TenKhuyenMai?.Trim();
			if (string.IsNullOrWhiteSpace(id) && string.IsNullOrWhiteSpace(name))
			{
				throw new ArgumentException("Vui lòng chọn chương trình khuyến mãi cần xóa.");
			}

			var existingDiscount = !string.IsNullOrWhiteSpace(id)
				? await _unitOfWork.GenericRepository<Marketing>()
					.Query()
					.Include(m => m.ChiTietKhuyenMais)
						.ThenInclude(ct => ct.ApDungKhuyenMais)
					.FirstOrDefaultAsync(m => m.MaKhuyenMai == id, cancellationToken)
				: await _unitOfWork.GenericRepository<Marketing>()
					.Query()
					.Include(m => m.ChiTietKhuyenMais)
						.ThenInclude(ct => ct.ApDungKhuyenMais)
					.FirstOrDefaultAsync(m => m.TenKhuyenMai == name, cancellationToken);

			if (existingDiscount == null)
			{
				throw new KeyNotFoundException($"Chương trình khuyến mãi \"{(!string.IsNullOrWhiteSpace(name) ? name : id)}\" không tồn tại.");
			}

			// Kiểm tra khóa lạc quan (Optimistic Concurrency)
			var effectiveRowVersion = rowVersion is { Length: > 0 }
				? rowVersion
				: discount.RowVersion;

			if (effectiveRowVersion == null || effectiveRowVersion.Length == 0)
			{
				throw new InvalidOperationException("Thiếu thông tin phiên bản dữ liệu. Vui lòng tải lại trang và thử lại.");
			}

			if (existingDiscount.RowVersion == null || !existingDiscount.RowVersion.SequenceEqual(effectiveRowVersion))
			{
				throw new ConcurrencyConflictException(
					$"Chương trình khuyến mãi \"{existingDiscount.TenKhuyenMai}\" vừa được người khác cập nhật trước đó. Vui lòng tải lại trang và thử lại.");
			}

			// Chặn xóa nếu khuyến mãi đã được áp dụng cho đơn hàng thực tế
			if (existingDiscount.ChiTietKhuyenMais.Any(ct => ct.ApDungKhuyenMais.Any()))
			{
				throw new InvalidOperationException(
					$"Không thể xóa chương trình khuyến mãi \"{existingDiscount.TenKhuyenMai}\" vì đã được áp dụng cho đơn hàng.");
			}

			var result = new DeleteDiscountDTO
			{
				MaKhuyenMai = existingDiscount.MaKhuyenMai,
				TenKhuyenMai = existingDiscount.TenKhuyenMai,
				NgayBatDau = existingDiscount.NgayBatDau.ToDateTime(TimeOnly.MinValue),
				NgayKetThuc = existingDiscount.NgayKetThuc.ToDateTime(TimeOnly.MinValue),
				PhanTramGiamGia = existingDiscount.GiamGia,
				RowVersion = existingDiscount.RowVersion
			};

			// Xóa chi tiết khuyến mãi con chưa áp dụng trước khi xóa chương trình khuyến mãi
			if (existingDiscount.ChiTietKhuyenMais.Any())
			{
				_unitOfWork.GenericRepository<ChiTietKhuyenMai>().DeleteRange(existingDiscount.ChiTietKhuyenMais);
			}

			_unitOfWork.GenericRepository<Marketing>().SetOriginalRowVersion(existingDiscount, effectiveRowVersion);
			_unitOfWork.GenericRepository<Marketing>().Delete(existingDiscount);

			try
			{
				await _unitOfWork.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException ex)
			{
				throw new ConcurrencyConflictException(
					$"Chương trình khuyến mãi \"{existingDiscount.TenKhuyenMai}\" đã bị thay đổi hoặc xóa bởi người khác. Vui lòng tải lại trang và thử lại.", ex);
			}
			catch (DbUpdateException)
			{
				throw new InvalidOperationException("Không thể xóa chương trình khuyến mãi này vì đang có dữ liệu liên quan.");
			}

			return result;
		}
	}
}
