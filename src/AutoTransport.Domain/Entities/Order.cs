using AutoTransport.Domain.Enums;

namespace AutoTransport.Domain.Entities;

public class Order
{
    public Guid Id { get; private set; }
    public string TenantId { get; private set; } = string.Empty;
    public Guid LeadId { get; private set; }
    public string OrderNumber { get; private set; } = string.Empty;
    public string CustomerName { get; private set; } = string.Empty;
    public string CustomerEmail { get; private set; } = string.Empty;
    public string CustomerPhone { get; private set; } = string.Empty;
    public string PickupLocation { get; private set; } = string.Empty;
    public string PickupZip { get; private set; } = string.Empty;
    public string DeliveryLocation { get; private set; } = string.Empty;
    public string DeliveryZip { get; private set; } = string.Empty;
    public string VehicleMake { get; private set; } = string.Empty;
    public string VehicleModel { get; private set; } = string.Empty;
    public int VehicleYear { get; private set; }
    public string VehicleType { get; private set; } = string.Empty;
    public bool IsRunning { get; private set; }
    public decimal QuotedPrice { get; private set; }
    public decimal? CarrierPay { get; private set; }
    public OrderStatus Status { get; private set; }
    public string? ESignatureUrl { get; private set; }
    public bool IsSigned { get; private set; }
    public string? PdfQuoteUrl { get; private set; }
    public string? Notes { get; private set; }
    public DateTime? EstimatedPickup { get; private set; }
    public DateTime? EstimatedDelivery { get; private set; }
    public DateTime? ActualPickup { get; private set; }
    public DateTime? ActualDelivery { get; private set; }
    public string? AssignedToUserId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    private Order() { }

    public static Order Create(string tenantId, Guid leadId, string customerName,
        string customerEmail, string customerPhone,
        string pickupLocation, string pickupZip,
        string deliveryLocation, string deliveryZip,
        string vehicleMake, string vehicleModel, int vehicleYear,
        string vehicleType, bool isRunning, decimal quotedPrice)
    {
        return new Order
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            LeadId = leadId,
            OrderNumber = GenerateOrderNumber(),
            CustomerName = customerName,
            CustomerEmail = customerEmail,
            CustomerPhone = customerPhone,
            PickupLocation = pickupLocation,
            PickupZip = pickupZip,
            DeliveryLocation = deliveryLocation,
            DeliveryZip = deliveryZip,
            VehicleMake = vehicleMake,
            VehicleModel = vehicleModel,
            VehicleYear = vehicleYear,
            VehicleType = vehicleType,
            IsRunning = isRunning,
            QuotedPrice = quotedPrice,
            Status = OrderStatus.Pending,
            IsSigned = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public void Sign(string signatureUrl) { ESignatureUrl = signatureUrl; IsSigned = true; Status = OrderStatus.Signed; UpdatedAt = DateTime.UtcNow; }
    public void Confirm() { if (!IsSigned) throw new InvalidOperationException("Order must be signed first."); Status = OrderStatus.Confirmed; UpdatedAt = DateTime.UtcNow; }
    public void SetCarrierPay(decimal pay) { CarrierPay = pay; UpdatedAt = DateTime.UtcNow; }
    public void SetPickup(DateTime date) { ActualPickup = date; Status = OrderStatus.InTransit; UpdatedAt = DateTime.UtcNow; }
    public void SetDelivery(DateTime date) { ActualDelivery = date; Status = OrderStatus.Delivered; UpdatedAt = DateTime.UtcNow; }
    public void SetPdfUrl(string url) { PdfQuoteUrl = url; UpdatedAt = DateTime.UtcNow; }
    public void AddNote(string note) { Notes = note; UpdatedAt = DateTime.UtcNow; }
    public void SetEstimates(DateTime pickup, DateTime delivery) { EstimatedPickup = pickup; EstimatedDelivery = delivery; UpdatedAt = DateTime.UtcNow; }
    public void Assign(string userId) { AssignedToUserId = userId; UpdatedAt = DateTime.UtcNow; }
    public void Cancel() { Status = OrderStatus.Cancelled; UpdatedAt = DateTime.UtcNow; }
    public decimal Profit => CarrierPay.HasValue ? QuotedPrice - CarrierPay.Value : 0;

    private static string GenerateOrderNumber() =>
        $"AT-{DateTime.UtcNow:yyyyMM}-{Random.Shared.Next(1000, 9999)}";
}
