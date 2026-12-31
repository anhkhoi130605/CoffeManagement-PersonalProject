using System.ComponentModel.DataAnnotations;

namespace CoffeManagement.DTOs.Report
{
	/// <summary>
	/// 8 mục thống kê, báo cáo theo mockup 6.12
	/// </summary>
	public enum ReportCategory
	{
		[Display(Name = "Tất cả")]
		All = 0,

		[Display(Name = "Nhập-xuất")]
		ImportExport = 1,

		[Display(Name = "Nhập")]
		Import = 2,

		[Display(Name = "Bán hàng")]
		Sales = 3,

		[Display(Name = "Lương")]
		Salary = 4,

		[Display(Name = "TT nhân viên")]
		EmployeeInfo = 5,

		[Display(Name = "Xuất")]
		Export = 6,

		[Display(Name = "Phí khác")]
		OtherExpenses = 7
	}

	/// <summary>
	/// 3 định dạng xuất file theo mockup 6.12
	/// </summary>
	public enum ReportExportFormat
	{
		Txt = 0,
		Xls = 1,
		Sql = 2
	}
}
