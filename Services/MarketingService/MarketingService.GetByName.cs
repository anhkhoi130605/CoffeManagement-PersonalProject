using CoffeManagement.DTOs.Marketing;
using CoffeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.MarketingService
{
	public partial class MarketingService
	{
		/// <summary>
		/// Lấy chi tiết 1 chương trình khuyến mãi theo tên khuyến mãi để chỉnh sửa / xóa
		/// </summary>
		public async Task<UpdateDiscountDTO?> GetDiscountByNameAsync(string name, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(name))
			{
				return null;
			}

			var targetName = name.Trim();
			var item = await _unitOfWork.GenericRepository<Marketing>()
				.Query()
				.AsNoTracking()
				.FirstOrDefaultAsync(m => m.TenKhuyenMai == targetName, cancellationToken);

			if (item == null)
			{
				return null;
			}

			return new UpdateDiscountDTO
			{
				MaKhuyenMai = item.MaKhuyenMai,
				TenKhuyenMai = item.TenKhuyenMai,
				NgayBatDau = item.NgayBatDau.ToDateTime(TimeOnly.MinValue),
				NgayKetThuc = item.NgayKetThuc.ToDateTime(TimeOnly.MinValue),
				PhanTramGiamGia = item.GiamGia,
				RowVersion = item.RowVersion
			};
		}
	}
}
