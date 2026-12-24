using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace CoffeManagement.Models.Entities.Enum
{
	public static class EnumExtensions
	{
		public static string GetDisplayName(this System.Enum value)
		{
			var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
			var displayAttribute = member?.GetCustomAttribute<DisplayAttribute>();
			return displayAttribute?.GetName() ?? value.ToString();
		}

		public static string GetDescription(this System.Enum value)
		{
			var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
			var displayAttribute = member?.GetCustomAttribute<DisplayAttribute>();
			return displayAttribute?.GetDescription() ?? string.Empty;
		}
	}
}
