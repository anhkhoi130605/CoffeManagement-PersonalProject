namespace CoffeManagement.DTOs.Menu
{
	public class SearchMenuDTO
	{
		public string? Id { get; set; }
		public int? Number { get; set; }
		public string? Name { get; set; }
		public decimal Price { get; set; }
		public List<MenuIngredientDTO> Ingredients { get; set; } = new();
		public byte[]? RowVersion { get; set; }
		public string RowVersionBase64 =>
			RowVersion != null && RowVersion.Length > 0
				? Convert.ToBase64String(RowVersion)
				: string.Empty;
	}
}
