using CoffeManagement.DTOs.Equipment;
using CoffeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.EquipmentServices
{
	public partial class EquipmentService
	{
		/// <summary>
		/// Lấy 1 thiết bị theo mã thiết bị (MaThietBi)
		/// </summary>
		/// <param name="id"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		public async Task<EquipmentDTO?> GetEquipmentByIdAsync(string id, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(id))
			{
				return null;
			}

			var equipmentId = id.Trim();
			var equipment = await _unitOfWork.GenericRepository<TrangThietBi>()
				.Query()
				.AsNoTracking()
				.FirstOrDefaultAsync(t => t.MaThietBi == equipmentId, cancellationToken);

			if (equipment == null)
			{
				return null;
			}

			return new EquipmentDTO
			{
				Id = equipment.MaThietBi,
				Name = string.IsNullOrWhiteSpace(equipment.TenThietBi) ? equipment.MaThietBi : equipment.TenThietBi,
				PurchaseDate = equipment.NgayMua ?? default,
				Quantity = equipment.SoLuong ?? 0,
				UnitPrice = equipment.DonGia ?? 0m,
				TotalPrice = equipment.Gia ?? ((equipment.SoLuong ?? 0) * (equipment.DonGia ?? 0m)),
				RowVersion = equipment.RowVersion
			};
		}
	}
}
