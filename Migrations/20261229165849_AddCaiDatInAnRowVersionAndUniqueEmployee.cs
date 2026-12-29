using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeManagement.Migrations
{
    /// <inheritdoc />
    public partial class AddCaiDatInAnRowVersionAndUniqueEmployee : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                @"IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CaiDatInAn_MaNhanVien' AND object_id = OBJECT_ID('CaiDatInAn'))
                  DROP INDEX [IX_CaiDatInAn_MaNhanVien] ON [CaiDatInAn];");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "CaiDatInAn",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateIndex(
                name: "UQ_CaiDatInAn_MaNhanVien",
                table: "CaiDatInAn",
                column: "MaNhanVien",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UQ_CaiDatInAn_MaNhanVien",
                table: "CaiDatInAn");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "CaiDatInAn");

            migrationBuilder.CreateIndex(
                name: "IX_CaiDatInAn_MaNhanVien",
                table: "CaiDatInAn",
                column: "MaNhanVien");
        }
    }
}
