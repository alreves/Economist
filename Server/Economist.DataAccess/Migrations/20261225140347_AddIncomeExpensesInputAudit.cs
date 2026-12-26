using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Economist.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddIncomeExpensesInputAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                table: "IncomeExpensesInputs",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedBy",
                table: "IncomeExpensesInputs",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "IncomeExpensesInputs");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "IncomeExpensesInputs");
        }
    }
}
