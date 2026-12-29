using CoffeManagement.DTOs.Equipment;

namespace CoffeManagement.Interfaces.Equipments
{
	/// <summary>
	/// Interface xử lý nghiệp vụ 6.6 Quản lý trang thiết bị (Xem, thêm, sửa, xóa thiết bị).
	/// </summary>
	public interface IEquipmentService
	{
		Task<List<EquipmentDTO>> GetAllEquipmentsAsync(CancellationToken cancellationToken = default);
		Task<List<EquipmentDTO>> SearchEquipmentsAsync(string? keyword, DateOnly? fromDate = null, DateOnly? toDate = null, CancellationToken cancellationToken = default);
		Task<EquipmentDTO?> GetEquipmentByIdAsync(string id, CancellationToken cancellationToken = default);
		Task<EquipmentDTO?> CreateEquipmentAsync(EquipmentDTO equipment, CancellationToken cancellationToken = default);
		Task<EquipmentDTO?> UpdateEquipmentAsync(string id, EquipmentDTO equipment, CancellationToken cancellationToken = default);
		Task<EquipmentDTO> DeleteEquipmentAsync(string id, byte[]? rowVersion = null, CancellationToken cancellationToken = default);
	}
}
