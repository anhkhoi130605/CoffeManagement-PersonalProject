using CoffeManagement.Models.Context;
using CoffeManagement.Models.Transactions.Implementations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Collections.Concurrent;
using System.Data;

namespace CoffeManagement.Models.Transactions.Interfaces
{
	public class UnitOfWork : IUnitOfWork
	{
		private readonly ApplicationDbContext _context;
		private IDbContextTransaction? _currentTransaction;
		private readonly ConcurrentDictionary<string, object> _repositories = new ConcurrentDictionary<string, object>();
		private bool _disposed;
		public UnitOfWork(ApplicationDbContext context)
		{
			_context = context;
		}


		public void Dispose()
		{
			Dispose(disposing: true);
			GC.SuppressFinalize(this);
		}


		protected virtual void Dispose(bool disposing)
		{
			if (_disposed) return;

			if (disposing)
			{
				_currentTransaction?.Dispose();
				_context.Dispose();
			}

			_disposed = true;
		}

		public async ValueTask DisposeAsync()
		{
			if (_currentTransaction != null)
			{
				await _currentTransaction.DisposeAsync();
			}
			await _context.DisposeAsync();
			GC.SuppressFinalize(this);
		}


		protected virtual async ValueTask DisposeAsyncCore()
		{
			if (_disposed) return;

			if (_currentTransaction != null)
			{
				await _currentTransaction.DisposeAsync();
				_currentTransaction = null;
			}

			await _context.DisposeAsync();
			_disposed = true;
		}


		public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
		{
			if (_currentTransaction != null) return;
			_currentTransaction = await _context.Database.BeginTransactionAsync(cancellationToken);
		}

		public IGenericRepository<T> GenericRepository<T>() where T : class
		{
			var typeName = typeof(T).Name;
			return (IGenericRepository<T>)_repositories.GetOrAdd(typeName,_ => new GenericRepository<T>(_context));
		}

		public async Task BeginTransactionIsolationLevelAsync(IsolationLevel isolationLevel, CancellationToken cancellationToken = default)
		{
			if (_currentTransaction != null) return;
			_currentTransaction = await _context.Database.BeginTransactionAsync(isolationLevel, cancellationToken);
		}

		public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
		{
			if (_currentTransaction == null) return;
			try
			{
				await _context.SaveChangesAsync(cancellationToken);
				await _currentTransaction.CommitAsync(cancellationToken);
			}
			catch
			{
				await RollbackTransactionAsync(cancellationToken);
				throw;
			}
			finally
			{
				if (_currentTransaction != null)
				{
					await _currentTransaction.DisposeAsync();
					_currentTransaction = null;
				}
			}
		}

		public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
		{
			if (_currentTransaction == null) return;
			try
			{
				await _currentTransaction.RollbackAsync(cancellationToken);
			}
			finally
			{
				if (_currentTransaction != null)
				{
					await _currentTransaction.DisposeAsync();
					_currentTransaction = null;
				}
			}
		}

		public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
		{
			return await _context.SaveChangesAsync(cancellationToken);
		}

		
	}
}
