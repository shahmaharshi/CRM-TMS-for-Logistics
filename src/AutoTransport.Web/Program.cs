using AutoTransport.Application.Interfaces;
using AutoTransport.Infrastructure.Persistence;
using AutoTransport.Infrastructure.Repositories;
using AutoTransport.Infrastructure.Services;
using AutoTransport.Web.Hubs;
using AutoTransport.Infrastructure.ExternalApis;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSignalR();

// Session (used for auth)
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(8);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

// Tenant-scoped DbContext
builder.Services.AddScoped<ITenantContext, TenantContext>();
builder.Services.AddScoped<AppDbContext>(sp =>
{
    var tenant = sp.GetRequiredService<ITenantContext>();
    var opts = new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
        .Options;
    return new AppDbContext(opts, tenant.TenantId);
});

// Repositories
builder.Services.AddScoped<ILeadRepository, LeadRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IDispatchRepository, DispatchRepository>();
builder.Services.AddScoped<ICarrierRepository, CarrierRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IInvoiceRepository, InvoiceRepository>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();

// Services
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();

// External API services
builder.Services.AddHttpClient<FmcsaService>();
builder.Services.AddHttpClient<GoogleMapsService>();
builder.Services.AddHttpClient<SuperDispatchService>();
builder.Services.AddScoped<PdfQuoteService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Auto-migrate + seed demo data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    await SeedDemoDataAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher>());
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.MapControllerRoute(name: "default", pattern: "{controller=Account}/{action=Login}/{id?}");
app.MapHub<NotificationHub>("/hubs/notifications");

app.Run();

static async Task SeedDemoDataAsync(AppDbContext db, IPasswordHasher hasher)
{
    if (db.Users.IgnoreQueryFilters().Any()) return;

    var tenantId = "demo";
    var adminUser = AutoTransport.Domain.Entities.AppUser.Create(tenantId, "Admin User", "admin@demo.com", hasher.Hash("Admin123!"), AutoTransport.Domain.Enums.UserRole.Admin);
    var dispUser = AutoTransport.Domain.Entities.AppUser.Create(tenantId, "Sarah Dispatcher", "dispatcher@demo.com", hasher.Hash("Demo123!"), AutoTransport.Domain.Enums.UserRole.Dispatcher);
    var salesUser = AutoTransport.Domain.Entities.AppUser.Create(tenantId, "Mike Sales", "sales@demo.com", hasher.Hash("Demo123!"), AutoTransport.Domain.Enums.UserRole.SalesRep);
    db.Users.AddRange(adminUser, dispUser, salesUser);

    var carrier1 = AutoTransport.Domain.Entities.Carrier.Create(tenantId, "FastLane Transport", "Bob Driver", "bob@fastlane.com", "(312) 555-1001", "1234567", "MC-111222");
    carrier1.UpdateInsurance("State Farm", DateTime.UtcNow.AddYears(1));
    var carrier2 = AutoTransport.Domain.Entities.Carrier.Create(tenantId, "CrossCountry Haulers", "Alice Smith", "alice@crosscountry.com", "(773) 555-2002", "7654321", "MC-333444");
    carrier2.UpdateInsurance("Allstate", DateTime.UtcNow.AddMonths(6));
    db.Carriers.AddRange(carrier1, carrier2);

    var lead1 = AutoTransport.Domain.Entities.Lead.Create(tenantId, "James Wilson", "james@example.com", "(555) 100-2001", "Chicago, IL", "60601", "Los Angeles, CA", "90001", "Toyota", "Camry", 2021, "Sedan", true, AutoTransport.Domain.Enums.LeadSource.Website);
    var lead2 = AutoTransport.Domain.Entities.Lead.Create(tenantId, "Emma Johnson", "emma@example.com", "(555) 100-3003", "New York, NY", "10001", "Miami, FL", "33101", "Honda", "Accord", 2020, "Sedan", true, AutoTransport.Domain.Enums.LeadSource.Phone);
    lead2.SetQuote(950);
    db.Leads.AddRange(lead1, lead2);

    await db.SaveChangesAsync();
}
