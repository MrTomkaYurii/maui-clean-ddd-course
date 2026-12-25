using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Library.Migrations;

/// <inheritdoc />
public partial class _20261224214827_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Author",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Author", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Books",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Title = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                Year = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Books", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Readers",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", nullable: false),
                Phone = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Readers", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AuthorBook",
            columns: table => new
            {
                AuthorsId = table.Column<int>(type: "INTEGER", nullable: false),
                BookId = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuthorBook", x => new { x.AuthorsId, x.BookId });
                table.ForeignKey(
                    name: "FK_AuthorBook_Author_AuthorsId",
                    column: x => x.AuthorsId,
                    principalTable: "Author",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_AuthorBook_Books_BookId",
                    column: x => x.BookId,
                    principalTable: "Books",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Loan",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                BookId = table.Column<int>(type: "INTEGER", nullable: false),
                ReturnedOn = table.Column<DateOnly>(type: "TEXT", nullable: true),
                ReaderId = table.Column<int>(type: "INTEGER", nullable: false),
                DueOn = table.Column<DateOnly>(type: "TEXT", nullable: false),
                TakenOn = table.Column<DateOnly>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Loan", x => x.Id);
                table.ForeignKey(
                    name: "FK_Loan_Books_BookId",
                    column: x => x.BookId,
                    principalTable: "Books",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Loan_Readers_ReaderId",
                    column: x => x.ReaderId,
                    principalTable: "Readers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AuthorBook_BookId",
            table: "AuthorBook",
            column: "BookId");

        migrationBuilder.CreateIndex(
            name: "IX_Loan_BookId",
            table: "Loan",
            column: "BookId");

        migrationBuilder.CreateIndex(
            name: "IX_Loan_ReaderId",
            table: "Loan",
            column: "ReaderId");

        migrationBuilder.CreateIndex(
            name: "IX_Readers_Phone",
            table: "Readers",
            column: "Phone",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AuthorBook");

        migrationBuilder.DropTable(
            name: "Loan");

        migrationBuilder.DropTable(
            name: "Author");

        migrationBuilder.DropTable(
            name: "Books");

        migrationBuilder.DropTable(
            name: "Readers");
    }
}
