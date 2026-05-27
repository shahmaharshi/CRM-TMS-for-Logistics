namespace AutoTransport.Application.DTOs;

// ── Auth ─────────────────────────────────────────────────────────────────────
public record LoginRequest(string Email, string Password, string TenantId);
public record LoginResponse(bool Success, string? Error, string? UserId, string? UserName, string? Role, string? TenantId);

// ── Lead ─────────────────────────────────────────────────────────────────────
public record LeadDto(Guid Id, string CustomerName, string CustomerEmail, string CustomerPhone,
    string PickupLocation, string DeliveryLocation, string VehicleMake, string VehicleModel,
    int VehicleYear, string VehicleType, bool IsRunning, string Status, string Source,
    string? AssignedToUserName, string? Notes, decimal? QuotedPrice, DateTime? FollowUpDate, DateTime CreatedAt);

public record CreateLeadRequest(
    string CustomerName, string CustomerEmail, string CustomerPhone,
    string PickupLocation, string PickupZip, string DeliveryLocation, string DeliveryZip,
    string VehicleMake, string VehicleModel, int VehicleYear,
    string VehicleType = "Sedan", bool IsRunning = true, string Source = "Website");

public record UpdateLeadRequest(string? Notes, string? Status, string? AssignedToUserId,
    decimal? QuotedPrice, DateTime? FollowUpDate);

// ── Order ─────────────────────────────────────────────────────────────────────
public record OrderDto(Guid Id, string OrderNumber, string CustomerName, string CustomerEmail,
    string CustomerPhone, string PickupLocation, string DeliveryLocation,
    string VehicleMake, string VehicleModel, int VehicleYear, string VehicleType,
    bool IsRunning, decimal QuotedPrice, decimal? CarrierPay, decimal Profit,
    string Status, bool IsSigned, string? PdfQuoteUrl, string? Notes,
    DateTime? EstimatedPickup, DateTime? EstimatedDelivery,
    DateTime? ActualPickup, DateTime? ActualDelivery, DateTime CreatedAt);

public record CreateOrderRequest(Guid LeadId, decimal? OverridePrice = null);

public record SignOrderRequest(string SignatureUrl);

// ── Dispatch ──────────────────────────────────────────────────────────────────
public record DispatchDto(Guid Id, Guid OrderId, string OrderNumber, string CustomerName,
    string PickupLocation, string DeliveryLocation, string VehicleInfo,
    string CarrierName, string DriverName, string DriverPhone, string TrackingNumber,
    string Status, DateTime ScheduledPickup, DateTime? ActualPickup, DateTime? ActualDelivery,
    string? PickupNotes, string? DeliveryNotes, DateTime CreatedAt);

public record CreateDispatchRequest(Guid OrderId, Guid CarrierId, string DriverName,
    string DriverPhone, DateTime ScheduledPickup);

public record UpdateDispatchStatusRequest(string Status, string? Notes = null, string? PhotoUrl = null);

// ── Carrier ───────────────────────────────────────────────────────────────────
public record CarrierDto(Guid Id, string Name, string ContactName, string Email, string Phone,
    string? DotNumber, string? McNumber, string? InsuranceProvider, DateTime? InsuranceExpiry,
    decimal Rating, int TotalDeliveries, bool IsActive, bool IsInsuranceExpired);

public record CreateCarrierRequest(string Name, string ContactName, string Email, string Phone,
    string? DotNumber = null, string? McNumber = null);

// ── Dashboard ─────────────────────────────────────────────────────────────────
public record DashboardStatsDto(
    int TotalLeads, int NewLeadsToday, int TotalOrders, int ActiveOrders,
    int TotalDispatches, int InTransitDispatches, int TotalCarriers,
    decimal RevenueThisMonth, decimal RevenueAllTime,
    List<MonthlyRevenueDto> MonthlyRevenue,
    List<LeadStatusCountDto> LeadsByStatus,
    List<RecentActivityDto> RecentActivity
);

public record MonthlyRevenueDto(string Month, decimal Revenue);
public record LeadStatusCountDto(string Status, int Count);
public record RecentActivityDto(string Action, string Entity, string User, DateTime Time);

// ── Invoice ───────────────────────────────────────────────────────────────────
public record InvoiceDto(Guid Id, string InvoiceNumber, string CustomerName,
    string CustomerEmail, decimal Amount, decimal TaxAmount, decimal TotalAmount,
    string Status, DateTime DueDate, DateTime? PaidAt, string? PdfUrl, DateTime CreatedAt);
