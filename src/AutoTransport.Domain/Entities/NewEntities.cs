namespace AutoTransport.Domain.Entities;

// ── Multiple vehicles per order ───────────────────────────────────────────────
public class OrderVehicle
{
    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public string TenantId { get; private set; } = string.Empty;
    public string VehicleMake { get; private set; } = string.Empty;
    public string VehicleModel { get; private set; } = string.Empty;
    public int VehicleYear { get; private set; }
    public string VehicleType { get; private set; } = "Sedan";
    public bool IsRunning { get; private set; } = true;
    public string Color { get; private set; } = string.Empty;
    public string? Vin { get; private set; }
    public decimal VehiclePrice { get; private set; }
    public string? PickupPhotoUrl { get; private set; }
    public string? DeliveryPhotoUrl { get; private set; }
    public VehicleInspectionStatus InspectionStatus { get; private set; }
    public int SortOrder { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private OrderVehicle() { }

    public static OrderVehicle Create(Guid orderId, string tenantId, string make, string model,
        int year, string type, bool isRunning, string color, decimal price,
        string? vin = null, int sortOrder = 0)
    {
        return new OrderVehicle
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            TenantId = tenantId,
            VehicleMake = make,
            VehicleModel = model,
            VehicleYear = year,
            VehicleType = type,
            IsRunning = isRunning,
            Color = color,
            VehiclePrice = price,
            Vin = vin,
            SortOrder = sortOrder,
            InspectionStatus = VehicleInspectionStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void SetPickupPhoto(string url) { PickupPhotoUrl = url; InspectionStatus = VehicleInspectionStatus.PickedUp; }
    public void SetDeliveryPhoto(string url) { DeliveryPhotoUrl = url; InspectionStatus = VehicleInspectionStatus.Delivered; }
    public void UpdatePrice(decimal price) { VehiclePrice = price; }
}

public enum VehicleInspectionStatus { Pending, PickedUp, Delivered }

// ── Pricing rule engine ───────────────────────────────────────────────────────
public class PricingRule
{
    public Guid Id { get; private set; }
    public string TenantId { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public decimal BaseRatePerMile { get; private set; }
    public decimal MinimumCharge { get; private set; }
    public decimal SedanMultiplier { get; private set; } = 1.0m;
    public decimal SuvMultiplier { get; private set; } = 1.15m;
    public decimal TruckMultiplier { get; private set; } = 1.2m;
    public decimal VanMultiplier { get; private set; } = 1.2m;
    public decimal MotorcycleMultiplier { get; private set; } = 0.8m;
    public decimal BoatMultiplier { get; private set; } = 1.5m;
    public decimal RvMultiplier { get; private set; } = 1.8m;
    public decimal NonRunningAdder { get; private set; } = 150m;
    public decimal EnclosedAdder { get; private set; } = 300m;
    public bool IsDefault { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private PricingRule() { }

    public static PricingRule CreateDefault(string tenantId)
    {
        return new PricingRule
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Standard Rate",
            BaseRatePerMile = 0.60m,
            MinimumCharge = 350m,
            IsDefault = true,
            CreatedAt = DateTime.UtcNow
        };
    }

    public decimal Calculate(double miles, string vehicleType, bool isRunning, bool isEnclosed)
    {
        var multiplier = vehicleType switch
        {
            "SUV" => SuvMultiplier,
            "Truck" => TruckMultiplier,
            "Van" => VanMultiplier,
            "Motorcycle" => MotorcycleMultiplier,
            "Boat" => BoatMultiplier,
            "RV" => RvMultiplier,
            _ => SedanMultiplier
        };

        var base_ = Math.Max((decimal)miles * BaseRatePerMile * multiplier, MinimumCharge);
        if (!isRunning) base_ += NonRunningAdder;
        if (isEnclosed) base_ += EnclosedAdder;
        return Math.Round(base_, 0);
    }
}

// ── Super Dispatch integration ────────────────────────────────────────────────
public class SuperDispatchLoad
{
    public Guid Id { get; private set; }
    public string TenantId { get; private set; } = string.Empty;
    public Guid? OrderId { get; private set; }
    public string SuperDispatchId { get; private set; } = string.Empty;
    public string Status { get; private set; } = string.Empty;
    public string CustomerName { get; private set; } = string.Empty;
    public string PickupCity { get; private set; } = string.Empty;
    public string DeliveryCity { get; private set; } = string.Empty;
    public string VehicleInfo { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public bool IsIncoming { get; private set; }
    public bool IsAccepted { get; private set; }
    public string? RawJson { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private SuperDispatchLoad() { }

    public static SuperDispatchLoad CreateIncoming(string tenantId, string sdId, string customer,
        string pickup, string delivery, string vehicle, decimal price, string rawJson)
    {
        return new SuperDispatchLoad
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SuperDispatchId = sdId,
            CustomerName = customer,
            PickupCity = pickup,
            DeliveryCity = delivery,
            VehicleInfo = vehicle,
            Price = price,
            IsIncoming = true,
            IsAccepted = false,
            RawJson = rawJson,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public void Accept(Guid orderId) { IsAccepted = true; OrderId = orderId; Status = "Accepted"; UpdatedAt = DateTime.UtcNow; }
    public void UpdateStatus(string status) { Status = status; UpdatedAt = DateTime.UtcNow; }
    public void LinkOrder(Guid orderId) { OrderId = orderId; UpdatedAt = DateTime.UtcNow; }
}

// ── Quote (editable before sending) ──────────────────────────────────────────
public class Quote
{
    public Guid Id { get; private set; }
    public string TenantId { get; private set; } = string.Empty;
    public Guid LeadId { get; private set; }
    public string QuoteNumber { get; private set; } = string.Empty;
    public string CustomerName { get; private set; } = string.Empty;
    public string CustomerEmail { get; private set; } = string.Empty;
    public string PickupLocation { get; private set; } = string.Empty;
    public string DeliveryLocation { get; private set; } = string.Empty;
    public double EstimatedMiles { get; private set; }
    public decimal BaseAmount { get; private set; }
    public decimal Adjustments { get; private set; }
    public decimal TotalAmount { get; private set; }
    public string? Notes { get; private set; }
    public bool IsEnclosed { get; private set; }
    public QuoteStatus Status { get; private set; }
    public string? PdfUrl { get; private set; }
    public DateTime ValidUntil { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public List<QuoteVehicle> Vehicles { get; private set; } = new();

    private Quote() { }

    public static Quote Create(string tenantId, Guid leadId, string customerName,
        string customerEmail, string pickupLocation, string deliveryLocation,
        double estimatedMiles, decimal baseAmount, bool isEnclosed)
    {
        var total = baseAmount;
        return new Quote
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            LeadId = leadId,
            QuoteNumber = $"Q-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}",
            CustomerName = customerName,
            CustomerEmail = customerEmail,
            PickupLocation = pickupLocation,
            DeliveryLocation = deliveryLocation,
            EstimatedMiles = estimatedMiles,
            BaseAmount = baseAmount,
            TotalAmount = total,
            IsEnclosed = isEnclosed,
            Status = QuoteStatus.Draft,
            ValidUntil = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public void UpdateAmounts(decimal baseAmount, decimal adjustments, string? notes)
    {
        BaseAmount = baseAmount;
        Adjustments = adjustments;
        TotalAmount = baseAmount + adjustments;
        Notes = notes;
        UpdatedAt = DateTime.UtcNow;
    }
    public void SetPdfUrl(string url) { PdfUrl = url; UpdatedAt = DateTime.UtcNow; }
    public void MarkSent() { Status = QuoteStatus.Sent; UpdatedAt = DateTime.UtcNow; }
    public void MarkAccepted() { Status = QuoteStatus.Accepted; UpdatedAt = DateTime.UtcNow; }
    public void MarkExpired() { Status = QuoteStatus.Expired; UpdatedAt = DateTime.UtcNow; }
}

public class QuoteVehicle
{
    public Guid Id { get; private set; }
    public Guid QuoteId { get; private set; }
    public string Make { get; private set; } = string.Empty;
    public string Model { get; private set; } = string.Empty;
    public int Year { get; private set; }
    public string Type { get; private set; } = "Sedan";
    public bool IsRunning { get; private set; } = true;
    public decimal Price { get; private set; }
    public int SortOrder { get; private set; }

    private QuoteVehicle() { }

    public static QuoteVehicle Create(Guid quoteId, string make, string model, int year,
        string type, bool isRunning, decimal price, int sortOrder = 0)
    {
        return new QuoteVehicle
        {
            Id = Guid.NewGuid(),
            QuoteId = quoteId,
            Make = make,
            Model = model,
            Year = year,
            Type = type,
            IsRunning = isRunning,
            Price = price,
            SortOrder = sortOrder
        };
    }
}

public enum QuoteStatus { Draft, Sent, Accepted, Expired, Rejected }
