using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace FixedExpenses.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class InitialFixedExpenses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConditionallyFixedExpenseDocuments",
                columns: table => new
                {
                    Id = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                    OperationDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DocumentNumber = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    DocumentNumberYear = table.Column<int>(type: "integer", nullable: false),
                    ArticleId = table.Column<int>(type: "integer", nullable: false),
                    ArticleName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CharacteristicId = table.Column<int>(type: "integer", nullable: false),
                    CharacteristicName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CharacteristicUnit = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    TotalAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConditionallyFixedExpenseDocuments", x => x.Id);
                    table.CheckConstraint("CK_ConditionallyFixedExpenseDocuments_TotalAmount", "\"TotalAmount\" > 0");
                });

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
                name: "OutboxMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Topic = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    MessageKey = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    MessageType = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Payload = table.Column<string>(type: "jsonb", nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    LastError = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutboxMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ConditionallyFixedExpenseAllocations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DocumentId = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                    SubdivisionId = table.Column<int>(type: "integer", nullable: false),
                    SubdivisionName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CharacteristicValue = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConditionallyFixedExpenseAllocations", x => x.Id);
                    table.CheckConstraint("CK_ConditionallyFixedExpenseAllocations_Amount", "\"Amount\" > 0");
                    table.CheckConstraint("CK_ConditionallyFixedExpenseAllocations_CharacteristicValue", "\"CharacteristicValue\" > 0");
                    table.ForeignKey(
                        name: "FK_ConditionallyFixedExpenseAllocations_ConditionallyFixedExpe~",
                        column: x => x.DocumentId,
                        principalTable: "ConditionallyFixedExpenseDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConditionallyFixedExpenseAllocations_DocumentId",
                table: "ConditionallyFixedExpenseAllocations",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_ConditionallyFixedExpenseAllocations_DocumentId_Subdivision~",
                table: "ConditionallyFixedExpenseAllocations",
                columns: new[] { "DocumentId", "SubdivisionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConditionallyFixedExpenseAllocations_SubdivisionId",
                table: "ConditionallyFixedExpenseAllocations",
                column: "SubdivisionId");

            migrationBuilder.CreateIndex(
                name: "IX_ConditionallyFixedExpenseDocuments_ArticleId",
                table: "ConditionallyFixedExpenseDocuments",
                column: "ArticleId");

            migrationBuilder.CreateIndex(
                name: "IX_ConditionallyFixedExpenseDocuments_CharacteristicId",
                table: "ConditionallyFixedExpenseDocuments",
                column: "CharacteristicId");

            migrationBuilder.CreateIndex(
                name: "IX_ConditionallyFixedExpenseDocuments_OperationDate",
                table: "ConditionallyFixedExpenseDocuments",
                column: "OperationDate");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentNumberRegistries_Year_Number",
                table: "DocumentNumberRegistries",
                columns: new[] { "Year", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_ProcessedAt_OccurredAt",
                table: "OutboxMessages",
                columns: new[] { "ProcessedAt", "OccurredAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConditionallyFixedExpenseAllocations");

            migrationBuilder.DropTable(
                name: "DocumentIdSequences");

            migrationBuilder.DropTable(
                name: "DocumentNumberRegistries");

            migrationBuilder.DropTable(
                name: "DocumentNumberSequences");

            migrationBuilder.DropTable(
                name: "OutboxMessages");

            migrationBuilder.DropTable(
                name: "ConditionallyFixedExpenseDocuments");
        }
    }
}
