using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HomeMindOrange1.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261226003000_AddContactMessageReadFlag")]
public class AddContactMessageReadFlag : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsRead",
            schema: "dbo",
            table: "ContactMessages",
            type: "bit",
            nullable: false,
            defaultValue: false);

        // Messages previously acted on are considered read. Keep all legacy data.
        migrationBuilder.Sql(@"
UPDATE dbo.ContactMessages
SET IsRead = 1
WHERE Status IN (N'In Progress', N'Resolved');");

        migrationBuilder.CreateIndex(
            name: "IX_ContactMessages_IsRead_CreatedAt",
            schema: "dbo",
            table: "ContactMessages",
            columns: new[] { "IsRead", "CreatedAt" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_ContactMessages_IsRead_CreatedAt",
            schema: "dbo",
            table: "ContactMessages");
        migrationBuilder.DropColumn(name: "IsRead", schema: "dbo", table: "ContactMessages");
    }
}
