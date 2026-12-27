using CoffeManagement.DTOs.Equipment;

namespace CoffeManagement.Interfaces.Equipments
{
	/// <summary>
	/// Interface xử lý nghiệp vụ 6.6 Quản lý trang thiết bị (Xem, thêm, sửa, xóa thiết bị).
	/// </summary>
	public interface IEquipmentService
	{
		Task<List<EquipmentDTO>> GetAllEquipmentsAsync(CancellationToken cancellationToken = default);
		Task<EquipmentDTO?> GetEquipmentByIdAsync(int id, CancellationToken cancellationToken = default);
		Task<EquipmentDTO?> CreateEquipmentAsync(EquipmentDTO equipment, CancellationToken cancellationToken = default);
		Task<EquipmentDTO?> UpdateEquipmentAsync(int id, EquipmentDTO equipment, CancellationToken cancellationToken = default);
		Task<bool> DeleteEquipmentAsync(int id, CancellationToken cancellationToken = default);
	}
}
