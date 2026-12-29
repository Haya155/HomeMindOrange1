using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace HomeMindOrange1.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261228210000_ShopReviewsAndInvoiceSignatures")]
public class ShopReviewsAndInvoiceSignatures : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        m.Sql("""
            CREATE TABLE ShopProductReviews (
              ShopProductReviewId int IDENTITY(1,1) NOT NULL PRIMARY KEY,
              ShopProductId int NOT NULL, UserId nvarchar(450) NOT NULL,
              Rating int NOT NULL, Comment nvarchar(1000) NOT NULL, UpdatedAt datetime2 NOT NULL,
              CONSTRAINT FK_ShopProductReviews_ShopProducts FOREIGN KEY (ShopProductId) REFERENCES ShopProducts(ShopProductId),
              CONSTRAINT CK_ShopProductReviews_Rating CHECK (Rating BETWEEN 1 AND 5)
            );
            CREATE UNIQUE INDEX IX_ShopProductReviews_ShopProductId_UserId ON ShopProductReviews(ShopProductId, UserId);
            ALTER TABLE ServiceInvoices ADD CustomerSignature nvarchar(160) NULL, CustomerSignedAt datetime2 NULL,
              TechnicianSignature nvarchar(160) NULL, TechnicianSignedAt datetime2 NULL;
            """);
    }
    protected override void Down(MigrationBuilder m)
    {
        m.Sql("DROP TABLE ShopProductReviews; ALTER TABLE ServiceInvoices DROP COLUMN CustomerSignature, CustomerSignedAt, TechnicianSignature, TechnicianSignedAt;");
    }
}
