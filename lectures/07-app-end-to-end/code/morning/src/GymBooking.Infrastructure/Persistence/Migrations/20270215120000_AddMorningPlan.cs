using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GymBooking.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Версія 1.1: ранковий абонемент (BR-15). Нова колонка необов'язкова: в абонементах,
    /// проданих до оновлення, вона порожня, і це означає «без обмеження годин».
    /// </summary>
    public partial class AddMorningPlan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<TimeOnly>(
                name: "PlanStartsBefore",
                table: "Memberships",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PlanStartsBefore",
                table: "Memberships");
        }
    }
}
