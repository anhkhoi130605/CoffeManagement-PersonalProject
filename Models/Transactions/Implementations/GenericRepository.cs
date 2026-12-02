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

		public async Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken = default)
		{
			return await _dbSet.ToListAsync(cancellationToken);
		}

		public async Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default)
		{
			return await _dbSet.FindAsync(id, cancellationToken);
		}

		public async Task<T?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
		{
			return await _dbSet.FirstOrDefaultAsync(x => EF.Property<string>(x, propertyName) == name, cancellationToken);
		}

		public IQueryable<T> Query()
		{
			throw new NotImplementedException();
		}

		public void Update(T entity)
		{
			throw new NotImplementedException();
		}
	}
}
