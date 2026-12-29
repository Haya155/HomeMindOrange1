using HomeMindOrange1.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace HomeMindOrange1.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261227210000_AddAgentShop")]
public class AddAgentShop : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        m.Sql("""
            CREATE TABLE ShopProducts (
                ShopProductId int IDENTITY(1,1) NOT NULL PRIMARY KEY,
                ServiceCenterId int NOT NULL, ManufacturerId int NOT NULL,
                Name nvarchar(160) NOT NULL, Description nvarchar(2000) NOT NULL,
                ModelNumber nvarchar(80) NULL, ImagePath nvarchar(300) NULL,
                Price decimal(18,2) NOT NULL, DiscountPercent int NOT NULL, Stock int NOT NULL,
                IsPublished bit NOT NULL, CreatedAt datetime2 NOT NULL,
                CONSTRAINT FK_ShopProducts_ServiceCenters_ServiceCenterId FOREIGN KEY (ServiceCenterId) REFERENCES ServiceCenters(ServiceCenterId),
                CONSTRAINT FK_ShopProducts_Manufacturers_ManufacturerId FOREIGN KEY (ManufacturerId) REFERENCES Manufacturers(ManufacturerId),
                CONSTRAINT CK_ShopProduct_Values CHECK (Price > 0 AND DiscountPercent BETWEEN 0 AND 90 AND Stock >= 0)
            );
            CREATE INDEX IX_ShopProducts_IsPublished_ManufacturerId_ServiceCenterId ON ShopProducts(IsPublished, ManufacturerId, ServiceCenterId);
            CREATE INDEX IX_ShopProducts_ServiceCenterId ON ShopProducts(ServiceCenterId);
            CREATE INDEX IX_ShopProducts_ManufacturerId ON ShopProducts(ManufacturerId);
            CREATE TABLE ShopProductImages (
                ShopProductImageId int IDENTITY(1,1) NOT NULL PRIMARY KEY,
                ShopProductId int NOT NULL, ImagePath nvarchar(300) NOT NULL,
                CONSTRAINT FK_ShopProductImages_ShopProducts_ShopProductId FOREIGN KEY (ShopProductId) REFERENCES ShopProducts(ShopProductId) ON DELETE CASCADE
            );
            CREATE INDEX IX_ShopProductImages_ShopProductId ON ShopProductImages(ShopProductId);
            CREATE TABLE ShopOrders (
                ShopOrderId int IDENTITY(1,1) NOT NULL PRIMARY KEY,
                ServiceCenterId int NOT NULL, UserId nvarchar(450) NOT NULL,
                RecipientName nvarchar(160) NOT NULL, Phone nvarchar(40) NOT NULL, DeliveryAddress nvarchar(500) NOT NULL,
                TotalJod decimal(18,2) NOT NULL, PaymentMethod nvarchar(20) NOT NULL,
                PaymentStatus nvarchar(24) NOT NULL, Status nvarchar(24) NOT NULL,
                PayPalOrderId nvarchar(100) NULL, PayPalApproveUrl nvarchar(1000) NULL,
                PayPalCaptureId nvarchar(100) NULL, PayPalAmountUsd decimal(18,2) NULL,
                CreatedAt datetime2 NOT NULL,
                CONSTRAINT FK_ShopOrders_ServiceCenters_ServiceCenterId FOREIGN KEY (ServiceCenterId) REFERENCES ServiceCenters(ServiceCenterId),
                CONSTRAINT FK_ShopOrders_AspNetUsers_UserId FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id)
            );
            CREATE INDEX IX_ShopOrders_ServiceCenterId_CreatedAt ON ShopOrders(ServiceCenterId, CreatedAt);
            CREATE INDEX IX_ShopOrders_UserId_CreatedAt ON ShopOrders(UserId, CreatedAt);
            CREATE UNIQUE INDEX IX_ShopOrders_PayPalOrderId ON ShopOrders(PayPalOrderId) WHERE PayPalOrderId IS NOT NULL;
            CREATE UNIQUE INDEX IX_ShopOrders_PayPalCaptureId ON ShopOrders(PayPalCaptureId) WHERE PayPalCaptureId IS NOT NULL;
            CREATE TABLE ShopOrderItems (
                ShopOrderItemId int IDENTITY(1,1) NOT NULL PRIMARY KEY,
                ShopOrderId int NOT NULL, ShopProductId int NOT NULL,
                ProductName nvarchar(160) NOT NULL, Quantity int NOT NULL, UnitPriceJod decimal(18,2) NOT NULL,
                CONSTRAINT FK_ShopOrderItems_ShopOrders_ShopOrderId FOREIGN KEY (ShopOrderId) REFERENCES ShopOrders(ShopOrderId),
                CONSTRAINT FK_ShopOrderItems_ShopProducts_ShopProductId FOREIGN KEY (ShopProductId) REFERENCES ShopProducts(ShopProductId)
            );
            CREATE INDEX IX_ShopOrderItems_ShopOrderId ON ShopOrderItems(ShopOrderId);
            CREATE INDEX IX_ShopOrderItems_ShopProductId ON ShopOrderItems(ShopProductId);
            CREATE TABLE ShopCartItems (
                ShopCartItemId int IDENTITY(1,1) NOT NULL PRIMARY KEY,
                UserId nvarchar(450) NOT NULL, ShopProductId int NOT NULL, Quantity int NOT NULL,
                CONSTRAINT FK_ShopCartItems_ShopProducts_ShopProductId FOREIGN KEY (ShopProductId) REFERENCES ShopProducts(ShopProductId) ON DELETE CASCADE
            );
            CREATE UNIQUE INDEX IX_ShopCartItems_UserId_ShopProductId ON ShopCartItems(UserId, ShopProductId);
            CREATE INDEX IX_ShopCartItems_ShopProductId ON ShopCartItems(ShopProductId);
            """);
    }

    protected override void Down(MigrationBuilder m)
    {
        m.Sql("DROP TABLE ShopCartItems; DROP TABLE ShopOrderItems; DROP TABLE ShopOrders; DROP TABLE ShopProductImages; DROP TABLE ShopProducts;");
    }
}
