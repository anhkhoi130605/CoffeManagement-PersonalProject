using CoffeManagement.DTOs.Equipment;

namespace CoffeManagement.Interfaces.Equipments
{
	/// <summary>
	/// Interface xử lý nghiệp vụ 6.6 Quản lý trang thiết bị (Xem, thêm, sửa, xóa thiết bị).
	/// </summary>
	public interface IEquipmentService
	{
		Task<List<EquipmentDTO>> GetAllEquipmentsAsync(CancellationToken cancellationToken = default);
	}
}
