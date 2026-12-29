using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ActualServiceQuantities.DataAccess.Migrations;

/// <inheritdoc />
public partial class _20261229103133_UseSourceRecipientMonthlyUniqueness : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_ActualServiceQuantityDocuments_SourceSubdivisionId_PeriodMo~",
            table: "ActualServiceQuantityDocuments");

        migrationBuilder.AddColumn<DateOnly>(
            name: "PeriodMonth",
            table: "ActualServiceQuantityLines",
            type: "date",
            nullable: false,
            defaultValue: new DateOnly(1, 1, 1));

        migrationBuilder.AddColumn<int>(
            name: "SourceSubdivisionId",
            table: "ActualServiceQuantityLines",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.Sql(
            """
            UPDATE "ActualServiceQuantityLines" AS line
            SET "SourceSubdivisionId" = document."SourceSubdivisionId",
                "PeriodMonth" = document."PeriodMonth"
            FROM "ActualServiceQuantityDocuments" AS document
            WHERE line."DocumentId" = document."Id";
            """);

        migrationBuilder.CreateIndex(
            name: "UX_ActualServiceQuantityLines_SourceMonthRecipient",
            table: "ActualServiceQuantityLines",
            columns: new[] { "SourceSubdivisionId", "PeriodMonth", "RecipientSubdivisionId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "UX_ActualServiceQuantityLines_SourceMonthRecipient",
            table: "ActualServiceQuantityLines");

        migrationBuilder.DropColumn(
            name: "PeriodMonth",
            table: "ActualServiceQuantityLines");

        migrationBuilder.DropColumn(
            name: "SourceSubdivisionId",
            table: "ActualServiceQuantityLines");

        migrationBuilder.CreateIndex(
            name: "IX_ActualServiceQuantityDocuments_SourceSubdivisionId_PeriodMo~",
            table: "ActualServiceQuantityDocuments",
            columns: new[] { "SourceSubdivisionId", "PeriodMonth", "ProvidedServiceId" },
            unique: true);
    }
}
