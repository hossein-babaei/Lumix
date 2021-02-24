using Microsoft.EntityFrameworkCore.Migrations;

namespace Lumix.Data.Migrations
{
    public partial class MainSliderUpdate : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ButtonText",
                schema: "dbo",
                table: "MainSlider",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Description",
                schema: "dbo",
                table: "MainSlider",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ButtonText",
                schema: "dbo",
                table: "MainSlider");

            migrationBuilder.DropColumn(
                name: "Description",
                schema: "dbo",
                table: "MainSlider");
        }
    }
}
