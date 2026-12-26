using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Entities.Enum;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.SaleServices
{
	public partial class SaleService
	{
		/// <summary>
		/// Lấy MaHanhDong từ bảng HanhDong trong DB theo TableActionEnum; nếu chưa có sẽ tự sinh mã HDxx và thêm mới vào DB
		/// </summary>
		private async Task<string> GetOrCreateActionCodeAsync(
			TableActionEnum actionType,
			CancellationToken cancellationToken)
		{
			var actionName = actionType.GetDisplayName();
			var description = actionType.GetDescription();

			var actions = await _unitOfWork.GenericRepository<HanhDong>()
				.Query()
				.AsNoTracking()
				.ToListAsync(cancellationToken);

			var existing = actions.FirstOrDefault(hd =>
				string.Equals(hd.TenHanhDong?.Trim(), actionName, StringComparison.OrdinalIgnoreCase));

			if (existing != null)
			{
				return existing.MaHanhDong;
			}

			var maxNumber = 0;
			foreach (var item in actions)
			{
				var id = item.MaHanhDong;
				if (!string.IsNullOrWhiteSpace(id)
					&& id.StartsWith("HD", StringComparison.OrdinalIgnoreCase)
					&& id.Length > 2
					&& int.TryParse(id.Substring(2), out var number)
					&& number > maxNumber)
				{
					maxNumber = number;
				}
			}

			var newCode = $"HD{maxNumber + 1:D2}";

			await _unitOfWork.GenericRepository<HanhDong>().AddAsync(new HanhDong
			{
				MaHanhDong = newCode,
				TenHanhDong = actionName,
				MoTa = description
			}, cancellationToken);

			return newCode;
		}
	}
}
