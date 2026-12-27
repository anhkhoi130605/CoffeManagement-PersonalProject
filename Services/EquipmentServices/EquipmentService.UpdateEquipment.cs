using CoffeManagement.DTOs.Equipment;
using CoffeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.EquipmentServices
{
	public partial class EquipmentService
	{
		/// <summary>
		/// Cập nhật thông tin 1 thiết bị (kiểm tra tồn tại, trùng tên và tính lại thành tiền)
		/// </summary>
		/// <param name="id"></param>
		/// <param name="equipment"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		public async Task<EquipmentDTO?> UpdateEquipmentAsync(string id, EquipmentDTO equipment, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(id))
			{
				throw new ArgumentException("Vui lòng chọn trang thiết bị cần chỉnh sửa.");
			}

			if (equipment == null)
			{
				throw new ArgumentNullException(nameof(equipment));
			}

			if (string.IsNullOrWhiteSpace(equipment.Name))
			{
				throw new ArgumentException("Vui lòng nhập tên thiết bị.");
			}

			var name = equipment.Name.Trim();
			if (name.Length > 100)
			{
				throw new ArgumentException("Tên thiết bị không được vượt quá 100 ký tự.");
			}

			if (equipment.Quantity < 1)
			{
				throw new ArgumentException("Số lượng phải lớn hơn hoặc bằng 1.");
			}

			if (equipment.UnitPrice < 0)
			{
				throw new ArgumentException("Đơn giá không được nhỏ hơn 0.");
			}

			var equipmentId = id.Trim();
			var existingEquipment = await _unitOfWork.GenericRepository<TrangThietBi>()
				.GetByIdAsync(equipmentId, cancellationToken);

			if (existingEquipment == null)
			{
				throw new KeyNotFoundException("Trang thiết bị không tồn tại.");
			}

			var duplicateEquipment = await _unitOfWork.GenericRepository<TrangThietBi>()
				.Query()
				.AsNoTracking()
				.FirstOrDefaultAsync(x => x.TenThietBi == name && x.MaThietBi != existingEquipment.MaThietBi, cancellationToken);

			if (duplicateEquipment != null)
			{
				throw new InvalidOperationException("Tên thiết bị đã tồn tại. Vui lòng nhập tên trang thiết bị khác.");
			}

			var purchaseDate = equipment.PurchaseDate == default
				? (existingEquipment.NgayMua ?? DateOnly.FromDateTime(DateTime.Today))
				: equipment.PurchaseDate;
			var totalPrice = equipment.Quantity * equipment.UnitPrice;

			existingEquipment.TenThietBi = name;
			existingEquipment.NgayMua = purchaseDate;
			existingEquipment.SoLuong = equipment.Quantity;
			existingEquipment.DonGia = equipment.UnitPrice;
			existingEquipment.Gia = totalPrice;

			_unitOfWork.GenericRepository<TrangThietBi>().Update(existingEquipment);
			await _unitOfWork.SaveChangesAsync(cancellationToken);

			return new EquipmentDTO
			{
				Id = existingEquipment.MaThietBi,
				Name = existingEquipment.TenThietBi,
				PurchaseDate = purchaseDate,
				Quantity = equipment.Quantity,
				UnitPrice = equipment.UnitPrice,
				TotalPrice = totalPrice
			};
		}
	}
}
