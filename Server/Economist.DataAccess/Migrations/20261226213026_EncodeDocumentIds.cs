using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Economist.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class EncodeDocumentIds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SubdivisionTaskPerformanceRecipients_SubdivisionTaskPerform~",
                table: "SubdivisionTaskPerformanceRecipients");

            migrationBuilder.DropForeignKey(
                name: "FK_SubdivisionCharacteristicDocumentLines_SubdivisionCharacte~1",
                table: "SubdivisionCharacteristicDocumentLines");

            migrationBuilder.DropForeignKey(
                name: "FK_IncomeExpensesInputLines_IncomeExpensesInputs_InputId",
                table: "IncomeExpensesInputLines");

            migrationBuilder.DropForeignKey(
                name: "FK_ConditionallyFixedExpenseAllocations_ConditionallyFixedExpe~",
                table: "ConditionallyFixedExpenseAllocations");

            migrationBuilder.AlterColumn<long>(
                name: "DocumentId",
                table: "SubdivisionTaskPerformanceRecipients",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<long>(
                name: "Id",
                table: "SubdivisionTaskPerformanceDocuments",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer")
                .OldAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AlterColumn<long>(
                name: "Id",
                table: "SubdivisionCharacteristicDocuments",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer")
                .OldAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AlterColumn<long>(
                name: "DocumentId",
                table: "SubdivisionCharacteristicDocumentLines",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<long>(
                name: "Id",
                table: "IncomeExpensesInputs",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer")
                .OldAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AlterColumn<long>(
                name: "InputId",
                table: "IncomeExpensesInputLines",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<long>(
                name: "Id",
                table: "ConditionallyFixedExpenseDocuments",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer")
                .OldAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AlterColumn<long>(
                name: "DocumentId",
                table: "ConditionallyFixedExpenseAllocations",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.Sql("""
                UPDATE "SubdivisionTaskPerformanceDocuments"
                SET "Id" = ((4::bigint << 54) | "Id");
                UPDATE "SubdivisionTaskPerformanceRecipients"
                SET "DocumentId" = ((4::bigint << 54) | "DocumentId");

                UPDATE "SubdivisionCharacteristicDocuments"
                SET "Id" = ((3::bigint << 54) | "Id");
                UPDATE "SubdivisionCharacteristicDocumentLines"
                SET "DocumentId" = ((3::bigint << 54) | "DocumentId");

                UPDATE "ConditionallyFixedExpenseDocuments"
                SET "Id" = ((2::bigint << 54) | "Id");
                UPDATE "ConditionallyFixedExpenseAllocations"
                SET "DocumentId" = ((2::bigint << 54) | "DocumentId");

                UPDATE "IncomeExpensesInputs"
                SET "Id" = ((1::bigint << 54) | "Id");
                UPDATE "IncomeExpensesInputLines"
                SET "InputId" = ((1::bigint << 54) | "InputId");
                """);

            migrationBuilder.CreateTable(
                name: "DocumentIdSequences",
                columns: table => new
                {
                    DocumentType = table.Column<int>(type: "integer", nullable: false),
                    LastValue = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentIdSequences", x => x.DocumentType);
                });

            migrationBuilder.Sql("""
                INSERT INTO "DocumentIdSequences" ("DocumentType", "LastValue")
                VALUES
                    (1, COALESCE((SELECT MAX("Id" & 18014398509481983) FROM "IncomeExpensesInputs"), 0)),
                    (2, COALESCE((SELECT MAX("Id" & 18014398509481983) FROM "ConditionallyFixedExpenseDocuments"), 0)),
                    (3, COALESCE((SELECT MAX("Id" & 18014398509481983) FROM "SubdivisionCharacteristicDocuments"), 0)),
                    (4, COALESCE((SELECT MAX("Id" & 18014398509481983) FROM "SubdivisionTaskPerformanceDocuments"), 0));
                """);

            migrationBuilder.AddForeignKey(
                name: "FK_ConditionallyFixedExpenseAllocations_ConditionallyFixedExpe~",
                table: "ConditionallyFixedExpenseAllocations",
                column: "DocumentId",
                principalTable: "ConditionallyFixedExpenseDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_IncomeExpensesInputLines_IncomeExpensesInputs_InputId",
                table: "IncomeExpensesInputLines",
                column: "InputId",
                principalTable: "IncomeExpensesInputs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SubdivisionCharacteristicDocumentLines_SubdivisionCharacte~1",
                table: "SubdivisionCharacteristicDocumentLines",
                column: "DocumentId",
                principalTable: "SubdivisionCharacteristicDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SubdivisionTaskPerformanceRecipients_SubdivisionTaskPerform~",
                table: "SubdivisionTaskPerformanceRecipients",
                column: "DocumentId",
                principalTable: "SubdivisionTaskPerformanceDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SubdivisionTaskPerformanceRecipients_SubdivisionTaskPerform~",
                table: "SubdivisionTaskPerformanceRecipients");

            migrationBuilder.DropForeignKey(
                name: "FK_SubdivisionCharacteristicDocumentLines_SubdivisionCharacte~1",
                table: "SubdivisionCharacteristicDocumentLines");

            migrationBuilder.DropForeignKey(
                name: "FK_IncomeExpensesInputLines_IncomeExpensesInputs_InputId",
                table: "IncomeExpensesInputLines");

            migrationBuilder.DropForeignKey(
                name: "FK_ConditionallyFixedExpenseAllocations_ConditionallyFixedExpe~",
                table: "ConditionallyFixedExpenseAllocations");

            migrationBuilder.DropTable(
                name: "DocumentIdSequences");

            migrationBuilder.Sql("""
                UPDATE "SubdivisionTaskPerformanceDocuments"
                SET "Id" = ("Id" & 18014398509481983);
                UPDATE "SubdivisionTaskPerformanceRecipients"
                SET "DocumentId" = ("DocumentId" & 18014398509481983);

                UPDATE "SubdivisionCharacteristicDocuments"
                SET "Id" = ("Id" & 18014398509481983);
                UPDATE "SubdivisionCharacteristicDocumentLines"
                SET "DocumentId" = ("DocumentId" & 18014398509481983);

                UPDATE "ConditionallyFixedExpenseDocuments"
                SET "Id" = ("Id" & 18014398509481983);
                UPDATE "ConditionallyFixedExpenseAllocations"
                SET "DocumentId" = ("DocumentId" & 18014398509481983);

                UPDATE "IncomeExpensesInputs"
                SET "Id" = ("Id" & 18014398509481983);
                UPDATE "IncomeExpensesInputLines"
                SET "InputId" = ("InputId" & 18014398509481983);
                """);

            migrationBuilder.AlterColumn<int>(
                name: "DocumentId",
                table: "SubdivisionTaskPerformanceRecipients",
                type: "integer",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<int>(
                name: "Id",
                table: "SubdivisionTaskPerformanceDocuments",
                type: "integer",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint")
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AlterColumn<int>(
                name: "Id",
                table: "SubdivisionCharacteristicDocuments",
                type: "integer",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint")
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AlterColumn<int>(
                name: "DocumentId",
                table: "SubdivisionCharacteristicDocumentLines",
                type: "integer",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<int>(
                name: "Id",
                table: "IncomeExpensesInputs",
                type: "integer",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint")
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AlterColumn<int>(
                name: "InputId",
                table: "IncomeExpensesInputLines",
                type: "integer",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<int>(
                name: "Id",
                table: "ConditionallyFixedExpenseDocuments",
                type: "integer",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint")
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AlterColumn<int>(
                name: "DocumentId",
                table: "ConditionallyFixedExpenseAllocations",
                type: "integer",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddForeignKey(
                name: "FK_ConditionallyFixedExpenseAllocations_ConditionallyFixedExpe~",
                table: "ConditionallyFixedExpenseAllocations",
                column: "DocumentId",
                principalTable: "ConditionallyFixedExpenseDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_IncomeExpensesInputLines_IncomeExpensesInputs_InputId",
                table: "IncomeExpensesInputLines",
                column: "InputId",
                principalTable: "IncomeExpensesInputs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SubdivisionCharacteristicDocumentLines_SubdivisionCharacte~1",
                table: "SubdivisionCharacteristicDocumentLines",
                column: "DocumentId",
                principalTable: "SubdivisionCharacteristicDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SubdivisionTaskPerformanceRecipients_SubdivisionTaskPerform~",
                table: "SubdivisionTaskPerformanceRecipients",
                column: "DocumentId",
                principalTable: "SubdivisionTaskPerformanceDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
