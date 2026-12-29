using HomeMindOrange1.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace HomeMindOrange1.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261227020000_MaintenancePaymentLifecycle")]
public class MaintenancePaymentLifecycle : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint("CK_ServiceRequest_Status", "ServiceRequests");
        migrationBuilder.AddCheckConstraint("CK_ServiceRequest_Status", "ServiceRequests",
            "[RequestStatus] IN ('Pending','Assigned','InProgress','WaitingApproval','Completed','Cancelled','Escalated','Rejected','AwaitingPayment')");
        migrationBuilder.Sql("""
            UPDATE r SET RequestStatus = 'AwaitingPayment', CompletedAt = NULL
            FROM ServiceRequests r JOIN ServiceInvoices i ON i.ServiceRequestId = r.ServiceRequestId
            JOIN Technicians t ON t.TechnicianId = r.TechnicianId
            LEFT JOIN Payments p ON p.ServiceRequestId = r.ServiceRequestId
            WHERE r.RequestStatus = 'Completed' AND t.TechnicianType = 'Independent'
              AND (p.PaymentId IS NULL OR p.PaymentStatus <> 'Paid');
            UPDATE h SET Status = 'AwaitingPayment', Notes = 'Repair finished; payment has not been confirmed.'
            FROM RequestStatusHistories h JOIN ServiceRequests r ON r.ServiceRequestId = h.ServiceRequestId
            WHERE r.RequestStatus = 'AwaitingPayment' AND h.Status = 'Completed';
            UPDATE RequestStatusHistories SET Status = 'EstimateApproved' WHERE Status = 'InProgress' AND Notes = 'Customer approved the estimate.';
            UPDATE r SET RequestStatus = 'Assigned'
            FROM ServiceRequests r WHERE r.RequestStatus = 'InProgress'
            AND NOT EXISTS (SELECT 1 FROM RequestStatusHistories h WHERE h.ServiceRequestId = r.ServiceRequestId AND h.Status = 'RepairStarted')
            AND NOT EXISTS (SELECT 1 FROM ServiceInvoices i WHERE i.ServiceRequestId = r.ServiceRequestId)
            AND EXISTS (SELECT 1 FROM ServiceEstimates e WHERE e.ServiceRequestId = r.ServiceRequestId AND e.Status = 'Approved');
            """);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("UPDATE ServiceRequests SET RequestStatus = 'Completed', CompletedAt = COALESCE((SELECT CreatedAt FROM ServiceInvoices i WHERE i.ServiceRequestId = ServiceRequests.ServiceRequestId), CreatedAt) WHERE RequestStatus = 'AwaitingPayment'");
        migrationBuilder.DropCheckConstraint("CK_ServiceRequest_Status", "ServiceRequests");
        migrationBuilder.AddCheckConstraint("CK_ServiceRequest_Status", "ServiceRequests",
            "[RequestStatus] IN ('Pending','Assigned','InProgress','WaitingApproval','Completed','Cancelled','Escalated','Rejected')");
    }
}
