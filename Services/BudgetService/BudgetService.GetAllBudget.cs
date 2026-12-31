using CoffeManagement.DTOs.Budget;
using CoffeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.BudgetService
{
	public partial class BudgetService
	{
		/// <summary>
		/// 6.10.1 Xem tổng hợp thu chi theo từng ngày trong khoảng [startDate, endDate]
		/// </summary>
		public async Task<List<BudgeDTO>> GetAllBudgetAsync(DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default)
		{
			if (endDate < startDate)
			{
				throw new ArgumentException("Ngày kết thúc không được nhỏ hơn ngày bắt đầu.");
			}

			var startDateTime = startDate.ToDateTime(TimeOnly.MinValue);
			var endDateTimeExclusive = endDate.AddDays(1).ToDateTime(TimeOnly.MinValue);

			// 1. Lấy các khoản thu trong khoảng ngày (ưu tiên NgayThu, fallback NganSach.Ngay)
			var thuItems = await _unitOfWork.GenericRepository<ChiTietThuTien>()
				.Query()
				.AsNoTracking()
				.Include(t => t.MaGiaoDichNavigation)
				.Where(t =>
					(t.NgayThu.HasValue && t.NgayThu.Value >= startDateTime && t.NgayThu.Value < endDateTimeExclusive)
					|| (!t.NgayThu.HasValue && t.MaGiaoDichNavigation != null && t.MaGiaoDichNavigation.Ngay.HasValue
						&& t.MaGiaoDichNavigation.Ngay.Value >= startDate && t.MaGiaoDichNavigation.Ngay.Value <= endDate))
				.ToListAsync(cancellationToken);

			// 2. Lấy các khoản chi trong khoảng ngày
			var chiItems = await _unitOfWork.GenericRepository<ChiTietChiTien>()
				.Query()
				.AsNoTracking()
				.Where(c => c.NgayChi >= startDate && c.NgayChi <= endDate)
				.ToListAsync(cancellationToken);

			// 3. Gom nhóm tổng Thu và tổng Chi theo từng ngày
			var dailyMap = new SortedDictionary<DateOnly, (decimal Collect, decimal Spend)>();

			foreach (var thu in thuItems)
			{
				var day = thu.NgayThu.HasValue
					? DateOnly.FromDateTime(thu.NgayThu.Value)
					: (thu.MaGiaoDichNavigation?.Ngay ?? startDate);

				if (day < startDate || day > endDate)
				{
					continue;
				}

				dailyMap.TryGetValue(day, out var current);
				dailyMap[day] = (current.Collect + thu.SoTienThu, current.Spend);
			}

			foreach (var chi in chiItems)
			{
				var day = chi.NgayChi;
				dailyMap.TryGetValue(day, out var current);
				dailyMap[day] = (current.Collect, current.Spend + chi.SoTien);
			}

			return dailyMap.Select(kv => new BudgeDTO
			{
				Date = kv.Key,
				StartDate = startDate,
				EndDate = endDate,
				Collect = kv.Value.Collect,
				Spend = kv.Value.Spend
			}).ToList();
		}
	}
}
