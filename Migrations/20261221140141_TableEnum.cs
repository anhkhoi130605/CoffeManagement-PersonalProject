using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeManagement.Migrations
{
    /// <inheritdoc />
    public partial class TableEnum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Chuyển các giá trị chữ cũ trong TrangThaiBan sang mã số tương ứng với TableEnum trước khi đổi kiểu sang int
            migrationBuilder.Sql(@"
                UPDATE [Ban]
                SET [TrangThaiBan] = CASE LTRIM(RTRIM([TrangThaiBan]))
                    WHEN N'Trống' THEN '0'
                    WHEN N'0' THEN '0'
                    WHEN N'Có khách' THEN '1'
                    WHEN N'1' THEN '1'
                    WHEN N'Đang dùng' THEN '2'
                    WHEN N'2' THEN '2'
                    WHEN N'Đã đặt' THEN '3'
                    WHEN N'3' THEN '3'
                    WHEN N'Đang dọn' THEN '4'
                    WHEN N'4' THEN '4'
                    WHEN N'Bảo trì' THEN '5'
                    WHEN N'5' THEN '5'
                    ELSE '0'
                END;
            ");

            migrationBuilder.AlterColumn<int>(
                name: "TrangThaiBan",
                table: "Ban",
                type: "int",
                maxLength: 10,
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(string),
                oldType: "nvarchar(10)",
                oldMaxLength: 10,
                oldNullable: true,
                oldDefaultValue: "Trống");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "TrangThaiBan",
                table: "Ban",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true,
                defaultValue: "Trống",
                oldClrType: typeof(int),
                oldType: "int",
                oldMaxLength: 10,
                oldDefaultValue: 0);

            migrationBuilder.Sql(@"
                UPDATE [Ban]
                SET [TrangThaiBan] = CASE LTRIM(RTRIM([TrangThaiBan]))
                    WHEN '0' THEN N'Trống'
                    WHEN '1' THEN N'Có khách'
                    WHEN '2' THEN N'Đang dùng'
                    WHEN '3' THEN N'Đã đặt'
                    WHEN '4' THEN N'Đang dọn'
                    WHEN '5' THEN N'Bảo trì'
                    ELSE N'Trống'
                END;
            ");
        }
    }
}
