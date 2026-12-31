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
		/// 6.9.2 Thêm chương trình khuyến mãi mới (tự sinh mã KMxx, kiểm tra ngày, % giảm giá và chống trùng tên đồng thời)
		/// </summary>
		public async Task<CreateDiscountDTO> CreateDiscountAsync(CreateDiscountDTO discount, CancellationToken cancellationToken = default)
		{
			if (discount == null)
			{
				throw new ArgumentNullException(nameof(discount));
			}

			var name = discount.Name?.Trim();
			if (string.IsNullOrWhiteSpace(name))
			{
				throw new ArgumentException("Tên chương trình khuyến mãi không được để trống.");
			}

			if (name.Length > 100)
			{
				throw new ArgumentException("Tên chương trình khuyến mãi không được vượt quá 100 ký tự.");
			}

			if (discount.StartDate == default)
			{
				throw new ArgumentException("Vui lòng chọn ngày bắt đầu hợp lệ.");
			}

			if (discount.EndDate == default)
			{
				throw new ArgumentException("Vui lòng chọn ngày kết thúc hợp lệ.");
			}

			if (discount.EndDate < discount.StartDate)
			{
				throw new ArgumentException("Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu.");
			}

			if (discount.DiscountPercentage <= 0 || discount.DiscountPercentage > 100)
			{
				throw new ArgumentException("Phần trăm giảm giá phải lớn hơn 0 và nhỏ hơn hoặc bằng 100%.");
			}

			var duplicateDiscount = await _unitOfWork.GenericRepository<Marketing>()
				.Query()
				.AsNoTracking()
				.FirstOrDefaultAsync(m => m.TenKhuyenMai == name, cancellationToken);

			if (duplicateDiscount != null)
			{
				throw new InvalidOperationException($"Chương trình khuyến mãi \"{name}\" đã tồn tại. Vui lòng nhập tên khác.");
			}

			// Tự sinh mã khuyến mãi mới (ví dụ KM01..KM03 -> KM04)
			var existingIds = await _unitOfWork.GenericRepository<Marketing>()
				.Query()
				.AsNoTracking()
				.Select(m => m.MaKhuyenMai)
				.ToListAsync(cancellationToken);

			var maxNumber = 0;
			var digitWidth = 2;
			foreach (var id in existingIds)
			{
				if (!string.IsNullOrWhiteSpace(id)
					&& id.StartsWith("KM", StringComparison.OrdinalIgnoreCase)
					&& id.Length > 2
					&& int.TryParse(id[2..], out var number))
				{
					if (id.Length - 2 > digitWidth)
					{
						digitWidth = id.Length - 2;
					}
					if (number > maxNumber)
					{
						maxNumber = number;
					}
				}
			}

			var newDiscountId = $"KM{(maxNumber + 1).ToString($"D{digitWidth}")}";

			var newDiscount = new Marketing
			{
				MaKhuyenMai = newDiscountId,
				TenKhuyenMai = name,
				NgayBatDau = discount.StartDate,
				NgayKetThuc = discount.EndDate,
				GiamGia = discount.DiscountPercentage
			};

			await _unitOfWork.GenericRepository<Marketing>().AddAsync(newDiscount, cancellationToken);

			try
			{
				await _unitOfWork.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
			{
				throw new ConcurrencyConflictException(
					$"Chương trình khuyến mãi \"{name}\" hoặc mã khuyến mãi vừa được người khác thêm mới cùng lúc. Vui lòng thử lại.", ex);
			}
			catch (DbUpdateException)
			{
				throw new InvalidOperationException("Không thể thêm chương trình khuyến mãi. Vui lòng kiểm tra lại dữ liệu và thử lại.");
			}

			return new CreateDiscountDTO
			{
				Name = newDiscount.TenKhuyenMai,
				StartDate = newDiscount.NgayBatDau,
				EndDate = newDiscount.NgayKetThuc,
				DiscountPercentage = newDiscount.GiamGia ?? discount.DiscountPercentage
			};
		}
	}
}
