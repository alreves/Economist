using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TaskPerformance.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class InitialTaskPerformance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DocumentIdSequences",
                columns: table => new
                {
                    DocumentType = table.Column<int>(type: "integer", nullable: false),
                    LastValue = table.Column<decimal>(type: "numeric(20,0)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentIdSequences", x => x.DocumentType);
                });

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

            migrationBuilder.CreateTable(
                name: "SubdivisionTaskPerformanceDocuments",
                columns: table => new
                {
                    Id = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                    ExecutorSubdivisionId = table.Column<int>(type: "integer", nullable: false),
                    ExecutorSubdivisionName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PeriodMonth = table.Column<DateOnly>(type: "date", nullable: false),
                    DocumentNumber = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    DocumentNumberYear = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubdivisionTaskPerformanceDocuments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SubdivisionTaskPerformanceRecipients",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DocumentId = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                    SubdivisionId = table.Column<int>(type: "integer", nullable: false),
                    SubdivisionName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubdivisionTaskPerformanceRecipients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SubdivisionTaskPerformanceRecipients_SubdivisionTaskPerform~",
                        column: x => x.DocumentId,
                        principalTable: "SubdivisionTaskPerformanceDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DocumentNumberRegistries_Year_Number",
                table: "DocumentNumberRegistries",
                columns: new[] { "Year", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubdivisionTaskPerformanceDocuments_ExecutorSubdivisionId",
                table: "SubdivisionTaskPerformanceDocuments",
                column: "ExecutorSubdivisionId");

            migrationBuilder.CreateIndex(
                name: "IX_SubdivisionTaskPerformanceDocuments_ExecutorSubdivisionId_P~",
                table: "SubdivisionTaskPerformanceDocuments",
                columns: new[] { "ExecutorSubdivisionId", "PeriodMonth" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubdivisionTaskPerformanceDocuments_PeriodMonth",
                table: "SubdivisionTaskPerformanceDocuments",
                column: "PeriodMonth");

            migrationBuilder.CreateIndex(
                name: "IX_SubdivisionTaskPerformanceRecipients_DocumentId",
                table: "SubdivisionTaskPerformanceRecipients",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_SubdivisionTaskPerformanceRecipients_DocumentId_Subdivision~",
                table: "SubdivisionTaskPerformanceRecipients",
                columns: new[] { "DocumentId", "SubdivisionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubdivisionTaskPerformanceRecipients_SubdivisionId",
                table: "SubdivisionTaskPerformanceRecipients",
                column: "SubdivisionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DocumentIdSequences");

            migrationBuilder.DropTable(
                name: "DocumentNumberRegistries");

            migrationBuilder.DropTable(
                name: "DocumentNumberSequences");

            migrationBuilder.DropTable(
                name: "SubdivisionTaskPerformanceRecipients");

            migrationBuilder.DropTable(
                name: "SubdivisionTaskPerformanceDocuments");
        }
    }
}
