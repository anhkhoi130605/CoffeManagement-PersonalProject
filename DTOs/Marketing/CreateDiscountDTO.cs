using System.ComponentModel.DataAnnotations;

namespace CoffeManagement.DTOs.Marketing
{
	public class CreateDiscountDTO
	{
		[Required(ErrorMessage = "Tên chương trình khuyến mãi không được để trống.")]
		public string? Name { get; set; }

		[Required(ErrorMessage = "Ngày bắt đầu không được để trống.")]
		public DateOnly StartDate { get; set; }

		[Required(ErrorMessage = "Ngày kết thúc không được để trống.")]
		public DateOnly EndDate { get; set; }

		public decimal DiscountPercentage { get; set; }
	}
}
