using CoffeManagement.DTOs.DataManagement;

namespace CoffeManagement.Interfaces.DataManagement
{
	/// <summary>
	/// Interface xử lý nghiệp vụ 6.11 Quản lý dữ liệu (Sao lưu và phục hồi cơ sở dữ liệu).
	/// </summary>
	public interface IDataManagementService
	{
		Task<string> GetDefaultBackupPathAsync(CancellationToken cancellationToken = default);
		Task<BackupRequestDTO> BackupDatabaseAsync(string? folderPath, CancellationToken cancellationToken = default);
		Task<RestoreResultDTO> RestoreDatabaseAsync(string? backupFilePath, CancellationToken cancellationToken = default);
		Task<FileSystemBrowseDTO> BrowseServerPathAsync(string? path, bool includeBackupFiles, CancellationToken cancellationToken = default);
	}
}
