using CoffeManagement.DTOs.Sale;
using CoffeManagement.Interfaces.Sales;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Transactions.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services
{
	/// <summary>
	/// Service xử lý nghiệp vụ 6.5 Quản lý bán hàng (UC04).
	/// Chức năng: Quản lý bàn (xem, chuyển, gộp, tách, hủy, đặt bàn), gọi món, thanh toán hóa đơn và cài đặt in ấn (Ban, DonHang, ChiTietDonHang, ThongTinDatBan, LichSuThaoTacBan, CaiDatInAn).
	/// </summary>
	public class SalesService : ISalesService
	{
		private readonly IUnitOfWork _unitOfWork;

		public SalesService(IUnitOfWork unitOfWork)
		{
			_unitOfWork = unitOfWork;
		}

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
					Status = t.TrangThaiBan
				})
				.ToList();
		}

		public async Task<TableDTO?> GetTableByIdAsync(string tableId, CancellationToken cancellationToken = default)
		{
			var table = await _unitOfWork.GenericRepository<Ban>()
				.Query()
				.Include(t => t.ThongTinDatBans)
				.Include(t => t.DonHangs.Where(dh => dh.TrangThai == null || dh.TrangThai == "Chưa thanh toán"))
					.ThenInclude(dh => dh.ChiTietDonHangs)
						.ThenInclude(td => td.MaMonNavigation)
				.FirstOrDefaultAsync(b => b.MaBan == tableId, cancellationToken);

			if (table == null)
			{
				return null;
			}

			var dto = new TableDTO
			{
				Id = table.MaBan,
				Name = string.IsNullOrWhiteSpace(table.TenBan) ? table.MaBan : table.TenBan,
				Status = table.TrangThaiBan,

				//Các món đã gọi
				OrderedItems = table.DonHangs
					.SelectMany(dh => dh.ChiTietDonHangs)
					.GroupBy(ct => new
					{
						ct.MaMon,
						TenMon = ct.MaMonNavigation?.TenMon ?? ct.MaMon,
						ct.DonGia
					})
					.Select(g => new OrderedItemDTO
					{
						DishId = g.Key.MaMon,
						DishName = g.Key.TenMon,
						Quantity = g.Sum(x => x.SoLuong),
						UnitPrice = g.Key.DonGia
					})
					.ToList(),


				//Đặt trước
				Reservations = table.ThongTinDatBans
					.OrderBy(r => r.Ngay)
					.ThenBy(r => r.Gio)
					.Select(r => new ReservationDTO
					{
						ReservationId = r.MaDatBan,
						TableId = r.MaBan,
						CustomerName = r.KhachHang,
						Date = r.Ngay,
						Time = r.Gio,
						PhoneNumber = r.SoDienThoai
					})
					.ToList()
			};

			return dto;
		}
	}
}
