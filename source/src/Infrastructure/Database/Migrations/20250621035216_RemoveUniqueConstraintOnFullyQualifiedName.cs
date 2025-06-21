using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class RemoveUniqueConstraintOnFullyQualifiedName : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_symbol_indexes_fully_qualified_name",
            schema: "public",
            table: "symbol_indexes");

        migrationBuilder.CreateIndex(
            name: "ix_symbol_indexes_fully_qualified_name",
            schema: "public",
            table: "symbol_indexes",
            column: "fully_qualified_name");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_symbol_indexes_fully_qualified_name",
            schema: "public",
            table: "symbol_indexes");

        migrationBuilder.CreateIndex(
            name: "ix_symbol_indexes_fully_qualified_name",
            schema: "public",
            table: "symbol_indexes",
            column: "fully_qualified_name",
            unique: true);
    }
}