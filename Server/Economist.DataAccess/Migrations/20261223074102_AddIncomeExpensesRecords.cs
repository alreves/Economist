using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Economist.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddIncomeExpensesRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IncomeExpensesRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IncomeExpensesRecords");
        }
    }
}
