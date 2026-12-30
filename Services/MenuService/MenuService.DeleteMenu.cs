using CoffeManagement.DTOs.Menu;
using CoffeManagement.Exceptions;
using CoffeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.MenuService
{
	public partial class MenuService
	{
		/// <summary>
		/// 6.8.4 Xóa món khỏi thực đơn (kiểm tra ràng buộc đơn hàng/khuyến mãi, khóa lạc quan RowVersion và xóa kèm định lượng)
		/// </summary>
		public async Task<DeleteMenuDTO> DeleteMenuAsync(string id, byte[]? rowVersion = null, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(id))
			{
				throw new ArgumentException("Vui lòng chọn món cần xóa.");
			}

			var targetId = id.Trim();
			var menuItem = await _unitOfWork.GenericRepository<ThucDon>()
				.Query()
				.Include(t => t.DinhLuongs)
					.ThenInclude(dl => dl.MaNguyenLieuNavigation)
				.Include(t => t.ChiTietDonHangs)
				.Include(t => t.ChiTietKhuyenMais)
				.FirstOrDefaultAsync(t => t.MaMon == targetId, cancellationToken);

			if (menuItem == null)
			{
				throw new KeyNotFoundException($"Không tìm thấy món có mã \"{targetId}\" trong thực đơn.");
			}

			// Kiểm tra khóa lạc quan (Optimistic Concurrency)
			if (rowVersion == null || rowVersion.Length == 0)
			{
				throw new InvalidOperationException("Thiếu thông tin phiên bản dữ liệu. Vui lòng tải lại trang và thử lại.");
			}

			if (menuItem.RowVersion == null || !menuItem.RowVersion.SequenceEqual(rowVersion))
			{
				throw new ConcurrencyConflictException(
					$"Dữ liệu món \"{menuItem.TenMon}\" vừa được người khác cập nhật trước đó. Vui lòng tải lại trang và thử lại.");
			}

			if (menuItem.ChiTietDonHangs.Any())
			{
				throw new InvalidOperationException(
					$"Không thể xóa món \"{menuItem.TenMon}\" vì đã phát sinh trong lịch sử đơn hàng.");
			}

			if (menuItem.ChiTietKhuyenMais.Any())
			{
				throw new InvalidOperationException(
					$"Không thể xóa món \"{menuItem.TenMon}\" vì đang được áp dụng trong chương trình khuyến mãi.");
			}

			var result = new DeleteMenuDTO
			{
				Id = menuItem.MaMon,
				Number = menuItem.SoThuTu,
				Name = menuItem.TenMon,
				Price = menuItem.GiaTien,
				Ingredients = menuItem.DinhLuongs
					.OrderBy(dl => dl.MaNguyenLieu, StringComparer.OrdinalIgnoreCase)
					.Select(dl => new MenuIngredientDTO
					{
						IngredientId = dl.MaNguyenLieu,
						IngredientName = dl.MaNguyenLieuNavigation?.TenThanhPhan ?? dl.MaNguyenLieu,
						Quantity = dl.KhoiLuong,
						Unit = string.IsNullOrWhiteSpace(dl.DonViTinh)
							? dl.MaNguyenLieuNavigation?.DonViTinh
							: dl.DonViTinh
					})
					.ToList(),
				RowVersion = menuItem.RowVersion
			};

			// Xóa định lượng con trước khi xóa món trong cùng 1 transaction SaveChangesAsync
			if (menuItem.DinhLuongs.Any())
			{
				_unitOfWork.GenericRepository<DinhLuong>().DeleteRange(menuItem.DinhLuongs);
			}

			_unitOfWork.GenericRepository<ThucDon>().SetOriginalRowVersion(menuItem, rowVersion);
			_unitOfWork.GenericRepository<ThucDon>().Delete(menuItem);

			try
			{
				await _unitOfWork.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException ex)
			{
				throw new ConcurrencyConflictException(
					$"Dữ liệu món \"{menuItem.TenMon}\" đã bị thay đổi hoặc xóa bởi người khác. Vui lòng tải lại trang và thử lại.", ex);
			}
			catch (DbUpdateException)
			{
				throw new InvalidOperationException("Không thể xóa món này vì đang có dữ liệu liên quan.");
			}

			return result;
		}
	}
}
