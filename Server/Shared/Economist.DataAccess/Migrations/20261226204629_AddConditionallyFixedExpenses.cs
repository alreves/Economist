using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Economist.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddConditionallyFixedExpenses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "InputLineId",
                table: "IncomeExpensesRegisterEntries",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<int>(
                name: "ConditionallyFixedExpenseAllocationId",
                table: "IncomeExpensesRegisterEntries",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ConditionallyFixedExpenseDocuments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OperationDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ArticleId = table.Column<int>(type: "integer", nullable: false),
                    CharacteristicId = table.Column<int>(type: "integer", nullable: false),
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
                    table.ForeignKey(
                        name: "FK_ConditionallyFixedExpenseDocuments_IncomeExpensesItems_Arti~",
                        column: x => x.ArticleId,
                        principalTable: "IncomeExpensesItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ConditionallyFixedExpenseDocuments_SubdivisionCharacteristi~",
                        column: x => x.CharacteristicId,
                        principalTable: "SubdivisionCharacteristics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ConditionallyFixedExpenseAllocations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DocumentId = table.Column<int>(type: "integer", nullable: false),
                    SubdivisionId = table.Column<int>(type: "integer", nullable: false),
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
                    table.ForeignKey(
                        name: "FK_ConditionallyFixedExpenseAllocations_Subdivisions_Subdivisi~",
                        column: x => x.SubdivisionId,
                        principalTable: "Subdivisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IncomeExpensesRegisterEntries_ConditionallyFixedExpenseAllo~",
                table: "IncomeExpensesRegisterEntries",
                column: "ConditionallyFixedExpenseAllocationId",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_IncomeExpensesRegisterEntries_Source",
                table: "IncomeExpensesRegisterEntries",
                sql: "(\"InputLineId\" IS NOT NULL) <> (\"ConditionallyFixedExpenseAllocationId\" IS NOT NULL)");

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

            migrationBuilder.AddForeignKey(
                name: "FK_IncomeExpensesRegisterEntries_ConditionallyFixedExpenseAllo~",
                table: "IncomeExpensesRegisterEntries",
                column: "ConditionallyFixedExpenseAllocationId",
                principalTable: "ConditionallyFixedExpenseAllocations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_IncomeExpensesRegisterEntries_ConditionallyFixedExpenseAllo~",
                table: "IncomeExpensesRegisterEntries");

            migrationBuilder.Sql("""
                DELETE FROM "IncomeExpensesRegisterEntries"
                WHERE "InputLineId" IS NULL;
                """);

            migrationBuilder.DropTable(
                name: "ConditionallyFixedExpenseAllocations");

            migrationBuilder.DropTable(
                name: "ConditionallyFixedExpenseDocuments");

            migrationBuilder.DropIndex(
                name: "IX_IncomeExpensesRegisterEntries_ConditionallyFixedExpenseAllo~",
                table: "IncomeExpensesRegisterEntries");

            migrationBuilder.DropCheckConstraint(
                name: "CK_IncomeExpensesRegisterEntries_Source",
                table: "IncomeExpensesRegisterEntries");

            migrationBuilder.DropColumn(
                name: "ConditionallyFixedExpenseAllocationId",
                table: "IncomeExpensesRegisterEntries");

            migrationBuilder.AlterColumn<int>(
                name: "InputLineId",
                table: "IncomeExpensesRegisterEntries",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);
        }
    }
}
