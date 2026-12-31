using CoffeManagement.DTOs.Marketing;
using CoffeManagement.Exceptions;
using CoffeManagement.Models.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.MarketingService
{
	public partial class MarketingService
	{
		/// <summary>
		/// 6.9.3 Cập nhật thông tin chương trình khuyến mãi (kiểm tra ngày, % giảm giá, trùng tên và khóa lạc quan RowVersion)
		/// </summary>
		public async Task<UpdateDiscountDTO> UpdateDiscountAsync(UpdateDiscountDTO discount, CancellationToken cancellationToken = default)
		{
			if (discount == null)
			{
				throw new ArgumentNullException(nameof(discount));
			}

			var name = discount.TenKhuyenMai?.Trim();
			if (string.IsNullOrWhiteSpace(name))
			{
				throw new ArgumentException("Tên chương trình khuyến mãi không được để trống.");
			}

			if (name.Length > 100)
			{
				throw new ArgumentException("Tên chương trình khuyến mãi không được vượt quá 100 ký tự.");
			}

			if (!discount.NgayBatDau.HasValue)
			{
				throw new ArgumentException("Vui lòng chọn ngày bắt đầu hợp lệ.");
			}

			if (!discount.NgayKetThuc.HasValue)
			{
				throw new ArgumentException("Vui lòng chọn ngày kết thúc hợp lệ.");
			}

			var startDate = DateOnly.FromDateTime(discount.NgayBatDau.Value);
			var endDate = DateOnly.FromDateTime(discount.NgayKetThuc.Value);

			if (endDate < startDate)
			{
				throw new ArgumentException("Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu.");
			}

			if (!discount.PhanTramGiamGia.HasValue || discount.PhanTramGiamGia.Value <= 0 || discount.PhanTramGiamGia.Value > 100)
			{
				throw new ArgumentException("Phần trăm giảm giá phải lớn hơn 0 và nhỏ hơn hoặc bằng 100%.");
			}

			var targetId = discount.MaKhuyenMai?.Trim();

			// Tìm theo MaKhuyenMai (ưu tiên), fallback theo TenKhuyenMai nếu không có mã
			var existingDiscount = !string.IsNullOrWhiteSpace(targetId)
				? await _unitOfWork.GenericRepository<Marketing>()
					.Query()
					.FirstOrDefaultAsync(m => m.MaKhuyenMai == targetId, cancellationToken)
				: await _unitOfWork.GenericRepository<Marketing>()
					.Query()
					.FirstOrDefaultAsync(m => m.TenKhuyenMai == name, cancellationToken);

			if (existingDiscount == null)
			{
				throw new KeyNotFoundException("Chương trình khuyến mãi không tồn tại.");
			}

			// Kiểm tra khóa lạc quan (Optimistic Concurrency)
			if (discount.RowVersion == null || discount.RowVersion.Length == 0)
			{
				throw new InvalidOperationException("Thiếu thông tin phiên bản dữ liệu. Vui lòng tải lại trang và thử lại.");
			}

			if (existingDiscount.RowVersion == null || !existingDiscount.RowVersion.SequenceEqual(discount.RowVersion))
			{
				throw new ConcurrencyConflictException(
					$"Chương trình khuyến mãi \"{existingDiscount.TenKhuyenMai}\" vừa được người khác cập nhật trước đó. Vui lòng tải lại trang và thử lại.");
			}

			// Kiểm tra trùng tên với các chương trình khuyến mãi khác
			var duplicateDiscount = await _unitOfWork.GenericRepository<Marketing>()
				.Query()
				.AsNoTracking()
				.FirstOrDefaultAsync(m => m.TenKhuyenMai == name && m.MaKhuyenMai != existingDiscount.MaKhuyenMai, cancellationToken);

			if (duplicateDiscount != null)
			{
				throw new InvalidOperationException($"Chương trình khuyến mãi \"{name}\" đã tồn tại. Vui lòng nhập tên khác.");
			}

			existingDiscount.TenKhuyenMai = name;
			existingDiscount.NgayBatDau = startDate;
			existingDiscount.NgayKetThuc = endDate;
			existingDiscount.GiamGia = discount.PhanTramGiamGia.Value;

			_unitOfWork.GenericRepository<Marketing>().Update(existingDiscount);
			_unitOfWork.GenericRepository<Marketing>().SetOriginalRowVersion(existingDiscount, discount.RowVersion);

			try
			{
				await _unitOfWork.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException ex)
			{
				throw new ConcurrencyConflictException(
					$"Chương trình khuyến mãi \"{name}\" vừa được người khác cập nhật hoặc xóa trước đó. Vui lòng tải lại trang và thử lại.", ex);
			}
			catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
			{
				throw new ConcurrencyConflictException(
					$"Tên chương trình khuyến mãi \"{name}\" vừa được người khác sử dụng cùng lúc. Vui lòng nhập tên khác.", ex);
			}
			catch (DbUpdateException)
			{
				throw new InvalidOperationException("Không thể cập nhật chương trình khuyến mãi. Vui lòng kiểm tra lại dữ liệu và thử lại.");
			}

			return new UpdateDiscountDTO
			{
				MaKhuyenMai = existingDiscount.MaKhuyenMai,
				TenKhuyenMai = existingDiscount.TenKhuyenMai,
				NgayBatDau = existingDiscount.NgayBatDau.ToDateTime(TimeOnly.MinValue),
				NgayKetThuc = existingDiscount.NgayKetThuc.ToDateTime(TimeOnly.MinValue),
				PhanTramGiamGia = existingDiscount.GiamGia,
				RowVersion = existingDiscount.RowVersion
			};
		}
	}
}
