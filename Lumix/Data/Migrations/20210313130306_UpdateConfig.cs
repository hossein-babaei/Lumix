using Microsoft.EntityFrameworkCore.Migrations;

namespace Lumix.Data.Migrations
{
    public partial class UpdateConfig : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Description",
                schema: "dbo",
                table: "Product",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CatalogDescription",
                schema: "dbo",
                table: "Config",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CatalogTitle",
                schema: "dbo",
                table: "Config",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Description",
                schema: "dbo",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "CatalogDescription",
                schema: "dbo",
                table: "Config");

            migrationBuilder.DropColumn(
                name: "CatalogTitle",
                schema: "dbo",
                table: "Config");
        }
    }
}
