using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Economist.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class RemoveIncomeExpenseComments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Description",
                table: "IncomeExpensesRegisterEntries");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "IncomeExpensesInputs");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "IncomeExpensesInputLines");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "IncomeExpensesRegisterEntries",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "IncomeExpensesInputs",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "IncomeExpensesInputLines",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);
        }
    }
}
