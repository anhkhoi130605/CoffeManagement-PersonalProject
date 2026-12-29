using CoffeManagement.DTOs.Inventory;
using CoffeManagement.Exceptions;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Entities.Enum;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.InventoryService
{
	public partial class InventoryService
	{
		/// <summary>
		/// 6.7.3 Xuất hàng hóa khỏi kho (kiểm tra tồn kho, kiểm soát đồng thời RowVersion và ghi lịch sử phiếu xuất)
		/// </summary>
		public async Task<ExportInventoryDTO> ExportInventoryItem(ExportInventoryDTO exportDto, CancellationToken cancellationToken = default)
		{

			//Validate dữ liệu đầu vào
			if (exportDto == null)
			{
				throw new ArgumentNullException(nameof(exportDto));
			}

			var name = exportDto.Name?.Trim();
			if (string.IsNullOrWhiteSpace(name))
			{
				throw new ArgumentException("Tên hàng hóa không được để trống.");
			}

			if (name.Length > 100)
			{
				throw new ArgumentException("Tên hàng hóa không được vượt quá 100 ký tự.");
			}

			var unit = exportDto.Unit?.Trim();
			if (string.IsNullOrWhiteSpace(unit))
			{
				throw new ArgumentException("Đơn vị tính không được để trống.");
			}

			if (unit.Length > 30)
			{
				throw new ArgumentException("Đơn vị tính không được vượt quá 30 ký tự.");
			}

			var quantity = exportDto.Quantity ?? 0m;
			if (quantity <= 0)
			{
				throw new ArgumentException("Số lượng xuất phải lớn hơn 0.");
			}

			var exportDate = exportDto.ExportDate ?? DateTime.Now;

			// Bước 1: Lấy nguyên liệu từ bảng NguyenLieu kèm chi tiết để lấy đơn giá gần nhất
			var existingItem = await _unitOfWork.GenericRepository<NguyenLieu>()
				.Query()
				.Include(nl => nl.ChiTietXuatNhapHangs)
				.FirstOrDefaultAsync(nl => nl.TenThanhPhan == name, cancellationToken);

			if (existingItem == null)
			{
				throw new KeyNotFoundException($"Hàng hóa \"{name}\" không tồn tại trong kho.");
			}

			// Kiểm tra khóa lạc quan (Optimistic Concurrency)
			if (exportDto.RowVersion != null && exportDto.RowVersion.Length > 0)
			{
				if (existingItem.RowVersion == null || !existingItem.RowVersion.SequenceEqual(exportDto.RowVersion))
				{
					throw new ConcurrencyConflictException(
						$"Dữ liệu tồn kho của \"{existingItem.TenThanhPhan}\" vừa được người khác cập nhật trước đó. Vui lòng tải lại trang và thử lại.");
				}
			}

			// Kiểm tra đơn vị tính
			if (!string.Equals(existingItem.DonViTinh?.Trim(), unit, StringComparison.OrdinalIgnoreCase))
			{
				throw new InvalidOperationException(
					$"Hàng hóa \"{existingItem.TenThanhPhan}\" đang dùng đơn vị \"{existingItem.DonViTinh}\", không thể xuất theo \"{unit}\".");
			}

			// Kiểm tra số lượng tồn kho đủ để xuất
			var currentStock = existingItem.KhoiLuongTon ?? 0m;
			if (currentStock < quantity)
			{
				throw new InvalidOperationException(
					$"Số lượng xuất ({quantity:0.##} {existingItem.DonViTinh}) vượt quá tồn kho hiện tại ({currentStock:0.##} {existingItem.DonViTinh}).");
			}

			existingItem.KhoiLuongTon = currentStock - quantity;
			_unitOfWork.GenericRepository<NguyenLieu>().Update(existingItem);

			// Gắn OriginalValue cho RowVersion để SQL Server kiểm tra đồng thời khi chạy UPDATE
			var expectedRowVersion = exportDto.RowVersion != null && exportDto.RowVersion.Length > 0
				? exportDto.RowVersion
				: existingItem.RowVersion;
			_unitOfWork.GenericRepository<NguyenLieu>().SetOriginalRowVersion(existingItem, expectedRowVersion);

			var latestPrice = existingItem.ChiTietXuatNhapHangs
				.Where(ct => ct.DonGia.HasValue)
				.OrderByDescending(ct => ct.MaXuatNhap)
				.Select(ct => ct.DonGia)
				.FirstOrDefault();

			// Bước 2: Ghi thêm 1 dòng lịch sử xuất vào bảng ChiTietXuatNhapHang
			var chiTiet = new ChiTietXuatNhapHang
			{
				MaNguyenLieu = existingItem.MaNguyenLieu,
				Loai = InventoryActionEnum.Export,
				SoLuong = quantity,
				NgayNhap = null,
				NgayXuat = exportDate,
				DonGia = latestPrice
			};
			await _unitOfWork.GenericRepository<ChiTietXuatNhapHang>().AddAsync(chiTiet, cancellationToken);

			// Bước 3: Lưu cả 2 bảng trong cùng 1 transaction và bắt xung đột đồng thời
			try
			{
				await _unitOfWork.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException ex)
			{
				throw new ConcurrencyConflictException(
					$"Dữ liệu tồn kho của \"{name}\" vừa được người khác cập nhật hoặc xóa trước đó. Vui lòng tải lại trang và thử lại.", ex);
			}
			catch (DbUpdateException)
			{
				throw new InvalidOperationException("Không thể lưu phiếu xuất hàng. Vui lòng kiểm tra lại dữ liệu và thử lại.");
			}

			// Bước 4: Trả kết quả DTO (kèm RowVersion mới nhất sau khi lưu DB)
			return new ExportInventoryDTO
			{
				Name = name,
				Type = InventoryActionEnum.Export,
				Quantity = quantity,
				Unit = existingItem.DonViTinh,
				ExportDate = exportDate,
				RowVersion = existingItem.RowVersion
			};
		}
	}
}
