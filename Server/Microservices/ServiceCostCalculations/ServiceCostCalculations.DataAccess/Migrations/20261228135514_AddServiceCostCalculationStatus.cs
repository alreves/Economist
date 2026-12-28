using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServiceCostCalculations.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceCostCalculationStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "ServiceCostCalculationDocuments",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ServiceCostCalculationDocuments_Status",
                table: "ServiceCostCalculationDocuments",
                sql: "\"Status\" BETWEEN 1 AND 3");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ServiceCostCalculationDocuments_Status",
                table: "ServiceCostCalculationDocuments");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "ServiceCostCalculationDocuments");
        }
    }
}
