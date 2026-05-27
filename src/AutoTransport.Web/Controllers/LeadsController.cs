using AutoTransport.Application.DTOs;
using AutoTransport.Application.Interfaces;
using AutoTransport.Domain.Entities;
using AutoTransport.Domain.Enums;
using AutoTransport.Web.Middleware;
using Microsoft.AspNetCore.Mvc;

namespace AutoTransport.Web.Controllers;

[RequireAuth]
public class LeadsController : Controller
{
    private readonly ILeadRepository _leadRepo;
    private readonly IOrderRepository _orderRepo;
    private readonly IUserRepository _userRepo;
    private readonly IAuditLogRepository _auditRepo;
    private readonly INotificationService _notify;
    private readonly ITenantContext _tenant;

    public LeadsController(ILeadRepository leadRepo, IOrderRepository orderRepo,
        IUserRepository userRepo, IAuditLogRepository auditRepo,
        INotificationService notify, ITenantContext tenant)
    {
        _leadRepo = leadRepo; _orderRepo = orderRepo; _userRepo = userRepo;
        _auditRepo = auditRepo; _notify = notify; _tenant = tenant;
    }

    public async Task<IActionResult> Index(string? status, string? search, CancellationToken ct)
    {
        var leads = (await _leadRepo.GetAllAsync(ct)).ToList();
        if (!string.IsNullOrEmpty(status) && Enum.TryParse<LeadStatus>(status, out var s))
            leads = leads.Where(l => l.Status == s).ToList();
        if (!string.IsNullOrEmpty(search))
            leads = leads.Where(l => l.CustomerName.Contains(search, StringComparison.OrdinalIgnoreCase)
                || l.CustomerEmail.Contains(search, StringComparison.OrdinalIgnoreCase)
                || l.VehicleMake.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();

        ViewBag.StatusFilter = status;
        ViewBag.Search = search;
        return View(leads);
    }

    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var lead = await _leadRepo.GetByIdAsync(id, ct);
        if (lead is null) return NotFound();
        var users = await _userRepo.GetAllAsync(ct);
        ViewBag.Users = users.Where(u => u.IsActive).ToList();
        return View(lead);
    }

    [HttpGet]
    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateLeadRequest model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        var lead = Lead.Create(_tenant.TenantId, model.CustomerName, model.CustomerEmail,
            model.CustomerPhone, model.PickupLocation, model.PickupZip,
            model.DeliveryLocation, model.DeliveryZip,
            model.VehicleMake, model.VehicleModel, model.VehicleYear,
            model.VehicleType, model.IsRunning,
            Enum.TryParse<LeadSource>(model.Source, out var src) ? src : LeadSource.Website);

        await _leadRepo.AddAsync(lead, ct);
        var audit = AuditLog.Create(_tenant.TenantId, "Lead", lead.Id.ToString(),
            "Created", _tenant.UserId, _tenant.UserName, newValues: $"Customer: {lead.CustomerName}");
        await _auditRepo.AddAsync(audit, ct);
        await _leadRepo.SaveChangesAsync(ct);

        await _notify.SendRealTimeAsync(_tenant.TenantId, "LeadCreated",
            new { LeadId = lead.Id, CustomerName = lead.CustomerName, Status = "New" }, ct);

        TempData["Success"] = $"Lead for {lead.CustomerName} created successfully.";
        return RedirectToAction(nameof(Details), new { id = lead.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetQuote(Guid id, decimal price, CancellationToken ct)
    {
        var lead = await _leadRepo.GetByIdAsync(id, ct);
        if (lead is null) return NotFound();

        lead.SetQuote(price);
        await _leadRepo.UpdateAsync(lead, ct);
        var audit = AuditLog.Create(_tenant.TenantId, "Lead", lead.Id.ToString(),
            "Quoted", _tenant.UserId, _tenant.UserName, newValues: $"Price: ${price}");
        await _auditRepo.AddAsync(audit, ct);
        await _leadRepo.SaveChangesAsync(ct);

        await _notify.SendEmailAsync(lead.CustomerEmail,
            $"Your Auto Transport Quote — ${price:F2}",
            $"<h2>Hello {lead.CustomerName},</h2><p>Your quote for transporting your {lead.VehicleYear} {lead.VehicleMake} {lead.VehicleModel} from <strong>{lead.PickupLocation}</strong> to <strong>{lead.DeliveryLocation}</strong> is <strong>${price:F2}</strong>.</p><p>Please contact us to confirm your order.</p>", ct);

        TempData["Success"] = "Quote sent to customer.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(Guid id, string userId, CancellationToken ct)
    {
        var lead = await _leadRepo.GetByIdAsync(id, ct);
        if (lead is null) return NotFound();
        var user = await _userRepo.GetByIdAsync(Guid.Parse(userId), ct);
        if (user is null) return NotFound();

        lead.Assign(userId, user.FullName);
        await _leadRepo.UpdateAsync(lead, ct);
        var audit = AuditLog.Create(_tenant.TenantId, "Lead", lead.Id.ToString(),
            "Assigned", _tenant.UserId, _tenant.UserName, newValues: $"AssignedTo: {user.FullName}");
        await _auditRepo.AddAsync(audit, ct);
        await _leadRepo.SaveChangesAsync(ct);

        TempData["Success"] = $"Lead assigned to {user.FullName}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Convert(Guid id, decimal quotedPrice, CancellationToken ct)
    {
        var lead = await _leadRepo.GetByIdAsync(id, ct);
        if (lead is null) return NotFound();

        var order = Order.Create(_tenant.TenantId, lead.Id, lead.CustomerName, lead.CustomerEmail,
            lead.CustomerPhone, lead.PickupLocation, lead.PickupZip,
            lead.DeliveryLocation, lead.DeliveryZip,
            lead.VehicleMake, lead.VehicleModel, lead.VehicleYear,
            lead.VehicleType, lead.IsRunning, quotedPrice);

        lead.Convert();
        await _orderRepo.AddAsync(order, ct);
        await _leadRepo.UpdateAsync(lead, ct);
        var audit = AuditLog.Create(_tenant.TenantId, "Lead", lead.Id.ToString(),
            "Converted", _tenant.UserId, _tenant.UserName, newValues: $"OrderId: {order.Id}");
        await _auditRepo.AddAsync(audit, ct);
        await _orderRepo.SaveChangesAsync(ct);

        await _notify.SendRealTimeAsync(_tenant.TenantId, "OrderCreated",
            new { OrderId = order.Id, OrderNumber = order.OrderNumber }, ct);

        TempData["Success"] = $"Lead converted to Order #{order.OrderNumber}.";
        return RedirectToAction("Details", "Orders", new { id = order.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkLost(Guid id, string reason, CancellationToken ct)
    {
        var lead = await _leadRepo.GetByIdAsync(id, ct);
        if (lead is null) return NotFound();

        lead.MarkLost(reason);
        await _leadRepo.UpdateAsync(lead, ct);
        await _leadRepo.SaveChangesAsync(ct);

        TempData["Info"] = "Lead marked as lost.";
        return RedirectToAction(nameof(Index));
    }
}
