using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Register.DataAccess.Migrations;

/// <inheritdoc />
public partial class _20261229092338_AddIncomeExpenseKindToRegisterEntries : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "IncomeExpenseKindId",
            table: "RegisterEntries",
            type: "integer",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.AddCheckConstraint(
            name: "CK_RegisterEntries_IncomeExpenseKindId",
            table: "RegisterEntries",
            sql: "\"IncomeExpenseKindId\" IN (1, 2)");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_RegisterEntries_IncomeExpenseKindId",
            table: "RegisterEntries");

        migrationBuilder.DropColumn(
            name: "IncomeExpenseKindId",
            table: "RegisterEntries");
    }
}
