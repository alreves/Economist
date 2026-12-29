using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ExpenseDistributionRegister.DataAccess.Migrations;

/// <inheritdoc />
public partial class _20261229112643_InitialExpenseDistributionRegister : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ExpenseDistributionRegisterContributions",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                SourceDocumentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                SourceDocumentId = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                PeriodMonth = table.Column<DateOnly>(type: "date", nullable: false),
                SourceSubdivisionId = table.Column<int>(type: "integer", nullable: false),
                SourceSubdivisionName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                RecipientSubdivisionId = table.Column<int>(type: "integer", nullable: false),
                RecipientSubdivisionName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExpenseDistributionRegisterContributions", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ExpenseDistributionRegisterEntries",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                PeriodMonth = table.Column<DateOnly>(type: "date", nullable: false),
                SourceSubdivisionId = table.Column<int>(type: "integer", nullable: false),
                SourceSubdivisionName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                RecipientSubdivisionId = table.Column<int>(type: "integer", nullable: false),
                RecipientSubdivisionName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExpenseDistributionRegisterEntries", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ExpenseDistributionRegisterProjectionStates",
            columns: table => new
            {
                SourceDocumentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                SourceDocumentId = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                SourceDocumentNumber = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                LastVersion = table.Column<long>(type: "bigint", nullable: false),
                LastEventId = table.Column<Guid>(type: "uuid", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExpenseDistributionRegisterProjectionStates", x => new { x.SourceDocumentType, x.SourceDocumentId });
            });

        migrationBuilder.CreateIndex(
            name: "IX_ExpenseDistributionRegisterContributions_PeriodMonth_Source~",
            table: "ExpenseDistributionRegisterContributions",
            columns: new[] { "PeriodMonth", "SourceSubdivisionId", "RecipientSubdivisionId" });

        migrationBuilder.CreateIndex(
            name: "IX_ExpenseDistributionRegisterContributions_SourceDocumentType~",
            table: "ExpenseDistributionRegisterContributions",
            columns: new[] { "SourceDocumentType", "SourceDocumentId", "RecipientSubdivisionId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "UX_ExpenseDistributionRegisterEntries_PeriodSourceRecipient",
            table: "ExpenseDistributionRegisterEntries",
            columns: new[] { "PeriodMonth", "SourceSubdivisionId", "RecipientSubdivisionId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ExpenseDistributionRegisterContributions");

        migrationBuilder.DropTable(
            name: "ExpenseDistributionRegisterEntries");

        migrationBuilder.DropTable(
            name: "ExpenseDistributionRegisterProjectionStates");
    }
}
