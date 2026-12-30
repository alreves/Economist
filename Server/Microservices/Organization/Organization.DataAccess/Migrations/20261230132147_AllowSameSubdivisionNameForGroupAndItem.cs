using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Organization.DataAccess.Migrations;

/// <inheritdoc />
public partial class _20261230132147_AllowSameSubdivisionNameForGroupAndItem : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Subdivisions_Name",
            table: "Subdivisions");

        migrationBuilder.CreateIndex(
            name: "IX_Subdivisions_Name_IsFolder",
            table: "Subdivisions",
            columns: new[] { "Name", "IsFolder" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Subdivisions_Name_IsFolder",
            table: "Subdivisions");

        migrationBuilder.CreateIndex(
            name: "IX_Subdivisions_Name",
            table: "Subdivisions",
            column: "Name",
            unique: true);
    }
}
