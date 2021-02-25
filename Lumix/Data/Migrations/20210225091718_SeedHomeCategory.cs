using Microsoft.EntityFrameworkCore.Migrations;

namespace Lumix.Data.Migrations
{
    public partial class SeedHomeCategory : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "dbo",
                table: "HomeCategoryBoxes",
                columns: new[] { "Id", "BigPicture", "Href", "SmallPicture", "Sort", "Title" },
                values: new object[,]
                {
                    { 1, "1.jpg", "#", "1-xs.jpg", 1, "دسته اول" },
                    { 2, "2.jpg", "#", "2-xs.jpg", 2, "دسته دوم" },
                    { 3, "3.jpg", "#", "3-xs.jpg", 3, "دسته سوم" },
                    { 4, "4.jpg", "#", "4-xs.jpg", 4, "دسته چهارم" },
                    { 5, "5.jpg", "#", "5-xs.jpg", 5, "دسته پنجم" }
                });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "dbo",
                table: "HomeCategoryBoxes",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                schema: "dbo",
                table: "HomeCategoryBoxes",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                schema: "dbo",
                table: "HomeCategoryBoxes",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                schema: "dbo",
                table: "HomeCategoryBoxes",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                schema: "dbo",
                table: "HomeCategoryBoxes",
                keyColumn: "Id",
                keyValue: 5);
        }
    }
}
