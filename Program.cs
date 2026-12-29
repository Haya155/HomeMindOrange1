using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using HomeMindOrange1.Models;
using HomeMindOrange1.Services;
using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString)
        // The warranty migration was authored manually because the design-time
        // host cannot write to this machine's Windows Event Log. Runtime startup
        // still applies the migration through Database.MigrateAsync().
        .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = true;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);

// Send users to our own login page instead of the default Identity UI
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/login";
    options.AccessDeniedPath = "/login";
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.SlidingExpiration = true;
});

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<HomeMindOrange1.Filters.BusinessVerificationFilter>();
    options.Filters.Add<HomeMindOrange1.Filters.ServiceCenterSubscriptionFilter>();
});
builder.Services.AddHttpClient<OllamaService>();
builder.Services.AddHttpClient<PayPalService>(client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddScoped<AiPromptService>();
builder.Services.AddScoped<InvoiceCheckoutService>();
builder.Services.AddScoped<ChatbotDataService>();
builder.Services.AddScoped<ChatbotIntentService>();
builder.Services.AddScoped<ChatbotContextService>();
builder.Services.AddScoped<IEmailService, SmtpEmailService>();
builder.Services.AddScoped<AISubscriptionService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<AuditLogService>();
builder.Services.AddScoped<SmartWarrantyMonitoringService>();
builder.Services.AddHostedService<WarrantyMonitoringWorker>();
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(
        Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "HOMEmind", "Keys")))
    .SetApplicationName("HOMEmind");
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromDays(14);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.Configure<Microsoft.AspNetCore.Builder.RequestLocalizationOptions>(options =>
{
    options.SetDefaultCulture("en").AddSupportedCultures("en", "ar").AddSupportedUICultures("en", "ar");
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    // Apply any pending migrations before seeding
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();

    var roleManager = scope.ServiceProvider
        .GetRequiredService<RoleManager<IdentityRole>>();

    string[] roles =
    {
        "Individual",
        "Technician",
        "ServiceCenter",
        "CompanyAdmin",
        "Admin"
    };

    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(
                new IdentityRole(role));
        }
    }

    // Seed subscription plans once
    if (!await db.ProviderPlans.AnyAsync(p => p.ProviderType == "Technician"))
    {
        db.ProviderPlans.Add(new ProviderPlan
        {
            Name = "Technician Monthly",
            ProviderType = "Technician",
            MonthlyPrice = 30m,
            Currency = "JOD",
            TrialDays = 15,
            IsActive = true
        });
    }

    if (!await db.ProviderPlans.AnyAsync(p => p.ProviderType == "ServiceCenter"))
    {
        db.ProviderPlans.Add(new ProviderPlan
        {
            Name = "Agent Monthly",
            ProviderType = "ServiceCenter",
            MonthlyPrice = 40m,
            Currency = "JOD",
            TrialDays = 15,
            IsActive = true
        });
    }

    if (!await db.ProviderPlans.AnyAsync(p => p.ProviderType == "Company"))
    {
        db.ProviderPlans.Add(new ProviderPlan
        {
            Name = "Company Monthly",
            ProviderType = "Company",
            MonthlyPrice = 50m,
            Currency = "JOD",
            TrialDays = 15,
            IsActive = true
        });
    }

    await db.SaveChangesAsync();
    // Seed AI plans once; preserve future admin changes.
    if (!await db.AIPlans.AnyAsync(p => !p.IsPremium))
        db.AIPlans.Add(new AIPlan
        {
            Name = "Free",
            MonthlyPrice = 0m,
            DailyMessageLimit = 50
        });

    if (!await db.AIPlans.AnyAsync(p => p.IsPremium))
        db.AIPlans.Add(new AIPlan
        {
            Name = "Premium",
            MonthlyPrice = 5m,
            DailyMessageLimit = 250,
            TrialDays = 2,
            IsPremium = true
        });

    await db.SaveChangesAsync();

    // Create a default location only for companies without locations.
    await using (var locationTransaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
    {
        var companiesWithoutLocations = await db.Companies
            .Where(c => !db.CompanyLocations.Any(l => l.CompanyId == c.CompanyId))
            .Select(c => c.CompanyId).ToListAsync();
        foreach (var companyId in companiesWithoutLocations)
        {
            db.CompanyLocations.Add(new CompanyLocation { CompanyId = companyId, Name = "Main Branch" });
        }
        await db.SaveChangesAsync();
        await locationTransaction.CommitAsync();
    }

    // Backfill subscriptions only for companies that never had one.
    var companyPlan = await db.ProviderPlans.FirstOrDefaultAsync(p => p.ProviderType == "Company" && p.IsActive);
    if (companyPlan != null)
    {
        await using var companyTrialTransaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var missingTrials = await db.Companies.Include(c => c.User)
            .Where(c => !db.ProviderSubscriptions.Any(s => s.CompanyId == c.CompanyId))
            .ToListAsync();
        var now = DateTime.UtcNow;
        foreach (var company in missingTrials)
        {
            var start = company.User.CreatedAt ?? now;
            db.ProviderSubscriptions.Add(new ProviderSubscription
            {
                CompanyId = company.CompanyId,
                ProviderPlanId = companyPlan.ProviderPlanId,
                StartDate = start,
                TrialEndDate = start.AddDays(companyPlan.TrialDays),
                IsActive = true
            });
        }
        await db.SaveChangesAsync();
        await companyTrialTransaction.CommitAsync();
    }


    if (app.Environment.IsDevelopment())
    {
        var adminEmail =
            app.Configuration["HOMEMIND_ADMIN_EMAIL"];

        var adminPassword =
            app.Configuration["HOMEMIND_ADMIN_PASSWORD"];

        if (!string.IsNullOrWhiteSpace(adminEmail) &&
            !string.IsNullOrWhiteSpace(adminPassword))
        {
            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var admin = await userManager.FindByEmailAsync(
                adminEmail);

            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    FullName = "HOMEmind Admin",
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true
                };

                var createResult = await userManager.CreateAsync(
                    admin, adminPassword);

                if (!createResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        string.Join("; ",
                            createResult.Errors.Select(e => e.Description)));
                }

                var roleResult = await userManager.AddToRoleAsync(
                    admin, "Admin");

                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Admin role assignment failed.");
                }
            }
            else if (!await userManager.IsInRoleAsync(admin, "Admin"))
            {
                throw new InvalidOperationException(
                    "Admin email is already used by another account.");
            }
        }
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();


app.UseRouting();
app.UseRequestLocalization();

app.UseSession();
// Block the built-in Identity pages: they skip the account type and approval rules.
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/Identity"))
    {
        context.Response.Redirect("/login");
        return;
    }
    await next();
});

app.UseAuthentication();
// Render the branded error page only for empty browser-navigation 404 responses.
app.Use(async (context, next) =>
{
    await next();
    if (context.Response.StatusCode != 404 || context.Response.HasStarted ||
        context.Response.ContentLength is > 0 || !string.IsNullOrEmpty(context.Response.ContentType) ||
        !HttpMethods.IsGet(context.Request.Method) ||
        context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/uploads") ||
        string.Equals(context.Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase) ||
        !context.Request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase))
        return;

    context.Response.ContentLength = null;
    context.Response.Headers["Cache-Control"] = "no-store";
    var actionContext = new Microsoft.AspNetCore.Mvc.ActionContext(context,
        new Microsoft.AspNetCore.Routing.RouteData(),
        new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor());
    var page = new Microsoft.AspNetCore.Mvc.ViewResult
    {
        ViewName = "~/Views/Shared/NotFound.cshtml",
        StatusCode = 404,
        ViewData = new Microsoft.AspNetCore.Mvc.ViewFeatures.ViewDataDictionary(
            new Microsoft.AspNetCore.Mvc.ModelBinding.EmptyModelMetadataProvider(), actionContext.ModelState)
    };
    await page.ExecuteResultAsync(actionContext);
});
app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    if (path.StartsWithSegments("/uploads/devices", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWithSegments("/uploads/service-requests", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWithSegments("/uploads/problem-reports", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Headers["Cache-Control"] = "private, no-store";
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["Cache-Control"] = "private, no-store";
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            return Task.CompletedTask;
        });
        if (!await PrivateUploadAccess.AllowedAsync(context))
        {
            context.Response.StatusCode = context.User.Identity?.IsAuthenticated == true ? 404 : 401;
            return;
        }
    }
    await next();
});
app.UseStaticFiles();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Dashboard}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
