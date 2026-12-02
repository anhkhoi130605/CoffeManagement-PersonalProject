using System.Transactions;

namespace CoffeManagement.Models.Transactions.Interfaces
{
	public class UnitOfWork : IUnitOfWork
	{
		public Task BeginTransactionAsync(CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		public Task BeginTransactionIsolationLevelAsync(IsolationLevel isolationLevel, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		public Task CommitTransactionAsync(CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		public IGenericRepository<T> Repository<T>() where T : class
		{
			throw new NotImplementedException();
		}

		public Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}
	}
}
