using AutoTransport.Domain.Enums;

namespace AutoTransport.Domain.Entities;

public class Dispatch
{
    public Guid Id { get; private set; }
    public string TenantId { get; private set; } = string.Empty;
    public Guid OrderId { get; private set; }
    public Guid CarrierId { get; private set; }
    public string CarrierName { get; private set; } = string.Empty;
    public string DriverName { get; private set; } = string.Empty;
    public string DriverPhone { get; private set; } = string.Empty;
    public string TrackingNumber { get; private set; } = string.Empty;
    public DispatchStatus Status { get; private set; }
    public DateTime ScheduledPickup { get; private set; }
    public DateTime? ActualPickup { get; private set; }
    public DateTime? ActualDelivery { get; private set; }
    public string? SuperDispatchId { get; private set; }
    public string? PickupNotes { get; private set; }
    public string? DeliveryNotes { get; private set; }
    public string? PickupPhotoUrl { get; private set; }
    public string? DeliveryPhotoUrl { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Dispatch() { }

    public static Dispatch Create(string tenantId, Guid orderId, Guid carrierId,
        string carrierName, string driverName, string driverPhone, DateTime scheduledPickup)
    {
        return new Dispatch
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OrderId = orderId,
            CarrierId = carrierId,
            CarrierName = carrierName,
            DriverName = driverName,
            DriverPhone = driverPhone,
            TrackingNumber = $"AT-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}",
            Status = DispatchStatus.Assigned,
            ScheduledPickup = scheduledPickup,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public void MarkPickedUp(string? notes = null, string? photoUrl = null)
    {
        Status = DispatchStatus.PickedUp;
        ActualPickup = DateTime.UtcNow;
        PickupNotes = notes;
        PickupPhotoUrl = photoUrl;
        UpdatedAt = DateTime.UtcNow;
    }
    public void MarkDelivered(string? notes = null, string? photoUrl = null)
    {
        Status = DispatchStatus.Delivered;
        ActualDelivery = DateTime.UtcNow;
        DeliveryNotes = notes;
        DeliveryPhotoUrl = photoUrl;
        UpdatedAt = DateTime.UtcNow;
    }
    public void SetSuperDispatchId(string id) { SuperDispatchId = id; UpdatedAt = DateTime.UtcNow; }
    public void Cancel() { Status = DispatchStatus.Cancelled; UpdatedAt = DateTime.UtcNow; }
}

public class Carrier
{
    public Guid Id { get; private set; }
    public string TenantId { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string ContactName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string? DotNumber { get; private set; }
    public string? McNumber { get; private set; }
    public string? InsuranceProvider { get; private set; }
    public DateTime? InsuranceExpiry { get; private set; }
    public decimal Rating { get; private set; } = 5.0m;
    public int TotalDeliveries { get; private set; }
    public bool IsActive { get; private set; } = true;
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Carrier() { }

    public static Carrier Create(string tenantId, string name, string contactName,
        string email, string phone, string? dotNumber = null, string? mcNumber = null)
    {
        return new Carrier
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name,
            ContactName = contactName,
            Email = email,
            Phone = phone,
            DotNumber = dotNumber,
            McNumber = mcNumber,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }
    public void UpdateInsurance(string provider, DateTime expiry) { InsuranceProvider = provider; InsuranceExpiry = expiry; UpdatedAt = DateTime.UtcNow; }
    public void UpdateRating(decimal rating) { Rating = rating; UpdatedAt = DateTime.UtcNow; }
    public void IncrementDeliveries() { TotalDeliveries++; UpdatedAt = DateTime.UtcNow; }
    public void Deactivate() { IsActive = false; UpdatedAt = DateTime.UtcNow; }
    public bool IsInsuranceExpired => InsuranceExpiry.HasValue && InsuranceExpiry.Value < DateTime.UtcNow;
}

public class AppUser
{
    public Guid Id { get; private set; }
    public string TenantId { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime? LastLogin { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private AppUser() { }

    public static AppUser Create(string tenantId, string fullName, string email,
        string passwordHash, UserRole role)
    {
        return new AppUser
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            FullName = fullName,
            Email = email,
            PasswordHash = passwordHash,
            Role = role,
            CreatedAt = DateTime.UtcNow
        };
    }
    public void RecordLogin() { LastLogin = DateTime.UtcNow; }
    public void Deactivate() { IsActive = false; }
}

public class Invoice
{
    public Guid Id { get; private set; }
    public string TenantId { get; private set; } = string.Empty;
    public Guid OrderId { get; private set; }
    public string InvoiceNumber { get; private set; } = string.Empty;
    public string CustomerName { get; private set; } = string.Empty;
    public string CustomerEmail { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public InvoiceStatus Status { get; private set; }
    public string? StripePaymentUrl { get; private set; }
    public string? PdfUrl { get; private set; }
    public DateTime DueDate { get; private set; }
    public DateTime? PaidAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Invoice() { }

    public static Invoice Create(string tenantId, Guid orderId, string customerName,
        string customerEmail, decimal amount, decimal taxRate = 0)
    {
        var tax = Math.Round(amount * taxRate, 2);
        return new Invoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OrderId = orderId,
            InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}",
            CustomerName = customerName,
            CustomerEmail = customerEmail,
            Amount = amount,
            TaxAmount = tax,
            TotalAmount = amount + tax,
            Status = InvoiceStatus.Pending,
            DueDate = DateTime.UtcNow.AddDays(30),
            CreatedAt = DateTime.UtcNow
        };
    }
    public void MarkPaid() { Status = InvoiceStatus.Paid; PaidAt = DateTime.UtcNow; }
    public void SetPaymentUrl(string url) { StripePaymentUrl = url; }
    public void SetPdfUrl(string url) { PdfUrl = url; }
}

public class AuditLog
{
    public Guid Id { get; private set; }
    public string TenantId { get; private set; } = string.Empty;
    public string EntityName { get; private set; } = string.Empty;
    public string EntityId { get; private set; } = string.Empty;
    public string Action { get; private set; } = string.Empty;
    public string? OldValues { get; private set; }
    public string? NewValues { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public string UserName { get; private set; } = string.Empty;
    public string? IpAddress { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private AuditLog() { }

    public static AuditLog Create(string tenantId, string entityName, string entityId,
        string action, string userId, string userName,
        string? oldValues = null, string? newValues = null, string? ipAddress = null)
    {
        return new AuditLog
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EntityName = entityName,
            EntityId = entityId,
            Action = action,
            UserId = userId,
            UserName = userName,
            OldValues = oldValues,
            NewValues = newValues,
            IpAddress = ipAddress,
            CreatedAt = DateTime.UtcNow
        };
    }
}
