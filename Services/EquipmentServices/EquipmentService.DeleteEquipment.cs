using CoffeManagement.DTOs.Equipment;
using CoffeManagement.Exceptions;
using CoffeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.EquipmentServices
{
	public partial class EquipmentService
	{
		/// <summary>
		/// Xóa 1 thiết bị
		/// </summary>
		/// <param name="id"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		public async Task<EquipmentDTO> DeleteEquipmentAsync(string id, byte[]? rowVersion = null, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(id))
			{
				throw new ArgumentException("Id thiết bị muốn xóa không được để trống.");
			}

			id = id.Trim();
			var equipments = await _unitOfWork.GenericRepository<TrangThietBi>().GetByIdAsync(id, cancellationToken);

			if (equipments == null)
			{
				throw new KeyNotFoundException($"Không tìm thấy thiết bị có id: {id}");
			}

			// Kiểm tra khóa lạc quan (Optimistic Concurrency)
			if (rowVersion == null || rowVersion.Length == 0)
			{
				throw new InvalidOperationException("Thiếu thông tin phiên bản dữ liệu. Vui lòng tải lại trang và thử lại.");
			}

			if (equipments.RowVersion == null || !equipments.RowVersion.SequenceEqual(rowVersion))
			{
				throw new ConcurrencyConflictException("Dữ liệu trang thiết bị đã được người khác cập nhật trước đó. Vui lòng tải lại trang và thử lại.");
			}

			var result = new EquipmentDTO
			{
				Id = equipments.MaThietBi,
				Name = string.IsNullOrWhiteSpace(equipments.TenThietBi) ? equipments.MaThietBi : equipments.TenThietBi,
				PurchaseDate = equipments.NgayMua ?? default,
				Quantity = equipments.SoLuong ?? 0,
				UnitPrice = equipments.DonGia ?? 0m,
				TotalPrice = equipments.Gia ?? ((equipments.SoLuong ?? 0) * (equipments.DonGia ?? 0m)),
				RowVersion = equipments.RowVersion
			};

			_unitOfWork.GenericRepository<TrangThietBi>().SetOriginalRowVersion(equipments, rowVersion);
			_unitOfWork.GenericRepository<TrangThietBi>().Delete(equipments);

			try
			{
				await _unitOfWork.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException ex)
			{
				throw new ConcurrencyConflictException("Dữ liệu trang thiết bị đã bị thay đổi hoặc xóa bởi người khác. Vui lòng tải lại trang và thử lại.", ex);
			}
			catch (DbUpdateException)
			{
				throw new InvalidOperationException("Không thể xóa thiết bị này vì đang được sử dụng.");
			}

			return result;
		}
	}
}
