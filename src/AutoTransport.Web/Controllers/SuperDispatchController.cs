using AutoTransport.Application.Interfaces;
using AutoTransport.Domain.Entities;
using AutoTransport.Domain.Enums;
using AutoTransport.Infrastructure.ExternalApis;
using AutoTransport.Infrastructure.Persistence;
using AutoTransport.Web.Middleware;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace AutoTransport.Web.Controllers;

[RequireAuth]
public class SuperDispatchController : Controller
{
    private readonly AppDbContext _db;
    private readonly SuperDispatchService _sdService;
    private readonly INotificationService _notify;
    private readonly ITenantContext _tenant;
    private readonly ILogger<SuperDispatchController> _logger;

    public SuperDispatchController(AppDbContext db, SuperDispatchService sdService,
        INotificationService notify, ITenantContext tenant, ILogger<SuperDispatchController> logger)
    {
        _db = db; _sdService = sdService; _notify = notify;
        _tenant = tenant; _logger = logger;
    }

    // ── Incoming Loads Inbox ──────────────────────────────────────────────────
    public async Task<IActionResult> Inbox(CancellationToken ct)
    {
        // Get cached loads from DB + refresh from API
        var cachedLoads = await _db.SuperDispatchLoads
            .Where(l => l.IsIncoming && !l.IsAccepted)
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync(ct);

        // Try to refresh from Super Dispatch API
        try
        {
            var apiLoads = await _sdService.GetIncomingLoadsAsync(ct);
            foreach (var load in apiLoads)
            {
                var sdId = GetStr(load, "id");
                if (string.IsNullOrEmpty(sdId)) continue;
                if (cachedLoads.Any(l => l.SuperDispatchId == sdId)) continue;

                var newLoad = SuperDispatchLoad.CreateIncoming(
                    _tenant.TenantId, sdId,
                    GetStr(load, "customer_name"),
                    GetStr(load, "pickup_city"),
                    GetStr(load, "delivery_city"),
                    GetStr(load, "vehicle_info"),
                    load.TryGetProperty("price", out var p) ? p.GetDecimal() : 0,
                    load.GetRawText()
                );
                _db.SuperDispatchLoads.Add(newLoad);
                cachedLoads.Add(newLoad);
            }
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not refresh Super Dispatch loads — showing cached data");
            ViewBag.ApiError = "Super Dispatch API unavailable — showing cached loads.";
        }

        return View(cachedLoads);
    }

    // ── Accept incoming load → create Order ──────────────────────────────────
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AcceptLoad(Guid loadId, CancellationToken ct)
    {
        var load = await _db.SuperDispatchLoads.FindAsync(new object[] { loadId }, ct);
        if (load is null) return NotFound();

        // Parse raw JSON to build order
        var json = JsonSerializer.Deserialize<JsonElement>(load.RawJson ?? "{}");
        var pickupCity = GetStr(json, "pickup_city");
        var deliveryCity = GetStr(json, "delivery_city");

        // Create a lead first
        var lead = Lead.Create(_tenant.TenantId, load.CustomerName, "",
            "", pickupCity, "", deliveryCity, "", "Unknown", "Unknown", DateTime.UtcNow.Year,
            "Sedan", true, LeadSource.Other);
        _db.Leads.Add(lead);

        // Create order from load
        var order = Order.Create(_tenant.TenantId, lead.Id, load.CustomerName, "",
            "", pickupCity, "", deliveryCity, "", "Unknown", "Unknown",
            DateTime.UtcNow.Year, "Sedan", true, load.Price);
        _db.Orders.Add(order);

        lead.Convert();
        load.Accept(order.Id);
        await _db.SaveChangesAsync(ct);

        await _notify.SendRealTimeAsync(_tenant.TenantId, "OrderCreated",
            new { OrderId = order.Id, OrderNumber = order.OrderNumber, Source = "SuperDispatch" }, ct);

        TempData["Success"] = $"Load accepted and Order #{order.OrderNumber} created.";
        return RedirectToAction("Details", "Orders", new { id = order.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeclineLoad(Guid loadId, CancellationToken ct)
    {
        var load = await _db.SuperDispatchLoads.FindAsync(new object[] { loadId }, ct);
        if (load is null) return NotFound();
        load.UpdateStatus("Declined");
        await _db.SaveChangesAsync(ct);
        TempData["Info"] = "Load declined.";
        return RedirectToAction(nameof(Inbox));
    }

    // ── Post Order to Super Dispatch ──────────────────────────────────────────
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> PostOrder(Guid orderId, CancellationToken ct)
    {
        var order = await _db.Orders.FindAsync(new object[] { orderId }, ct);
        if (order is null) return NotFound();

        var vehicles = await _db.OrderVehicles.Where(v => v.OrderId == orderId).ToListAsync(ct);
        if (!vehicles.Any())
        {
            // fallback to order's own vehicle info
            vehicles = new List<OrderVehicle>();
        }

        var payload = new SuperDispatchOrderPayload(
            PickupCity: order.PickupLocation.Split(',')[0].Trim(),
            PickupState: order.PickupLocation.Contains(',') ? order.PickupLocation.Split(',').Last().Trim() : "",
            PickupZip: order.PickupZip,
            DeliveryCity: order.DeliveryLocation.Split(',')[0].Trim(),
            DeliveryState: order.DeliveryLocation.Contains(',') ? order.DeliveryLocation.Split(',').Last().Trim() : "",
            DeliveryZip: order.DeliveryZip,
            CustomerName: order.CustomerName,
            CustomerPhone: order.CustomerPhone,
            CustomerEmail: order.CustomerEmail,
            Price: order.QuotedPrice,
            Vehicles: vehicles.Any()
                ? vehicles.Select(v => new SdVehicle(v.VehicleMake, v.VehicleModel, v.VehicleYear, v.VehicleType, !v.IsRunning)).ToList()
                : new List<SdVehicle> { new(order.VehicleMake, order.VehicleModel, order.VehicleYear, order.VehicleType, !order.IsRunning) }
        );

        var result = await _sdService.PostOrderAsync(payload, ct);
        if (result is null)
        {
            TempData["Error"] = "Failed to post to Super Dispatch. Check API credentials in appsettings.json.";
            return RedirectToAction("Details", "Orders", new { id = orderId });
        }

        order.AddNote($"Posted to Super Dispatch. Load ID: {result.LoadId}");
        await _db.SaveChangesAsync(ct);

        TempData["Success"] = $"Order posted to Super Dispatch! Load ID: {result.LoadId}";
        return RedirectToAction("Details", "Orders", new { id = orderId });
    }

    // ── Super Dispatch Webhook ────────────────────────────────────────────────
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Webhook([FromBody] JsonElement payload, CancellationToken ct)
    {
        try
        {
            var sdId = GetStr(payload, "load_id");
            var status = GetStr(payload, "status");
            if (string.IsNullOrEmpty(sdId)) return Ok();

            var load = await _db.SuperDispatchLoads.FirstOrDefaultAsync(l => l.SuperDispatchId == sdId, ct);
            if (load is not null && load.OrderId.HasValue)
            {
                load.UpdateStatus(status);
                var order = await _db.Orders.FindAsync(new object[] { load.OrderId.Value }, ct);
                if (order is not null)
                {
                    if (status == "picked_up") order.SetPickup(DateTime.UtcNow);
                    else if (status == "delivered") order.SetDelivery(DateTime.UtcNow);
                }
                await _db.SaveChangesAsync(ct);
                await _notify.SendRealTimeAsync(_tenant.TenantId, "DispatchStatusUpdated",
                    new { SuperDispatchId = sdId, Status = status }, ct);
            }
        }
        catch (Exception ex) { _logger.LogError(ex, "Webhook error"); }
        return Ok();
    }

    private static string GetStr(JsonElement el, string key) =>
        el.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
}
