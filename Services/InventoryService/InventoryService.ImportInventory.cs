using CoffeManagement.DTOs.Inventory;
using CoffeManagement.Exceptions;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Entities.Enum;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.InventoryService
{
	public partial class InventoryService
	{
		/// <summary>
		/// 6.7.2 Nhập hàng hóa vào kho (có kiểm soát đồng thời Optimistic Concurrency với RowVersion và chống trùng tên/mã khi tạo mới đồng thời)
		/// </summary>
		public async Task<ImportInventoryDTO> ImportInventoryItem(ImportInventoryDTO importDto, CancellationToken cancellationToken = default)
		{
			if (importDto == null)
			{
				throw new ArgumentNullException(nameof(importDto));
			}

			var name = importDto.Name?.Trim();
			if (string.IsNullOrWhiteSpace(name))
			{
				throw new ArgumentException("Tên nguyên liệu không được để trống.");
			}

			if (name.Length > 100)
			{
				throw new ArgumentException("Tên nguyên liệu không được vượt quá 100 ký tự.");
			}

			var unit = importDto.Unit?.Trim();
			if (string.IsNullOrWhiteSpace(unit))
			{
				throw new ArgumentException("Đơn vị tính không được để trống.");
			}

			if (unit.Length > 30)
			{
				throw new ArgumentException("Đơn vị tính không được vượt quá 30 ký tự.");
			}

			var quantity = importDto.Quantity ?? 0m;
			if (quantity <= 0)
			{
				throw new ArgumentException("Số lượng nhập phải lớn hơn 0.");
			}

			if (!importDto.Price.HasValue || importDto.Price.Value < 0)
			{
				throw new ArgumentException("Đơn giá không được nhỏ hơn 0.");
			}

			var price = importDto.Price.Value;
			var importDate = importDto.ImportDate ?? DateTime.Now;

			// Bước 1: Kiểm tra nguyên liệu đã có trong bảng NguyenLieu chưa
			var existingItem = await _unitOfWork.GenericRepository<NguyenLieu>()
				.Query()
				.FirstOrDefaultAsync(nl => nl.TenThanhPhan == name, cancellationToken);

			NguyenLieu targetItem;
			var isNewItem = existingItem == null;

			if (existingItem != null)
			{
				// Kiểm tra khóa lạc quan nếu form có gửi kèm RowVersion
				if (importDto.RowVersion != null && importDto.RowVersion.Length > 0)
				{
					if (existingItem.RowVersion == null || !existingItem.RowVersion.SequenceEqual(importDto.RowVersion))
					{
						throw new ConcurrencyConflictException(
							$"Dữ liệu tồn kho của \"{existingItem.TenThanhPhan}\" vừa được người khác cập nhật trước đó. Vui lòng tải lại trang và thử lại.");
					}
				}

				if (!string.Equals(existingItem.DonViTinh?.Trim(), unit, StringComparison.OrdinalIgnoreCase))
				{
					throw new InvalidOperationException(
						$"Hàng hóa \"{existingItem.TenThanhPhan}\" đang dùng đơn vị \"{existingItem.DonViTinh}\", không thể nhập theo \"{unit}\".");
				}

				existingItem.KhoiLuongTon = (existingItem.KhoiLuongTon ?? 0m) + quantity;
				_unitOfWork.GenericRepository<NguyenLieu>().Update(existingItem);

				// Gắn OriginalValue cho RowVersion để SQL Server kiểm tra đồng thời khi chạy UPDATE
				var expectedRowVersion = importDto.RowVersion != null && importDto.RowVersion.Length > 0
					? importDto.RowVersion
					: existingItem.RowVersion;
				_unitOfWork.GenericRepository<NguyenLieu>().SetOriginalRowVersion(existingItem, expectedRowVersion);

				targetItem = existingItem;
			}
			else
			{
				// Chưa có: tự sinh mã NLxx mới và thêm mới NguyenLieu
				var existingIds = await _unitOfWork.GenericRepository<NguyenLieu>()
					.Query()
					.AsNoTracking()
					.Select(nl => nl.MaNguyenLieu)
					.ToListAsync(cancellationToken);

				var maxNum = 0;
				var width = 2;
				foreach (var id in existingIds)
				{
					if (!string.IsNullOrWhiteSpace(id)
						&& id.StartsWith("NL", StringComparison.OrdinalIgnoreCase)
						&& id.Length > 2
						&& int.TryParse(id[2..], out var num))
					{
						if (id.Length - 2 > width)
						{
							width = id.Length - 2;
						}
						if (num > maxNum)
						{
							maxNum = num;
						}
					}
				}

				var newId = $"NL{(maxNum + 1).ToString($"D{width}")}";
				var newItem = new NguyenLieu
				{
					MaNguyenLieu = newId,
					TenThanhPhan = name,
					DonViTinh = unit,
					KhoiLuongTon = quantity
				};
				await _unitOfWork.GenericRepository<NguyenLieu>().AddAsync(newItem, cancellationToken);
				targetItem = newItem;
			}

			// Bước 2: Ghi thêm 1 dòng lịch sử nhập vào bảng ChiTietXuatNhapHang
			var chiTiet = new ChiTietXuatNhapHang
			{
				MaNguyenLieu = targetItem.MaNguyenLieu,
				Loai = InventoryActionEnum.Import,
				SoLuong = quantity,
				NgayNhap = importDate,
				NgayXuat = null,
				DonGia = price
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
			catch (DbUpdateException ex) when (isNewItem && ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
			{
				throw new ConcurrencyConflictException(
					$"Hàng hóa \"{name}\" vừa được người khác thêm mới cùng lúc. Vui lòng thử lại để cộng dồn vào tồn kho.", ex);
			}
			catch (DbUpdateException)
			{
				throw new InvalidOperationException("Không thể lưu phiếu nhập hàng. Vui lòng kiểm tra lại dữ liệu và thử lại.");
			}

			// Bước 4: Trả kết quả DTO (kèm RowVersion mới nhất sau khi lưu DB)
			return new ImportInventoryDTO
			{
				Name = name,
				Type = InventoryActionEnum.Import,
				Quantity = quantity,
				Unit = unit,
				Price = price,
				ImportDate = importDate,
				RowVersion = targetItem.RowVersion
			};
		}
	}
}
