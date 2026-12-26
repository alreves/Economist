using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Economist.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class SplitIncomeExpenseInputDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TypeId",
                table: "IncomeExpensesInputs",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql("""
                DO $migration$
                DECLARE
                    input_row record;
                    expense_input_id integer;
                    income_count integer;
                    expense_count integer;
                BEGIN
                    FOR input_row IN
                        SELECT "Id", "SubdivisionId", "OperationDate", "CreatedAt", "UpdatedAt"
                        FROM "IncomeExpensesInputs"
                        ORDER BY "Id"
                    LOOP
                        SELECT
                            count(*) FILTER (WHERE r."TypeId" = 1),
                            count(*) FILTER (WHERE r."TypeId" = 2)
                        INTO income_count, expense_count
                        FROM "IncomeExpensesInputLines" l
                        LEFT JOIN "IncomeExpensesRegisterEntries" r ON r."InputLineId" = l."Id"
                        WHERE l."InputId" = input_row."Id";

                        IF income_count = 0 AND expense_count > 0 THEN
                            UPDATE "IncomeExpensesInputs"
                            SET "TypeId" = 2
                            WHERE "Id" = input_row."Id";
                        ELSIF income_count > 0 AND expense_count > 0 THEN
                            INSERT INTO "IncomeExpensesInputs"
                                ("SubdivisionId", "TypeId", "OperationDate", "CreatedAt", "UpdatedAt")
                            VALUES
                                (input_row."SubdivisionId", 2, input_row."OperationDate", input_row."CreatedAt", input_row."UpdatedAt")
                            RETURNING "Id" INTO expense_input_id;

                            UPDATE "IncomeExpensesInputLines" l
                            SET "InputId" = expense_input_id
                            FROM "IncomeExpensesRegisterEntries" r
                            WHERE r."InputLineId" = l."Id"
                              AND l."InputId" = input_row."Id"
                              AND r."TypeId" = 2;

                            UPDATE "IncomeExpensesInputs"
                            SET "TypeId" = 1
                            WHERE "Id" = input_row."Id";
                        ELSE
                            UPDATE "IncomeExpensesInputs"
                            SET "TypeId" = 1
                            WHERE "Id" = input_row."Id";
                        END IF;
                    END LOOP;
                END $migration$;
                """);

            migrationBuilder.AlterColumn<int>(
                name: "TypeId",
                table: "IncomeExpensesInputs",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_IncomeExpensesInputs_TypeId_OperationDate",
                table: "IncomeExpensesInputs",
                columns: new[] { "TypeId", "OperationDate" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_IncomeExpensesInputs_TypeId",
                table: "IncomeExpensesInputs",
                sql: "\"TypeId\" IN (1, 2)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_IncomeExpensesInputs_TypeId_OperationDate",
                table: "IncomeExpensesInputs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_IncomeExpensesInputs_TypeId",
                table: "IncomeExpensesInputs");

            migrationBuilder.DropColumn(
                name: "TypeId",
                table: "IncomeExpensesInputs");
        }
    }
}
