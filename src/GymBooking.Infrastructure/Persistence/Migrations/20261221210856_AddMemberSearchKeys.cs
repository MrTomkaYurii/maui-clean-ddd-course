using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GymBooking.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Версія 1.1 (лекція 7, розділ 7.13): ключі пошуку й сортування клієнтів. Міграція змінює лише
    /// схему і створює колонки порожніми. Значення для наявних клієнтів обчислює C#-код
    /// у DatabaseInitializer, бо SQL у SQLite не вміє перевести кирилицю в нижній регістр.
    /// Колонки додаються в кінець таблиці командою ALTER TABLE ADD COLUMN, тож SQLite не перебудовує
    /// таблицю і наявні рядки не копіюються.
    /// </summary>
    public partial class AddMemberSearchKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SearchKey",
                table: "Members",
                type: "TEXT",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SortKey",
                table: "Members",
                type: "TEXT",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Members_SortKey",
                table: "Members",
                column: "SortKey");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Members_SortKey",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "SearchKey",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "SortKey",
                table: "Members");
        }
    }
}
