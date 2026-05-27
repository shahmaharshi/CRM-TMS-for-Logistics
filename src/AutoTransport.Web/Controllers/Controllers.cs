using AutoTransport.Application.Interfaces;
using AutoTransport.Domain.Entities;
using AutoTransport.Web.Middleware;
using Microsoft.AspNetCore.Mvc;

namespace AutoTransport.Web.Controllers;

[RequireAuth]
public class OrdersController : Controller
{
    private readonly IOrderRepository _orderRepo;
    private readonly IDispatchRepository _dispatchRepo;
    private readonly IInvoiceRepository _invoiceRepo;
    private readonly IAuditLogRepository _auditRepo;
    private readonly INotificationService _notify;
    private readonly ITenantContext _tenant;

    public OrdersController(IOrderRepository orderRepo, IDispatchRepository dispatchRepo,
        IInvoiceRepository invoiceRepo, IAuditLogRepository auditRepo,
        INotificationService notify, ITenantContext tenant)
    {
        _orderRepo = orderRepo; _dispatchRepo = dispatchRepo;
        _invoiceRepo = invoiceRepo; _auditRepo = auditRepo;
        _notify = notify; _tenant = tenant;
    }

    public async Task<IActionResult> Index(string? status, string? search, CancellationToken ct)
    {
        var orders = (await _orderRepo.GetAllAsync(ct)).ToList();
        if (!string.IsNullOrEmpty(status) && Enum.TryParse<Domain.Enums.OrderStatus>(status, out var s))
            orders = orders.Where(o => o.Status == s).ToList();
        if (!string.IsNullOrEmpty(search))
            orders = orders.Where(o => o.CustomerName.Contains(search, StringComparison.OrdinalIgnoreCase)
                || o.OrderNumber.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();

        ViewBag.StatusFilter = status; ViewBag.Search = search;
        return View(orders);
    }

    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var order = await _orderRepo.GetByIdAsync(id, ct);
        if (order is null) return NotFound();
        var dispatch = await _dispatchRepo.GetByOrderIdAsync(id, ct);
        var invoice = await _invoiceRepo.GetByOrderIdAsync(id, ct);
        ViewBag.Dispatch = dispatch;
        ViewBag.Invoice = invoice;
        return View(order);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken ct)
    {
        var order = await _orderRepo.GetByIdAsync(id, ct);
        if (order is null) return NotFound();
        try { order.Confirm(); } catch (Exception ex) { TempData["Error"] = ex.Message; return RedirectToAction(nameof(Details), new { id }); }
        await _orderRepo.UpdateAsync(order, ct);
        var audit = AuditLog.Create(_tenant.TenantId, "Order", order.Id.ToString(), "Confirmed", _tenant.UserId, _tenant.UserName);
        await _auditRepo.AddAsync(audit, ct);
        await _orderRepo.SaveChangesAsync(ct);
        await _notify.SendRealTimeAsync(_tenant.TenantId, "OrderConfirmed", new { OrderId = id, OrderNumber = order.OrderNumber }, ct);
        TempData["Success"] = "Order confirmed.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateInvoice(Guid id, CancellationToken ct)
    {
        var order = await _orderRepo.GetByIdAsync(id, ct);
        if (order is null) return NotFound();
        var existing = await _invoiceRepo.GetByOrderIdAsync(id, ct);
        if (existing is not null) { TempData["Info"] = "Invoice already exists."; return RedirectToAction(nameof(Details), new { id }); }

        var invoice = Invoice.Create(_tenant.TenantId, order.Id, order.CustomerName, order.CustomerEmail, order.QuotedPrice);
        await _invoiceRepo.AddAsync(invoice, ct);
        await _invoiceRepo.SaveChangesAsync(ct);

        await _notify.SendEmailAsync(order.CustomerEmail,
            $"Invoice {invoice.InvoiceNumber} — ${invoice.TotalAmount:F2}",
            $"<h2>Invoice {invoice.InvoiceNumber}</h2><p>Amount: ${invoice.TotalAmount:F2}</p><p>Due: {invoice.DueDate:yyyy-MM-dd}</p>", ct);

        TempData["Success"] = $"Invoice {invoice.InvoiceNumber} generated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        var order = await _orderRepo.GetByIdAsync(id, ct);
        if (order is null) return NotFound();
        order.Cancel();
        await _orderRepo.UpdateAsync(order, ct);
        await _orderRepo.SaveChangesAsync(ct);
        TempData["Info"] = "Order cancelled.";
        return RedirectToAction(nameof(Index));
    }
}

[RequireAuth]
public class DispatchesController : Controller
{
    private readonly IDispatchRepository _dispatchRepo;
    private readonly IOrderRepository _orderRepo;
    private readonly ICarrierRepository _carrierRepo;
    private readonly IAuditLogRepository _auditRepo;
    private readonly INotificationService _notify;
    private readonly ITenantContext _tenant;

    public DispatchesController(IDispatchRepository dispatchRepo, IOrderRepository orderRepo,
        ICarrierRepository carrierRepo, IAuditLogRepository auditRepo,
        INotificationService notify, ITenantContext tenant)
    {
        _dispatchRepo = dispatchRepo; _orderRepo = orderRepo; _carrierRepo = carrierRepo;
        _auditRepo = auditRepo; _notify = notify; _tenant = tenant;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var dispatches = await _dispatchRepo.GetAllAsync(ct);
        return View(dispatches);
    }

    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var dispatch = await _dispatchRepo.GetByIdAsync(id, ct);
        if (dispatch is null) return NotFound();
        var order = await _orderRepo.GetByIdAsync(dispatch.OrderId, ct);
        ViewBag.Order = order;
        return View(dispatch);
    }

    [HttpGet]
    public async Task<IActionResult> Create(Guid? orderId, CancellationToken ct)
    {
        var orders = await _orderRepo.GetByStatusAsync(Domain.Enums.OrderStatus.Confirmed, ct);
        var carriers = await _carrierRepo.GetActiveAsync(ct);
        ViewBag.Orders = orders.ToList();
        ViewBag.Carriers = carriers.ToList();
        ViewBag.SelectedOrderId = orderId;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Guid orderId, Guid carrierId, string driverName,
        string driverPhone, DateTime scheduledPickup, CancellationToken ct)
    {
        var order = await _orderRepo.GetByIdAsync(orderId, ct);
        var carrier = await _carrierRepo.GetByIdAsync(carrierId, ct);
        if (order is null || carrier is null) return NotFound();

        var dispatch = Dispatch.Create(_tenant.TenantId, orderId, carrierId,
            carrier.Name, driverName, driverPhone, scheduledPickup);

        await _dispatchRepo.AddAsync(dispatch, ct);
        var audit = AuditLog.Create(_tenant.TenantId, "Dispatch", dispatch.Id.ToString(),
            "Created", _tenant.UserId, _tenant.UserName, newValues: $"Carrier: {carrier.Name}, Driver: {driverName}");
        await _auditRepo.AddAsync(audit, ct);
        await _dispatchRepo.SaveChangesAsync(ct);

        await _notify.SendRealTimeAsync(_tenant.TenantId, "DispatchCreated",
            new { DispatchId = dispatch.Id, TrackingNumber = dispatch.TrackingNumber, CarrierName = carrier.Name }, ct);

        await _notify.SendEmailAsync(order.CustomerEmail,
            $"Your Vehicle Has Been Dispatched — Tracking: {dispatch.TrackingNumber}",
            $"<h2>Great news, {order.CustomerName}!</h2><p>Your {order.VehicleYear} {order.VehicleMake} {order.VehicleModel} has been assigned to a carrier.</p><p><strong>Carrier:</strong> {carrier.Name}<br><strong>Driver:</strong> {driverName}<br><strong>Scheduled Pickup:</strong> {scheduledPickup:yyyy-MM-dd}<br><strong>Tracking #:</strong> {dispatch.TrackingNumber}</p>", ct);

        TempData["Success"] = $"Dispatch created. Tracking: {dispatch.TrackingNumber}";
        return RedirectToAction(nameof(Details), new { id = dispatch.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(Guid id, string newStatus, string? notes, CancellationToken ct)
    {
        var dispatch = await _dispatchRepo.GetByIdAsync(id, ct);
        if (dispatch is null) return NotFound();

        var oldStatus = dispatch.Status.ToString();
        if (newStatus == "PickedUp") dispatch.MarkPickedUp(notes);
        else if (newStatus == "Delivered") dispatch.MarkDelivered(notes);
        else { TempData["Error"] = "Invalid status."; return RedirectToAction(nameof(Details), new { id }); }

        await _dispatchRepo.UpdateAsync(dispatch, ct);
        var audit = AuditLog.Create(_tenant.TenantId, "Dispatch", dispatch.Id.ToString(),
            "StatusUpdated", _tenant.UserId, _tenant.UserName, oldStatus, newStatus);
        await _auditRepo.AddAsync(audit, ct);
        await _dispatchRepo.SaveChangesAsync(ct);

        await _notify.SendRealTimeAsync(_tenant.TenantId, "DispatchStatusUpdated",
            new { DispatchId = id, Status = newStatus, TrackingNumber = dispatch.TrackingNumber }, ct);

        TempData["Success"] = $"Dispatch status updated to {newStatus}.";
        return RedirectToAction(nameof(Details), new { id });
    }
}

[RequireAuth]
public class CarriersController : Controller
{
    private readonly ICarrierRepository _carrierRepo;
    private readonly IDispatchRepository _dispatchRepo;
    private readonly IAuditLogRepository _auditRepo;
    private readonly ITenantContext _tenant;

    public CarriersController(ICarrierRepository carrierRepo, IDispatchRepository dispatchRepo,
        IAuditLogRepository auditRepo, ITenantContext tenant)
    {
        _carrierRepo = carrierRepo; _dispatchRepo = dispatchRepo;
        _auditRepo = auditRepo; _tenant = tenant;
    }

    public async Task<IActionResult> Index(CancellationToken ct) => View(await _carrierRepo.GetAllAsync(ct));

    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var carrier = await _carrierRepo.GetByIdAsync(id, ct);
        if (carrier is null) return NotFound();
        var history = await _dispatchRepo.GetByCarrierAsync(id, ct);
        ViewBag.DispatchHistory = history.ToList();
        return View(carrier);
    }

    [HttpGet] public IActionResult Create() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name, string contactName, string email,
        string phone, string? dotNumber, string? mcNumber, CancellationToken ct)
    {
        var carrier = Carrier.Create(_tenant.TenantId, name, contactName, email, phone, dotNumber, mcNumber);
        await _carrierRepo.AddAsync(carrier, ct);
        var audit = AuditLog.Create(_tenant.TenantId, "Carrier", carrier.Id.ToString(),
            "Created", _tenant.UserId, _tenant.UserName, newValues: $"Name: {name}");
        await _auditRepo.AddAsync(audit, ct);
        await _carrierRepo.SaveChangesAsync(ct);
        TempData["Success"] = $"Carrier {name} added.";
        return RedirectToAction(nameof(Details), new { id = carrier.Id });
    }
}
