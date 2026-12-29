using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HomeMindOrange1.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261226000000_AddContactMessages")]
public partial class AddContactMessages : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Earlier builds could create this table from the admin inbox.
        // Adopt that table (including its messages) if it already exists.
        migrationBuilder.Sql(@"
IF OBJECT_ID(N'dbo.ContactMessages', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ContactMessages (
        ContactMessageId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ContactMessages PRIMARY KEY,
        FullName nvarchar(160) NOT NULL,
        Email nvarchar(254) NOT NULL,
        Subject nvarchar(120) NOT NULL,
        Message nvarchar(2000) NOT NULL,
        Status nvarchar(32) NOT NULL,
        CreatedAt datetime2 NOT NULL,
        ResolvedAt datetime2 NULL
    );
END");

        // Create the index only if the legacy table did not already have it.
        migrationBuilder.Sql(@"
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.ContactMessages', N'U')
      AND name = N'IX_ContactMessages_Status_CreatedAt'
)
BEGIN
    CREATE INDEX IX_ContactMessages_Status_CreatedAt
        ON dbo.ContactMessages(Status, CreatedAt);
END");
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "ContactMessages", schema: "dbo");
}
