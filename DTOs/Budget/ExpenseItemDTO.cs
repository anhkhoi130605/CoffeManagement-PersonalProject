namespace CoffeManagement.DTOs.Budget
{
	public class ExpenseItemDTO
	{
		public int? Id { get; set; }
		public DateOnly? Date { get; set; }
		public string? Description { get; set; }
		public decimal? Amount { get; set; }
	}
}
