using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeManagement.Migrations
{
    /// <inheritdoc />
    public partial class AddNguyenLieuRowVersionAndUniqueName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "NguyenLieu",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateIndex(
                name: "UQ_NguyenLieu_TenThanhPhan",
                table: "NguyenLieu",
                column: "TenThanhPhan",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UQ_NguyenLieu_TenThanhPhan",
                table: "NguyenLieu");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "NguyenLieu");
        }
    }
}
