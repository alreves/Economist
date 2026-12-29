using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServiceProvision.DataAccess.Migrations;

/// <inheritdoc />
public partial class _20261229175053_AddServiceQuantityDistributionMethod : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            table: "ServiceProvisionDistributionMethods",
            columns: new[] { "Id", "Name" },
            values: new object[] { 2, "Пропорционально количеству оказанных услуг" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "ServiceProvisionDistributionMethods",
            keyColumn: "Id",
            keyValue: 2);
    }
}
