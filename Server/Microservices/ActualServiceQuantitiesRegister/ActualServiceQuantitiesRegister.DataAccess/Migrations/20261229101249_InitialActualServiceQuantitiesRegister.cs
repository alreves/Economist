using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ActualServiceQuantitiesRegister.DataAccess.Migrations;

/// <inheritdoc />
public partial class _20261229101249_InitialActualServiceQuantitiesRegister : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ActualServiceQuantityRegisterEntries",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                SourceDocumentId = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                SourceDocumentNumber = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                PeriodMonth = table.Column<DateOnly>(type: "date", nullable: false),
                SourceSubdivisionId = table.Column<int>(type: "integer", nullable: false),
                SourceSubdivisionName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                ProvidedServiceId = table.Column<int>(type: "integer", nullable: false),
                ProvidedServiceName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                RecipientSubdivisionId = table.Column<int>(type: "integer", nullable: false),
                RecipientSubdivisionName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ActualServiceQuantityRegisterEntries", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ActualServiceQuantityRegisterProjectionStates",
            columns: table => new
            {
                SourceDocumentId = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                SourceDocumentNumber = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                LastVersion = table.Column<long>(type: "bigint", nullable: false),
                LastEventId = table.Column<Guid>(type: "uuid", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ActualServiceQuantityRegisterProjectionStates", x => x.SourceDocumentId);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ActualServiceQuantityRegisterEntries_PeriodMonth",
            table: "ActualServiceQuantityRegisterEntries",
            column: "PeriodMonth");

        migrationBuilder.CreateIndex(
            name: "IX_ActualServiceQuantityRegisterEntries_RecipientSubdivisionId~",
            table: "ActualServiceQuantityRegisterEntries",
            columns: new[] { "RecipientSubdivisionId", "PeriodMonth" });

        migrationBuilder.CreateIndex(
            name: "IX_ActualServiceQuantityRegisterEntries_SourceDocumentId",
            table: "ActualServiceQuantityRegisterEntries",
            column: "SourceDocumentId");

        migrationBuilder.CreateIndex(
            name: "IX_ActualServiceQuantityRegisterEntries_SourceDocumentId_Recip~",
            table: "ActualServiceQuantityRegisterEntries",
            columns: new[] { "SourceDocumentId", "RecipientSubdivisionId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ActualServiceQuantityRegisterEntries_SourceSubdivisionId_Pe~",
            table: "ActualServiceQuantityRegisterEntries",
            columns: new[] { "SourceSubdivisionId", "PeriodMonth" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ActualServiceQuantityRegisterEntries");

        migrationBuilder.DropTable(
            name: "ActualServiceQuantityRegisterProjectionStates");
    }
}
