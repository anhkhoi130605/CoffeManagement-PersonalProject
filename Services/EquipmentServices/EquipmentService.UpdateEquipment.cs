using CoffeManagement.DTOs.Equipment;

namespace CoffeManagement.Services.EquipmentServices
{
	public partial class EquipmentService
	{
		/// <summary>
		/// Cập nhật thông tin 1 thiết bị
		/// </summary>
		/// <param name="id"></param>
		/// <param name="equipment"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		/// <exception cref="NotImplementedException"></exception>
		public async Task<EquipmentDTO?> UpdateEquipmentAsync(int id, EquipmentDTO equipment, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}
	}
}
