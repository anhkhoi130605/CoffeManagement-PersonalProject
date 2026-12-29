using CoffeManagement.DTOs.Equipment;
using CoffeManagement.Models.Entities;

namespace CoffeManagement.Services.EquipmentServices
{
	public partial class EquipmentService
	{
		/// <summary>
		/// Lấy danh sách tất cả các thiết bị
		/// </summary>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		public async Task<List<EquipmentDTO>> GetAllEquipmentsAsync(CancellationToken cancellationToken = default)
		{
			var equipments = await _unitOfWork.GenericRepository<TrangThietBi>().GetAllAsync(cancellationToken);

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
