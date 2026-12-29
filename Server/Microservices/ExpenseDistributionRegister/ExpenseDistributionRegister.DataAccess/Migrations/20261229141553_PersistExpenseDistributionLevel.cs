using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExpenseDistributionRegister.DataAccess.Migrations;

/// <inheritdoc />
public partial class _20261229141553_PersistExpenseDistributionLevel : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Level",
            table: "ExpenseDistributionRegisterEntries",
            type: "integer",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Level",
            table: "ExpenseDistributionRegisterEntries");
    }
}
