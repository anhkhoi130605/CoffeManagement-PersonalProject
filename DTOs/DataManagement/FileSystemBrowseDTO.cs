namespace CoffeManagement.DTOs.DataManagement
{
	public class FileSystemEntryDTO
	{
		public string Name { get; set; } = string.Empty;
		public string FullPath { get; set; } = string.Empty;
		public bool IsDirectory { get; set; }
		public long FileSizeBytes { get; set; }
		public DateTime LastModified { get; set; }
	}

	public class FileSystemBrowseDTO
	{
		public string CurrentPath { get; set; } = string.Empty;
		public string? ParentPath { get; set; }
		public string DefaultBackupPath { get; set; } = string.Empty;
		public List<string> Drives { get; set; } = new();
		public List<FileSystemEntryDTO> Directories { get; set; } = new();
		public List<FileSystemEntryDTO> Files { get; set; } = new();
		public string? WarningMessage { get; set; }
	}
}
