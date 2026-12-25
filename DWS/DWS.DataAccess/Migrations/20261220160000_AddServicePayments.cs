using System;
using DWS.DataAccess.Context;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DWS.DataAccess.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261220160000_AddServicePayments")]
public partial class AddServicePayments : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "ServiceCharge",
            table: "ServiceRequests",
            type: "decimal(18,2)",
            precision: 18,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.CreateTable(
            name: "Payments",
            columns: table => new
            {
                PaymentId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ServiceRequestId = table.Column<int>(type: "int", nullable: false),
                CustomerId = table.Column<int>(type: "int", nullable: false),
                Amount = table.Column<decimal>(
                    type: "decimal(18,2)",
                    precision: 18,
                    scale: 2,
                    nullable: false),
                Currency = table.Column<string>(
                    type: "nvarchar(3)",
                    maxLength: 3,
                    nullable: false),
                TransactionId = table.Column<string>(
                    type: "nvarchar(30)",
                    maxLength: 30,
                    nullable: false),
                SessionKey = table.Column<string>(
                    type: "nvarchar(100)",
                    maxLength: 100,
                    nullable: true),
                GatewayPageUrl = table.Column<string>(
                    type: "nvarchar(500)",
                    maxLength: 500,
                    nullable: true),
                ValidationId = table.Column<string>(
                    type: "nvarchar(100)",
                    maxLength: 100,
                    nullable: true),
                BankTransactionId = table.Column<string>(
                    type: "nvarchar(100)",
                    maxLength: 100,
                    nullable: true),
                CardType = table.Column<string>(
                    type: "nvarchar(100)",
                    maxLength: 100,
                    nullable: true),
                GatewayStatus = table.Column<string>(
                    type: "nvarchar(30)",
                    maxLength: 30,
                    nullable: true),
                Status = table.Column<int>(
                    type: "int",
                    nullable: false,
                    defaultValue: 1),
                CreatedAt = table.Column<DateTime>(
                    type: "datetime2",
                    nullable: false),
                PaidAt = table.Column<DateTime>(
                    type: "datetime2",
                    nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Payments", payment => payment.PaymentId);
                table.ForeignKey(
                    name: "FK_Payments_AspNetUsers_CustomerId",
                    column: payment => payment.CustomerId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.NoAction);
                table.ForeignKey(
                    name: "FK_Payments_ServiceRequests_ServiceRequestId",
                    column: payment => payment.ServiceRequestId,
                    principalTable: "ServiceRequests",
                    principalColumn: "ServiceRequestId",
                    onDelete: ReferentialAction.NoAction);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Payments_CustomerId",
            table: "Payments",
            column: "CustomerId");

        migrationBuilder.CreateIndex(
            name: "IX_Payments_ServiceRequestId",
            table: "Payments",
            column: "ServiceRequestId");

        migrationBuilder.CreateIndex(
            name: "IX_Payments_TransactionId",
            table: "Payments",
            column: "TransactionId",
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Payments");

        migrationBuilder.DropColumn(
            name: "ServiceCharge",
            table: "ServiceRequests");
    }
}
