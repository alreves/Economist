using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Economist.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddRegisterDocumentType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_IncomeExpensesRegisterEntries_Source",
                table: "IncomeExpensesRegisterEntries");

            migrationBuilder.AddColumn<int>(
                name: "DocumentType",
                table: "IncomeExpensesRegisterEntries",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql("""
                UPDATE "IncomeExpensesRegisterEntries"
                SET "DocumentType" = CASE
                    WHEN "ConditionallyFixedExpenseAllocationId" IS NOT NULL THEN 2
                    ELSE 1
                END;
                """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_IncomeExpensesRegisterEntries_Source",
                table: "IncomeExpensesRegisterEntries",
                sql: "(\"DocumentType\" = 1 AND \"InputLineId\" IS NOT NULL AND \"ConditionallyFixedExpenseAllocationId\" IS NULL) OR (\"DocumentType\" = 2 AND \"InputLineId\" IS NULL AND \"ConditionallyFixedExpenseAllocationId\" IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_IncomeExpensesRegisterEntries_Source",
                table: "IncomeExpensesRegisterEntries");

            migrationBuilder.DropColumn(
                name: "DocumentType",
                table: "IncomeExpensesRegisterEntries");

            migrationBuilder.AddCheckConstraint(
                name: "CK_IncomeExpensesRegisterEntries_Source",
                table: "IncomeExpensesRegisterEntries",
                sql: "(\"InputLineId\" IS NOT NULL) <> (\"ConditionallyFixedExpenseAllocationId\" IS NOT NULL)");
        }
    }
}
