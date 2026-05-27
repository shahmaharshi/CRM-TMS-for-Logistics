using AutoTransport.Domain.Entities;
using AutoTransport.Domain.Enums;

namespace AutoTransport.Application.Interfaces;

public interface ILeadRepository
{
    Task<Lead?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IEnumerable<Lead>> GetAllAsync(CancellationToken ct = default);
    Task<IEnumerable<Lead>> GetByStatusAsync(LeadStatus status, CancellationToken ct = default);
    Task<IEnumerable<Lead>> GetByAssignedUserAsync(string userId, CancellationToken ct = default);
    Task<int> CountAsync(CancellationToken ct = default);
    Task<int> CountByStatusAsync(LeadStatus status, CancellationToken ct = default);
    Task AddAsync(Lead lead, CancellationToken ct = default);
    Task UpdateAsync(Lead lead, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Order?> GetByOrderNumberAsync(string orderNumber, CancellationToken ct = default);
    Task<IEnumerable<Order>> GetAllAsync(CancellationToken ct = default);
    Task<IEnumerable<Order>> GetByStatusAsync(OrderStatus status, CancellationToken ct = default);
    Task<int> CountAsync(CancellationToken ct = default);
    Task<decimal> GetTotalRevenueAsync(CancellationToken ct = default);
    Task<decimal> GetMonthlyRevenueAsync(int year, int month, CancellationToken ct = default);
    Task AddAsync(Order order, CancellationToken ct = default);
    Task UpdateAsync(Order order, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IDispatchRepository
{
    Task<Dispatch?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Dispatch?> GetByOrderIdAsync(Guid orderId, CancellationToken ct = default);
    Task<Dispatch?> GetByTrackingNumberAsync(string trackingNumber, CancellationToken ct = default);
    Task<IEnumerable<Dispatch>> GetAllAsync(CancellationToken ct = default);
    Task<IEnumerable<Dispatch>> GetByStatusAsync(DispatchStatus status, CancellationToken ct = default);
    Task<IEnumerable<Dispatch>> GetByCarrierAsync(Guid carrierId, CancellationToken ct = default);
    Task<int> CountByStatusAsync(DispatchStatus status, CancellationToken ct = default);
    Task AddAsync(Dispatch dispatch, CancellationToken ct = default);
    Task UpdateAsync(Dispatch dispatch, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface ICarrierRepository
{
    Task<Carrier?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IEnumerable<Carrier>> GetAllAsync(CancellationToken ct = default);
    Task<IEnumerable<Carrier>> GetActiveAsync(CancellationToken ct = default);
    Task<IEnumerable<Carrier>> GetExpiredInsuranceAsync(CancellationToken ct = default);
    Task AddAsync(Carrier carrier, CancellationToken ct = default);
    Task UpdateAsync(Carrier carrier, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IUserRepository
{
    Task<AppUser?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<AppUser?> GetByEmailAsync(string email, string tenantId, CancellationToken ct = default);
    Task<IEnumerable<AppUser>> GetAllAsync(CancellationToken ct = default);
    Task AddAsync(AppUser user, CancellationToken ct = default);
    Task UpdateAsync(AppUser user, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IInvoiceRepository
{
    Task<Invoice?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Invoice?> GetByOrderIdAsync(Guid orderId, CancellationToken ct = default);
    Task<IEnumerable<Invoice>> GetAllAsync(CancellationToken ct = default);
    Task AddAsync(Invoice invoice, CancellationToken ct = default);
    Task UpdateAsync(Invoice invoice, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IAuditLogRepository
{
    Task AddAsync(AuditLog log, CancellationToken ct = default);
    Task<IEnumerable<AuditLog>> GetByEntityAsync(string entityName, string entityId, CancellationToken ct = default);
    Task<IEnumerable<AuditLog>> GetRecentAsync(int count = 50, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface INotificationService
{
    Task SendEmailAsync(string to, string subject, string body, CancellationToken ct = default);
    Task SendRealTimeAsync(string tenantId, string @event, object payload, CancellationToken ct = default);
}

public interface ITenantContext
{
    string TenantId { get; }
    string UserId { get; }
    string UserName { get; }
    string UserRole { get; }
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface IPdfService
{
    Task<byte[]> GenerateQuotePdfAsync(Order order, CancellationToken ct = default);
    Task<byte[]> GenerateInvoicePdfAsync(Invoice invoice, CancellationToken ct = default);
}
