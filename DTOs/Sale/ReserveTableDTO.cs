namespace CoffeManagement.DTOs.Sale
{
	public class ReserveTableDTO
	{
		public TableDTO? Table { get; set; }
		public ReservationDTO? Reservation { get; set; }
		public string? EmployeeId { get; set; }
	}
}
