using CoffeManagement.DTOs.Sale;
using CoffeManagement.Interfaces.Sales;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Transactions.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.SaleServices
{
	public partial class SaleService : ISalesService
	{
		private readonly IUnitOfWork _unitOfWork;

		public SalesService(IUnitOfWork unitOfWork)
		{
			_unitOfWork = unitOfWork;
		}


		/// <summary>
		/// Xem tất cả các bàn
		/// </summary>
		public async Task<List<TableDTO>> GetAllTablesAsync(CancellationToken cancellationToken = default)
		{
			var tables = await _unitOfWork.GenericRepository<Ban>().GetAllAsync(cancellationToken);

			return tables
				.OrderBy(t => t.MaBan.Length)
				.ThenBy(t => t.MaBan, StringComparer.OrdinalIgnoreCase)
				.Select(t => new TableDTO
				{
					Id = t.MaBan,
					Name = string.IsNullOrWhiteSpace(t.TenBan) ? t.MaBan : t.TenBan,
					Status = t.TrangThaiBan,
					RowVersion = t.RowVersion
				})
				.ToList();
		}

		/// <summary>
		/// Lấy chi tiết bàn theo ID (món đã gọi + thông tin đặt trước)
		/// </summary>
		public async Task<TableDTO?> GetTableByIdAsync(string tableId, CancellationToken cancellationToken = default)
		{
			var table = await _unitOfWork.GenericRepository<Ban>()
				.Query()
				.Include(t => t.ThongTinDatBans)
				.Include(t => t.DonHangs.Where(dh => dh.TrangThai == OrderEnum.Unpaid))
					.ThenInclude(dh => dh.ChiTietDonHangs)
						.ThenInclude(td => td.MaMonNavigation)
				.FirstOrDefaultAsync(b => b.MaBan == tableId, cancellationToken);

			if (table == null)
			{
				return null;
			}

			return MapToTableDTO(table, table.DonHangs);
		}
	}
}
