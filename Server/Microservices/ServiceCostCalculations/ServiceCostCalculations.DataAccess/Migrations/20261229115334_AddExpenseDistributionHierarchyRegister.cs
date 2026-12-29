using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ServiceCostCalculations.DataAccess.Migrations;

/// <inheritdoc />
public partial class _20261229115334_AddExpenseDistributionHierarchyRegister : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ExpenseDistributionHierarchyRegisterEntries",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ServiceCostCalculationDocumentId = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                PeriodMonth = table.Column<DateOnly>(type: "date", nullable: false),
                ParentSubdivisionId = table.Column<int>(type: "integer", nullable: true),
                ParentSubdivisionName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                SubdivisionId = table.Column<int>(type: "integer", nullable: false),
                SubdivisionName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Level = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExpenseDistributionHierarchyRegisterEntries", x => x.Id);
                table.ForeignKey(
                    name: "FK_ExpenseDistributionHierarchyRegisterEntries_ServiceCostCalc~",
                    column: x => x.ServiceCostCalculationDocumentId,
                    principalTable: "ServiceCostCalculationDocuments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ExpenseDistributionHierarchyRegisterEntries_ServiceCostCal~1",
            table: "ExpenseDistributionHierarchyRegisterEntries",
            columns: new[] { "ServiceCostCalculationDocumentId", "ParentSubdivisionId", "SubdivisionId" });

        migrationBuilder.CreateIndex(
            name: "IX_ExpenseDistributionHierarchyRegisterEntries_ServiceCostCalc~",
            table: "ExpenseDistributionHierarchyRegisterEntries",
            column: "ServiceCostCalculationDocumentId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ExpenseDistributionHierarchyRegisterEntries");
    }
}
