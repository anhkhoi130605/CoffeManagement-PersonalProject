using CoffeManagement.DTOs.Budget;
using CoffeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.BudgetService
{
	public partial class BudgetService
	{
		/// <summary>
		/// Lấy danh sách tất cả các khoản chi tiêu hiện có (bảng ChiTietChiTien)
		/// </summary>
		public async Task<List<ExpenseItemDTO>> GetAllExpensesAsync(CancellationToken cancellationToken = default)
		{
			var items = await _unitOfWork.GenericRepository<ChiTietChiTien>()
				.Query()
				.AsNoTracking()
				.OrderBy(c => c.NgayChi)
				.ThenBy(c => c.MaChiTien)
				.ToListAsync(cancellationToken);

			return items.Select(c => new ExpenseItemDTO
			{
				Id = c.MaChiTien,
				Date = c.NgayChi,
				Description = c.KhoanChi,
				Amount = c.SoTien
			}).ToList();
		}





		/// <summary>
		/// 6.10.2 Thêm một hoặc nhiều khoản chi tiêu mới (ghi đồng thời NganSach và ChiTietChiTien trong 1 Transaction)
		/// </summary>
		public async Task<List<ExpenseItemDTO>> AddExpensesAsync(
			List<ExpenseItemDTO> expenses,
			string? username,
			CancellationToken cancellationToken = default)
		{
			var nonEmptyRows = (expenses ?? new List<ExpenseItemDTO>())
				.Where(e => e != null && (!string.IsNullOrWhiteSpace(e.Description) || e.Amount.HasValue || e.Date.HasValue))
				.ToList();

			if (!nonEmptyRows.Any())
			{
				throw new ArgumentException("Vui lòng nhập ít nhất một khoản chi tiêu mới trước khi lưu.");
			}

			var validatedRows = new List<(DateOnly Date, string Description, decimal Amount)>();
			for (var i = 0; i < nonEmptyRows.Count; i++)
			{
				var row = nonEmptyRows[i];
				var rowNumber = i + 1;

				var description = row.Description?.Trim();
				if (string.IsNullOrWhiteSpace(description))
				{
					throw new ArgumentException($"Dòng thêm mới #{rowNumber}: Vui lòng nhập khoản chi.");
				}

				if (description.Length > 150)
				{
					throw new ArgumentException($"Dòng thêm mới #{rowNumber}: Khoản chi không được vượt quá 150 ký tự.");
				}

				if (!row.Amount.HasValue || row.Amount.Value <= 0)
				{
					throw new ArgumentException($"Dòng thêm mới #{rowNumber}: Số tiền chi phải lớn hơn 0.");
				}

				var expenseDate = row.Date ?? DateOnly.FromDateTime(DateTime.Today);
				validatedRows.Add((expenseDate, description, row.Amount.Value));
			}

			if (string.IsNullOrWhiteSpace(username))
			{
				throw new InvalidOperationException("Không xác định được nhân viên đang đăng nhập để lưu khoản chi tiêu.");
			}

			var employee = await _unitOfWork.GenericRepository<NhanVien>()
				.GetByUserNameAsync(nv => nv.TenDangNhap == username.Trim(), cancellationToken);

			if (employee == null)
			{
				throw new KeyNotFoundException("Không tìm thấy thông tin nhân viên đang đăng nhập.");
			}

			var savedEntities = new List<ChiTietChiTien>();

			await _unitOfWork.BeginTransactionAsync(cancellationToken);
			try
			{
				var actions = await _unitOfWork.GenericRepository<HanhDongThuChi>()
					.Query()
					.AsNoTracking()
					.ToListAsync(cancellationToken);

				var expenseAction = actions.FirstOrDefault(hd =>
					string.Equals(hd.TenHanhDong?.Trim(), "Chi vận hành", StringComparison.OrdinalIgnoreCase)
					|| (hd.TenHanhDong != null && hd.TenHanhDong.StartsWith("Chi", StringComparison.OrdinalIgnoreCase)));

				int expenseActionId;
				if (expenseAction != null)
				{
					expenseActionId = expenseAction.MaHanhDong;
				}
				else
				{
					expenseActionId = actions.Any() ? actions.Max(hd => hd.MaHanhDong) + 1 : 1;
					await _unitOfWork.GenericRepository<HanhDongThuChi>().AddAsync(new HanhDongThuChi
					{
						MaHanhDong = expenseActionId,
						TenHanhDong = "Chi vận hành",
						MoTa = "Chi phí vận hành"
					}, cancellationToken);
				}

				foreach (var row in validatedRows)
				{
					var budgetEntry = new NganSach
					{
						Ngay = row.Date,
						Loai = "Chi",
						KhoanMuc = row.Description,
						MaHanhDongThuChi = expenseActionId
					};
					await _unitOfWork.GenericRepository<NganSach>().AddAsync(budgetEntry, cancellationToken);

					var expenseEntity = new ChiTietChiTien
					{
						NgayChi = row.Date,
						KhoanChi = row.Description,
						SoTien = row.Amount,
						MaNhanVien = employee.MaNhanVien,
						MaGiaoDichNavigation = budgetEntry
					};
					await _unitOfWork.GenericRepository<ChiTietChiTien>().AddAsync(expenseEntity, cancellationToken);
					savedEntities.Add(expenseEntity);
				}

				await _unitOfWork.CommitTransactionAsync(cancellationToken);
			}
			catch (DbUpdateException)
			{
				await _unitOfWork.RollbackTransactionAsync(cancellationToken);
				throw new InvalidOperationException("Không thể lưu khoản chi tiêu. Vui lòng kiểm tra lại dữ liệu và thử lại.");
			}
			catch
			{
				await _unitOfWork.RollbackTransactionAsync(cancellationToken);
				throw;
			}

			return savedEntities.Select(e => new ExpenseItemDTO
			{
				Id = e.MaChiTien,
				Date = e.NgayChi,
				Description = e.KhoanChi,
				Amount = e.SoTien
			}).ToList();
		}
	}
}
