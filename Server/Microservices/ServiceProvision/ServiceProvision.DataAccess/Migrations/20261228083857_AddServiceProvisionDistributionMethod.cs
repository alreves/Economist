using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServiceProvision.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceProvisionDistributionMethod : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ServiceProvisionDistributionMethods",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceProvisionDistributionMethods", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "ServiceProvisionDistributionMethods",
                columns: new[] { "Id", "Name" },
                values: new object[] { 1, "Пропорционально доходам" });

            migrationBuilder.AddColumn<int>(
                name: "DistributionMethodId",
                table: "SubdivisionServiceProvisionDocuments",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE "SubdivisionServiceProvisionDocuments"
                SET "DistributionMethodId" = 1;
                """);

            migrationBuilder.AlterColumn<int>(
                name: "DistributionMethodId",
                table: "SubdivisionServiceProvisionDocuments",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubdivisionServiceProvisionDocuments_DistributionMethodId",
                table: "SubdivisionServiceProvisionDocuments",
                column: "DistributionMethodId");

            migrationBuilder.AddForeignKey(
                name: "FK_SubdivisionServiceProvisionDocuments_ServiceProvisionDistri~",
                table: "SubdivisionServiceProvisionDocuments",
                column: "DistributionMethodId",
                principalTable: "ServiceProvisionDistributionMethods",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SubdivisionServiceProvisionDocuments_ServiceProvisionDistri~",
                table: "SubdivisionServiceProvisionDocuments");

            migrationBuilder.DropTable(
                name: "ServiceProvisionDistributionMethods");

            migrationBuilder.DropIndex(
                name: "IX_SubdivisionServiceProvisionDocuments_DistributionMethodId",
                table: "SubdivisionServiceProvisionDocuments");

            migrationBuilder.DropColumn(
                name: "DistributionMethodId",
                table: "SubdivisionServiceProvisionDocuments");
        }
    }
}
