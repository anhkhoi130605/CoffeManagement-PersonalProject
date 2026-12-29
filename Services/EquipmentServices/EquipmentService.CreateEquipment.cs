using CoffeManagement.DTOs.Equipment;
using CoffeManagement.Exceptions;
using CoffeManagement.Models.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.EquipmentServices
{
	public partial class EquipmentService
	{
		/// <summary>
		/// Thêm mới 1 thiết bị (tự sinh mã TBxx, kiểm tra trùng tên và tính thành tiền)
		/// </summary>
		public async Task<EquipmentDTO?> CreateEquipmentAsync(EquipmentDTO equipment, CancellationToken cancellationToken = default)
		{
			if (equipment == null)
			{
				throw new ArgumentNullException(nameof(equipment));
			}

			if (string.IsNullOrWhiteSpace(equipment.Name))
			{
				throw new ArgumentException("Vui lòng nhập tên thiết bị.");
			}

			var name = equipment.Name.Trim();
			if (name.Length > 100)
			{
				throw new ArgumentException("Tên thiết bị không được vượt quá 100 ký tự.");
			}

			if (equipment.Quantity < 1)
			{
				throw new ArgumentException("Số lượng phải lớn hơn hoặc bằng 1.");
			}

			if (equipment.UnitPrice < 0)
			{
				throw new ArgumentException("Đơn giá không được nhỏ hơn 0.");
			}

			var existingEquipment = await _unitOfWork.GenericRepository<TrangThietBi>()
				.GetByUserNameAsync(x => x.TenThietBi == name, cancellationToken);

			if (existingEquipment != null)
			{
				throw new InvalidOperationException("Tên thiết bị đã tồn tại. Vui lòng nhập tên trang thiết bị khác.");
			}

			// Tự sinh mã thiết bị mới (ví dụ TB01 -> TB06) vì MaThietBi là khóa chính string không tự tăng
			var existingIds = await _unitOfWork.GenericRepository<TrangThietBi>()
				.Query()
				.AsNoTracking()
				.Select(tb => tb.MaThietBi)
				.ToListAsync(cancellationToken);

			var maxNumber = 0;
			var digitWidth = 2;
			foreach (var id in existingIds)
			{
				if (!string.IsNullOrWhiteSpace(id)
					&& id.StartsWith("TB", StringComparison.OrdinalIgnoreCase)
					&& id.Length > 2
					&& int.TryParse(id[2..], out var number))
				{
					if (id.Length - 2 > digitWidth)
					{
						digitWidth = id.Length - 2;
					}
					if (number > maxNumber)
					{
						maxNumber = number;
					}
				}
			}

			var newEquipmentId = $"TB{(maxNumber + 1).ToString($"D{digitWidth}")}";
			var purchaseDate = equipment.PurchaseDate == default
				? DateOnly.FromDateTime(DateTime.Today)
				: equipment.PurchaseDate;
			var totalPrice = equipment.Quantity * equipment.UnitPrice;

			var newEquipment = new TrangThietBi
			{
				MaThietBi = newEquipmentId,
				TenThietBi = name,
				NgayMua = purchaseDate,
				SoLuong = equipment.Quantity,
				DonGia = equipment.UnitPrice,
				Gia = totalPrice
			};

			await _unitOfWork.GenericRepository<TrangThietBi>().AddAsync(newEquipment, cancellationToken);
			try
			{
				await _unitOfWork.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
			{
				throw new ConcurrencyConflictException("Trang thiết bị hoặc mã thiết bị vừa được người khác thêm mới cùng lúc. Vui lòng thử lại.", ex);
			}

			return new EquipmentDTO
			{
				Id = newEquipment.MaThietBi,
				Name = newEquipment.TenThietBi,
				PurchaseDate = purchaseDate,
				Quantity = equipment.Quantity,
				UnitPrice = equipment.UnitPrice,
				TotalPrice = totalPrice,
				RowVersion = newEquipment.RowVersion
			};
		}
	}
}
