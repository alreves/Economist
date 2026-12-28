using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Economist.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class DecoupleIncomeExpensesItems : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ArticleName",
                table: "IncomeExpensesInputLines",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                UPDATE "IncomeExpensesInputLines" AS line
                SET "ArticleName" = article."Name"
                FROM "IncomeExpensesItems" AS article
                WHERE line."ArticleId" = article."Id";
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_IncomeExpensesInputLines_IncomeExpensesItems_ArticleId",
                table: "IncomeExpensesInputLines");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ArticleName",
                table: "IncomeExpensesInputLines");

            migrationBuilder.AddForeignKey(
                name: "FK_IncomeExpensesInputLines_IncomeExpensesItems_ArticleId",
                table: "IncomeExpensesInputLines",
                column: "ArticleId",
                principalTable: "IncomeExpensesItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
