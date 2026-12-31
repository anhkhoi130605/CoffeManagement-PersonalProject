namespace CoffeManagement.DTOs.DataManagement
{
	public class RestoreResultDTO
	{
		public string FileName { get; set; } = string.Empty;
		public string FullPath { get; set; } = string.Empty;
		public DateTime RestoredAt { get; set; }
	}
}
