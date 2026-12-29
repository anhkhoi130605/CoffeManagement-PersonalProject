using CoffeManagement.Interfaces.Employees;
using CoffeManagement.Interfaces.Photo;
using CoffeManagement.Interfaces.Users;
using CoffeManagement.Models.Transactions.Interfaces;

namespace CoffeManagement.Services.EmployeeService
{
	public partial class EmployeeService : IEmployeeService
	{
		private readonly IUnitOfWork _unitOfWork;
		private readonly IPhotoService _photoService;
		private readonly IRoleServices _roleServices;
		public EmployeeService(IUnitOfWork unitOfWork, IPhotoService photoService, IRoleServices roleServices)
		{
			_unitOfWork = unitOfWork;
			_photoService = photoService;
			_roleServices = roleServices;
		}
	}
}
