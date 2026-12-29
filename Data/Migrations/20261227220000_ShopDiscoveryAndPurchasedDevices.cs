using HomeMindOrange1.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace HomeMindOrange1.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261227220000_ShopDiscoveryAndPurchasedDevices")]
public class ShopDiscoveryAndPurchasedDevices : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        // Separate SQL batches: SQL Server binds column names when compiling a batch.
        m.Sql("""
            ALTER TABLE ShopProducts ADD CategoryId int NULL, Specifications nvarchar(3000) NOT NULL CONSTRAINT DF_ShopProducts_Specifications DEFAULT N'', WarrantyMonths int NULL;
            ALTER TABLE Devices ADD ShopOrderItemId int NULL, ShopOrderUnit int NULL;
            ALTER TABLE ShopOrderItems ADD CategoryId int NULL, ManufacturerId int NOT NULL CONSTRAINT DF_ShopOrderItems_ManufacturerId DEFAULT 0, ModelNumber nvarchar(80) NULL, WarrantyMonths int NULL;
            """);
        m.Sql("""
            ALTER TABLE ShopProducts ADD CONSTRAINT FK_ShopProducts_Categories_CategoryId FOREIGN KEY (CategoryId) REFERENCES Categories(CategoryId);
            CREATE INDEX IX_ShopProducts_CategoryId ON ShopProducts(CategoryId);
            CREATE UNIQUE INDEX IX_Devices_ShopOrderItemId_ShopOrderUnit ON Devices(ShopOrderItemId, ShopOrderUnit) WHERE ShopOrderItemId IS NOT NULL AND ShopOrderUnit IS NOT NULL;
            CREATE TABLE ShopFavorites (ShopFavoriteId int IDENTITY(1,1) NOT NULL PRIMARY KEY, UserId nvarchar(450) NOT NULL, ShopProductId int NOT NULL,
                CONSTRAINT FK_ShopFavorites_ShopProducts_ShopProductId FOREIGN KEY (ShopProductId) REFERENCES ShopProducts(ShopProductId) ON DELETE CASCADE);
            """);
        m.Sql("""
            CREATE UNIQUE INDEX IX_ShopFavorites_UserId_ShopProductId ON ShopFavorites(UserId, ShopProductId);
            CREATE INDEX IX_ShopFavorites_ShopProductId ON ShopFavorites(ShopProductId);
            """);
    }

    protected override void Down(MigrationBuilder m)
    {
        m.Sql("""
            DROP TABLE ShopFavorites;
            DROP INDEX IX_Devices_ShopOrderItemId_ShopOrderUnit ON Devices;
            ALTER TABLE ShopProducts DROP CONSTRAINT FK_ShopProducts_Categories_CategoryId;
            DROP INDEX IX_ShopProducts_CategoryId ON ShopProducts;
            ALTER TABLE ShopOrderItems DROP CONSTRAINT DF_ShopOrderItems_ManufacturerId;
            ALTER TABLE ShopProducts DROP CONSTRAINT DF_ShopProducts_Specifications;
            """);
        m.Sql("""
            ALTER TABLE Devices DROP COLUMN ShopOrderItemId, ShopOrderUnit;
            ALTER TABLE ShopOrderItems DROP COLUMN CategoryId, ModelNumber, WarrantyMonths, ManufacturerId;
            ALTER TABLE ShopProducts DROP COLUMN CategoryId, WarrantyMonths, Specifications;
            """);
    }
}
