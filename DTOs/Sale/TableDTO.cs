using CoffeManagement.Models.Entities.Enum;

namespace CoffeManagement.DTOs.Sale
{
	public class TableDTO
	{
		public string? Id { get; set; }
		public string? Name { get; set; }
		public TableEnum Status { get; set; }
		public List<OrderedItemDTO> OrderedItems { get; set; } = new();
		public List<ReservationDTO> Reservations { get; set; } = new();
	}
}
