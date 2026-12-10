using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeManagement.Migrations
{
    /// <inheritdoc />
    public partial class SoLanDangNhapSaitoNhanVien : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SoLanDangNhapSai",
                table: "NhanVien",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SoLanDangNhapSai",
                table: "NhanVien");
        }
    }
}
