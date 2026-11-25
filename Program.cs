using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using HomeMindOrange1.Models;
using HomeMindOrange1.Services;
using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

// Send users to our own login page instead of the default Identity UI
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/login";
    options.AccessDeniedPath = "/login";
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.SlidingExpiration = true;
});

builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient<OllamaService>();
builder.Services.AddScoped<AiPromptService>();
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(
        Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "HOMEmind", "Keys")))
    .SetApplicationName("HOMEmind");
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
            MonthlyPrice = 20m,
            Currency = "JOD",
            TrialDays = 30,
            IsActive = true
        });
    }

    if (!await db.ProviderPlans.AnyAsync(p => p.ProviderType == "ServiceCenter"))
    {
        db.ProviderPlans.Add(new ProviderPlan
        {
            Name = "Agent Monthly",
            ProviderType = "ServiceCenter",
            MonthlyPrice = 30m,
            Currency = "JOD",
            TrialDays = 30,
            IsActive = true
        });
    }

    await db.SaveChangesAsync();
    // Create the initial Admin account in Development only
    if (app.Environment.IsDevelopment())
    {
        var adminEmail =
            Environment.GetEnvironmentVariable("HOMEMIND_ADMIN_EMAIL");

        var adminPassword =
            Environment.GetEnvironmentVariable("HOMEMIND_ADMIN_PASSWORD");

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

app.UseAuthentication();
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