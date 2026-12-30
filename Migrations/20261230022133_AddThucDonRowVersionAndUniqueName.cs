using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeManagement.Migrations
{
    /// <inheritdoc />
    public partial class AddThucDonRowVersionAndUniqueName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "ThucDon",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateIndex(
                name: "UQ_ThucDon_TenMon",
                table: "ThucDon",
                column: "TenMon",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UQ_ThucDon_TenMon",
                table: "ThucDon");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "ThucDon");
        }
    }
}
