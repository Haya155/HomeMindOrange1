
using HomeMindOrange1.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HomeMindOrange1.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<BusinessVerificationDocument> BusinessVerificationDocuments => Set<BusinessVerificationDocument>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Manufacturer> Manufacturers => Set<Manufacturer>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<CompanyLocation> CompanyLocations => Set<CompanyLocation>();
    public DbSet<ServiceCenter> ServiceCenters => Set<ServiceCenter>();
    public DbSet<ServiceCenterBrand> ServiceCenterBrands => Set<ServiceCenterBrand>();
    public DbSet<Technician> Technicians => Set<Technician>();
    public DbSet<TechnicianCategory> TechnicianCategorys => Set<TechnicianCategory>();

    public DbSet<AIConversation> AIConversations => Set<AIConversation>();
    public DbSet<AIMessage> AIMessages => Set<AIMessage>();
    public DbSet<AIPlan> AIPlans => Set<AIPlan>();
    public DbSet<AISubscription> AISubscriptions => Set<AISubscription>();
    public DbSet<AIUsageLog> AIUsageLogs => Set<AIUsageLog>();

    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<RequestStatusHistory> RequestStatusHistories => Set<RequestStatusHistory>();

    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Review> Reviews => Set<Review>();

    public DbSet<ProviderPlan> ProviderPlans => Set<ProviderPlan>();
    public DbSet<ProviderSubscription> ProviderSubscriptions => Set<ProviderSubscription>();
    public DbSet<SubscriptionPayment> SubscriptionPayments => Set<SubscriptionPayment>();

    public DbSet<ServiceEstimate> ServiceEstimates => Set<ServiceEstimate>();
    public DbSet<ServiceEstimateItem> ServiceEstimateItems => Set<ServiceEstimateItem>();

    public DbSet<ServiceInvoice> ServiceInvoices => Set<ServiceInvoice>();
    public DbSet<ServiceInvoiceItem> ServiceInvoiceItems => Set<ServiceInvoiceItem>();

    public DbSet<WarrantyClaim> WarrantyClaims => Set<WarrantyClaim>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<WarrantyAlert> WarrantyAlerts => Set<WarrantyAlert>();

    // Reports submitted after a completed service
    public DbSet<ServiceProblemReport> ServiceProblemReports
        => Set<ServiceProblemReport>();

    public DbSet<SubscriptionTransaction> SubscriptionTransactions => Set<SubscriptionTransaction>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<SubscriptionTransaction>().Property(x => x.Amount).HasPrecision(18, 3);
        builder.Entity<SubscriptionTransaction>().HasIndex(x => new { x.UserId, x.CreatedAt });
        builder.Entity<WarrantyAlert>().HasIndex(x => new { x.DeviceId, x.Milestone, x.WarrantyDate, x.OwnerKey }).IsUnique();
        builder.Entity<WarrantyAlert>().Property(x => x.Milestone).HasMaxLength(32).IsRequired();
        builder.Entity<WarrantyAlert>().Property(x => x.OwnerKey).HasMaxLength(450).IsRequired();

        builder.Entity<AIPlan>().Property(x => x.MonthlyPrice).HasPrecision(18, 2);
        builder.Entity<AIPlan>().HasIndex(x => x.IsPremium).IsUnique();
        builder.Entity<AISubscription>().HasIndex(x => x.UserId).IsUnique();
        builder.Entity<AIUsageLog>().HasIndex(x => new { x.UserId, x.CreatedAt });

        // ================= COMPOSITE KEYS =================

        builder.Entity<TechnicianCategory>()
            .HasKey(x => new { x.TechnicianId, x.CategoryId });

        builder.Entity<ServiceCenterBrand>()
            .HasKey(x => new { x.ServiceCenterId, x.ManufacturerId });

        builder.Entity<BusinessVerificationDocument>(d =>
        {
            d.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.NoAction);
            d.HasOne(x => x.ServiceCenter).WithMany().HasForeignKey(x => x.ServiceCenterId).OnDelete(DeleteBehavior.NoAction);
            d.HasOne(x => x.Manufacturer).WithMany().HasForeignKey(x => x.ManufacturerId).OnDelete(DeleteBehavior.NoAction);
            d.HasOne(x => x.AuthorizedBrand).WithMany().HasForeignKey(x => new { x.ServiceCenterId, x.ManufacturerId }).OnDelete(DeleteBehavior.NoAction);
            d.ToTable(t => t.HasCheckConstraint("CK_BusinessDocument_Owner", "([CompanyId] IS NOT NULL AND [ServiceCenterId] IS NULL) OR ([CompanyId] IS NULL AND [ServiceCenterId] IS NOT NULL)"));
            d.ToTable(t => t.HasCheckConstraint("CK_BusinessDocument_Brand", "([Kind] = 'BrandAuthorization' AND [ServiceCenterId] IS NOT NULL AND [ManufacturerId] IS NOT NULL) OR ([Kind] <> 'BrandAuthorization' AND [ManufacturerId] IS NULL)"));
        });

        // ================= ONE-TO-ONE RELATIONSHIPS =================

        builder.Entity<Payment>()
            .HasOne(x => x.ServiceRequest)
            .WithOne(x => x.Payment)
            .HasForeignKey<Payment>(x => x.ServiceRequestId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<Review>()
            .HasOne(x => x.ServiceRequest)
            .WithOne(x => x.Review)
            .HasForeignKey<Review>(x => x.ServiceRequestId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<ServiceInvoice>()
            .HasOne(x => x.ServiceRequest)
            .WithOne(x => x.Invoice)
            .HasForeignKey<ServiceInvoice>(x => x.ServiceRequestId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<WarrantyClaim>()
            .HasOne(x => x.ServiceRequest)
            .WithOne(x => x.WarrantyClaim)
            .HasForeignKey<WarrantyClaim>(x => x.ServiceRequestId)
            .OnDelete(DeleteBehavior.NoAction);

        // One service request can have one problem report
        builder.Entity<ServiceProblemReport>()
            .HasOne(x => x.ServiceRequest)
            .WithOne(x => x.ProblemReport)
            .HasForeignKey<ServiceProblemReport>(x => x.ServiceRequestId)
            .OnDelete(DeleteBehavior.NoAction);

        // ================= SERVICE REQUEST RELATIONSHIPS =================

        builder.Entity<ServiceRequest>()
            .HasOne(x => x.Conversation)
            .WithMany(x => x.ServiceRequests)
            .HasForeignKey(x => x.ConversationId)
            .OnDelete(DeleteBehavior.NoAction);

        // ================= DELETE BEHAVIOR =================

        // Disable cascades only for HOMEmind entities.
        // Preserve Identity's own schema behavior.
        foreach (var entity in builder.Model.GetEntityTypes()
                     .Where(e => e.ClrType?.Namespace == typeof(Device).Namespace))
        {
            foreach (var fk in entity.GetForeignKeys())
            {
                fk.DeleteBehavior = DeleteBehavior.NoAction;
            }
        }

        // ================= DECIMAL PRECISION =================

        builder.Entity<Payment>()
            .Property(x => x.Amount)
            .HasPrecision(18, 2);

        builder.Entity<ProviderPlan>()
            .Property(x => x.MonthlyPrice)
            .HasPrecision(18, 2);

        builder.Entity<Device>()
            .Property(x => x.PurchasePrice)
            .HasPrecision(18, 2);

        builder.Entity<SubscriptionPayment>()
            .Property(x => x.Amount)
            .HasPrecision(18, 2);

        builder.Entity<ServiceEstimate>()
            .Property(x => x.EstimatedAmount)
            .HasPrecision(18, 2);

        builder.Entity<ServiceEstimate>()
            .Property(x => x.LaborCost)
            .HasPrecision(18, 2);

        builder.Entity<ServiceEstimate>()
            .Property(x => x.PartsCost)
            .HasPrecision(18, 2);

        builder.Entity<ServiceEstimateItem>()
            .Property(x => x.UnitPrice)
            .HasPrecision(18, 2);

        builder.Entity<ServiceInvoice>()
            .Property(x => x.TotalAmount)
            .HasPrecision(18, 2);

        builder.Entity<ServiceInvoiceItem>()
            .Property(x => x.UnitPrice)
            .HasPrecision(18, 2);

        // ================= CHECK CONSTRAINTS =================

        builder.Entity<Review>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Review_Rating",
                "[Rating] BETWEEN 1 AND 5"));

        builder.Entity<Device>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Device_Owner",
                "([UserId] IS NOT NULL AND [CompanyId] IS NULL) OR " +
                "([UserId] IS NULL AND [CompanyId] IS NOT NULL)"));

        builder.Entity<Device>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Device_Location",
                "[CompanyLocationId] IS NULL OR [CompanyId] IS NOT NULL"));

        builder.Entity<ProviderSubscription>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Subscription_Owner",
                "(CASE WHEN [TechnicianId] IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN [ServiceCenterId] IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN [CompanyId] IS NOT NULL THEN 1 ELSE 0 END) = 1"));

        builder.Entity<Technician>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Technician_Type",
                "[TechnicianType] IN ('Independent','Authorized')"));

        builder.Entity<ServiceRequest>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_ServiceRequest_Status",
                "[RequestStatus] IN " +
                "('Pending','Assigned','InProgress','WaitingApproval'," +
                "'Completed','Cancelled','Escalated')"));

        builder.Entity<ServiceRequest>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_ServiceRequest_Warranty",
                "[WarrantyStatus] IN ('UnderWarranty','Expired')"));

        // ================= INDEXES =================
        builder.Entity<Company>().HasIndex(x => x.UserId).IsUnique();
        builder.Entity<ServiceCenter>().HasIndex(x => x.UserId).IsUnique();
        builder.Entity<Technician>().HasIndex(x => x.UserId).IsUnique().HasFilter("[UserId] IS NOT NULL");

        builder.Entity<ProviderPlan>()
            .HasIndex(x => x.ProviderType);
    }
}
