using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using HomeMindOrange1.Data;

#nullable disable

namespace HomeMindOrange1.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261214120000_AddWarrantyMonitoring")]
public partial class AddWarrantyMonitoring : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "WarrantyAlerts",
            columns: table => new
            {
                WarrantyAlertId = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                DeviceId = table.Column<int>(type: "int", nullable: false),
                OwnerKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Milestone = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                WarrantyDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                SentAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WarrantyAlerts", x => x.WarrantyAlertId);
                table.ForeignKey("FK_WarrantyAlerts_Devices_DeviceId", x => x.DeviceId, "Devices", "DeviceId", onDelete: ReferentialAction.NoAction);
            });
        migrationBuilder.CreateIndex("IX_WarrantyAlerts_DeviceId_Milestone_WarrantyDate_OwnerKey", "WarrantyAlerts", new[] { "DeviceId", "Milestone", "WarrantyDate", "OwnerKey" }, unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "WarrantyAlerts");
    }
}
