using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ServiceCostCalculations.DataAccess.Migrations;

/// <inheritdoc />
public partial class _20261230103946_AddServiceCostCalculationExecutionStages : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ServiceCostCalculationExecutionStages",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ServiceCostCalculationDocumentId = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                CommandId = table.Column<Guid>(type: "uuid", nullable: false),
                StageCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                StageName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                Message = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                ErrorMessage = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                Attempts = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                FailureCount = table.Column<int>(type: "integer", nullable: false),
                StartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ErrorOccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                LastUpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ServiceCostCalculationExecutionStages", x => x.Id);
                table.ForeignKey(
                    name: "FK_ServiceCostCalculationExecutionStages_ServiceCostCalculationDocum~",
                    column: x => x.ServiceCostCalculationDocumentId,
                    principalTable: "ServiceCostCalculationDocuments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "UX_ServiceCostCalculationExecutionStages_DocumentCommandStage",
            table: "ServiceCostCalculationExecutionStages",
            columns: new[] { "ServiceCostCalculationDocumentId", "CommandId", "StageCode" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ServiceCostCalculationExecutionStages_DocumentStartedAt",
            table: "ServiceCostCalculationExecutionStages",
            columns: new[] { "ServiceCostCalculationDocumentId", "StartedAtUtc" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ServiceCostCalculationExecutionStages");
    }
}
