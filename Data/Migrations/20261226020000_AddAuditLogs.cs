using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HomeMindOrange1.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261226020000_AddAuditLogs")]
public class AddAuditLogs : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AuditLogs",
            columns: table => new
            {
                AuditLogId = table.Column<long>(type: "bigint", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Action = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                EntityType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                EntityId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                OldValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                NewValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                IsSuccessful = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_AuditLogs", x => x.AuditLogId));
        migrationBuilder.CreateIndex(name: "IX_AuditLogs_CreatedAt", table: "AuditLogs", column: "CreatedAt");
        migrationBuilder.CreateIndex(name: "IX_AuditLogs_EntityType_CreatedAt", table: "AuditLogs", columns: new[] { "EntityType", "CreatedAt" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "AuditLogs");
    }
}
