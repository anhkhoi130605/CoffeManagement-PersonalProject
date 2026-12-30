using CoffeManagement.DTOs.Menu;
using CoffeManagement.Exceptions;
using CoffeManagement.Models.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.MenuService
{
	public partial class MenuService
	{
		/// <summary>
		/// 6.8.3 Cập nhật thông tin món và định lượng thành phần (có kiểm soát đồng thời RowVersion)
		/// </summary>
		public async Task<SearchMenuDTO> UpdateMenuAsync(UpdateMenuDTO updateDto, CancellationToken cancellationToken = default)
		{
			if (updateDto == null)
			{
				throw new ArgumentNullException(nameof(updateDto));
			}

			var targetId = updateDto.Id?.Trim();
			if (string.IsNullOrWhiteSpace(targetId))
			{
				throw new ArgumentException("Vui lòng chọn món cần chỉnh sửa.");
			}

			var name = updateDto.Name?.Trim();
			if (string.IsNullOrWhiteSpace(name))
			{
				throw new ArgumentException("Vui lòng nhập tên món.");
			}

			if (name.Length > 100)
			{
				throw new ArgumentException("Tên món không được vượt quá 100 ký tự.");
			}

			if (!updateDto.Price.HasValue || updateDto.Price.Value < 0)
			{
				throw new ArgumentException("Đơn giá không được nhỏ hơn 0.");
			}

			if (updateDto.Number.HasValue && updateDto.Number.Value < 1)
			{
				throw new ArgumentException("Số thứ tự phải lớn hơn hoặc bằng 1.");
			}

			var existingMenu = await _unitOfWork.GenericRepository<ThucDon>()
				.Query()
				.Include(t => t.DinhLuongs)
				.FirstOrDefaultAsync(t => t.MaMon == targetId, cancellationToken);

			if (existingMenu == null)
			{
				throw new KeyNotFoundException("Món không tồn tại trong thực đơn.");
			}

			// Kiểm tra khóa lạc quan (Optimistic Concurrency)
			if (updateDto.RowVersion == null || updateDto.RowVersion.Length == 0)
			{
				throw new InvalidOperationException("Thiếu thông tin phiên bản dữ liệu. Vui lòng tải lại trang và thử lại.");
			}

			if (existingMenu.RowVersion == null || !existingMenu.RowVersion.SequenceEqual(updateDto.RowVersion))
			{
				throw new ConcurrencyConflictException(
					$"Dữ liệu món \"{existingMenu.TenMon}\" vừa được người khác cập nhật trước đó. Vui lòng tải lại trang và thử lại.");
			}

			// Kiểm tra trùng tên với món khác
			var duplicateMenu = await _unitOfWork.GenericRepository<ThucDon>()
				.Query()
				.AsNoTracking()
				.FirstOrDefaultAsync(t => t.TenMon == name && t.MaMon != existingMenu.MaMon, cancellationToken);

			if (duplicateMenu != null)
			{
				throw new InvalidOperationException($"Tên món \"{name}\" đã tồn tại trong thực đơn. Vui lòng nhập tên khác.");
			}

			// Validate định lượng nguyên liệu mới
			var normalizedIngredients = await ValidateAndBuildIngredientsAsync(updateDto.Ingredients, cancellationToken);

			existingMenu.TenMon = name;
			existingMenu.GiaTien = updateDto.Price.Value;
			if (updateDto.Number.HasValue)
			{
				existingMenu.SoThuTu = updateDto.Number.Value;
			}

			// Luôn đánh dấu sửa đổi trên ThucDon để SQL Server kiểm tra & tăng RowVersion kể cả khi chỉ đổi định lượng
			_unitOfWork.GenericRepository<ThucDon>().MarkPropertyModified(existingMenu, nameof(ThucDon.TenMon));
			_unitOfWork.GenericRepository<ThucDon>().SetOriginalRowVersion(existingMenu, updateDto.RowVersion);

			// Đồng bộ bảng định lượng (xóa cũ, ghi mới trong cùng 1 transaction)
			if (existingMenu.DinhLuongs.Any())
			{
				_unitOfWork.GenericRepository<DinhLuong>().DeleteRange(existingMenu.DinhLuongs);
			}

			if (normalizedIngredients.Any())
			{
				var newDinhLuongs = normalizedIngredients.Select(ing => new DinhLuong
				{
					MaMon = existingMenu.MaMon,
					MaNguyenLieu = ing.IngredientId!,
					KhoiLuong = ing.Quantity,
					DonViTinh = ing.Unit
				}).ToList();

				await _unitOfWork.GenericRepository<DinhLuong>().AddRangeAsync(newDinhLuongs, cancellationToken);
			}

			try
			{
				await _unitOfWork.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException ex)
			{
				throw new ConcurrencyConflictException(
					$"Dữ liệu món \"{name}\" vừa được người khác cập nhật hoặc xóa trước đó. Vui lòng tải lại trang và thử lại.", ex);
			}
			catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
			{
				throw new ConcurrencyConflictException(
					$"Tên món \"{name}\" vừa được người khác sử dụng cùng lúc. Vui lòng nhập tên khác.", ex);
			}
			catch (DbUpdateException)
			{
				throw new InvalidOperationException("Không thể cập nhật món. Vui lòng kiểm tra lại dữ liệu và thử lại.");
			}

			return new SearchMenuDTO
			{
				Id = existingMenu.MaMon,
				Number = existingMenu.SoThuTu,
				Name = existingMenu.TenMon,
				Price = existingMenu.GiaTien,
				Ingredients = normalizedIngredients,
				RowVersion = existingMenu.RowVersion
			};
		}
	}
}
