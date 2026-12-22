using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HomeMindOrange1.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBusinessVerification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                table: "ServiceCenters",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AuthorizedRepresentative",
                table: "ServiceCenters",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BusinessLicenseNumber",
                table: "ServiceCenters",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BusinessRegistrationNumber",
                table: "ServiceCenters",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "ServiceCenters",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RepresentativeJobTitle",
                table: "ServiceCenters",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresVerification",
                table: "ServiceCenters",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                table: "Companies",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AuthorizedRepresentative",
                table: "Companies",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BusinessRegistrationNumber",
                table: "Companies",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BusinessType",
                table: "Companies",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsApproved",
                table: "Companies",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsRejected",
                table: "Companies",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "Companies",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RepresentativeJobTitle",
                table: "Companies",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresVerification",
                table: "Companies",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "BusinessVerificationDocuments",
                columns: table => new
                {
                    BusinessVerificationDocumentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: true),
                    ServiceCenterId = table.Column<int>(type: "int", nullable: true),
                    ManufacturerId = table.Column<int>(type: "int", nullable: true),
                    IsApproved = table.Column<bool>(type: "bit", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Content = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BusinessVerificationDocuments", x => x.BusinessVerificationDocumentId);
                    table.CheckConstraint("CK_BusinessDocument_Brand", "([Kind] = 'BrandAuthorization' AND [ServiceCenterId] IS NOT NULL AND [ManufacturerId] IS NOT NULL) OR ([Kind] <> 'BrandAuthorization' AND [ManufacturerId] IS NULL)");
                    table.CheckConstraint("CK_BusinessDocument_Owner", "([CompanyId] IS NOT NULL AND [ServiceCenterId] IS NULL) OR ([CompanyId] IS NULL AND [ServiceCenterId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_BusinessVerificationDocuments_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "CompanyId");
                    table.ForeignKey(
                        name: "FK_BusinessVerificationDocuments_Manufacturers_ManufacturerId",
                        column: x => x.ManufacturerId,
                        principalTable: "Manufacturers",
                        principalColumn: "ManufacturerId");
                    table.ForeignKey(
                        name: "FK_BusinessVerificationDocuments_ServiceCenterBrands_ServiceCenterId_ManufacturerId",
                        columns: x => new { x.ServiceCenterId, x.ManufacturerId },
                        principalTable: "ServiceCenterBrands",
                        principalColumns: new[] { "ServiceCenterId", "ManufacturerId" });
                    table.ForeignKey(
                        name: "FK_BusinessVerificationDocuments_ServiceCenters_ServiceCenterId",
                        column: x => x.ServiceCenterId,
                        principalTable: "ServiceCenters",
                        principalColumn: "ServiceCenterId");
                });

           

            migrationBuilder.CreateIndex(
                name: "IX_BusinessVerificationDocuments_CompanyId",
                table: "BusinessVerificationDocuments",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_BusinessVerificationDocuments_ManufacturerId",
                table: "BusinessVerificationDocuments",
                column: "ManufacturerId");

            migrationBuilder.CreateIndex(
                name: "IX_BusinessVerificationDocuments_ServiceCenterId_ManufacturerId",
                table: "BusinessVerificationDocuments",
                columns: new[] { "ServiceCenterId", "ManufacturerId" });

            
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BusinessVerificationDocuments");

            

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "ServiceCenters");

            migrationBuilder.DropColumn(
                name: "AuthorizedRepresentative",
                table: "ServiceCenters");

            migrationBuilder.DropColumn(
                name: "BusinessLicenseNumber",
                table: "ServiceCenters");

            migrationBuilder.DropColumn(
                name: "BusinessRegistrationNumber",
                table: "ServiceCenters");

            migrationBuilder.DropColumn(
                name: "RejectionReason",
                table: "ServiceCenters");

            migrationBuilder.DropColumn(
                name: "RepresentativeJobTitle",
                table: "ServiceCenters");

            migrationBuilder.DropColumn(
                name: "RequiresVerification",
                table: "ServiceCenters");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "AuthorizedRepresentative",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "BusinessRegistrationNumber",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "BusinessType",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "IsApproved",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "IsRejected",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "RejectionReason",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "RepresentativeJobTitle",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "RequiresVerification",
                table: "Companies");
        }
    }
}
