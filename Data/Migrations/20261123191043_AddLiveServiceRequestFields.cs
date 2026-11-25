using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HomeMindOrange1.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLiveServiceRequestFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "PreferredDate",
                table: "ServiceRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreferredTime",
                table: "ServiceRequests",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProblemPhotoPath",
                table: "ServiceRequests",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ServiceLocation",
                table: "ServiceRequests",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ServiceType",
                table: "ServiceRequests",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PreferredDate",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "PreferredTime",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "ProblemPhotoPath",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "ServiceLocation",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "ServiceType",
                table: "ServiceRequests");
        }
    }
}
