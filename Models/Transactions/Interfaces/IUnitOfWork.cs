using System.Data;

namespace CoffeManagement.Models.Transactions.Interfaces
{
	public interface IUnitOfWork : IDisposable, IAsyncDisposable
	{
		// Khai báo Generic Repository động cho mọi Entity (không cần tạo class riêng nếu chỉ dùng CRUD cơ bản)
		IGenericRepository<T> GenericRepository<T>() where T : class;

		// Nếu có Repository riêng cho nghiệp vụ đặc thù thì khai báo thêm ở đây:
		// IDonHangRepository DonHangs { get; }

		Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
		Task BeginTransactionAsync(CancellationToken cancellationToken = default);
		Task BeginTransactionIsolationLevelAsync(IsolationLevel isolationLevel, CancellationToken cancellationToken = default);
		Task CommitTransactionAsync(CancellationToken cancellationToken = default);
		Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
	}
}
