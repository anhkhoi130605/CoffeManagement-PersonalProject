using CoffeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.SaleServices
{
	public partial class SaleService
	{
		/// <summary>
		/// Sinh mã đơn hàng mới theo định dạng DHxxxx (ví dụ: DH0011)
		/// </summary>
		private async Task<string> GenerateNextOrderIdAsync(CancellationToken cancellationToken)
		{
			var existingIds = await _unitOfWork.GenericRepository<DonHang>()
				.Query()
				.AsNoTracking()
				.Where(dh => dh.MaDonHang.StartsWith("DH"))
				.Select(dh => dh.MaDonHang)
				.ToListAsync(cancellationToken);

			var maxNumber = 0;
			foreach (var id in existingIds)
			{
				if (id.Length > 2 && int.TryParse(id.Substring(2), out var number) && number > maxNumber)
				{
					maxNumber = number;
				}
			}

			return $"DH{maxNumber + 1:D4}";
		}
	}
}
