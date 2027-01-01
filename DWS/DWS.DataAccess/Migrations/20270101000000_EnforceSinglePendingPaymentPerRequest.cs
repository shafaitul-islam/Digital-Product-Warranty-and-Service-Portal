using DWS.DataAccess.Context;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DWS.DataAccess.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20270101000000_EnforceSinglePendingPaymentPerRequest")]
public partial class EnforceSinglePendingPaymentPerRequest : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Fail rather than discard payment attempts if earlier requests created duplicate pending rows.
        migrationBuilder.Sql(
            """
            IF EXISTS
            (
                SELECT ServiceRequestId
                FROM dbo.Payments
                WHERE Status = 1
                GROUP BY ServiceRequestId
                HAVING COUNT_BIG(*) > 1
            )
            BEGIN
                THROW 51300, 'Multiple pending payments exist for one or more service requests. Review and resolve them before applying this migration.', 1;
            END;
            """);

        migrationBuilder.CreateIndex(
            name: "IX_Payments_ServiceRequestId_Pending",
            table: "Payments",
            column: "ServiceRequestId",
            unique: true,
            filter: "[Status] = 1");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Payments_ServiceRequestId_Pending",
            table: "Payments");
    }
}
