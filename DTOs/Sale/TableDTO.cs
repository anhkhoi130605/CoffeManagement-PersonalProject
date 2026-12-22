using CoffeManagement.Models.Entities.Enum;

namespace CoffeManagement.DTOs.Sale
{
	public class TableDTO
	{
		public string? Id { get; set; }
		public string? Name { get; set; }
		public TableEnum Status { get; set; }
		public byte[]? RowVersion { get; set; }
		public string RowVersionBase64 => RowVersion is { Length: > 0 }
			? Convert.ToBase64String(RowVersion)
			: string.Empty;
		public List<OrderedItemDTO> OrderedItems { get; set; } = new();
		public List<ReservationDTO> Reservations { get; set; } = new();
	}
}
