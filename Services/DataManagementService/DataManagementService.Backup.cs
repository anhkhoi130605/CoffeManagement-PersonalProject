using CoffeManagement.DTOs.DataManagement;
using Microsoft.Data.SqlClient;

namespace CoffeManagement.Services.DataManagementService
{
	public partial class DataManagementService
	{
		/// <summary>
		/// Lấy thư mục backup mặc định của SQL Server (luôn có sẵn quyền ghi cho SQL Server)
		/// </summary>
		public async Task<string> GetDefaultBackupPathAsync(CancellationToken cancellationToken = default)
		{
			await using var connection = new SqlConnection(_connectionString);
			await connection.OpenAsync(cancellationToken);

			const string sql = "SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS NVARCHAR(500));";
			await using var command = new SqlCommand(sql, connection);
			var result = await command.ExecuteScalarAsync(cancellationToken) as string;

			if (!string.IsNullOrWhiteSpace(result))
			{
				return result.Trim();
			}

			// Dự phòng nếu SQL Server không trả về path mặc định
			return Path.Combine(AppContext.BaseDirectory, "Backups");
		}

		/// <summary>
		/// 6.11.1 Thực hiện sao lưu toàn bộ database ra file .bak
		/// </summary>
		public async Task<BackupRequestDTO> BackupDatabaseAsync(string? folderPath, CancellationToken cancellationToken = default)
		{
			var targetFolder = string.IsNullOrWhiteSpace(folderPath)
				? await GetDefaultBackupPathAsync(cancellationToken)
				: folderPath.Trim();

			// Kiểm tra đường dẫn hợp lệ (tránh ký tự lạ hoặc đường dẫn tương đối)
			if (!Path.IsPathRooted(targetFolder))
			{
				throw new ArgumentException("Vui lòng nhập đường dẫn thư mục đầy đủ (ví dụ: C:\\BackupCoffe\\).");
			}

			// Tự tạo thư mục nếu chưa tồn tại trên máy
			if (!Directory.Exists(targetFolder))
			{
				try
				{
					Directory.CreateDirectory(targetFolder);
				}
				catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException || ex is ArgumentException)
				{
					throw new InvalidOperationException($"Không thể tạo hoặc truy cập thư mục \"{targetFolder}\": {ex.Message}");
				}
			}

			var now = DateTime.Now;
			var fileName = $"{_databaseName}_{now:yyyyMMdd_HHmmss_fff}.bak";
			var fullPath = Path.Combine(targetFolder, fileName);

			await _dbOperationLock.WaitAsync(cancellationToken);
			try
			{
				await using var connection = new SqlConnection(_connectionString);
				await connection.OpenAsync(cancellationToken);

				// Escape dấu ']' trong tên DB để chống SQL Injection
				var safeDbName = _databaseName.Replace("]", "]]");
				var sql = $"BACKUP DATABASE [{safeDbName}] TO DISK = @BackupPath WITH FORMAT, INIT, NAME = @BackupName;";

				await using var command = new SqlCommand(sql, connection)
				{
					CommandTimeout = 300 // Cho phép tối đa 5 phút nếu DB lớn
				};
				command.Parameters.AddWithValue("@BackupPath", fullPath);
				command.Parameters.AddWithValue("@BackupName", $"Full Backup of {_databaseName}");

				await command.ExecuteNonQueryAsync(cancellationToken);
			}
			catch (SqlException ex) when (ex.Number == 3201)
			{
				// Mã lỗi 3201: SQL Server không có quyền ghi vào thư mục người dùng chọn
				throw new InvalidOperationException(
					$"SQL Server không có quyền ghi vào thư mục \"{targetFolder}\". " +
					"Hãy dùng thư mục Backup mặc định của SQL Server hoặc cấp quyền Write/Modify cho tài khoản dịch vụ SQL Server.");
			}
			catch (SqlException ex)
			{
				throw new InvalidOperationException($"Sao lưu cơ sở dữ liệu thất bại: {ex.Message}");
			}
			finally
			{
				_dbOperationLock.Release();
			}

			var fileSize = File.Exists(fullPath) ? new FileInfo(fullPath).Length : 0L;

			return new BackupRequestDTO
			{
				FileName = fileName,
				FullPath = fullPath,
				FileSizeBytes = fileSize.ToString(),
				CreatedAt = now
			};
		}
	}
}