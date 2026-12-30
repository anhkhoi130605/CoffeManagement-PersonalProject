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
		/// 6.8.2 Thêm món mới vào thực đơn kèm định lượng nguyên liệu (tự sinh mã MONxx và chống trùng tên đồng thời)
		/// </summary>
		public async Task<SearchMenuDTO> CreateMenuAsync(CreateMenuDTO createDto, CancellationToken cancellationToken = default)
		{
			if (createDto == null)
			{
				throw new ArgumentNullException(nameof(createDto));
			}

			var name = createDto.Name?.Trim();
			if (string.IsNullOrWhiteSpace(name))
			{
				throw new ArgumentException("Vui lòng nhập tên món.");
			}

			if (name.Length > 100)
			{
				throw new ArgumentException("Tên món không được vượt quá 100 ký tự.");
			}

			if (!createDto.Price.HasValue || createDto.Price.Value < 0)
			{
				throw new ArgumentException("Đơn giá không được nhỏ hơn 0.");
			}

			if (createDto.Number.HasValue && createDto.Number.Value < 1)
			{
				throw new ArgumentException("Số thứ tự phải lớn hơn hoặc bằng 1.");
			}

			var price = createDto.Price.Value;

			var duplicateMenu = await _unitOfWork.GenericRepository<ThucDon>()
				.Query()
				.AsNoTracking()
				.FirstOrDefaultAsync(t => t.TenMon == name, cancellationToken);

			if (duplicateMenu != null)
			{
				throw new InvalidOperationException($"Tên món \"{name}\" đã tồn tại trong thực đơn. Vui lòng nhập tên khác.");
			}

			// Validate định lượng nguyên liệu (nếu có chọn)
			var normalizedIngredients = await ValidateAndBuildIngredientsAsync(createDto.Ingredients, cancellationToken);

			// Tự sinh mã MONxx và SoThuTu tiếp theo
			var existingItems = await _unitOfWork.GenericRepository<ThucDon>()
				.Query()
				.AsNoTracking()
				.Select(t => new { t.MaMon, t.SoThuTu })
				.ToListAsync(cancellationToken);

			var maxNumber = 0;
			var digitWidth = 2;
			var maxOrder = 0;

			foreach (var item in existingItems)
			{
				if (item.SoThuTu.HasValue && item.SoThuTu.Value > maxOrder)
				{
					maxOrder = item.SoThuTu.Value;
				}

				if (!string.IsNullOrWhiteSpace(item.MaMon)
					&& item.MaMon.StartsWith("MON", StringComparison.OrdinalIgnoreCase)
					&& item.MaMon.Length > 3
					&& int.TryParse(item.MaMon[3..], out var number))
				{
					if (item.MaMon.Length - 3 > digitWidth)
					{
						digitWidth = item.MaMon.Length - 3;
					}
					if (number > maxNumber)
					{
						maxNumber = number;
					}
				}
			}

			var newMenuId = $"MON{(maxNumber + 1).ToString($"D{digitWidth}")}";
			var sortOrder = createDto.Number ?? (maxOrder + 1);

			var newMenu = new ThucDon
			{
				MaMon = newMenuId,
				SoThuTu = sortOrder,
				TenMon = name,
				GiaTien = price
			};

			await _unitOfWork.GenericRepository<ThucDon>().AddAsync(newMenu, cancellationToken);

			if (normalizedIngredients.Any())
			{
				var dinhLuongs = normalizedIngredients.Select(ing => new DinhLuong
				{
					MaMon = newMenuId,
					MaNguyenLieu = ing.IngredientId!,
					KhoiLuong = ing.Quantity,
					DonViTinh = ing.Unit
				}).ToList();

				await _unitOfWork.GenericRepository<DinhLuong>().AddRangeAsync(dinhLuongs, cancellationToken);
			}

			try
			{
				await _unitOfWork.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
			{
				throw new ConcurrencyConflictException($"Món \"{name}\" hoặc mã món vừa được người khác thêm mới cùng lúc. Vui lòng thử lại.", ex);
			}
			catch (DbUpdateException)
			{
				throw new InvalidOperationException("Không thể thêm món mới. Vui lòng kiểm tra lại dữ liệu và thử lại.");
			}

			return new SearchMenuDTO
			{
				Id = newMenu.MaMon,
				Number = newMenu.SoThuTu,
				Name = newMenu.TenMon,
				Price = newMenu.GiaTien,
				Ingredients = normalizedIngredients,
				RowVersion = newMenu.RowVersion
			};
		}

		/// <summary>
		/// Kiểm tra danh sách định lượng nguyên liệu hợp lệ (không trùng nguyên liệu, tồn tại trong kho, khối lượng > 0)
		/// </summary>
		private async Task<List<MenuIngredientDTO>> ValidateAndBuildIngredientsAsync(
			List<MenuIngredientDTO>? rawIngredients,
			CancellationToken cancellationToken)
		{
			var result = new List<MenuIngredientDTO>();
			if (rawIngredients == null || !rawIngredients.Any())
			{
				return result;
			}

			var nonEmptyRows = rawIngredients
				.Where(i => !string.IsNullOrWhiteSpace(i.IngredientId) || i.Quantity > 0)
				.ToList();

			if (!nonEmptyRows.Any())
			{
				return result;
			}

			var allIngredients = await _unitOfWork.GenericRepository<NguyenLieu>()
				.Query()
				.AsNoTracking()
				.ToDictionaryAsync(nl => nl.MaNguyenLieu, StringComparer.OrdinalIgnoreCase, cancellationToken);

			var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

			foreach (var row in nonEmptyRows)
			{
				var ingId = row.IngredientId?.Trim();
				if (string.IsNullOrWhiteSpace(ingId))
				{
					throw new ArgumentException("Vui lòng chọn nguyên liệu cho từng dòng định lượng.");
				}

				if (!allIngredients.TryGetValue(ingId, out var ingredientEntity))
				{
					throw new KeyNotFoundException($"Nguyên liệu có mã \"{ingId}\" không tồn tại trong kho.");
				}

				if (!seenIds.Add(ingredientEntity.MaNguyenLieu))
				{
					throw new ArgumentException($"Nguyên liệu \"{ingredientEntity.TenThanhPhan}\" bị chọn trùng lặp trong định lượng.");
				}

				if (row.Quantity <= 0)
				{
					throw new ArgumentException($"Khối lượng của nguyên liệu \"{ingredientEntity.TenThanhPhan}\" phải lớn hơn 0.");
				}

				var unit = !string.IsNullOrWhiteSpace(row.Unit)
					? row.Unit.Trim()
					: ingredientEntity.DonViTinh;

				if (!string.IsNullOrWhiteSpace(unit) && unit.Length > 30)
				{
					throw new ArgumentException("Đơn vị tính định lượng không được vượt quá 30 ký tự.");
				}

				result.Add(new MenuIngredientDTO
				{
					IngredientId = ingredientEntity.MaNguyenLieu,
					IngredientName = ingredientEntity.TenThanhPhan,
					Quantity = row.Quantity,
					Unit = unit
				});
			}

			return result;
		}
	}
}
