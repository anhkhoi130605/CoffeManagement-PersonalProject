using CoffeManagement.DTOs.Sale;
using CoffeManagement.Models.Entities;

namespace CoffeManagement.Services.SaleServices
{
	public partial class SaleService
	{
		/// <summary>
		/// Mapping table
		/// </summary>
		/// <param name="table"></param>
		/// <param name="unpaidOrders"></param>
		/// <returns></returns>
		private static TableDTO MapToTableDTO(Ban table, IEnumerable<DonHang> unpaidOrders)
		{
			return new TableDTO
			{
				Id = table.MaBan,
				Name = string.IsNullOrWhiteSpace(table.TenBan) ? table.MaBan : table.TenBan,
				Status = table.TrangThaiBan,
				RowVersion = table.RowVersion,
				OrderedItems = unpaidOrders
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
		}
	}
}
