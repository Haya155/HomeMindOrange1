using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HomeMindOrange1.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261226010000_AddContactMessageReplies")]
public class AddContactMessageReplies : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ContactMessageReplies",
            schema: "dbo",
            columns: table => new
            {
                ContactMessageReplyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ContactMessageId = table.Column<int>(type: "int", nullable: false),
                Body = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                SentAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                FailedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ContactMessageReplies", x => x.ContactMessageReplyId);
                table.ForeignKey(
                    name: "FK_ContactMessageReplies_ContactMessages_ContactMessageId",
                    column: x => x.ContactMessageId,
                    principalSchema: "dbo",
                    principalTable: "ContactMessages",
                    principalColumn: "ContactMessageId",
                    onDelete: ReferentialAction.NoAction);
            });
        migrationBuilder.CreateIndex(
            name: "IX_ContactMessageReplies_ContactMessageId_CreatedAt",
            schema: "dbo",
            table: "ContactMessageReplies",
            columns: new[] { "ContactMessageId", "CreatedAt" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "ContactMessageReplies", schema: "dbo");
    }
}
