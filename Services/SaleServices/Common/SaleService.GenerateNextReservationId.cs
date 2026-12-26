using CoffeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.SaleServices
{
	public partial class SaleService
	{
		/// <summary>
		/// Sinh mã đặt bàn mới theo định dạng DBxxxx (ví dụ: DB0008)
		/// </summary>
		private async Task<string> GenerateNextReservationIdAsync(CancellationToken cancellationToken)
		{
			var existingIds = await _unitOfWork.GenericRepository<ThongTinDatBan>()
				.Query()
				.AsNoTracking()
				.Where(db => db.MaDatBan.StartsWith("DB"))
				.Select(db => db.MaDatBan)
				.ToListAsync(cancellationToken);

			var maxNumber = 0;
			foreach (var id in existingIds)
			{
				if (id.Length > 2 && int.TryParse(id.Substring(2), out var number) && number > maxNumber)
				{
					maxNumber = number;
				}
			}

			return $"DB{maxNumber + 1:D4}";
		}
	}
}
