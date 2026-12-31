using CoffeManagement.DTOs.Report;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Entities.Enum;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using static CoffeManagement.Models.Entities.Enum.UserEnum;

namespace CoffeManagement.Services.ReportService
{
	public partial class ReportService
	{
		private static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");

		/// <summary>
		/// 6.12 Tổng hợp số liệu báo cáo theo mục được chọn và khoảng thời gian [startDate, endDate]
		/// </summary>
		public async Task<ReportResultDTO> GenerateReportAsync(
			ReportCategory category,
			DateOnly startDate,
			DateOnly endDate,
			string? username = null,
			CancellationToken cancellationToken = default)
		{
			if (endDate < startDate)
			{
				throw new ArgumentException("Ngày kết thúc không được nhỏ hơn ngày bắt đầu.");
			}

			var result = category switch
			{
				ReportCategory.All => await BuildAllBudgetReportAsync(startDate, endDate, cancellationToken),
				ReportCategory.ImportExport => await BuildImportExportReportAsync(startDate, endDate, cancellationToken),
				ReportCategory.Import => await BuildInventoryDetailReportAsync(InventoryActionEnum.Import, startDate, endDate, cancellationToken),
				ReportCategory.Export => await BuildInventoryDetailReportAsync(InventoryActionEnum.Export, startDate, endDate, cancellationToken),
				ReportCategory.Sales => await BuildSalesReportAsync(startDate, endDate, cancellationToken),
				ReportCategory.Salary => await BuildSalaryReportAsync(startDate, endDate, cancellationToken),
				ReportCategory.EmployeeInfo => await BuildEmployeeInfoReportAsync(startDate, endDate, cancellationToken),
				ReportCategory.OtherExpenses => await BuildOtherExpensesReportAsync(startDate, endDate, cancellationToken),
				_ => await BuildAllBudgetReportAsync(startDate, endDate, cancellationToken)
			};

			result.PrintSettings = await GetPrintSettingsForUserAsync(username, cancellationToken);
			return result;
		}

		private async Task<ReportResultDTO> BuildAllBudgetReportAsync(
			DateOnly startDate,
			DateOnly endDate,
			CancellationToken cancellationToken)
		{
			var startDt = startDate.ToDateTime(TimeOnly.MinValue);
			var endDtExclusive = endDate.AddDays(1).ToDateTime(TimeOnly.MinValue);

			var thuItems = await _unitOfWork.GenericRepository<ChiTietThuTien>()
				.Query()
				.AsNoTracking()
				.Include(t => t.MaGiaoDichNavigation)
				.Where(t =>
					(t.NgayThu.HasValue && t.NgayThu.Value >= startDt && t.NgayThu.Value < endDtExclusive)
					|| (!t.NgayThu.HasValue && t.MaGiaoDichNavigation != null && t.MaGiaoDichNavigation.Ngay.HasValue
						&& t.MaGiaoDichNavigation.Ngay.Value >= startDate && t.MaGiaoDichNavigation.Ngay.Value <= endDate))
				.ToListAsync(cancellationToken);

			var chiItems = await _unitOfWork.GenericRepository<ChiTietChiTien>()
				.Query()
				.AsNoTracking()
				.Where(c => c.NgayChi >= startDate && c.NgayChi <= endDate)
				.ToListAsync(cancellationToken);

			var dailyMap = new SortedDictionary<DateOnly, (decimal Collect, decimal Spend)>();

			foreach (var thu in thuItems)
			{
				var day = thu.NgayThu.HasValue
					? DateOnly.FromDateTime(thu.NgayThu.Value)
					: (thu.MaGiaoDichNavigation?.Ngay ?? startDate);

				if (day < startDate || day > endDate) continue;

				dailyMap.TryGetValue(day, out var cur);
				dailyMap[day] = (cur.Collect + thu.SoTienThu, cur.Spend);
			}

			foreach (var chi in chiItems)
			{
				dailyMap.TryGetValue(chi.NgayChi, out var cur);
				dailyMap[chi.NgayChi] = (cur.Collect, cur.Spend + chi.SoTien);
			}

			var totalCollect = dailyMap.Values.Sum(v => v.Collect);
			var totalSpend = dailyMap.Values.Sum(v => v.Spend);

			return new ReportResultDTO
			{
				Category = ReportCategory.All,
				CategoryDisplayName = "Tất cả (Tổng hợp thu chi)",
				StartDate = startDate,
				EndDate = endDate,
				UsesDateRange = true,
				Columns =
				[
					new() { Key = "date", Header = "Ngày", SortType = "date" },
					new() { Key = "collect", Header = "Thu", SortType = "number", IsNumeric = true },
					new() { Key = "spend", Header = "Chi", SortType = "number", IsNumeric = true }
				],
				Rows = dailyMap.Select(kv => new ReportRowDTO
				{
					Cells =
					[
						DateCell(kv.Key),
						MoneyCell(kv.Value.Collect),
						MoneyCell(kv.Value.Spend)
					]
				}).ToList(),
				TotalCells = ["Tổng", FormatMoney(totalCollect), FormatMoney(totalSpend)]
			};
		}

		private async Task<ReportResultDTO> BuildImportExportReportAsync(
			DateOnly startDate,
			DateOnly endDate,
			CancellationToken cancellationToken)
		{
			var startDt = startDate.ToDateTime(TimeOnly.MinValue);
			var endDtExclusive = endDate.AddDays(1).ToDateTime(TimeOnly.MinValue);

			var items = await _unitOfWork.GenericRepository<ChiTietXuatNhapHang>()
				.Query()
				.AsNoTracking()
				.Where(x =>
					(x.Loai == InventoryActionEnum.Import && x.NgayNhap.HasValue && x.NgayNhap.Value >= startDt && x.NgayNhap.Value < endDtExclusive)
					|| (x.Loai == InventoryActionEnum.Export && x.NgayXuat.HasValue && x.NgayXuat.Value >= startDt && x.NgayXuat.Value < endDtExclusive))
				.ToListAsync(cancellationToken);

			var dailyMap = new SortedDictionary<DateOnly, (decimal ImportTotal, decimal ExportTotal)>();

			foreach (var item in items)
			{
				var amount = (item.SoLuong ?? 0m) * (item.DonGia ?? 0m);
				if (item.Loai == InventoryActionEnum.Import && item.NgayNhap.HasValue)
				{
					var day = DateOnly.FromDateTime(item.NgayNhap.Value);
					dailyMap.TryGetValue(day, out var cur);
					dailyMap[day] = (cur.ImportTotal + amount, cur.ExportTotal);
				}
				else if (item.Loai == InventoryActionEnum.Export && item.NgayXuat.HasValue)
				{
					var day = DateOnly.FromDateTime(item.NgayXuat.Value);
					dailyMap.TryGetValue(day, out var cur);
					dailyMap[day] = (cur.ImportTotal, cur.ExportTotal + amount);
				}
			}

			var totalImport = dailyMap.Values.Sum(v => v.ImportTotal);
			var totalExport = dailyMap.Values.Sum(v => v.ExportTotal);

			return new ReportResultDTO
			{
				Category = ReportCategory.ImportExport,
				CategoryDisplayName = "Nhập-xuất kho hàng",
				StartDate = startDate,
				EndDate = endDate,
				UsesDateRange = true,
				Columns =
				[
					new() { Key = "date", Header = "Ngày", SortType = "date" },
					new() { Key = "import", Header = "Tiền nhập", SortType = "number", IsNumeric = true },
					new() { Key = "export", Header = "Tiền xuất", SortType = "number", IsNumeric = true }
				],
				Rows = dailyMap.Select(kv => new ReportRowDTO
				{
					Cells =
					[
						DateCell(kv.Key),
						MoneyCell(kv.Value.ImportTotal),
						MoneyCell(kv.Value.ExportTotal)
					]
				}).ToList(),
				TotalCells = ["Tổng", FormatMoney(totalImport), FormatMoney(totalExport)]
			};
		}

		private async Task<ReportResultDTO> BuildInventoryDetailReportAsync(
			InventoryActionEnum action,
			DateOnly startDate,
			DateOnly endDate,
			CancellationToken cancellationToken)
		{
			var startDt = startDate.ToDateTime(TimeOnly.MinValue);
			var endDtExclusive = endDate.AddDays(1).ToDateTime(TimeOnly.MinValue);
			var isImport = action == InventoryActionEnum.Import;

			var items = await _unitOfWork.GenericRepository<ChiTietXuatNhapHang>()
				.Query()
				.AsNoTracking()
				.Include(x => x.MaNguyenLieuNavigation)
				.Where(x => x.Loai == action
					&& (isImport
						? (x.NgayNhap.HasValue && x.NgayNhap.Value >= startDt && x.NgayNhap.Value < endDtExclusive)
						: (x.NgayXuat.HasValue && x.NgayXuat.Value >= startDt && x.NgayXuat.Value < endDtExclusive)))
				.OrderBy(x => isImport ? x.NgayNhap : x.NgayXuat)
				.ThenBy(x => x.MaXuatNhap)
				.ToListAsync(cancellationToken);

			decimal totalQty = 0m;
			decimal totalMoney = 0m;
			var rows = new List<ReportRowDTO>();

			foreach (var item in items)
			{
				var dt = isImport ? item.NgayNhap : item.NgayXuat;
				var day = dt.HasValue ? DateOnly.FromDateTime(dt.Value) : startDate;
				var qty = item.SoLuong ?? 0m;
				var price = item.DonGia ?? 0m;
				var lineTotal = qty * price;

				totalQty += qty;
				totalMoney += lineTotal;

				rows.Add(new ReportRowDTO
				{
					Cells =
					[
						DateCell(day),
						TextCell(item.MaNguyenLieuNavigation?.TenThanhPhan ?? item.MaNguyenLieu ?? "-"),
						NumberCell(qty),
						TextCell(item.MaNguyenLieuNavigation?.DonViTinh ?? "-"),
						MoneyCell(price),
						MoneyCell(lineTotal)
					]
				});
			}

			return new ReportResultDTO
			{
				Category = isImport ? ReportCategory.Import : ReportCategory.Export,
				CategoryDisplayName = isImport ? "Nhập hàng hóa" : "Xuất hàng hóa",
				StartDate = startDate,
				EndDate = endDate,
				UsesDateRange = true,
				Columns =
				[
					new() { Key = "date", Header = isImport ? "Ngày nhập" : "Ngày xuất", SortType = "date" },
					new() { Key = "name", Header = "Tên hàng", SortType = "text" },
					new() { Key = "qty", Header = "Số lượng", SortType = "number", IsNumeric = true },
					new() { Key = "unit", Header = "Đơn vị", SortType = "text" },
					new() { Key = "price", Header = "Đơn giá", SortType = "number", IsNumeric = true },
					new() { Key = "total", Header = "Thành tiền", SortType = "number", IsNumeric = true }
				],
				Rows = rows,
				TotalCells = ["Tổng", $"{rows.Count} lượt", FormatNumber(totalQty), "", "", FormatMoney(totalMoney)]
			};
		}

		private async Task<ReportResultDTO> BuildSalesReportAsync(
			DateOnly startDate,
			DateOnly endDate,
			CancellationToken cancellationToken)
		{
			var startDt = startDate.ToDateTime(TimeOnly.MinValue);
			var endDtExclusive = endDate.AddDays(1).ToDateTime(TimeOnly.MinValue);

			var orders = await _unitOfWork.GenericRepository<DonHang>()
				.Query()
				.AsNoTracking()
				.Where(o => o.TrangThai == OrderEnum.Paid
					&& o.NgayTao.HasValue
					&& o.NgayTao.Value >= startDt
					&& o.NgayTao.Value < endDtExclusive)
				.ToListAsync(cancellationToken);

			var dailyMap = new SortedDictionary<DateOnly, (int OrderCount, decimal Revenue)>();

			foreach (var order in orders)
			{
				var day = DateOnly.FromDateTime(order.NgayTao!.Value);
				dailyMap.TryGetValue(day, out var cur);
				dailyMap[day] = (cur.OrderCount + 1, cur.Revenue + (order.TongTien ?? 0m));
			}

			var totalOrders = dailyMap.Values.Sum(v => v.OrderCount);
			var totalRevenue = dailyMap.Values.Sum(v => v.Revenue);

			return new ReportResultDTO
			{
				Category = ReportCategory.Sales,
				CategoryDisplayName = "Bán hàng",
				StartDate = startDate,
				EndDate = endDate,
				UsesDateRange = true,
				Columns =
				[
					new() { Key = "date", Header = "Ngày", SortType = "date" },
					new() { Key = "orders", Header = "Số đơn", SortType = "number", IsNumeric = true },
					new() { Key = "revenue", Header = "Doanh thu", SortType = "number", IsNumeric = true }
				],
				Rows = dailyMap.Select(kv => new ReportRowDTO
				{
					Cells =
					[
						DateCell(kv.Key),
						NumberCell(kv.Value.OrderCount),
						MoneyCell(kv.Value.Revenue)
					]
				}).ToList(),
				TotalCells = ["Tổng", totalOrders.ToString("N0", ViCulture), FormatMoney(totalRevenue)]
			};
		}

		private async Task<ReportResultDTO> BuildSalaryReportAsync(
			DateOnly startDate,
			DateOnly endDate,
			CancellationToken cancellationToken)
		{
			var employees = await _unitOfWork.GenericRepository<NhanVien>()
				.Query()
				.AsNoTracking()
				.Include(nv => nv.MaChucVuNavigation)
				.OrderBy(nv => nv.HoVaTen)
				.ToListAsync(cancellationToken);

			var totalSalary = employees.Sum(nv => nv.MaChucVuNavigation?.Luong ?? 0m);

			return new ReportResultDTO
			{
				Category = ReportCategory.Salary,
				CategoryDisplayName = "Lương nhân viên",
				StartDate = startDate,
				EndDate = endDate,
				UsesDateRange = false,
				Columns =
				[
					new() { Key = "name", Header = "Họ và tên", SortType = "text" },
					new() { Key = "role", Header = "Chức vụ", SortType = "text" },
					new() { Key = "salary", Header = "Lương", SortType = "number", IsNumeric = true }
				],
				Rows = employees.Select(nv => new ReportRowDTO
				{
					Cells =
					[
						TextCell(nv.HoVaTen ?? nv.TenDangNhap),
						TextCell(nv.MaChucVuNavigation?.TenChucVu ?? "Chưa phân công"),
						MoneyCell(nv.MaChucVuNavigation?.Luong ?? 0m)
					]
				}).ToList(),
				TotalCells = ["Tổng", $"{employees.Count} nhân viên", FormatMoney(totalSalary)]
			};
		}

		private async Task<ReportResultDTO> BuildEmployeeInfoReportAsync(
			DateOnly startDate,
			DateOnly endDate,
			CancellationToken cancellationToken)
		{
			var employees = await _unitOfWork.GenericRepository<NhanVien>()
				.Query()
				.AsNoTracking()
				.Include(nv => nv.MaChucVuNavigation)
				.OrderBy(nv => nv.HoVaTen)
				.ToListAsync(cancellationToken);

			return new ReportResultDTO
			{
				Category = ReportCategory.EmployeeInfo,
				CategoryDisplayName = "Thông tin nhân viên",
				StartDate = startDate,
				EndDate = endDate,
				UsesDateRange = false,
				Columns =
				[
					new() { Key = "name", Header = "Họ và tên", SortType = "text" },
					new() { Key = "role", Header = "Chức vụ", SortType = "text" },
					new() { Key = "phone", Header = "Số điện thoại", SortType = "text" },
					new() { Key = "address", Header = "Địa chỉ", SortType = "text" },
					new() { Key = "status", Header = "Trạng thái", SortType = "text" }
				],
				Rows = employees.Select(nv => new ReportRowDTO
				{
					Cells =
					[
						TextCell(nv.HoVaTen ?? nv.TenDangNhap),
						TextCell(nv.MaChucVuNavigation?.TenChucVu ?? "Chưa phân công"),
						TextCell(nv.SoDienThoai ?? "-"),
						TextCell(nv.DiaChi ?? "-"),
						TextCell(nv.IsActive == ISActive.Active ? "Đang làm việc" : "Ngừng hoạt động")
					]
				}).ToList(),
				TotalCells = ["Tổng", $"{employees.Count} nhân viên", "", "", ""]
			};
		}

		private async Task<ReportResultDTO> BuildOtherExpensesReportAsync(
			DateOnly startDate,
			DateOnly endDate,
			CancellationToken cancellationToken)
		{
			var expenses = await _unitOfWork.GenericRepository<ChiTietChiTien>()
				.Query()
				.AsNoTracking()
				.Include(c => c.MaNhanVienNavigation)
				.Where(c => c.NgayChi >= startDate && c.NgayChi <= endDate)
				.OrderBy(c => c.NgayChi)
				.ThenBy(c => c.MaChiTien)
				.ToListAsync(cancellationToken);

			var totalAmount = expenses.Sum(e => e.SoTien);

			return new ReportResultDTO
			{
				Category = ReportCategory.OtherExpenses,
				CategoryDisplayName = "Phí khác (Chi tiêu)",
				StartDate = startDate,
				EndDate = endDate,
				UsesDateRange = true,
				Columns =
				[
					new() { Key = "date", Header = "Ngày", SortType = "date" },
					new() { Key = "desc", Header = "Khoản chi", SortType = "text" },
					new() { Key = "staff", Header = "Người lập", SortType = "text" },
					new() { Key = "amount", Header = "Số tiền", SortType = "number", IsNumeric = true }
				],
				Rows = expenses.Select(e => new ReportRowDTO
				{
					Cells =
					[
						DateCell(e.NgayChi),
						TextCell(e.KhoanChi),
						TextCell(e.MaNhanVienNavigation?.HoVaTen ?? e.MaNhanVienNavigation?.TenDangNhap ?? "-"),
						MoneyCell(e.SoTien)
					]
				}).ToList(),
				TotalCells = ["Tổng", $"{expenses.Count} khoản chi", "", FormatMoney(totalAmount)]
			};
		}

		private async Task<ReportPrintSettingsDTO> GetPrintSettingsForUserAsync(
			string? username,
			CancellationToken cancellationToken)
		{
			CaiDatInAn? setting = null;

			if (!string.IsNullOrWhiteSpace(username))
			{
				var employee = await _unitOfWork.GenericRepository<NhanVien>()
					.GetByUserNameAsync(nv => nv.TenDangNhap == username.Trim(), cancellationToken);

				if (employee != null)
				{
					setting = await _unitOfWork.GenericRepository<CaiDatInAn>()
						.Query()
						.AsNoTracking()
						.Where(c => c.MaNhanVien == employee.MaNhanVien)
						.OrderByDescending(c => c.MaCaiDat)
						.FirstOrDefaultAsync(cancellationToken);
				}
			}

			setting ??= await _unitOfWork.GenericRepository<CaiDatInAn>()
				.Query()
				.AsNoTracking()
				.OrderByDescending(c => c.MaCaiDat)
				.FirstOrDefaultAsync(cancellationToken);

			return new ReportPrintSettingsDTO
			{
				PaperSize = string.IsNullOrWhiteSpace(setting?.KhoGiay) ? "A4" : setting.KhoGiay.Trim(),
				PrinterName = string.IsNullOrWhiteSpace(setting?.MayIn) ? "Hp Laser" : setting.MayIn.Trim(),
				Copies = setting?.GioiHanIn is > 0 ? setting.GioiHanIn.Value : 1
			};
		}

		private static ReportCellDTO TextCell(string? value)
		{
			var text = string.IsNullOrWhiteSpace(value) ? "-" : value.Trim();
			return new ReportCellDTO { DisplayValue = text, SortValue = text };
		}

		private static ReportCellDTO DateCell(DateOnly date)
		{
			return new ReportCellDTO
			{
				DisplayValue = date.ToString("dd/MM/yyyy"),
				SortValue = date.ToString("yyyy-MM-dd")
			};
		}

		private static ReportCellDTO MoneyCell(decimal value)
		{
			return new ReportCellDTO
			{
				DisplayValue = FormatMoney(value),
				SortValue = value.ToString(CultureInfo.InvariantCulture),
				IsNumeric = true
			};
		}

		private static ReportCellDTO NumberCell(decimal value)
		{
			return new ReportCellDTO
			{
				DisplayValue = FormatNumber(value),
				SortValue = value.ToString(CultureInfo.InvariantCulture),
				IsNumeric = true
			};
		}

		private static string FormatMoney(decimal value) => value.ToString("N0", ViCulture);

		private static string FormatNumber(decimal value) => value.ToString("#,##0.##", ViCulture);
	}
}
