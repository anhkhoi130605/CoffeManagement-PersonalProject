namespace CoffeManagement.DTOs.Report
{
	public class ReportColumnDTO
	{
		public string Key { get; set; } = string.Empty;
		public string Header { get; set; } = string.Empty;
		public string SortType { get; set; } = "text"; // text | date | number
		public bool IsNumeric { get; set; }
	}

	public class ReportCellDTO
	{
		public string DisplayValue { get; set; } = string.Empty;
		public string SortValue { get; set; } = string.Empty;
		public bool IsNumeric { get; set; }
	}

	public class ReportRowDTO
	{
		public List<ReportCellDTO> Cells { get; set; } = new();
	}

	public class ReportPrintSettingsDTO
	{
		public string PaperSize { get; set; } = "A4";
		public string PrinterName { get; set; } = "Hp Laser";
		public int Copies { get; set; } = 1;
	}

	public class ReportResultDTO
	{
		public ReportCategory Category { get; set; } = ReportCategory.All;
		public string CategoryDisplayName { get; set; } = string.Empty;
		public DateOnly StartDate { get; set; }
		public DateOnly EndDate { get; set; }
		public bool UsesDateRange { get; set; } = true;
		public List<ReportColumnDTO> Columns { get; set; } = new();
		public List<ReportRowDTO> Rows { get; set; } = new();
		public List<string>? TotalCells { get; set; }
		public ReportPrintSettingsDTO PrintSettings { get; set; } = new();
	}

	public class ReportExportFileDTO
	{
		public string FileName { get; set; } = string.Empty;
		public string ContentType { get; set; } = "application/octet-stream";
		public byte[] Content { get; set; } = Array.Empty<byte>();
	}
}
