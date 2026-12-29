using CoffeManagement.DTOs.Equipment;
using CoffeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.EquipmentServices
{
	public partial class EquipmentService
	{
		/// <summary>
		/// Tìm kiếm trang thiết bị theo từ khóa (mã hoặc tên thiết bị) và khoảng ngày mua
		/// </summary>
		/// <param name="keyword"></param>
		/// <param name="fromDate"></param>
		/// <param name="toDate"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		public async Task<List<EquipmentDTO>> SearchEquipmentsAsync(
			string? keyword,
			DateOnly? fromDate = null,
			DateOnly? toDate = null,
			CancellationToken cancellationToken = default)
		{
			if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
			{
				throw new ArgumentException("Ngày bắt đầu không được lớn hơn ngày kết thúc.");
			}

			var query = _unitOfWork.GenericRepository<TrangThietBi>()
				.Query()
				.AsNoTracking();

			if (!string.IsNullOrWhiteSpace(keyword))
			{
				var trimmedKeyword = keyword.Trim();
				query = query.Where(t =>
					t.MaThietBi.Contains(trimmedKeyword) ||
					t.TenThietBi.Contains(trimmedKeyword));
			}

			if (fromDate.HasValue)
			{
				query = query.Where(t => t.NgayMua >= fromDate.Value);
			}

			if (toDate.HasValue)
			{
				query = query.Where(t => t.NgayMua <= toDate.Value);
			}

			var equipments = await query.ToListAsync(cancellationToken);

			return equipments
				.OrderBy(t => t.MaThietBi.Length)
				.ThenBy(t => t.MaThietBi, StringComparer.OrdinalIgnoreCase)
				.Select(t => new EquipmentDTO
				{
					Id = t.MaThietBi,
					Name = string.IsNullOrWhiteSpace(t.TenThietBi) ? t.MaThietBi : t.TenThietBi,
					PurchaseDate = t.NgayMua ?? default,
					Quantity = t.SoLuong ?? 0,
					UnitPrice = t.DonGia ?? 0m,
					TotalPrice = t.Gia ?? ((t.SoLuong ?? 0) * (t.DonGia ?? 0m)),
					RowVersion = t.RowVersion
				})
				.ToList();
		}
	}
}
