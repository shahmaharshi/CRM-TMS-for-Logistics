using AutoTransport.Application.Interfaces;
using AutoTransport.Domain.Entities;
using AutoTransport.Domain.Enums;
using AutoTransport.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AutoTransport.Infrastructure.Repositories;

public class LeadRepository : ILeadRepository
{
    private readonly AppDbContext _ctx;
    public LeadRepository(AppDbContext ctx) => _ctx = ctx;
    public async Task<Lead?> GetByIdAsync(Guid id, CancellationToken ct = default) => await _ctx.Leads.FirstOrDefaultAsync(x => x.Id == id, ct);
    public async Task<IEnumerable<Lead>> GetAllAsync(CancellationToken ct = default) => await _ctx.Leads.OrderByDescending(x => x.CreatedAt).ToListAsync(ct);
    public async Task<IEnumerable<Lead>> GetByStatusAsync(LeadStatus status, CancellationToken ct = default) => await _ctx.Leads.Where(x => x.Status == status).OrderByDescending(x => x.CreatedAt).ToListAsync(ct);
    public async Task<IEnumerable<Lead>> GetByAssignedUserAsync(string userId, CancellationToken ct = default) => await _ctx.Leads.Where(x => x.AssignedToUserId == userId).ToListAsync(ct);
    public async Task<int> CountAsync(CancellationToken ct = default) => await _ctx.Leads.CountAsync(ct);
    public async Task<int> CountByStatusAsync(LeadStatus status, CancellationToken ct = default) => await _ctx.Leads.CountAsync(x => x.Status == status, ct);
    public async Task AddAsync(Lead lead, CancellationToken ct = default) => await _ctx.Leads.AddAsync(lead, ct);
    public Task UpdateAsync(Lead lead, CancellationToken ct = default) { _ctx.Leads.Update(lead); return Task.CompletedTask; }
    public async Task SaveChangesAsync(CancellationToken ct = default) => await _ctx.SaveChangesAsync(ct);
}

public class OrderRepository : IOrderRepository
{
    private readonly AppDbContext _ctx;
    public OrderRepository(AppDbContext ctx) => _ctx = ctx;
    public async Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default) => await _ctx.Orders.FirstOrDefaultAsync(x => x.Id == id, ct);
    public async Task<Order?> GetByOrderNumberAsync(string orderNumber, CancellationToken ct = default) => await _ctx.Orders.FirstOrDefaultAsync(x => x.OrderNumber == orderNumber, ct);
    public async Task<IEnumerable<Order>> GetAllAsync(CancellationToken ct = default) => await _ctx.Orders.OrderByDescending(x => x.CreatedAt).ToListAsync(ct);
    public async Task<IEnumerable<Order>> GetByStatusAsync(OrderStatus status, CancellationToken ct = default) => await _ctx.Orders.Where(x => x.Status == status).ToListAsync(ct);
    public async Task<int> CountAsync(CancellationToken ct = default) => await _ctx.Orders.CountAsync(ct);
    public async Task<decimal> GetTotalRevenueAsync(CancellationToken ct = default) => await _ctx.Orders.Where(x => x.Status == OrderStatus.Delivered).SumAsync(x => x.QuotedPrice, ct);
    public async Task<decimal> GetMonthlyRevenueAsync(int year, int month, CancellationToken ct = default) => await _ctx.Orders.Where(x => x.Status == OrderStatus.Delivered && x.CreatedAt.Year == year && x.CreatedAt.Month == month).SumAsync(x => x.QuotedPrice, ct);
    public async Task AddAsync(Order order, CancellationToken ct = default) => await _ctx.Orders.AddAsync(order, ct);
    public Task UpdateAsync(Order order, CancellationToken ct = default) { _ctx.Orders.Update(order); return Task.CompletedTask; }
    public async Task SaveChangesAsync(CancellationToken ct = default) => await _ctx.SaveChangesAsync(ct);
}

public class DispatchRepository : IDispatchRepository
{
    private readonly AppDbContext _ctx;
    public DispatchRepository(AppDbContext ctx) => _ctx = ctx;
    public async Task<Dispatch?> GetByIdAsync(Guid id, CancellationToken ct = default) => await _ctx.Dispatches.FirstOrDefaultAsync(x => x.Id == id, ct);
    public async Task<Dispatch?> GetByOrderIdAsync(Guid orderId, CancellationToken ct = default) => await _ctx.Dispatches.FirstOrDefaultAsync(x => x.OrderId == orderId, ct);
    public async Task<Dispatch?> GetByTrackingNumberAsync(string tracking, CancellationToken ct = default) => await _ctx.Dispatches.FirstOrDefaultAsync(x => x.TrackingNumber == tracking, ct);
    public async Task<IEnumerable<Dispatch>> GetAllAsync(CancellationToken ct = default) => await _ctx.Dispatches.OrderByDescending(x => x.CreatedAt).ToListAsync(ct);
    public async Task<IEnumerable<Dispatch>> GetByStatusAsync(DispatchStatus status, CancellationToken ct = default) => await _ctx.Dispatches.Where(x => x.Status == status).ToListAsync(ct);
    public async Task<IEnumerable<Dispatch>> GetByCarrierAsync(Guid carrierId, CancellationToken ct = default) => await _ctx.Dispatches.Where(x => x.CarrierId == carrierId).ToListAsync(ct);
    public async Task<int> CountByStatusAsync(DispatchStatus status, CancellationToken ct = default) => await _ctx.Dispatches.CountAsync(x => x.Status == status, ct);
    public async Task AddAsync(Dispatch dispatch, CancellationToken ct = default) => await _ctx.Dispatches.AddAsync(dispatch, ct);
    public Task UpdateAsync(Dispatch dispatch, CancellationToken ct = default) { _ctx.Dispatches.Update(dispatch); return Task.CompletedTask; }
    public async Task SaveChangesAsync(CancellationToken ct = default) => await _ctx.SaveChangesAsync(ct);
}

public class CarrierRepository : ICarrierRepository
{
    private readonly AppDbContext _ctx;
    public CarrierRepository(AppDbContext ctx) => _ctx = ctx;
    public async Task<Carrier?> GetByIdAsync(Guid id, CancellationToken ct = default) => await _ctx.Carriers.FirstOrDefaultAsync(x => x.Id == id, ct);
    public async Task<IEnumerable<Carrier>> GetAllAsync(CancellationToken ct = default) => await _ctx.Carriers.OrderBy(x => x.Name).ToListAsync(ct);
    public async Task<IEnumerable<Carrier>> GetActiveAsync(CancellationToken ct = default) => await _ctx.Carriers.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync(ct);
    public async Task<IEnumerable<Carrier>> GetExpiredInsuranceAsync(CancellationToken ct = default) => await _ctx.Carriers.Where(x => x.InsuranceExpiry.HasValue && x.InsuranceExpiry.Value < DateTime.UtcNow).ToListAsync(ct);
    public async Task AddAsync(Carrier carrier, CancellationToken ct = default) => await _ctx.Carriers.AddAsync(carrier, ct);
    public Task UpdateAsync(Carrier carrier, CancellationToken ct = default) { _ctx.Carriers.Update(carrier); return Task.CompletedTask; }
    public async Task SaveChangesAsync(CancellationToken ct = default) => await _ctx.SaveChangesAsync(ct);
}

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _ctx;
    public UserRepository(AppDbContext ctx) => _ctx = ctx;
    public async Task<AppUser?> GetByIdAsync(Guid id, CancellationToken ct = default) => await _ctx.Users.FirstOrDefaultAsync(x => x.Id == id, ct);
    public async Task<AppUser?> GetByEmailAsync(string email, string tenantId, CancellationToken ct = default) => await _ctx.Users.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Email == email && x.TenantId == tenantId, ct);
    public async Task<IEnumerable<AppUser>> GetAllAsync(CancellationToken ct = default) => await _ctx.Users.OrderBy(x => x.FullName).ToListAsync(ct);
    public async Task AddAsync(AppUser user, CancellationToken ct = default) => await _ctx.Users.AddAsync(user, ct);
    public Task UpdateAsync(AppUser user, CancellationToken ct = default) { _ctx.Users.Update(user); return Task.CompletedTask; }
    public async Task SaveChangesAsync(CancellationToken ct = default) => await _ctx.SaveChangesAsync(ct);
}

public class InvoiceRepository : IInvoiceRepository
{
    private readonly AppDbContext _ctx;
    public InvoiceRepository(AppDbContext ctx) => _ctx = ctx;
    public async Task<Invoice?> GetByIdAsync(Guid id, CancellationToken ct = default) => await _ctx.Invoices.FirstOrDefaultAsync(x => x.Id == id, ct);
    public async Task<Invoice?> GetByOrderIdAsync(Guid orderId, CancellationToken ct = default) => await _ctx.Invoices.FirstOrDefaultAsync(x => x.OrderId == orderId, ct);
    public async Task<IEnumerable<Invoice>> GetAllAsync(CancellationToken ct = default) => await _ctx.Invoices.OrderByDescending(x => x.CreatedAt).ToListAsync(ct);
    public async Task AddAsync(Invoice invoice, CancellationToken ct = default) => await _ctx.Invoices.AddAsync(invoice, ct);
    public Task UpdateAsync(Invoice invoice, CancellationToken ct = default) { _ctx.Invoices.Update(invoice); return Task.CompletedTask; }
    public async Task SaveChangesAsync(CancellationToken ct = default) => await _ctx.SaveChangesAsync(ct);
}

public class AuditLogRepository : IAuditLogRepository
{
    private readonly AppDbContext _ctx;
    public AuditLogRepository(AppDbContext ctx) => _ctx = ctx;
    public async Task AddAsync(AuditLog log, CancellationToken ct = default) => await _ctx.AuditLogs.AddAsync(log, ct);
    public async Task<IEnumerable<AuditLog>> GetByEntityAsync(string entityName, string entityId, CancellationToken ct = default) => await _ctx.AuditLogs.Where(x => x.EntityName == entityName && x.EntityId == entityId).OrderByDescending(x => x.CreatedAt).ToListAsync(ct);
    public async Task<IEnumerable<AuditLog>> GetRecentAsync(int count = 50, CancellationToken ct = default) => await _ctx.AuditLogs.OrderByDescending(x => x.CreatedAt).Take(count).ToListAsync(ct);
    public async Task SaveChangesAsync(CancellationToken ct = default) => await _ctx.SaveChangesAsync(ct);
}
