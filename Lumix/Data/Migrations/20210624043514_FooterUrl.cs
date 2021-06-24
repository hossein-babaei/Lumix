using Microsoft.EntityFrameworkCore.Migrations;

namespace Lumix.Data.Migrations
{
    public partial class FooterUrl : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FooterUrl1",
                schema: "dbo",
                table: "Config",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FooterUrl2",
                schema: "dbo",
                table: "Config",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FooterUrl3",
                schema: "dbo",
                table: "Config",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FooterUrl4",
                schema: "dbo",
                table: "Config",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FooterUrlTitle1",
                schema: "dbo",
                table: "Config",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FooterUrlTitle2",
                schema: "dbo",
                table: "Config",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FooterUrlTitle3",
                schema: "dbo",
                table: "Config",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FooterUrlTitle4",
                schema: "dbo",
                table: "Config",
                type: "nvarchar(max)",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FooterUrl1",
                schema: "dbo",
                table: "Config");

            migrationBuilder.DropColumn(
                name: "FooterUrl2",
                schema: "dbo",
                table: "Config");

            migrationBuilder.DropColumn(
                name: "FooterUrl3",
                schema: "dbo",
                table: "Config");

            migrationBuilder.DropColumn(
                name: "FooterUrl4",
                schema: "dbo",
                table: "Config");

            migrationBuilder.DropColumn(
                name: "FooterUrlTitle1",
                schema: "dbo",
                table: "Config");

            migrationBuilder.DropColumn(
                name: "FooterUrlTitle2",
                schema: "dbo",
                table: "Config");

            migrationBuilder.DropColumn(
                name: "FooterUrlTitle3",
                schema: "dbo",
                table: "Config");

            migrationBuilder.DropColumn(
                name: "FooterUrlTitle4",
                schema: "dbo",
                table: "Config");
        }
    }
}
