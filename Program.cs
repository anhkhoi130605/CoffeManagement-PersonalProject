using CoffeManagement.Interfaces.Budget;
using CoffeManagement.Interfaces.DataManagement;
using CoffeManagement.Interfaces.Employees;
using CoffeManagement.Interfaces.Equipments;
using CoffeManagement.Interfaces.Inventory;
using CoffeManagement.Interfaces.Marketing;
using CoffeManagement.Interfaces.Menu;
using CoffeManagement.Interfaces.Photo;
using CoffeManagement.Interfaces.Profile;
using CoffeManagement.Interfaces.Reports;
using CoffeManagement.Interfaces.Sales;
using CoffeManagement.Interfaces.Users;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Transactions.Interfaces;
using CoffeManagement.Services;
using CoffeManagement.Services.AuthService;
using CoffeManagement.Services.BudgetService;
using CoffeManagement.Services.DataManagementService;
using CoffeManagement.Services.EmployeeService;
using CoffeManagement.Services.EquipmentServices;
using CoffeManagement.Services.InventoryService;
using CoffeManagement.Services.MarketingService;
using CoffeManagement.Services.MenuService;
using CoffeManagement.Services.ReportService;
using CoffeManagement.Services.SaleServices;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
namespace CoffeManagement
{
	public class Program
	{
		public static void Main(string[] args)
		{
			var builder = WebApplication.CreateBuilder(args);

			// Add services to the container.
			builder.Services.AddControllersWithViews();
			builder.Services.Configure<CloudinarySettings>
			(
				builder.Configuration.GetSection("CloudinarySettings")
			);
			builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
			builder.Services.AddScoped<IUserServices, UserService>();
			builder.Services.AddScoped<IProfileService, ProfileService>();
			builder.Services.AddScoped<IRoleServices, RoleService>();
			builder.Services.AddScoped<IEmployeeService, EmployeeService>();
			builder.Services.AddScoped<ISalesService, SaleService>();
			builder.Services.AddScoped<IEquipmentService, EquipmentService>();
			builder.Services.AddScoped<IInventoryService, InventoryService>();
			builder.Services.AddScoped<IMenuService,MenuService>();
			builder.Services.AddScoped<IMarketingService, MarketingService>();
			builder.Services.AddScoped<IBudgetService, BudgetService>();
			builder.Services.AddScoped<IPhotoService, PhotoService>();
			builder.Services.AddScoped<IDataManagementService, DataManagementService>();
			builder.Services.AddScoped<IReportService, ReportService>();
			// Cấu hình Cookie Authentication cho MVC
			builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
				.AddCookie(options =>
				{
					options.LoginPath = "/Auth/Login";       // Chưa đăng nhập tự đẩy về đây
					options.AccessDeniedPath = "/Auth/Denied"; // Không đủ quyền đẩy về đây
					options.ExpireTimeSpan = TimeSpan.FromHours(8);
				});
			///<summary>	
			///Connection Database
			///</summary>
			builder.Services.AddDbContext<Models.Context.ApplicationDbContext>(options =>
			{
				options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
			});

			var app = builder.Build();
			
			// Configure the HTTP request pipeline.
			if (!app.Environment.IsDevelopment())
			{
				app.UseExceptionHandler("/Home/Error");
				// The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
				app.UseHsts();
			}
			app.UseHttpsRedirection();
			app.UseRouting();
			app.UseAuthentication();
			app.UseAuthorization();

			app.MapStaticAssets();
			app.MapControllerRoute(
				name: "default",
				pattern: "{controller=Home}/{action=Index}/{id?}")
				.WithStaticAssets();

			app.Run();
		}
	}
}
