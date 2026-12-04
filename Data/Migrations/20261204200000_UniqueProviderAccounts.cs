using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace HomeMindOrange1.Data.Migrations;
[DbContext(typeof(ApplicationDbContext))]
[Migration("20261204200000_UniqueProviderAccounts")]
public class UniqueProviderAccounts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        foreach (var table in new[] { "Companies", "ServiceCenters", "Technicians" })
        {
            migrationBuilder.Sql($"IF EXISTS (SELECT UserId FROM dbo.[{table}] WHERE UserId IS NOT NULL GROUP BY UserId HAVING COUNT(*) > 1) THROW 51000, 'Duplicate provider accounts; resolve before migration.', 1;");
            migrationBuilder.DropIndex(name: $"IX_{table}_UserId", table: table);
            migrationBuilder.CreateIndex(name: $"IX_{table}_UserId", table: table, column: "UserId", unique: true, filter: table == "Technicians" ? "[UserId] IS NOT NULL" : null);
        }
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var table in new[] { "Companies", "ServiceCenters", "Technicians" })
        {
            migrationBuilder.DropIndex(name: $"IX_{table}_UserId", table: table);
            migrationBuilder.CreateIndex(name: $"IX_{table}_UserId", table: table, column: "UserId");
        }
    }
}
