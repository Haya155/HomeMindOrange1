using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using HomeMindOrange1.Data;

namespace HomeMindOrange1.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261222200000_AddRejectedRequestStatus")]
public class AddRejectedRequestStatus : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint("CK_ServiceRequest_Status", "ServiceRequests");
        migrationBuilder.AddCheckConstraint("CK_ServiceRequest_Status", "ServiceRequests",
            "[RequestStatus] IN ('Pending','Assigned','InProgress','WaitingApproval','Completed','Cancelled','Escalated','Rejected')");
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("UPDATE ServiceRequests SET RequestStatus = 'Cancelled' WHERE RequestStatus = 'Rejected'");
        migrationBuilder.DropCheckConstraint("CK_ServiceRequest_Status", "ServiceRequests");
        migrationBuilder.AddCheckConstraint("CK_ServiceRequest_Status", "ServiceRequests",
            "[RequestStatus] IN ('Pending','Assigned','InProgress','WaitingApproval','Completed','Cancelled','Escalated')");
    }
}
