using CoffeManagement.Interfaces.DataManagement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeManagement.Controllers
{
	/// <summary>
	/// 6.11 Quản lý dữ liệu (UC10 - Chỉ Quản lý).
	/// Chức năng: Sao lưu dữ liệu (Backup) và phục hồi dữ liệu (Restore).
	/// </summary>
	[Authorize(Roles = "Quản lý")]
	public class DataManagementController : Controller
	{
		private readonly IDataManagementService _dataManagementService;

		public DataManagementController(IDataManagementService dataManagementService)
		{
			_dataManagementService = dataManagementService;
		}

		/// <summary>
		/// Chuyển mặc định vào màn hình 6.11.1 Sao lưu dữ liệu
		/// </summary>
		[HttpGet]
		public IActionResult Index()
		{
			return RedirectToAction(nameof(Backup));
		}

		/// <summary>
		/// 6.11.1 Hiển thị màn hình Sao lưu dữ liệu
		/// GET: DataManagement/Backup
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Backup(CancellationToken cancellationToken)
		{
			var rememberedPath = TempData["BackupFolderPath"]?.ToString();

			try
			{
				var defaultPath = await _dataManagementService.GetDefaultBackupPathAsync(cancellationToken);
				ViewBag.DefaultBackupPath = defaultPath;
				ViewBag.BackupFolderPath = !string.IsNullOrWhiteSpace(rememberedPath) ? rememberedPath : defaultPath;
			}
			catch (Exception ex)
			{
				ViewBag.DefaultBackupPath = string.Empty;
				ViewBag.BackupFolderPath = rememberedPath ?? string.Empty;
				ViewBag.ErrorMessage = $"Không thể lấy thư mục sao lưu mặc định: {ex.Message}";
			}

			return View();
		}

		/// <summary>
		/// 6.11.1 Thực hiện sao lưu dữ liệu ra file .bak (chuẩn PRG)
		/// POST: DataManagement/Backup
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Backup(string? backupFolderPath, CancellationToken cancellationToken)
		{
			try
			{
				var result = await _dataManagementService.BackupDatabaseAsync(backupFolderPath, cancellationToken);
				var sizeText = FormatFileSize(result.FileSizeBytes);

				TempData["SuccessMessage"] =
					$"Sao lưu dữ liệu thành công! File: \"{result.FileName}\" ({sizeText}) đã được lưu tại \"{result.FullPath}\".";
				TempData["BackupFolderPath"] = Path.GetDirectoryName(result.FullPath) ?? backupFolderPath;

				return RedirectToAction(nameof(Backup));
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
			{
				ViewBag.ErrorMessage = ex.Message;
				ViewBag.BackupFolderPath = backupFolderPath ?? string.Empty;
				ViewBag.DefaultBackupPath = await SafeGetDefaultPathAsync(cancellationToken);
				return View();
			}
		}

		/// <summary>
		/// 6.11.2 Hiển thị màn hình Phục hồi dữ liệu
		/// GET: DataManagement/Restore
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Restore(CancellationToken cancellationToken)
		{
			ViewBag.DefaultBackupPath = await SafeGetDefaultPathAsync(cancellationToken);
			ViewBag.BackupFilePath = string.Empty;
			return View();
		}

		/// <summary>
		/// 6.11.2 Thực hiện phục hồi cơ sở dữ liệu từ file .bak / .pcf (chuẩn PRG)
		/// POST: DataManagement/Restore
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Restore(string? backupFilePath, CancellationToken cancellationToken)
		{
			try
			{
				var result = await _dataManagementService.RestoreDatabaseAsync(backupFilePath, cancellationToken);

				TempData["SuccessMessage"] =
					$"Phục hồi cơ sở dữ liệu thành công từ file \"{result.FileName}\" lúc {result.RestoredAt:dd/MM/yyyy HH:mm:ss}!";

				return RedirectToAction(nameof(Restore));
			}
			catch (Exception ex) when (ex is ArgumentException || ex is FileNotFoundException || ex is InvalidOperationException)
			{
				ViewBag.ErrorMessage = ex.Message;
				ViewBag.BackupFilePath = backupFilePath ?? string.Empty;
				ViewBag.DefaultBackupPath = await SafeGetDefaultPathAsync(cancellationToken);
				return View();
			}
		}

		/// <summary>
		/// API duyệt thư mục và file sao lưu trên máy chủ cho nút "Duyệt...."
		/// GET: DataManagement/Browse?path=...&mode=folder|file
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Browse(string? path, string? mode, CancellationToken cancellationToken)
		{
			try
			{
				var includeBackupFiles = string.Equals(mode, "file", StringComparison.OrdinalIgnoreCase);
				var result = await _dataManagementService.BrowseServerPathAsync(path, includeBackupFiles, cancellationToken);
				return Json(result);
			}
			catch (Exception ex)
			{
				return BadRequest(new { message = $"Không thể duyệt thư mục: {ex.Message}" });
			}
		}

		private async Task<string> SafeGetDefaultPathAsync(CancellationToken cancellationToken)
		{
			try
			{
				return await _dataManagementService.GetDefaultBackupPathAsync(cancellationToken);
			}
			catch
			{
				return string.Empty;
			}
		}

		private static string FormatFileSize(string? bytesText)
		{
			if (!long.TryParse(bytesText, out var bytes) || bytes <= 0)
			{
				return "0 B";
			}

			string[] units = ["B", "KB", "MB", "GB"];
			double size = bytes;
			var unitIndex = 0;
			while (size >= 1024 && unitIndex < units.Length - 1)
			{
				size /= 1024;
				unitIndex++;
			}

			return $"{size:0.##} {units[unitIndex]}";
		}
	}
}
