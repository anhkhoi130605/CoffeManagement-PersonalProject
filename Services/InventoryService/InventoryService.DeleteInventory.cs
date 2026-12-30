using CoffeManagement.DTOs.Inventory;
using CoffeManagement.Exceptions;
using CoffeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.InventoryService
{
	public partial class InventoryService
	{
		/// <summary>
		/// 6.7.5 Xóa hàng hóa khỏi kho (kiểm tra ràng buộc định lượng thực đơn, khóa lạc quan RowVersion và xóa kèm chi tiết xuất/nhập liên quan)
		/// </summary>
		public async Task<DeleteInventoryDTO> DeleteInventoryItem(DeleteInventoryDTO deleteDto, byte[]? rowVersion = null, CancellationToken cancellationToken = default)
		{
			if (deleteDto.Id == null || deleteDto.Name == null)
			{
				throw new ArgumentNullException(nameof(deleteDto));
			}

			var id = deleteDto.Id?.Trim();
			var name = deleteDto.Name?.Trim();
			if (string.IsNullOrWhiteSpace(id) && string.IsNullOrWhiteSpace(name))
			{
				throw new ArgumentException("Vui lòng chọn hàng hóa cần xóa.");
			}

			var inventoryItem = !string.IsNullOrWhiteSpace(id)
				? await _unitOfWork.GenericRepository<NguyenLieu>()
					.Query()
					.Include(i => i.ChiTietXuatNhapHangs)
					.Include(i => i.DinhLuongs)
					.FirstOrDefaultAsync(i => i.MaNguyenLieu == id, cancellationToken)
				: await _unitOfWork.GenericRepository<NguyenLieu>()
					.Query()
					.Include(i => i.ChiTietXuatNhapHangs)
					.Include(i => i.DinhLuongs)
					.FirstOrDefaultAsync(i => i.TenThanhPhan == name, cancellationToken);

			if (inventoryItem == null)
			{
				throw new KeyNotFoundException($"Không tìm thấy hàng hóa \"{(!string.IsNullOrWhiteSpace(name) ? name : id)}\" trong kho.");
			}

			// Kiểm tra khóa lạc quan (Optimistic Concurrency)
			var effectiveRowVersion = rowVersion is { Length: > 0 }
				? rowVersion
				: deleteDto.RowVersion;

			if (effectiveRowVersion == null || effectiveRowVersion.Length == 0)
			{
				throw new InvalidOperationException("Thiếu thông tin phiên bản dữ liệu. Vui lòng tải lại trang và thử lại.");
			}

			if (inventoryItem.RowVersion == null || !inventoryItem.RowVersion.SequenceEqual(effectiveRowVersion))
			{
				throw new ConcurrencyConflictException(
					$"Dữ liệu hàng hóa \"{inventoryItem.TenThanhPhan}\" vừa được người khác cập nhật trước đó. Vui lòng tải lại trang và thử lại.");
			}

			// Chặn xóa nếu nguyên liệu đang được dùng trong định lượng món của thực đơn
			if (inventoryItem.DinhLuongs.Any())
			{
				throw new InvalidOperationException(
					$"Không thể xóa hàng hóa \"{inventoryItem.TenThanhPhan}\" vì đang được sử dụng trong định lượng món của thực đơn.");
			}

			var latestPrice = inventoryItem.ChiTietXuatNhapHangs
				.Where(x => x.DonGia.HasValue)
				.OrderByDescending(x => x.MaXuatNhap)
				.Select(x => x.DonGia)
				.FirstOrDefault();

			var latestImportDate = inventoryItem.ChiTietXuatNhapHangs
				.OrderByDescending(x => x.NgayNhap)
				.FirstOrDefault()?.NgayNhap;

			var latestExportDate = inventoryItem.ChiTietXuatNhapHangs
				.OrderByDescending(x => x.NgayXuat)
				.FirstOrDefault()?.NgayXuat;

			var quantity = inventoryItem.KhoiLuongTon ?? 0m;
			var result = new DeleteInventoryDTO
			{
				Id = inventoryItem.MaNguyenLieu,
				Name = inventoryItem.TenThanhPhan,
				ImportDate = latestImportDate,
				ExportDate = latestExportDate,
				Quantity = quantity,
				Unit = inventoryItem.DonViTinh,
				Price = latestPrice,
				TotalPrice = quantity * (latestPrice ?? 0m),
				RowVersion = inventoryItem.RowVersion
			};

			// Xóa các bản ghi lịch sử xuất/nhập con trước khi xóa nguyên liệu (trong cùng transaction SaveChangesAsync)
			if (inventoryItem.ChiTietXuatNhapHangs.Any())
			{
				_unitOfWork.GenericRepository<ChiTietXuatNhapHang>().DeleteRange(inventoryItem.ChiTietXuatNhapHangs);
			}

			_unitOfWork.GenericRepository<NguyenLieu>().SetOriginalRowVersion(inventoryItem, effectiveRowVersion);
			_unitOfWork.GenericRepository<NguyenLieu>().Delete(inventoryItem);

			try
			{
				await _unitOfWork.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException ex)
			{
				throw new ConcurrencyConflictException(
					$"Dữ liệu hàng hóa \"{inventoryItem.TenThanhPhan}\" đã bị thay đổi hoặc xóa bởi người khác. Vui lòng tải lại trang và thử lại.", ex);
			}
			catch (DbUpdateException)
			{
				throw new InvalidOperationException("Không thể xóa hàng hóa này vì đang được sử dụng.");
			}

			return result;
		}
	}
}
