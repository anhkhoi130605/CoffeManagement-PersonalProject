using CoffeManagement.Interfaces.DataManagement;
using Microsoft.Data.SqlClient;

namespace CoffeManagement.Services.DataManagementService
{
	/// <summary>
	/// Service xử lý nghiệp vụ 6.11 Quản lý dữ liệu (UC10).
	/// Chức năng: Sao lưu cơ sở dữ liệu ra file backup (.bak) và phục hồi dữ liệu từ file sao lưu (.bak/.pcf).
	/// </summary>
	public partial class DataManagementService : IDataManagementService
	{
		private static readonly SemaphoreSlim _dbOperationLock = new(1, 1);
		private static readonly string[] AllowedBackupExtensions = [".bak", ".pcf"];

		private readonly string _connectionString;
		private readonly string _databaseName;

		public DataManagementService(IConfiguration configuration)
		{
			_connectionString = configuration.GetConnectionString("DefaultConnection")
				?? throw new InvalidOperationException("Chưa cấu hình chuỗi kết nối DefaultConnection.");

			var builder = new SqlConnectionStringBuilder(_connectionString);
			if (string.IsNullOrWhiteSpace(builder.InitialCatalog))
			{
				throw new InvalidOperationException("Chuỗi kết nối không chứa tên cơ sở dữ liệu (Database/Initial Catalog).");
			}

			_databaseName = builder.InitialCatalog;
		}

		/// <summary>
		/// Tạo chuỗi kết nối trỏ vào database master (bắt buộc khi chạy RESTORE DATABASE).
		/// </summary>
		private string BuildMasterConnectionString()
		{
			var builder = new SqlConnectionStringBuilder(_connectionString)
			{
				InitialCatalog = "master"
			};
			return builder.ConnectionString;
		}
	}
}
