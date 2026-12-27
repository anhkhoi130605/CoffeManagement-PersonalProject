using CoffeManagement.Interfaces.Equipments;
using CoffeManagement.Models.Transactions.Interfaces;

namespace CoffeManagement.Services.EquipmentServices
{
	/// <summary>
	/// Service xử lý nghiệp vụ 6.6 Quản lý trang thiết bị (UC05).
	/// Chức năng: CRUD danh sách trang thiết bị (TrangThietBi: tên, ngày mua, số lượng, đơn giá, thành tiền).
	/// </summary>
	public partial class EquipmentService : IEquipmentService
	{
		private readonly IUnitOfWork _unitOfWork;
		public EquipmentService(IUnitOfWork unitOfWork)
		{
			_unitOfWork = unitOfWork;
		}
	}
}
