using Microsoft.EntityFrameworkCore.Migrations;

namespace Lumix.Data.Migrations
{
    public partial class RequiredIndexesAdded : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Type",
                schema: "dbo",
                table: "MainSlider");

            migrationBuilder.AlterColumn<string>(
                name: "Title",
                schema: "dbo",
                table: "MainMenu",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Link",
                schema: "dbo",
                table: "MainMenu",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tags_UniqueName",
                schema: "dbo",
                table: "Tags",
                column: "UniqueName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Product_Code",
                schema: "dbo",
                table: "Product",
                column: "Code",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tags_UniqueName",
                schema: "dbo",
                table: "Tags");

            migrationBuilder.DropIndex(
                name: "IX_Product_Code",
                schema: "dbo",
                table: "Product");

            migrationBuilder.AddColumn<byte>(
                name: "Type",
                schema: "dbo",
                table: "MainSlider",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.AlterColumn<string>(
                name: "Title",
                schema: "dbo",
                table: "MainMenu",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256);

            migrationBuilder.AlterColumn<string>(
                name: "Link",
                schema: "dbo",
                table: "MainMenu",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");
        }
    }
}
