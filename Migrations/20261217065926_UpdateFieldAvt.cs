using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeManagement.Migrations
{
    /// <inheritdoc />
    public partial class UpdateFieldAvt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Anh",
                table: "NhanVien",
                newName: "AvatarUrl");

            migrationBuilder.AddColumn<string>(
                name: "AvatarPublicId",
                table: "NhanVien",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AvatarPublicId",
                table: "NhanVien");

            migrationBuilder.RenameColumn(
                name: "AvatarUrl",
                table: "NhanVien",
                newName: "Anh");
        }
    }
}
