using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Economist.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddSubdivisionTaskPerformanceDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SubdivisionTaskPerformanceDocuments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ExecutorSubdivisionId = table.Column<int>(type: "integer", nullable: false),
                    PeriodMonth = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubdivisionTaskPerformanceDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SubdivisionTaskPerformanceDocuments_Subdivisions_ExecutorSu~",
                        column: x => x.ExecutorSubdivisionId,
                        principalTable: "Subdivisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SubdivisionTaskPerformanceRecipients",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DocumentId = table.Column<int>(type: "integer", nullable: false),
                    SubdivisionId = table.Column<int>(type: "integer", nullable: false)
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
                    table.ForeignKey(
                        name: "FK_SubdivisionTaskPerformanceRecipients_Subdivisions_Subdivisi~",
                        column: x => x.SubdivisionId,
                        principalTable: "Subdivisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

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
                name: "SubdivisionTaskPerformanceRecipients");

            migrationBuilder.DropTable(
                name: "SubdivisionTaskPerformanceDocuments");
        }
    }
}
