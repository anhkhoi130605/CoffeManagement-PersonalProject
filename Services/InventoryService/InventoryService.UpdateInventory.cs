using CoffeManagement.DTOs.Inventory;
using CoffeManagement.Exceptions;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Entities.Enum;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.InventoryService
{
	/// <summary>
	/// 6.7.4 Chỉnh sửa thông tin hàng hóa (có kiểm soát đồng thời RowVersion và kiểm tra trùng tên)
	/// </summary>
	public partial class InventoryService
	{
		

		/// <summary>
		/// Cập nhật thông tin mặt hàng (Tên hàng, Số lượng tồn, Đơn vị, Đơn giá, Ngày nhập)
		/// </summary>
		public async Task<UpdateInventoryItemDTO> UpdateInventoryItem(UpdateInventoryItemDTO updateDto, CancellationToken cancellationToken = default)
		{
			if (updateDto == null)
			{
				throw new ArgumentNullException(nameof(updateDto));
			}

			var name = updateDto.Name?.Trim();
			if (string.IsNullOrWhiteSpace(name))
			{
				throw new ArgumentException("Tên hàng hóa không được để trống.");
			}

			if (name.Length > 100)
			{
				throw new ArgumentException("Tên hàng hóa không được vượt quá 100 ký tự.");
			}

			var unit = updateDto.Unit?.Trim();
			if (string.IsNullOrWhiteSpace(unit))
			{
				throw new ArgumentException("Đơn vị tính không được để trống.");
			}

			if (unit.Length > 30)
			{
				throw new ArgumentException("Đơn vị tính không được vượt quá 30 ký tự.");
			}

			var quantity = updateDto.Quantity ?? 0m;
			if (quantity < 0)
			{
				throw new ArgumentException("Số lượng không được nhỏ hơn 0.");
			}

			if (!updateDto.Price.HasValue || updateDto.Price.Value < 0)
			{
				throw new ArgumentException("Đơn giá không được nhỏ hơn 0.");
			}

			var price = updateDto.Price.Value;
			var importDate = updateDto.ImportDate ?? DateTime.Now;
			var targetId = updateDto.Id?.Trim();

			// Bước 1: Tìm nguyên liệu theo MaNguyenLieu (giữ nguyên khóa chính kể cả khi đổi Tên hàng), fallback theo tên nếu không có Id
			var existingItem = !string.IsNullOrWhiteSpace(targetId)
				? await _unitOfWork.GenericRepository<NguyenLieu>()
					.Query()
					.Include(nl => nl.ChiTietXuatNhapHangs)
					.FirstOrDefaultAsync(nl => nl.MaNguyenLieu == targetId, cancellationToken)
				: await _unitOfWork.GenericRepository<NguyenLieu>()
					.Query()
					.Include(nl => nl.ChiTietXuatNhapHangs)
					.FirstOrDefaultAsync(nl => nl.TenThanhPhan == name, cancellationToken);

			if (existingItem == null)
			{
				throw new KeyNotFoundException("Hàng hóa không tồn tại trong kho.");
			}

			// Kiểm tra khóa lạc quan (Optimistic Concurrency)
			if (updateDto.RowVersion == null || updateDto.RowVersion.Length == 0)
			{
				throw new InvalidOperationException("Thiếu thông tin phiên bản dữ liệu. Vui lòng tải lại trang và thử lại.");
			}

			if (existingItem.RowVersion == null || !existingItem.RowVersion.SequenceEqual(updateDto.RowVersion))
			{
				throw new ConcurrencyConflictException(
					$"Dữ liệu hàng hóa \"{existingItem.TenThanhPhan}\" vừa được người khác cập nhật trước đó. Vui lòng tải lại trang và thử lại.");
			}

			// Kiểm tra trùng tên với các mặt hàng khác
			var duplicateItem = await _unitOfWork.GenericRepository<NguyenLieu>()
				.Query()
				.AsNoTracking()
				.FirstOrDefaultAsync(nl => nl.TenThanhPhan == name && nl.MaNguyenLieu != existingItem.MaNguyenLieu, cancellationToken);

			if (duplicateItem != null)
			{
				throw new InvalidOperationException($"Tên hàng hóa \"{name}\" đã tồn tại trong kho. Vui lòng nhập tên khác.");
			}

			// Bước 2: Cập nhật thông tin trên bảng NguyenLieu
			existingItem.TenThanhPhan = name;
			existingItem.DonViTinh = unit;
			existingItem.KhoiLuongTon = quantity;

			_unitOfWork.GenericRepository<NguyenLieu>().Update(existingItem);
			_unitOfWork.GenericRepository<NguyenLieu>().SetOriginalRowVersion(existingItem, updateDto.RowVersion);

			// Cập nhật Đơn giá & Ngày nhập ở phiếu nhập mới nhất (hoặc tạo phiếu mới nếu mặt hàng chưa từng có chi tiết nhập)
			var latestImport = existingItem.ChiTietXuatNhapHangs
				.Where(ct => ct.Loai == InventoryActionEnum.Import || ct.NgayNhap.HasValue)
				.OrderByDescending(ct => ct.NgayNhap)
				.ThenByDescending(ct => ct.MaXuatNhap)
				.FirstOrDefault();

			if (latestImport != null)
			{
				latestImport.DonGia = price;
				latestImport.NgayNhap = importDate;
				_unitOfWork.GenericRepository<ChiTietXuatNhapHang>().Update(latestImport);
			}
			else
			{
				var newImportDetail = new ChiTietXuatNhapHang
				{
					MaNguyenLieu = existingItem.MaNguyenLieu,
					Loai = InventoryActionEnum.Import,
					SoLuong = quantity,
					NgayNhap = importDate,
					NgayXuat = null,
					DonGia = price
				};
				await _unitOfWork.GenericRepository<ChiTietXuatNhapHang>().AddAsync(newImportDetail, cancellationToken);
			}

			// Bước 3: Lưu cả 2 bảng trong cùng 1 transaction và bắt xung đột đồng thời
			try
			{
				await _unitOfWork.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException ex)
			{
				throw new ConcurrencyConflictException(
					$"Dữ liệu hàng hóa \"{name}\" vừa được người khác cập nhật hoặc xóa trước đó. Vui lòng tải lại trang và thử lại.", ex);
			}
			catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
			{
				throw new ConcurrencyConflictException(
					$"Tên hàng hóa \"{name}\" vừa được người khác sử dụng cùng lúc. Vui lòng nhập tên khác.", ex);
			}
			catch (DbUpdateException)
			{
				throw new InvalidOperationException("Không thể cập nhật thông tin hàng hóa. Vui lòng kiểm tra lại dữ liệu và thử lại.");
			}

			// Bước 4: Trả kết quả DTO (kèm RowVersion mới nhất sau khi lưu DB)
			return new UpdateInventoryItemDTO
			{
				Id = existingItem.MaNguyenLieu,
				Name = existingItem.TenThanhPhan,
				Type = InventoryActionEnum.Import,
				Quantity = quantity,
				Unit = unit,
				Price = price,
				ImportDate = importDate,
				RowVersion = existingItem.RowVersion
			};
		}
	}
}
