using DWS.DataAccess.Context;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DWS.DataAccess.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261228170000_AddPhysicalDamageToServiceRequests")]
public partial class AddPhysicalDamageToServiceRequests : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsPhysicalDamage",
            table: "ServiceRequests",
            type: "bit",
            nullable: false,
            defaultValue: false);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "IsPhysicalDamage",
            table: "ServiceRequests");
    }
}
