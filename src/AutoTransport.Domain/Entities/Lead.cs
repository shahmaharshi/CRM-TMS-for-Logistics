using AutoTransport.Domain.Enums;

namespace AutoTransport.Domain.Entities;

public class Lead
{
    public Guid Id { get; private set; }
    public string TenantId { get; private set; } = string.Empty;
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
    public string VehicleType { get; private set; } = "Sedan";
    public bool IsRunning { get; private set; } = true;
    public LeadStatus Status { get; private set; }
    public LeadSource Source { get; private set; }
    public string? AssignedToUserId { get; private set; }
    public string? AssignedToUserName { get; private set; }
    public string? Notes { get; private set; }
    public decimal? QuotedPrice { get; private set; }
    public DateTime? FollowUpDate { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Lead() { }

    public static Lead Create(string tenantId, string customerName, string customerEmail,
        string customerPhone, string pickupLocation, string pickupZip,
        string deliveryLocation, string deliveryZip,
        string vehicleMake, string vehicleModel, int vehicleYear,
        string vehicleType = "Sedan", bool isRunning = true,
        LeadSource source = LeadSource.Website)
    {
        if (string.IsNullOrWhiteSpace(tenantId)) throw new ArgumentException("TenantId required.");
        if (string.IsNullOrWhiteSpace(customerName)) throw new ArgumentException("Customer name required.");
        if (string.IsNullOrWhiteSpace(customerEmail)) throw new ArgumentException("Customer email required.");

        return new Lead
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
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
            Status = LeadStatus.New,
            Source = source,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public void Assign(string userId, string userName) { AssignedToUserId = userId; AssignedToUserName = userName; UpdatedAt = DateTime.UtcNow; }
    public void UpdateStatus(LeadStatus status) { Status = status; UpdatedAt = DateTime.UtcNow; }
    public void SetQuote(decimal price) { QuotedPrice = price; Status = LeadStatus.Quoted; UpdatedAt = DateTime.UtcNow; }
    public void AddNote(string note) { Notes = note; UpdatedAt = DateTime.UtcNow; }
    public void SetFollowUp(DateTime date) { FollowUpDate = date; UpdatedAt = DateTime.UtcNow; }
    public void Convert() { Status = LeadStatus.Converted; UpdatedAt = DateTime.UtcNow; }
    public void MarkLost(string reason) { Status = LeadStatus.Lost; Notes = reason; UpdatedAt = DateTime.UtcNow; }
}
