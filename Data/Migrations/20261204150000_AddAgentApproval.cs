using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using HomeMindOrange1.Data;
namespace HomeMindOrange1.Data.Migrations;
[DbContext(typeof(ApplicationDbContext))]
[Migration("20261204150000_AddAgentApproval")]
public class AddAgentApproval : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>("IsApproved", "ServiceCenters", type: "bit", nullable: false, defaultValue: false);
        migrationBuilder.AddColumn<bool>("IsRejected", "ServiceCenters", type: "bit", nullable: false, defaultValue: false);
        migrationBuilder.Sql("UPDATE ServiceCenters SET IsApproved = 1");
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn("IsApproved", "ServiceCenters");
        migrationBuilder.DropColumn("IsRejected", "ServiceCenters");
    }
}
