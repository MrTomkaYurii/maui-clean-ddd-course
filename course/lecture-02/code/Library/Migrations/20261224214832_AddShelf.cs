using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Library.Migrations;

/// <inheritdoc />
public partial class _20261224214832_AddShelf : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Shelf",
            table: "Books",
            type: "TEXT",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Shelf",
            table: "Books");
    }
}
