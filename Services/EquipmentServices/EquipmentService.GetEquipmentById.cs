using CoffeManagement.DTOs.Equipment;

namespace CoffeManagement.Services.EquipmentServices
{
	public partial class EquipmentService
	{
		/// <summary>
		/// Lấy 1 thiết bị theo Id
		/// </summary>
		/// <param name="id"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		/// <exception cref="NotImplementedException"></exception>
		public async Task<EquipmentDTO?> GetEquipmentByIdAsync(int id, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}
	}
}
