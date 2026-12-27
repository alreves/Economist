using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Register.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class InitialRegister : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RegisterEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SourceDocumentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SourceDocumentId = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                    SourceDocumentNumber = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    SubdivisionId = table.Column<int>(type: "integer", nullable: false),
                    SubdivisionName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ArticleId = table.Column<int>(type: "integer", nullable: false),
                    ArticleName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TypeId = table.Column<int>(type: "integer", nullable: false),
                    OperationDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegisterEntries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RegisterProjectionStates",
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
                    table.PrimaryKey("PK_RegisterProjectionStates", x => new { x.SourceDocumentType, x.SourceDocumentId });
                });

            migrationBuilder.CreateIndex(
                name: "IX_RegisterEntries_OperationDate",
                table: "RegisterEntries",
                column: "OperationDate");

            migrationBuilder.CreateIndex(
                name: "IX_RegisterEntries_SourceDocumentType_SourceDocumentId_Operati~",
                table: "RegisterEntries",
                columns: new[] { "SourceDocumentType", "SourceDocumentId", "OperationDate" });

            migrationBuilder.CreateIndex(
                name: "IX_RegisterEntries_SubdivisionId_OperationDate",
                table: "RegisterEntries",
                columns: new[] { "SubdivisionId", "OperationDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RegisterEntries");

            migrationBuilder.DropTable(
                name: "RegisterProjectionStates");
        }
    }
}
