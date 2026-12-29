using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ServiceCostCalculations.DataAccess.Migrations;

/// <inheritdoc />
public partial class _20261228213413_RemoveServiceCostCalculationLines : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ServiceCostCalculationLines");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ServiceCostCalculationLines",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                DocumentId = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                ProvidedServiceId = table.Column<int>(type: "integer", nullable: false),
                ProvidedServiceName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Quantity = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                RecipientSubdivisionId = table.Column<int>(type: "integer", nullable: false),
                RecipientSubdivisionName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                SourceSubdivisionId = table.Column<int>(type: "integer", nullable: false),
                SourceSubdivisionName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ServiceCostCalculationLines", x => x.Id);
                table.ForeignKey(
                    name: "FK_ServiceCostCalculationLines_ServiceCostCalculationDocuments~",
                    column: x => x.DocumentId,
                    principalTable: "ServiceCostCalculationDocuments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ServiceCostCalculationLines_DocumentId",
            table: "ServiceCostCalculationLines",
            column: "DocumentId");

        migrationBuilder.CreateIndex(
            name: "IX_ServiceCostCalculationLines_DocumentId_SourceSubdivisionId_~",
            table: "ServiceCostCalculationLines",
            columns: new[] { "DocumentId", "SourceSubdivisionId", "ProvidedServiceId", "RecipientSubdivisionId" },
            unique: true);
    }
}
