using CoffeManagement.DTOs.DataManagement;
using Microsoft.Data.SqlClient;

namespace CoffeManagement.Services.DataManagementService
{
	public partial class DataManagementService
	{
		/// <summary>
		/// 6.11.2 Phục hồi toàn bộ cơ sở dữ liệu từ file sao lưu (.bak hoặc .pcf)
		/// </summary>
		public async Task<RestoreResultDTO> RestoreDatabaseAsync(string? backupFilePath, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(backupFilePath))
			{
				throw new ArgumentException("Vui lòng chọn hoặc nhập đường dẫn file phục hồi.");
			}

			var fullPath = backupFilePath.Trim();
			if (!Path.IsPathRooted(fullPath))
			{
				throw new ArgumentException("Vui lòng nhập đường dẫn file đầy đủ (ví dụ: C:\\BackupCoffe\\file.bak).");
			}

			var extension = Path.GetExtension(fullPath);
			if (!AllowedBackupExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
			{
				throw new ArgumentException("File phục hồi không hợp lệ. Chỉ hỗ trợ định dạng .bak hoặc .pcf.");
			}

			if (!File.Exists(fullPath))
			{
				throw new FileNotFoundException($"Không tìm thấy file phục hồi tại đường dẫn \"{fullPath}\".", fullPath);
			}

			var masterConnStr = BuildMasterConnectionString();
			var safeDbName = _databaseName.Replace("]", "]]");

			await _dbOperationLock.WaitAsync(cancellationToken);
			try
			{
				await using var connection = new SqlConnection(masterConnStr);
				await connection.OpenAsync(cancellationToken);

				// Bước 1: Kiểm tra tính toàn vẹn file backup trước khi ngắt kết nối người dùng
				await using (var verifyCmd = new SqlCommand("RESTORE VERIFYONLY FROM DISK = @BackupPath;", connection)
				{
					CommandTimeout = 300
				})
				{
					verifyCmd.Parameters.AddWithValue("@BackupPath", fullPath);
					await verifyCmd.ExecuteNonQueryAsync(cancellationToken);
				}

				// Đóng các connection trong pool của ứng dụng trước khi chuyển SINGLE_USER
				SqlConnection.ClearAllPools();

				var switchedToSingleUser = false;
				try
				{
					// Bước 2: Chuyển DB sang SINGLE_USER để ngắt mọi kết nối đang dùng DB
					var setSingleUserSql = $"ALTER DATABASE [{safeDbName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;";
					await using (var singleUserCmd = new SqlCommand(setSingleUserSql, connection) { CommandTimeout = 120 })
					{
						await singleUserCmd.ExecuteNonQueryAsync(cancellationToken);
						switchedToSingleUser = true;
					}

					// Bước 3: Phục hồi database (ghi đè bằng bản sao lưu)
					var restoreSql = $"RESTORE DATABASE [{safeDbName}] FROM DISK = @BackupPath WITH REPLACE;";
					await using (var restoreCmd = new SqlCommand(restoreSql, connection) { CommandTimeout = 300 })
					{
						restoreCmd.Parameters.AddWithValue("@BackupPath", fullPath);
						await restoreCmd.ExecuteNonQueryAsync(cancellationToken);
					}
				}
				finally
				{
					// Bước 4: Luôn đưa DB trở lại chế độ MULTI_USER kể cả khi bước Restore lỗi
					if (switchedToSingleUser)
					{
						try
						{
							var setMultiUserSql = $"ALTER DATABASE [{safeDbName}] SET MULTI_USER;";
							await using var multiUserCmd = new SqlCommand(setMultiUserSql, connection) { CommandTimeout = 60 };
							await multiUserCmd.ExecuteNonQueryAsync(CancellationToken.None);
						}
						catch
						{
							// Bỏ qua nếu kết nối master đã đóng; lỗi gốc (nếu có) vẫn sẽ được ném ra ngoài
						}
					}

					// Xóa sạch pool để các truy vấn EF Core tiếp theo mở kết nối mới sạch sẽ
					SqlConnection.ClearAllPools();
				}
			}
			catch (SqlException ex) when (ex.Number == 3201)
			{
				throw new InvalidOperationException(
					$"SQL Server không có quyền đọc file \"{fullPath}\". " +
					"Hãy chép file vào thư mục Backup mặc định của SQL Server hoặc cấp quyền Read cho tài khoản dịch vụ SQL Server.");
			}
			catch (SqlException ex) when (ex.Number == 3154 || ex.Number == 3241)
			{
				throw new InvalidOperationException(
					$"File \"{Path.GetFileName(fullPath)}\" không khớp với cơ sở dữ liệu hiện tại hoặc không phải file sao lưu SQL Server hợp lệ.");
			}
			catch (SqlException ex)
			{
				throw new InvalidOperationException($"Phục hồi cơ sở dữ liệu thất bại: {ex.Message}");
			}
			finally
			{
				_dbOperationLock.Release();
			}

			return new RestoreResultDTO
			{
				FileName = Path.GetFileName(fullPath),
				FullPath = fullPath,
				RestoredAt = DateTime.Now
			};
		}

		/// <summary>
		/// Duyệt thư mục và file sao lưu (.bak/.pcf) trên máy chủ cho nút "Duyệt...."
		/// </summary>
		public async Task<FileSystemBrowseDTO> BrowseServerPathAsync(
			string? path,
			bool includeBackupFiles,
			CancellationToken cancellationToken = default)
		{
			var defaultBackupPath = await GetDefaultBackupPathAsync(cancellationToken);
			var targetPath = string.IsNullOrWhiteSpace(path) ? defaultBackupPath : path.Trim();

			if (File.Exists(targetPath))
			{
				targetPath = Path.GetDirectoryName(targetPath) ?? defaultBackupPath;
			}

			var drives = DriveInfo.GetDrives()
				.Where(d => d.IsReady)
				.Select(d => d.Name)
				.OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
				.ToList();

			var result = new FileSystemBrowseDTO
			{
				DefaultBackupPath = defaultBackupPath,
				Drives = drives
			};

			if (!Directory.Exists(targetPath))
			{
				result.WarningMessage = $"Thư mục \"{targetPath}\" chưa tồn tại trên máy chủ. Đang hiển thị thư mục mặc định.";
				targetPath = Directory.Exists(defaultBackupPath)
					? defaultBackupPath
					: drives.FirstOrDefault() ?? AppContext.BaseDirectory;
			}

			var dirInfo = new DirectoryInfo(targetPath);
			result.CurrentPath = dirInfo.FullName;
			result.ParentPath = dirInfo.Parent?.FullName;

			try
			{
				foreach (var subDir in dirInfo.EnumerateDirectories().OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase))
				{
					// Bỏ qua thư mục hệ thống ẩn (ví dụ: System Volume Information, $RECYCLE.BIN)
					if ((subDir.Attributes & FileAttributes.System) != 0)
					{
						continue;
					}

					result.Directories.Add(new FileSystemEntryDTO
					{
						Name = subDir.Name,
						FullPath = subDir.FullName,
						IsDirectory = true,
						LastModified = subDir.LastWriteTime
					});
				}

				if (includeBackupFiles)
				{
					foreach (var file in dirInfo.EnumerateFiles()
						.Where(f => AllowedBackupExtensions.Contains(f.Extension, StringComparer.OrdinalIgnoreCase))
						.OrderByDescending(f => f.LastWriteTime))
					{
						result.Files.Add(new FileSystemEntryDTO
						{
							Name = file.Name,
							FullPath = file.FullName,
							IsDirectory = false,
							FileSizeBytes = file.Length,
							LastModified = file.LastWriteTime
						});
					}
				}
			}
			catch (UnauthorizedAccessException)
			{
				result.WarningMessage = $"Không có quyền đọc danh sách bên trong \"{dirInfo.FullName}\".";
			}
			catch (IOException ex)
			{
				result.WarningMessage = $"Không thể đọc thư mục \"{dirInfo.FullName}\": {ex.Message}";
			}

			return result;
		}
	}
}
