namespace CoffeManagement.DTOs.DataManagement
{
	public class BackupRequestDTO
	{
		public string FileName { get; set; } = string.Empty;
		public string FullPath { get; set; } = string.Empty;
		public string FileSizeBytes { get; set; } = string.Empty;
		public DateTime CreatedAt { get; set; }

	}
}
