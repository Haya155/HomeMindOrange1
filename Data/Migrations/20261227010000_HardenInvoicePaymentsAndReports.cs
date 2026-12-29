using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace HomeMindOrange1.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261227010000_HardenInvoicePaymentsAndReports")]
public class HardenInvoicePaymentsAndReports : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(name: "AmountUsd", table: "SubscriptionTransactions", type: "decimal(18,2)", precision: 18, scale: 2, nullable: true);
        migrationBuilder.AddColumn<string>(name: "ResolutionNotes", table: "ServiceProblemReports", type: "nvarchar(max)", nullable: true);
        migrationBuilder.AddColumn<DateTime>(name: "ResolvedAt", table: "ServiceProblemReports", type: "datetime2", nullable: true);
        migrationBuilder.CreateTable(name: "InvoicePaymentAttempts", columns: table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            ServiceRequestId = table.Column<int>(type: "int", nullable: false),
            UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
            AmountJod = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
            AmountUsd = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
            State = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
            IsOpen = table.Column<bool>(type: "bit", nullable: false),
            OrderId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
            CaptureId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
            ApproveUrl = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
            CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
            CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_InvoicePaymentAttempts", x => x.Id);
            table.ForeignKey(name: "FK_InvoicePaymentAttempts_ServiceRequests_ServiceRequestId", column: x => x.ServiceRequestId,
                principalTable: "ServiceRequests", principalColumn: "ServiceRequestId", onDelete: ReferentialAction.NoAction);
        });
        migrationBuilder.CreateIndex(name: "IX_InvoicePaymentAttempts_ServiceRequestId", table: "InvoicePaymentAttempts", column: "ServiceRequestId", unique: true, filter: "[IsOpen] = 1");
        migrationBuilder.CreateIndex(name: "IX_InvoicePaymentAttempts_OrderId", table: "InvoicePaymentAttempts", column: "OrderId", unique: true, filter: "[OrderId] IS NOT NULL");
        migrationBuilder.CreateIndex(name: "IX_InvoicePaymentAttempts_CaptureId", table: "InvoicePaymentAttempts", column: "CaptureId", unique: true, filter: "[CaptureId] IS NOT NULL");
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "InvoicePaymentAttempts");
        migrationBuilder.DropColumn(name: "AmountUsd", table: "SubscriptionTransactions");
        migrationBuilder.DropColumn(name: "ResolutionNotes", table: "ServiceProblemReports");
        migrationBuilder.DropColumn(name: "ResolvedAt", table: "ServiceProblemReports");
    }
}
