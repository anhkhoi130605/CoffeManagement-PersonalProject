using CoffeManagement.Models.Entities;
using System.Linq.Expressions;

namespace CoffeManagement.Models.Transactions.Interfaces
{
	public interface IGenericRepository<T> where T : class
	{
		/// <summary>
		/// Lấy tất cả
		/// </summary>
		/// <param name="includes"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken = default, params Expression<Func<T, object>>[] includes);



		/// <summary>
		/// Tìm kiếm
		/// </summary>
		/// <param name="predicate"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);




		/// <summary>
		/// Lấy theo Id
		/// </summary>
		/// <param name="id"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default);




		/// <summary>
		/// Dùng khi cần Include, OrderBy, phân trang phức tạp
		/// </summary>
		/// <returns></returns>
		IQueryable<T> Query();



		/// <summary>
		/// Lấy theo tên
		/// </summary>
		/// <param name="id"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		Task<T?> GetByUserNameAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);





		/// <summary>
		/// Thêm 1 phần tử
		/// </summary>
		/// <param name="entity"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		Task AddAsync(T entity, CancellationToken cancellationToken = default);




		/// <summary>
		/// Thêm phần tử trong khoảng
		/// </summary>
		/// <param name="entities"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default);




		/// <summary>
		/// Cập nhật 
		/// </summary>
		/// <param name="entity"></param>
		void Update(T entity);



		/// <summary>
		/// Gán OriginalValue cho cột RowVersion để EF Core kiểm tra khóa lạc quan (Optimistic Concurrency)
		/// </summary>
		/// <param name="entity"></param>
		/// <param name="rowVersion"></param>
		void SetOriginalRowVersion(T entity, byte[] rowVersion);



		/// <summary>
		/// Đánh dấu một thuộc tính là đã thay đổi để EF Core luôn sinh câu UPDATE (kèm kiểm tra và tăng RowVersion)
		/// </summary>
		/// <param name="entity"></param>
		/// <param name="propertyName"></param>
		void MarkPropertyModified(T entity, string propertyName);




		/// <summary>
		/// Xóa 1 phần tử
		/// </summary>
		/// <param name="entity"></param>
		void Delete(T entity);




		/// <summary>
		/// Xóa trong khoảng
		/// </summary>
		/// <param name="entities"></param>
		void DeleteRange(IEnumerable<T> entities);
	}
}
