using AutoTransport.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoTransport.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    private readonly string _tenantId;

    public AppDbContext(DbContextOptions<AppDbContext> options, string tenantId = "") : base(options)
    {
        _tenantId = tenantId;
    }

    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<OrderVehicle> OrderVehicles => Set<OrderVehicle>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<QuoteVehicle> QuoteVehicles => Set<QuoteVehicle>();
    public DbSet<PricingRule> PricingRules => Set<PricingRule>();
    public DbSet<SuperDispatchLoad> SuperDispatchLoads => Set<SuperDispatchLoad>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Dispatch> Dispatches => Set<Dispatch>();
    public DbSet<Carrier> Carriers => Set<Carrier>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder m)
    {
        // Global Query Filters — multi-tenant isolation
        if (!string.IsNullOrEmpty(_tenantId))
        {
            m.Entity<Lead>().HasQueryFilter(e => e.TenantId == _tenantId);
            m.Entity<Order>().HasQueryFilter(e => e.TenantId == _tenantId);
            m.Entity<Dispatch>().HasQueryFilter(e => e.TenantId == _tenantId);
            m.Entity<Carrier>().HasQueryFilter(e => e.TenantId == _tenantId);
            m.Entity<AppUser>().HasQueryFilter(e => e.TenantId == _tenantId);
            m.Entity<Invoice>().HasQueryFilter(e => e.TenantId == _tenantId);
            m.Entity<AuditLog>().HasQueryFilter(e => e.TenantId == _tenantId);
        }

        m.Entity<Lead>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.CustomerName).IsRequired().HasMaxLength(200);
            e.Property(x => x.CustomerEmail).IsRequired().HasMaxLength(255);
            e.Property(x => x.TenantId).IsRequired().HasMaxLength(100);
            e.Property(x => x.Status).HasConversion<string>();
            e.Property(x => x.Source).HasConversion<string>();
            e.Property(x => x.QuotedPrice).HasColumnType("decimal(18,2)");
            e.HasIndex(x => new { x.TenantId, x.Status });
            e.HasIndex(x => x.CustomerEmail);
        });

        m.Entity<Order>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.OrderNumber).IsRequired().HasMaxLength(50);
            e.Property(x => x.TenantId).IsRequired().HasMaxLength(100);
            e.Property(x => x.Status).HasConversion<string>();
            e.Property(x => x.QuotedPrice).HasColumnType("decimal(18,2)");
            e.Property(x => x.CarrierPay).HasColumnType("decimal(18,2)");
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => new { x.TenantId, x.Status });
            e.HasIndex(x => x.OrderNumber).IsUnique();
            e.HasIndex(x => x.LeadId);
        });

        m.Entity<Dispatch>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantId).IsRequired().HasMaxLength(100);
            e.Property(x => x.Status).HasConversion<string>();
            e.HasIndex(x => new { x.TenantId, x.Status });
            e.HasIndex(x => x.TrackingNumber).IsUnique();
            e.HasIndex(x => x.OrderId);
        });

        m.Entity<Carrier>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantId).IsRequired().HasMaxLength(100);
            e.Property(x => x.Rating).HasColumnType("decimal(3,2)");
            e.HasIndex(x => new { x.TenantId, x.IsActive });
        });

        m.Entity<AppUser>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantId).IsRequired().HasMaxLength(100);
            e.Property(x => x.Email).IsRequired().HasMaxLength(255);
            e.Property(x => x.Role).HasConversion<string>();
            e.HasIndex(x => new { x.TenantId, x.Email }).IsUnique();
        });

        m.Entity<Invoice>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantId).IsRequired().HasMaxLength(100);
            e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            e.Property(x => x.TaxAmount).HasColumnType("decimal(18,2)");
            e.Property(x => x.TotalAmount).HasColumnType("decimal(18,2)");
            e.Property(x => x.Status).HasConversion<string>();
            e.HasIndex(x => x.InvoiceNumber).IsUnique();
        });

        m.Entity<AuditLog>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantId).IsRequired().HasMaxLength(100);
            e.HasIndex(x => new { x.TenantId, x.EntityName, x.EntityId });
            e.HasIndex(x => x.CreatedAt);
        });
        m.Entity<OrderVehicle>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantId).IsRequired().HasMaxLength(100);
            e.Property(x => x.VehiclePrice).HasColumnType("decimal(18,2)");
            e.Property(x => x.InspectionStatus).HasConversion<string>();
            if (!string.IsNullOrEmpty(_tenantId)) e.HasQueryFilter(x => x.TenantId == _tenantId);
            e.HasIndex(x => x.OrderId);
        });

        m.Entity<Quote>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantId).IsRequired().HasMaxLength(100);
            e.Property(x => x.BaseAmount).HasColumnType("decimal(18,2)");
            e.Property(x => x.TotalAmount).HasColumnType("decimal(18,2)");
            e.Property(x => x.Adjustments).HasColumnType("decimal(18,2)");
            e.Property(x => x.Status).HasConversion<string>();
            if (!string.IsNullOrEmpty(_tenantId)) e.HasQueryFilter(x => x.TenantId == _tenantId);
            e.HasMany(x => x.Vehicles).WithOne().HasForeignKey(x => x.QuoteId).OnDelete(DeleteBehavior.Cascade);
        });

        m.Entity<QuoteVehicle>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.Price).HasColumnType("decimal(18,2)");
        });

        m.Entity<PricingRule>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantId).IsRequired().HasMaxLength(100);
            e.Property(x => x.BaseRatePerMile).HasColumnType("decimal(18,4)");
            e.Property(x => x.MinimumCharge).HasColumnType("decimal(18,2)");
            e.Property(x => x.SedanMultiplier).HasColumnType("decimal(5,2)");
            e.Property(x => x.SuvMultiplier).HasColumnType("decimal(5,2)");
            e.Property(x => x.TruckMultiplier).HasColumnType("decimal(5,2)");
            e.Property(x => x.VanMultiplier).HasColumnType("decimal(5,2)");
            e.Property(x => x.NonRunningAdder).HasColumnType("decimal(18,2)");
            e.Property(x => x.EnclosedAdder).HasColumnType("decimal(18,2)");
            if (!string.IsNullOrEmpty(_tenantId)) e.HasQueryFilter(x => x.TenantId == _tenantId);
        });

        m.Entity<SuperDispatchLoad>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantId).IsRequired().HasMaxLength(100);
            e.Property(x => x.Price).HasColumnType("decimal(18,2)");
            if (!string.IsNullOrEmpty(_tenantId)) e.HasQueryFilter(x => x.TenantId == _tenantId);
            e.HasIndex(x => x.SuperDispatchId);
        });

    }
}
