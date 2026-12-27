using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Economist.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class UseUnsignedIdsAndDocumentNumbers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SubdivisionTaskPerformanceRecipients_SubdivisionTaskPerform~",
                table: "SubdivisionTaskPerformanceRecipients");

            migrationBuilder.DropForeignKey(
                name: "FK_SubdivisionCharacteristicDocumentLines_SubdivisionCharacte~1",
                table: "SubdivisionCharacteristicDocumentLines");

            migrationBuilder.DropForeignKey(
                name: "FK_IncomeExpensesInputLines_IncomeExpensesInputs_InputId",
                table: "IncomeExpensesInputLines");

            migrationBuilder.DropForeignKey(
                name: "FK_ConditionallyFixedExpenseAllocations_ConditionallyFixedExpe~",
                table: "ConditionallyFixedExpenseAllocations");

            migrationBuilder.AlterColumn<decimal>(
                name: "DocumentId",
                table: "SubdivisionTaskPerformanceRecipients",
                type: "numeric(20,0)",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<decimal>(
                name: "Id",
                table: "SubdivisionTaskPerformanceDocuments",
                type: "numeric(20,0)",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<string>(
                name: "DocumentNumber",
                table: "SubdivisionTaskPerformanceDocuments",
                type: "character varying(12)",
                maxLength: 12,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "DocumentNumberYear",
                table: "SubdivisionTaskPerformanceDocuments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<decimal>(
                name: "Id",
                table: "SubdivisionCharacteristicDocuments",
                type: "numeric(20,0)",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<string>(
                name: "DocumentNumber",
                table: "SubdivisionCharacteristicDocuments",
                type: "character varying(12)",
                maxLength: 12,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "DocumentNumberYear",
                table: "SubdivisionCharacteristicDocuments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<decimal>(
                name: "DocumentId",
                table: "SubdivisionCharacteristicDocumentLines",
                type: "numeric(20,0)",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<decimal>(
                name: "Id",
                table: "IncomeExpensesInputs",
                type: "numeric(20,0)",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<string>(
                name: "DocumentNumber",
                table: "IncomeExpensesInputs",
                type: "character varying(12)",
                maxLength: 12,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "DocumentNumberYear",
                table: "IncomeExpensesInputs",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<decimal>(
                name: "InputId",
                table: "IncomeExpensesInputLines",
                type: "numeric(20,0)",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<decimal>(
                name: "LastValue",
                table: "DocumentIdSequences",
                type: "numeric(20,0)",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<decimal>(
                name: "Id",
                table: "ConditionallyFixedExpenseDocuments",
                type: "numeric(20,0)",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<string>(
                name: "DocumentNumber",
                table: "ConditionallyFixedExpenseDocuments",
                type: "character varying(12)",
                maxLength: 12,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "DocumentNumberYear",
                table: "ConditionallyFixedExpenseDocuments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<decimal>(
                name: "DocumentId",
                table: "ConditionallyFixedExpenseAllocations",
                type: "numeric(20,0)",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.CreateTable(
                name: "DocumentNumberRegistries",
                columns: table => new
                {
                    DocumentId = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                    DocumentType = table.Column<int>(type: "integer", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Prefix = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Number = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentNumberRegistries", x => x.DocumentId);
                });

            migrationBuilder.CreateTable(
                name: "DocumentNumberSequences",
                columns: table => new
                {
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Prefix = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    LastValue = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentNumberSequences", x => new { x.Year, x.Prefix });
                });

            migrationBuilder.Sql("""
                WITH numbered AS (
                    SELECT
                        "Id",
                        EXTRACT(YEAR FROM ("CreatedAt" AT TIME ZONE 'UTC'))::integer AS "Year",
                        CASE WHEN "TypeId" = 1 THEN 'ВД' ELSE 'ВР' END AS "Prefix",
                        ROW_NUMBER() OVER (
                            PARTITION BY EXTRACT(YEAR FROM ("CreatedAt" AT TIME ZONE 'UTC')),
                                CASE WHEN "TypeId" = 1 THEN 'ВД' ELSE 'ВР' END
                            ORDER BY "CreatedAt", "Id"
                        )::integer AS "Sequence"
                    FROM "IncomeExpensesInputs"
                ),
                updated AS (
                    UPDATE "IncomeExpensesInputs" AS document
                    SET "DocumentNumber" = numbered."Prefix" || LPAD(numbered."Sequence"::text, 6, '0'),
                        "DocumentNumberYear" = numbered."Year"
                    FROM numbered
                    WHERE document."Id" = numbered."Id"
                    RETURNING document."Id", document."DocumentNumber", document."DocumentNumberYear", document."CreatedAt"
                )
                INSERT INTO "DocumentNumberRegistries"
                    ("DocumentId", "DocumentType", "Year", "Prefix", "Sequence", "Number", "CreatedAt")
                SELECT
                    "Id",
                    1,
                    "DocumentNumberYear",
                    LEFT("DocumentNumber", 2),
                    SUBSTRING("DocumentNumber" FROM 3)::integer,
                    "DocumentNumber",
                    "CreatedAt"
                FROM updated;

                WITH numbered AS (
                    SELECT
                        "Id",
                        EXTRACT(YEAR FROM ("CreatedAt" AT TIME ZONE 'UTC'))::integer AS "Year",
                        'УП'::text AS "Prefix",
                        ROW_NUMBER() OVER (
                            PARTITION BY EXTRACT(YEAR FROM ("CreatedAt" AT TIME ZONE 'UTC'))
                            ORDER BY "CreatedAt", "Id"
                        )::integer AS "Sequence"
                    FROM "ConditionallyFixedExpenseDocuments"
                ),
                updated AS (
                    UPDATE "ConditionallyFixedExpenseDocuments" AS document
                    SET "DocumentNumber" = numbered."Prefix" || LPAD(numbered."Sequence"::text, 6, '0'),
                        "DocumentNumberYear" = numbered."Year"
                    FROM numbered
                    WHERE document."Id" = numbered."Id"
                    RETURNING document."Id", document."DocumentNumber", document."DocumentNumberYear", document."CreatedAt"
                )
                INSERT INTO "DocumentNumberRegistries"
                    ("DocumentId", "DocumentType", "Year", "Prefix", "Sequence", "Number", "CreatedAt")
                SELECT "Id", 2, "DocumentNumberYear", LEFT("DocumentNumber", 2),
                    SUBSTRING("DocumentNumber" FROM 3)::integer, "DocumentNumber", "CreatedAt"
                FROM updated;

                WITH numbered AS (
                    SELECT
                        "Id",
                        EXTRACT(YEAR FROM ("CreatedAt" AT TIME ZONE 'UTC'))::integer AS "Year",
                        'ХР'::text AS "Prefix",
                        ROW_NUMBER() OVER (
                            PARTITION BY EXTRACT(YEAR FROM ("CreatedAt" AT TIME ZONE 'UTC'))
                            ORDER BY "CreatedAt", "Id"
                        )::integer AS "Sequence"
                    FROM "SubdivisionCharacteristicDocuments"
                ),
                updated AS (
                    UPDATE "SubdivisionCharacteristicDocuments" AS document
                    SET "DocumentNumber" = numbered."Prefix" || LPAD(numbered."Sequence"::text, 6, '0'),
                        "DocumentNumberYear" = numbered."Year"
                    FROM numbered
                    WHERE document."Id" = numbered."Id"
                    RETURNING document."Id", document."DocumentNumber", document."DocumentNumberYear", document."CreatedAt"
                )
                INSERT INTO "DocumentNumberRegistries"
                    ("DocumentId", "DocumentType", "Year", "Prefix", "Sequence", "Number", "CreatedAt")
                SELECT "Id", 3, "DocumentNumberYear", LEFT("DocumentNumber", 2),
                    SUBSTRING("DocumentNumber" FROM 3)::integer, "DocumentNumber", "CreatedAt"
                FROM updated;

                WITH numbered AS (
                    SELECT
                        "Id",
                        EXTRACT(YEAR FROM ("CreatedAt" AT TIME ZONE 'UTC'))::integer AS "Year",
                        'ЗД'::text AS "Prefix",
                        ROW_NUMBER() OVER (
                            PARTITION BY EXTRACT(YEAR FROM ("CreatedAt" AT TIME ZONE 'UTC'))
                            ORDER BY "CreatedAt", "Id"
                        )::integer AS "Sequence"
                    FROM "SubdivisionTaskPerformanceDocuments"
                ),
                updated AS (
                    UPDATE "SubdivisionTaskPerformanceDocuments" AS document
                    SET "DocumentNumber" = numbered."Prefix" || LPAD(numbered."Sequence"::text, 6, '0'),
                        "DocumentNumberYear" = numbered."Year"
                    FROM numbered
                    WHERE document."Id" = numbered."Id"
                    RETURNING document."Id", document."DocumentNumber", document."DocumentNumberYear", document."CreatedAt"
                )
                INSERT INTO "DocumentNumberRegistries"
                    ("DocumentId", "DocumentType", "Year", "Prefix", "Sequence", "Number", "CreatedAt")
                SELECT "Id", 4, "DocumentNumberYear", LEFT("DocumentNumber", 2),
                    SUBSTRING("DocumentNumber" FROM 3)::integer, "DocumentNumber", "CreatedAt"
                FROM updated;

                INSERT INTO "DocumentNumberSequences" ("Year", "Prefix", "LastValue")
                SELECT "Year", "Prefix", MAX("Sequence")
                FROM "DocumentNumberRegistries"
                GROUP BY "Year", "Prefix";
                """);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentNumberRegistries_Year_Number",
                table: "DocumentNumberRegistries",
                columns: new[] { "Year", "Number" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ConditionallyFixedExpenseAllocations_ConditionallyFixedExpe~",
                table: "ConditionallyFixedExpenseAllocations",
                column: "DocumentId",
                principalTable: "ConditionallyFixedExpenseDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_IncomeExpensesInputLines_IncomeExpensesInputs_InputId",
                table: "IncomeExpensesInputLines",
                column: "InputId",
                principalTable: "IncomeExpensesInputs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SubdivisionCharacteristicDocumentLines_SubdivisionCharacte~1",
                table: "SubdivisionCharacteristicDocumentLines",
                column: "DocumentId",
                principalTable: "SubdivisionCharacteristicDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SubdivisionTaskPerformanceRecipients_SubdivisionTaskPerform~",
                table: "SubdivisionTaskPerformanceRecipients",
                column: "DocumentId",
                principalTable: "SubdivisionTaskPerformanceDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SubdivisionTaskPerformanceRecipients_SubdivisionTaskPerform~",
                table: "SubdivisionTaskPerformanceRecipients");

            migrationBuilder.DropForeignKey(
                name: "FK_SubdivisionCharacteristicDocumentLines_SubdivisionCharacte~1",
                table: "SubdivisionCharacteristicDocumentLines");

            migrationBuilder.DropForeignKey(
                name: "FK_IncomeExpensesInputLines_IncomeExpensesInputs_InputId",
                table: "IncomeExpensesInputLines");

            migrationBuilder.DropForeignKey(
                name: "FK_ConditionallyFixedExpenseAllocations_ConditionallyFixedExpe~",
                table: "ConditionallyFixedExpenseAllocations");

            migrationBuilder.DropTable(
                name: "DocumentNumberRegistries");

            migrationBuilder.DropTable(
                name: "DocumentNumberSequences");

            migrationBuilder.DropColumn(
                name: "DocumentNumber",
                table: "SubdivisionTaskPerformanceDocuments");

            migrationBuilder.DropColumn(
                name: "DocumentNumberYear",
                table: "SubdivisionTaskPerformanceDocuments");

            migrationBuilder.DropColumn(
                name: "DocumentNumber",
                table: "SubdivisionCharacteristicDocuments");

            migrationBuilder.DropColumn(
                name: "DocumentNumberYear",
                table: "SubdivisionCharacteristicDocuments");

            migrationBuilder.DropColumn(
                name: "DocumentNumber",
                table: "IncomeExpensesInputs");

            migrationBuilder.DropColumn(
                name: "DocumentNumberYear",
                table: "IncomeExpensesInputs");

            migrationBuilder.DropColumn(
                name: "DocumentNumber",
                table: "ConditionallyFixedExpenseDocuments");

            migrationBuilder.DropColumn(
                name: "DocumentNumberYear",
                table: "ConditionallyFixedExpenseDocuments");

            migrationBuilder.AlterColumn<long>(
                name: "DocumentId",
                table: "SubdivisionTaskPerformanceRecipients",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(20,0)");

            migrationBuilder.AlterColumn<long>(
                name: "Id",
                table: "SubdivisionTaskPerformanceDocuments",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(20,0)");

            migrationBuilder.AlterColumn<long>(
                name: "Id",
                table: "SubdivisionCharacteristicDocuments",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(20,0)");

            migrationBuilder.AlterColumn<long>(
                name: "DocumentId",
                table: "SubdivisionCharacteristicDocumentLines",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(20,0)");

            migrationBuilder.AlterColumn<long>(
                name: "Id",
                table: "IncomeExpensesInputs",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(20,0)");

            migrationBuilder.AlterColumn<long>(
                name: "InputId",
                table: "IncomeExpensesInputLines",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(20,0)");

            migrationBuilder.AlterColumn<long>(
                name: "LastValue",
                table: "DocumentIdSequences",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(20,0)");

            migrationBuilder.AlterColumn<long>(
                name: "Id",
                table: "ConditionallyFixedExpenseDocuments",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(20,0)");

            migrationBuilder.AlterColumn<long>(
                name: "DocumentId",
                table: "ConditionallyFixedExpenseAllocations",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(20,0)");

            migrationBuilder.AddForeignKey(
                name: "FK_ConditionallyFixedExpenseAllocations_ConditionallyFixedExpe~",
                table: "ConditionallyFixedExpenseAllocations",
                column: "DocumentId",
                principalTable: "ConditionallyFixedExpenseDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_IncomeExpensesInputLines_IncomeExpensesInputs_InputId",
                table: "IncomeExpensesInputLines",
                column: "InputId",
                principalTable: "IncomeExpensesInputs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SubdivisionCharacteristicDocumentLines_SubdivisionCharacte~1",
                table: "SubdivisionCharacteristicDocumentLines",
                column: "DocumentId",
                principalTable: "SubdivisionCharacteristicDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SubdivisionTaskPerformanceRecipients_SubdivisionTaskPerform~",
                table: "SubdivisionTaskPerformanceRecipients",
                column: "DocumentId",
                principalTable: "SubdivisionTaskPerformanceDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
