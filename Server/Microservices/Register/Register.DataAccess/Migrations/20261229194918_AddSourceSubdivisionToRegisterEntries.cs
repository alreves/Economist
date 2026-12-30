using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Register.DataAccess.Migrations;

/// <inheritdoc />
public partial class _20261229194918_AddSourceSubdivisionToRegisterEntries : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "SourceSubdivisionId",
            table: "RegisterEntries",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SourceSubdivisionName",
            table: "RegisterEntries",
            type: "character varying(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.Sql("""
            UPDATE "RegisterEntries"
            SET "SourceSubdivisionId" = "SubdivisionId",
                "SourceSubdivisionName" = "SubdivisionName";
            """);

        migrationBuilder.AlterColumn<int>(
            name: "SourceSubdivisionId",
            table: "RegisterEntries",
            type: "integer",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "integer",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "SourceSubdivisionName",
            table: "RegisterEntries",
            type: "character varying(200)",
            maxLength: 200,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(200)",
            oldMaxLength: 200,
            oldNullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_RegisterEntries_SourceSubdivisionId_OperationDate",
            table: "RegisterEntries",
            columns: new[] { "SourceSubdivisionId", "OperationDate" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_RegisterEntries_SourceSubdivisionId_OperationDate",
            table: "RegisterEntries");

        migrationBuilder.DropColumn(
            name: "SourceSubdivisionId",
            table: "RegisterEntries");

        migrationBuilder.DropColumn(
            name: "SourceSubdivisionName",
            table: "RegisterEntries");
    }
}
