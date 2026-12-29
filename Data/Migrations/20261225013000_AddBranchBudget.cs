using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace HomeMindOrange1.Data.Migrations;
[DbContext(typeof(ApplicationDbContext))]
[Migration("20261225013000_AddBranchBudget")]
public class AddBranchBudget : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.AddColumn<decimal>("MonthlyMaintenanceBudget", "CompanyLocations", type: "decimal(18,2)", nullable: true);
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropColumn("MonthlyMaintenanceBudget", "CompanyLocations");
}
