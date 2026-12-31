namespace CoffeManagement.DTOs.Budget
{
	public class BudgeDTO
	{
		public DateOnly Date { get; set; }
		public DateOnly StartDate { get; set; }
		public DateOnly EndDate { get; set; }
		//Thu tiền
		public decimal Collect { get; set; }
		//Chi tiền
		public decimal Spend { get; set; }
	}
}
