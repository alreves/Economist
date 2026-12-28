using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Economist.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class DecoupleOrganizations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ConditionallyFixedExpenseAllocations_Subdivisions_Subdivisi~",
                table: "ConditionallyFixedExpenseAllocations");

            migrationBuilder.DropForeignKey(
                name: "FK_ConditionallyFixedExpenseDocuments_SubdivisionCharacteristi~",
                table: "ConditionallyFixedExpenseDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_IncomeExpensesInputs_Subdivisions_SubdivisionId",
                table: "IncomeExpensesInputs");

            migrationBuilder.DropForeignKey(
                name: "FK_IncomeExpensesRegisterEntries_Subdivisions_SubdivisionId",
                table: "IncomeExpensesRegisterEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_SubdivisionTaskPerformanceDocuments_Subdivisions_ExecutorSu~",
                table: "SubdivisionTaskPerformanceDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_SubdivisionTaskPerformanceRecipients_Subdivisions_Subdivisi~",
                table: "SubdivisionTaskPerformanceRecipients");

            migrationBuilder.AddColumn<string>(
                name: "SubdivisionName",
                table: "SubdivisionTaskPerformanceRecipients",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ExecutorSubdivisionName",
                table: "SubdivisionTaskPerformanceDocuments",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SubdivisionName",
                table: "IncomeExpensesRegisterEntries",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SubdivisionName",
                table: "IncomeExpensesInputs",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CharacteristicName",
                table: "ConditionallyFixedExpenseDocuments",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CharacteristicUnit",
                table: "ConditionallyFixedExpenseDocuments",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SubdivisionName",
                table: "ConditionallyFixedExpenseAllocations",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                UPDATE "IncomeExpensesInputs" AS document
                SET "SubdivisionName" = subdivision."Name"
                FROM "Subdivisions" AS subdivision
                WHERE document."SubdivisionId" = subdivision."Id";

                UPDATE "IncomeExpensesRegisterEntries" AS entry
                SET "SubdivisionName" = subdivision."Name"
                FROM "Subdivisions" AS subdivision
                WHERE entry."SubdivisionId" = subdivision."Id";

                UPDATE "SubdivisionTaskPerformanceDocuments" AS document
                SET "ExecutorSubdivisionName" = subdivision."Name"
                FROM "Subdivisions" AS subdivision
                WHERE document."ExecutorSubdivisionId" = subdivision."Id";

                UPDATE "SubdivisionTaskPerformanceRecipients" AS recipient
                SET "SubdivisionName" = subdivision."Name"
                FROM "Subdivisions" AS subdivision
                WHERE recipient."SubdivisionId" = subdivision."Id";

                UPDATE "ConditionallyFixedExpenseDocuments" AS document
                SET "CharacteristicName" = characteristic."Name",
                    "CharacteristicUnit" = characteristic."Unit"
                FROM "SubdivisionCharacteristics" AS characteristic
                WHERE document."CharacteristicId" = characteristic."Id";

                UPDATE "ConditionallyFixedExpenseAllocations" AS allocation
                SET "SubdivisionName" = subdivision."Name"
                FROM "Subdivisions" AS subdivision
                WHERE allocation."SubdivisionId" = subdivision."Id";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SubdivisionName",
                table: "SubdivisionTaskPerformanceRecipients");

            migrationBuilder.DropColumn(
                name: "ExecutorSubdivisionName",
                table: "SubdivisionTaskPerformanceDocuments");

            migrationBuilder.DropColumn(
                name: "SubdivisionName",
                table: "IncomeExpensesRegisterEntries");

            migrationBuilder.DropColumn(
                name: "SubdivisionName",
                table: "IncomeExpensesInputs");

            migrationBuilder.DropColumn(
                name: "CharacteristicName",
                table: "ConditionallyFixedExpenseDocuments");

            migrationBuilder.DropColumn(
                name: "CharacteristicUnit",
                table: "ConditionallyFixedExpenseDocuments");

            migrationBuilder.DropColumn(
                name: "SubdivisionName",
                table: "ConditionallyFixedExpenseAllocations");

            migrationBuilder.AddForeignKey(
                name: "FK_ConditionallyFixedExpenseAllocations_Subdivisions_Subdivisi~",
                table: "ConditionallyFixedExpenseAllocations",
                column: "SubdivisionId",
                principalTable: "Subdivisions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ConditionallyFixedExpenseDocuments_SubdivisionCharacteristi~",
                table: "ConditionallyFixedExpenseDocuments",
                column: "CharacteristicId",
                principalTable: "SubdivisionCharacteristics",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_IncomeExpensesInputs_Subdivisions_SubdivisionId",
                table: "IncomeExpensesInputs",
                column: "SubdivisionId",
                principalTable: "Subdivisions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_IncomeExpensesRegisterEntries_Subdivisions_SubdivisionId",
                table: "IncomeExpensesRegisterEntries",
                column: "SubdivisionId",
                principalTable: "Subdivisions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SubdivisionTaskPerformanceDocuments_Subdivisions_ExecutorSu~",
                table: "SubdivisionTaskPerformanceDocuments",
                column: "ExecutorSubdivisionId",
                principalTable: "Subdivisions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SubdivisionTaskPerformanceRecipients_Subdivisions_Subdivisi~",
                table: "SubdivisionTaskPerformanceRecipients",
                column: "SubdivisionId",
                principalTable: "Subdivisions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
