using System.Linq.Expressions;
using CoffeManagement.Models.Context;
using CoffeManagement.Models.Transactions.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Models.Transactions.Implementations
{
	public class GenericRepository<T> : IGenericRepository<T> where T : class
	{
		private readonly ApplicationDbContext _context;
		private readonly DbSet<T> _dbSet;
		public GenericRepository(ApplicationDbContext context)
		{
			_context = context;
			_dbSet = _context.Set<T>();
		}
		public async Task AddAsync(T entity, CancellationToken cancellationToken = default)
		{
			 await _dbSet.AddAsync(entity, cancellationToken);
		}

		public async Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default)
		{
			await _dbSet.AddRangeAsync(entities, cancellationToken);
		}

		public void Delete(T entity)
		{
			_dbSet.Remove(entity);
		}

		public void DeleteRange(IEnumerable<T> entities)
		{
			_dbSet.RemoveRange(entities);
		}

		public async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
		{
			 return await _dbSet.Where(predicate).ToListAsync(cancellationToken);
		}

		public async Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken = default, params Expression<Func<T, object>>[] includes)
		{
			IQueryable<T> query = _dbSet;
			foreach (var include in includes)
			{
				query = query.Include(include);
			}
			return await query.ToListAsync(cancellationToken);
		}

		public async Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default)
		{
			return await _dbSet.FindAsync(new object[] { id }, cancellationToken);
		}

		public async Task<T?> GetByUserNameAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
		{
			return await _dbSet.FirstOrDefaultAsync(predicate, cancellationToken);
		}

		public IQueryable<T> Query()
		{
			return _dbSet.AsQueryable();
		}

		public void Update(T entity)
		{
			 _dbSet.Update(entity);
		}

		public void SetOriginalRowVersion(T entity, byte[] rowVersion)
		{
			_context.Entry(entity).Property("RowVersion").OriginalValue = rowVersion;
		}

		public void MarkPropertyModified(T entity, string propertyName)
		{
			_context.Entry(entity).Property(propertyName).IsModified = true;
		}
	}
}
