using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeManagement.Migrations
{
    /// <inheritdoc />
    public partial class AddBanRowVersionAndOrderEnum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Chuyển giá trị chữ cũ trong DonHang.TrangThai sang mã số OrderEnum trước khi đổi kiểu sang int
            migrationBuilder.Sql(@"
                UPDATE [DonHang]
                SET [TrangThai] = CASE LTRIM(RTRIM(ISNULL([TrangThai], N'')))
                    WHEN N'Chưa thanh toán' THEN '0'
                    WHEN N'0' THEN '0'
                    WHEN N'Đã thanh toán' THEN '1'
                    WHEN N'1' THEN '1'
                    WHEN N'Đã hủy' THEN '2'
                    WHEN N'2' THEN '2'
                    ELSE '0'
                END;
            ");

            migrationBuilder.AlterColumn<int>(
                name: "TrangThai",
                table: "DonHang",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldDefaultValue: "Chưa thanh toán");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Ban",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Ban");

            migrationBuilder.AlterColumn<string>(
                name: "TrangThai",
                table: "DonHang",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                defaultValue: "Chưa thanh toán",
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValue: 0);

            migrationBuilder.Sql(@"
                UPDATE [DonHang]
                SET [TrangThai] = CASE LTRIM(RTRIM(ISNULL([TrangThai], N'')))
                    WHEN '0' THEN N'Chưa thanh toán'
                    WHEN '1' THEN N'Đã thanh toán'
                    WHEN '2' THEN N'Đã hủy'
                    ELSE N'Chưa thanh toán'
                END;
            ");
        }
    }
}
