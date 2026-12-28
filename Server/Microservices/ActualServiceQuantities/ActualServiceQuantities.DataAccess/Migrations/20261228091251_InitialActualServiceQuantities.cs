using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ActualServiceQuantities.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class InitialActualServiceQuantities : Migration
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
                name: "ProvidedServices",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    IsFolder = table.Column<bool>(type: "boolean", nullable: false),
                    ParentId = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProvidedServices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProvidedServices_ProvidedServices_ParentId",
                        column: x => x.ParentId,
                        principalTable: "ProvidedServices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ActualServiceQuantityDocuments",
                columns: table => new
                {
                    Id = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                    PeriodMonth = table.Column<DateOnly>(type: "date", nullable: false),
                    SourceSubdivisionId = table.Column<int>(type: "integer", nullable: false),
                    SourceSubdivisionName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ProvidedServiceId = table.Column<int>(type: "integer", nullable: false),
                    ProvidedServiceName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    DocumentNumber = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    DocumentNumberYear = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActualServiceQuantityDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ActualServiceQuantityDocuments_ProvidedServices_ProvidedSer~",
                        column: x => x.ProvidedServiceId,
                        principalTable: "ProvidedServices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ActualServiceQuantityLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DocumentId = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                    RecipientSubdivisionId = table.Column<int>(type: "integer", nullable: false),
                    RecipientSubdivisionName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActualServiceQuantityLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ActualServiceQuantityLines_ActualServiceQuantityDocuments_D~",
                        column: x => x.DocumentId,
                        principalTable: "ActualServiceQuantityDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActualServiceQuantityDocuments_PeriodMonth",
                table: "ActualServiceQuantityDocuments",
                column: "PeriodMonth");

            migrationBuilder.CreateIndex(
                name: "IX_ActualServiceQuantityDocuments_ProvidedServiceId",
                table: "ActualServiceQuantityDocuments",
                column: "ProvidedServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_ActualServiceQuantityDocuments_SourceSubdivisionId",
                table: "ActualServiceQuantityDocuments",
                column: "SourceSubdivisionId");

            migrationBuilder.CreateIndex(
                name: "IX_ActualServiceQuantityDocuments_SourceSubdivisionId_PeriodMo~",
                table: "ActualServiceQuantityDocuments",
                columns: new[] { "SourceSubdivisionId", "PeriodMonth", "ProvidedServiceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ActualServiceQuantityLines_DocumentId",
                table: "ActualServiceQuantityLines",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_ActualServiceQuantityLines_DocumentId_RecipientSubdivisionId",
                table: "ActualServiceQuantityLines",
                columns: new[] { "DocumentId", "RecipientSubdivisionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ActualServiceQuantityLines_RecipientSubdivisionId",
                table: "ActualServiceQuantityLines",
                column: "RecipientSubdivisionId");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentNumberRegistries_Year_Number",
                table: "DocumentNumberRegistries",
                columns: new[] { "Year", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProvidedServices_ParentId",
                table: "ProvidedServices",
                column: "ParentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActualServiceQuantityLines");

            migrationBuilder.DropTable(
                name: "DocumentIdSequences");

            migrationBuilder.DropTable(
                name: "DocumentNumberRegistries");

            migrationBuilder.DropTable(
                name: "DocumentNumberSequences");

            migrationBuilder.DropTable(
                name: "ActualServiceQuantityDocuments");

            migrationBuilder.DropTable(
                name: "ProvidedServices");
        }
    }
}
