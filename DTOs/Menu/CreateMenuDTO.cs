using System.ComponentModel.DataAnnotations;

namespace CoffeManagement.DTOs.Menu
{
	public class CreateMenuDTO
	{
		[Required(ErrorMessage = "Vui lòng nhập tên món.")]
		[StringLength(100, ErrorMessage = "Tên món không được vượt quá 100 ký tự.")]
		public string? Name { get; set; }

		[Required(ErrorMessage = "Vui lòng nhập đơn giá.")]
		[Range(0, double.MaxValue, ErrorMessage = "Đơn giá không được nhỏ hơn 0.")]
		public decimal? Price { get; set; }

		[Range(1, int.MaxValue, ErrorMessage = "Số thứ tự phải lớn hơn hoặc bằng 1.")]
		public int? Number { get; set; }

		public List<MenuIngredientDTO> Ingredients { get; set; } = new();
	}
}
