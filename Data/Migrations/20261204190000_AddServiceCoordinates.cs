using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace HomeMindOrange1.Data.Migrations;
[DbContext(typeof(ApplicationDbContext))]
[Migration("20261204190000_AddServiceCoordinates")]
public class AddServiceCoordinates : Migration
{
 protected override void Up(MigrationBuilder migrationBuilder)
 {
  migrationBuilder.AddColumn<double>("Latitude", "ServiceRequests", type: "float", nullable: true);
  migrationBuilder.AddColumn<double>("Longitude", "ServiceRequests", type: "float", nullable: true);
 }
 protected override void Down(MigrationBuilder migrationBuilder)
 {
  migrationBuilder.DropColumn("Latitude", "ServiceRequests");
  migrationBuilder.DropColumn("Longitude", "ServiceRequests");
 }
}
