using DWS.DataAccess.Context;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DWS.DataAccess.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261228200000_AddFinalServiceCharge")]
public partial class AddFinalServiceCharge : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "FinalServiceCharge",
            table: "ServiceRequests",
            type: "decimal(18,2)",
            precision: 18,
            scale: 2,
            nullable: true);

        migrationBuilder.Sql(
            "UPDATE dbo.ServiceRequests SET FinalServiceCharge = ServiceCharge WHERE ServiceCharge > 0;");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "FinalServiceCharge",
            table: "ServiceRequests");
    }
}
