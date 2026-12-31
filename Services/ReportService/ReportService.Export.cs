using CoffeManagement.DTOs.Report;
using System.Net;
using System.Text;

namespace CoffeManagement.Services.ReportService
{
	public partial class ReportService
	{
		/// <summary>
		/// 6.12 Xuất báo cáo hiện tại ra file .txt, .xls hoặc .sql
		/// </summary>
		public async Task<ReportExportFileDTO> ExportReportAsync(
			ReportCategory category,
			DateOnly startDate,
			DateOnly endDate,
			ReportExportFormat format,
			CancellationToken cancellationToken = default)
		{
			var report = await GenerateReportAsync(category, startDate, endDate, null, cancellationToken);
			var datePart = $"{startDate:yyyyMMdd}_{endDate:yyyyMMdd}";
			var baseFileName = $"BaoCao_{category}_{datePart}";

			return format switch
			{
				ReportExportFormat.Txt => BuildTextExport(report, $"{baseFileName}.txt"),
				ReportExportFormat.Xls => BuildExcelExport(report, $"{baseFileName}.xls"),
				ReportExportFormat.Sql => BuildSqlExport(report, $"{baseFileName}.sql"),
				_ => throw new ArgumentException("Định dạng xuất file không được hỗ trợ.")
			};
		}

		private static ReportExportFileDTO BuildTextExport(ReportResultDTO report, string fileName)
		{
			var sb = new StringBuilder();
			sb.AppendLine("======================================================================");
			sb.AppendLine($"BAO CAO THONG KE - {report.CategoryDisplayName.ToUpperInvariant()}");
			if (report.UsesDateRange)
			{
				sb.AppendLine($"Khoang thoi gian: {report.StartDate:dd/MM/yyyy} - {report.EndDate:dd/MM/yyyy}");
			}
			sb.AppendLine($"Ngay xuat: {DateTime.Now:dd/MM/yyyy HH:mm:ss}");
			sb.AppendLine("======================================================================");
			sb.AppendLine();

			var colCount = report.Columns.Count;
			var widths = new int[colCount];
			for (var c = 0; c < colCount; c++)
			{
				widths[c] = report.Columns[c].Header.Length;
			}

			foreach (var row in report.Rows)
			{
				for (var c = 0; c < Math.Min(colCount, row.Cells.Count); c++)
				{
					widths[c] = Math.Max(widths[c], row.Cells[c].DisplayValue.Length);
				}
			}

			if (report.TotalCells != null)
			{
				for (var c = 0; c < Math.Min(colCount, report.TotalCells.Count); c++)
				{
					widths[c] = Math.Max(widths[c], report.TotalCells[c].Length);
				}
			}

			string FormatLine(IReadOnlyList<string> values)
			{
				var parts = new string[colCount];
				for (var c = 0; c < colCount; c++)
				{
					var val = c < values.Count ? values[c] : string.Empty;
					parts[c] = report.Columns[c].IsNumeric
						? val.PadLeft(widths[c])
						: val.PadRight(widths[c]);
				}
				return "| " + string.Join(" | ", parts) + " |";
			}

			var separator = "+" + string.Join("+", widths.Select(w => new string('-', w + 2))) + "+";

			sb.AppendLine(separator);
			sb.AppendLine(FormatLine(report.Columns.Select(c => c.Header).ToList()));
			sb.AppendLine(separator);

			if (!report.Rows.Any())
			{
				sb.AppendLine("Khong co du lieu trong khoang thoi gian da chon.");
			}
			else
			{
				foreach (var row in report.Rows)
				{
					sb.AppendLine(FormatLine(row.Cells.Select(cell => cell.DisplayValue).ToList()));
				}
			}

			sb.AppendLine(separator);
			if (report.TotalCells != null)
			{
				sb.AppendLine(FormatLine(report.TotalCells));
				sb.AppendLine(separator);
			}

			return new ReportExportFileDTO
			{
				FileName = fileName,
				ContentType = "text/plain; charset=utf-8",
				Content = EncodeUtf8WithBom(sb.ToString())
			};
		}

		private static ReportExportFileDTO BuildExcelExport(ReportResultDTO report, string fileName)
		{
			var sb = new StringBuilder();
			sb.AppendLine("<html xmlns:o=\"urn:schemas-microsoft-com:office:office\" xmlns:x=\"urn:schemas-microsoft-com:office:excel\">");
			sb.AppendLine("<head><meta charset=\"UTF-8\" /><style>");
			sb.AppendLine("body { font-family: Arial, sans-serif; font-size: 11pt; }");
			sb.AppendLine("table { border-collapse: collapse; width: 100%; }");
			sb.AppendLine("th, td { border: 1px solid #555555; padding: 6px 10px; }");
			sb.AppendLine("th { background-color: #d9e6f6; font-weight: bold; text-align: left; }");
			sb.AppendLine(".num { text-align: right; mso-number-format:\"\\@\"; }");
			sb.AppendLine(".total-row td { background-color: #f2f2f2; font-weight: bold; }");
			sb.AppendLine("</style></head><body>");

			sb.AppendLine($"<h3>BÁO CÁO THỐNG KÊ: {WebUtility.HtmlEncode(report.CategoryDisplayName)}</h3>");
			if (report.UsesDateRange)
			{
				sb.AppendLine($"<p>Từ ngày: <strong>{report.StartDate:dd/MM/yyyy}</strong> đến ngày: <strong>{report.EndDate:dd/MM/yyyy}</strong></p>");
			}
			sb.AppendLine($"<p>Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm:ss}</p>");

			sb.AppendLine("<table><thead><tr>");
			foreach (var col in report.Columns)
			{
				sb.AppendLine($"<th>{WebUtility.HtmlEncode(col.Header)}</th>");
			}
			sb.AppendLine("</tr></thead><tbody>");

			if (!report.Rows.Any())
			{
				sb.AppendLine($"<tr><td colspan=\"{report.Columns.Count}\" style=\"text-align:center;\">Không có dữ liệu phù hợp.</td></tr>");
			}
			else
			{
				foreach (var row in report.Rows)
				{
					sb.AppendLine("<tr>");
					for (var c = 0; c < report.Columns.Count; c++)
					{
						var cell = c < row.Cells.Count ? row.Cells[c] : new ReportCellDTO();
						var cls = cell.IsNumeric ? " class=\"num\"" : string.Empty;
						sb.AppendLine($"<td{cls}>{WebUtility.HtmlEncode(cell.DisplayValue)}</td>");
					}
					sb.AppendLine("</tr>");
				}
			}

			if (report.TotalCells != null)
			{
				sb.AppendLine("<tr class=\"total-row\">");
				for (var c = 0; c < report.Columns.Count; c++)
				{
					var val = c < report.TotalCells.Count ? report.TotalCells[c] : string.Empty;
					var cls = report.Columns[c].IsNumeric ? " class=\"num\"" : string.Empty;
					sb.AppendLine($"<td{cls}>{WebUtility.HtmlEncode(val)}</td>");
				}
				sb.AppendLine("</tr>");
			}

			sb.AppendLine("</tbody></table></body></html>");

			return new ReportExportFileDTO
			{
				FileName = fileName,
				ContentType = "application/vnd.ms-excel; charset=utf-8",
				Content = EncodeUtf8WithBom(sb.ToString())
			};
		}

		private static ReportExportFileDTO BuildSqlExport(ReportResultDTO report, string fileName)
		{
			var tableName = $"BaoCao_{report.Category}";
			var sb = new StringBuilder();
			sb.AppendLine($"-- Bao cao thong ke: {report.CategoryDisplayName}");
			if (report.UsesDateRange)
			{
				sb.AppendLine($"-- Khoang thoi gian: {report.StartDate:dd/MM/yyyy} - {report.EndDate:dd/MM/yyyy}");
			}
			sb.AppendLine($"-- Ngay xuat: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
			sb.AppendLine();

			var colNames = report.Columns
				.Select((col, idx) => SanitizeSqlIdentifier(col.Key, idx))
				.ToList();

			sb.AppendLine($"IF OBJECT_ID(N'dbo.{tableName}', N'U') IS NOT NULL DROP TABLE dbo.[{tableName}];");
			sb.AppendLine($"CREATE TABLE dbo.[{tableName}] (");
			sb.AppendLine("    [STT] INT IDENTITY(1,1) PRIMARY KEY,");
			for (var c = 0; c < colNames.Count; c++)
			{
				var comma = c < colNames.Count - 1 ? "," : string.Empty;
				sb.AppendLine($"    [{colNames[c]}] NVARCHAR(255) NULL{comma}");
			}
			sb.AppendLine(");");
			sb.AppendLine("GO");
			sb.AppendLine();

			var colListSql = string.Join(", ", colNames.Select(n => $"[{n}]"));
			foreach (var row in report.Rows)
			{
				var valuesSql = string.Join(", ", Enumerable.Range(0, colNames.Count).Select(c =>
				{
					var val = c < row.Cells.Count ? row.Cells[c].DisplayValue : string.Empty;
					return $"N'{val.Replace("'", "''")}'";
				}));

				sb.AppendLine($"INSERT INTO dbo.[{tableName}] ({colListSql}) VALUES ({valuesSql});");
			}

			sb.AppendLine("GO");

			return new ReportExportFileDTO
			{
				FileName = fileName,
				ContentType = "application/sql; charset=utf-8",
				Content = EncodeUtf8WithBom(sb.ToString())
			};
		}

		private static string SanitizeSqlIdentifier(string key, int index)
		{
			var clean = new string((key ?? string.Empty).Where(char.IsLetterOrDigit).ToArray());
			return string.IsNullOrWhiteSpace(clean) ? $"Col{index + 1}" : clean;
		}

		private static byte[] EncodeUtf8WithBom(string text)
		{
			var utf8Bom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
			var preamble = utf8Bom.GetPreamble();
			var body = utf8Bom.GetBytes(text);
			var result = new byte[preamble.Length + body.Length];
			Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
			Buffer.BlockCopy(body, 0, result, preamble.Length, body.Length);
			return result;
		}
	}
}
