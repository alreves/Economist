using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Economist.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class SeparateIncomeExpensesInputAndRegister : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IncomeExpensesInputs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SubdivisionId = table.Column<int>(type: "integer", nullable: false),
                    OperationDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IncomeExpensesInputs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IncomeExpensesInputs_Subdivisions_SubdivisionId",
                        column: x => x.SubdivisionId,
                        principalTable: "Subdivisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IncomeExpensesInputLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    InputId = table.Column<int>(type: "integer", nullable: false),
                    ArticleId = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IncomeExpensesInputLines", x => x.Id);
                    table.CheckConstraint("CK_IncomeExpensesInputLines_Amount", "\"Amount\" > 0");
                    table.ForeignKey(
                        name: "FK_IncomeExpensesInputLines_IncomeExpensesInputs_InputId",
                        column: x => x.InputId,
                        principalTable: "IncomeExpensesInputs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_IncomeExpensesInputLines_IncomeExpensesItems_ArticleId",
                        column: x => x.ArticleId,
                        principalTable: "IncomeExpensesItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IncomeExpensesRegisterEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    InputLineId = table.Column<int>(type: "integer", nullable: false),
                    SubdivisionId = table.Column<int>(type: "integer", nullable: false),
                    ArticleId = table.Column<int>(type: "integer", nullable: false),
                    TypeId = table.Column<int>(type: "integer", nullable: false),
                    OperationDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IncomeExpensesRegisterEntries", x => x.Id);
                    table.CheckConstraint("CK_IncomeExpensesRegisterEntries_Amount", "\"Amount\" > 0");
                    table.ForeignKey(
                        name: "FK_IncomeExpensesRegisterEntries_IncomeExpensesInputLines_Inpu~",
                        column: x => x.InputLineId,
                        principalTable: "IncomeExpensesInputLines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IncomeExpensesRegisterEntries_IncomeExpensesItems_ArticleId",
                        column: x => x.ArticleId,
                        principalTable: "IncomeExpensesItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IncomeExpensesRegisterEntries_Subdivisions_SubdivisionId",
                        column: x => x.SubdivisionId,
                        principalTable: "Subdivisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IncomeExpensesInputLines_ArticleId",
                table: "IncomeExpensesInputLines",
                column: "ArticleId");

            migrationBuilder.CreateIndex(
                name: "IX_IncomeExpensesInputLines_InputId",
                table: "IncomeExpensesInputLines",
                column: "InputId");

            migrationBuilder.CreateIndex(
                name: "IX_IncomeExpensesInputs_OperationDate",
                table: "IncomeExpensesInputs",
                column: "OperationDate");

            migrationBuilder.CreateIndex(
                name: "IX_IncomeExpensesInputs_SubdivisionId_OperationDate",
                table: "IncomeExpensesInputs",
                columns: new[] { "SubdivisionId", "OperationDate" });

            migrationBuilder.CreateIndex(
                name: "IX_IncomeExpensesRegisterEntries_ArticleId_OperationDate",
                table: "IncomeExpensesRegisterEntries",
                columns: new[] { "ArticleId", "OperationDate" });

            migrationBuilder.CreateIndex(
                name: "IX_IncomeExpensesRegisterEntries_InputLineId",
                table: "IncomeExpensesRegisterEntries",
                column: "InputLineId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IncomeExpensesRegisterEntries_OperationDate",
                table: "IncomeExpensesRegisterEntries",
                column: "OperationDate");

            migrationBuilder.CreateIndex(
                name: "IX_IncomeExpensesRegisterEntries_SubdivisionId_OperationDate",
                table: "IncomeExpensesRegisterEntries",
                columns: new[] { "SubdivisionId", "OperationDate" });

            migrationBuilder.Sql("""
                DO $migration$
                DECLARE
                    record_row record;
                    input_id integer;
                    line_id integer;
                BEGIN
                    FOR record_row IN
                        SELECT * FROM "IncomeExpensesRecords" ORDER BY "Id"
                    LOOP
                        INSERT INTO "IncomeExpensesInputs"
                            ("SubdivisionId", "OperationDate", "Description", "CreatedAt", "UpdatedAt")
                        VALUES
                            (record_row."SubdivisionId", record_row."OperationDate", NULL, record_row."CreatedAt", record_row."UpdatedAt")
                        RETURNING "Id" INTO input_id;

                        INSERT INTO "IncomeExpensesInputLines"
                            ("InputId", "ArticleId", "Amount", "Description")
                        VALUES
                            (input_id, record_row."ArticleId", record_row."Amount", record_row."Description")
                        RETURNING "Id" INTO line_id;

                        INSERT INTO "IncomeExpensesRegisterEntries"
                            ("InputLineId", "SubdivisionId", "ArticleId", "TypeId", "OperationDate", "Amount", "Description", "CreatedAt", "UpdatedAt")
                        VALUES
                            (line_id, record_row."SubdivisionId", record_row."ArticleId", record_row."TypeId", record_row."OperationDate", record_row."Amount", record_row."Description", record_row."CreatedAt", record_row."UpdatedAt");
                    END LOOP;
                END $migration$;
                """);

            migrationBuilder.DropTable(
                name: "IncomeExpensesRecords");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IncomeExpensesRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ArticleId = table.Column<int>(type: "integer", nullable: false),
                    SubdivisionId = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    OperationDate = table.Column<DateOnly>(type: "date", nullable: false),
                    TypeId = table.Column<int>(type: "integer", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IncomeExpensesRecords", x => x.Id);
                    table.CheckConstraint("CK_IncomeExpensesRecords_Amount", "\"Amount\" > 0");
                    table.ForeignKey(
                        name: "FK_IncomeExpensesRecords_IncomeExpensesItems_ArticleId",
                        column: x => x.ArticleId,
                        principalTable: "IncomeExpensesItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IncomeExpensesRecords_Subdivisions_SubdivisionId",
                        column: x => x.SubdivisionId,
                        principalTable: "Subdivisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IncomeExpensesRecords_ArticleId_OperationDate",
                table: "IncomeExpensesRecords",
                columns: new[] { "ArticleId", "OperationDate" });

            migrationBuilder.CreateIndex(
                name: "IX_IncomeExpensesRecords_OperationDate",
                table: "IncomeExpensesRecords",
                column: "OperationDate");

            migrationBuilder.CreateIndex(
                name: "IX_IncomeExpensesRecords_SubdivisionId_OperationDate",
                table: "IncomeExpensesRecords",
                columns: new[] { "SubdivisionId", "OperationDate" });

            migrationBuilder.Sql("""
                INSERT INTO "IncomeExpensesRecords"
                    ("SubdivisionId", "ArticleId", "Amount", "CreatedAt", "Description", "OperationDate", "TypeId", "UpdatedAt")
                SELECT
                    "SubdivisionId", "ArticleId", "Amount", "CreatedAt", "Description", "OperationDate", "TypeId", "UpdatedAt"
                FROM "IncomeExpensesRegisterEntries"
                ORDER BY "Id";
                """);

            migrationBuilder.DropTable(
                name: "IncomeExpensesRegisterEntries");

            migrationBuilder.DropTable(
                name: "IncomeExpensesInputLines");

            migrationBuilder.DropTable(
                name: "IncomeExpensesInputs");
        }
    }
}
