using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HomeMindOrange1.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAISubscriptionSystem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AIPlans",
                columns: table => new
                {
                    AIPlanId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MonthlyPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DailyMessageLimit = table.Column<int>(type: "int", nullable: false),
                    TrialDays = table.Column<int>(type: "int", nullable: false),
                    IsPremium = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AIPlans", x => x.AIPlanId);
                });

            migrationBuilder.CreateTable(
                name: "AIUsageLogs",
                columns: table => new
                {
                    AIUsageLogId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Feature = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AIUsageLogs", x => x.AIUsageLogId);
                    table.ForeignKey(
                        name: "FK_AIUsageLogs_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AISubscriptions",
                columns: table => new
                {
                    AISubscriptionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    AIPlanId = table.Column<int>(type: "int", nullable: false),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TrialEndDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PaidUntil = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AISubscriptions", x => x.AISubscriptionId);
                    table.ForeignKey(
                        name: "FK_AISubscriptions_AIPlans_AIPlanId",
                        column: x => x.AIPlanId,
                        principalTable: "AIPlans",
                        principalColumn: "AIPlanId");
                    table.ForeignKey(
                        name: "FK_AISubscriptions_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AIPlans_IsPremium",
                table: "AIPlans",
                column: "IsPremium",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AISubscriptions_AIPlanId",
                table: "AISubscriptions",
                column: "AIPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_AISubscriptions_UserId",
                table: "AISubscriptions",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AIUsageLogs_UserId_CreatedAt",
                table: "AIUsageLogs",
                columns: new[] { "UserId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AISubscriptions");

            migrationBuilder.DropTable(
                name: "AIUsageLogs");

            migrationBuilder.DropTable(
                name: "AIPlans");
        }
    }
}
