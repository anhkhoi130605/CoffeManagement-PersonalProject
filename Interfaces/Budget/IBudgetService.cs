using CoffeManagement.DTOs.Budget;

namespace CoffeManagement.Interfaces.Budget
{
	/// <summary>
	/// Interface xử lý nghiệp vụ 6.10 Quản lý ngân sách (Xem thu chi, thêm chi tiêu).
	/// </summary>
	public interface IBudgetService
	{
		Task<List<BudgeDTO>> GetAllBudgetAsync(DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default);
		Task<List<ExpenseItemDTO>> GetAllExpensesAsync(CancellationToken cancellationToken = default);
		Task<List<ExpenseItemDTO>> AddExpensesAsync(List<ExpenseItemDTO> expenses, string? username, CancellationToken cancellationToken = default);
	}
}
