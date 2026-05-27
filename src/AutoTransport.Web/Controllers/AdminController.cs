using AutoTransport.Application.Interfaces;
using AutoTransport.Domain.Entities;
using AutoTransport.Domain.Enums;
using AutoTransport.Infrastructure.ExternalApis;
using AutoTransport.Infrastructure.Persistence;
using AutoTransport.Infrastructure.Services;
using AutoTransport.Web.Middleware;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoTransport.Web.Controllers;

[RequireAuth]
[RequireRole("Admin")]
public class AdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly ITenantContext _tenant;

    public AdminController(AppDbContext db, IPasswordHasher hasher, ITenantContext tenant)
    {
        _db = db; _hasher = hasher; _tenant = tenant;
    }

    // ── Invoices ──────────────────────────────────────────────────────────────
    public async Task<IActionResult> Invoices(CancellationToken ct)
    {
        var invoices = await _db.Invoices.OrderByDescending(i => i.CreatedAt).ToListAsync(ct);
        return View(invoices);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkInvoicePaid(Guid id, CancellationToken ct)
    {
        var invoice = await _db.Invoices.FindAsync(new object[] { id }, ct);
        if (invoice is null) return NotFound();
        invoice.MarkPaid();
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = $"Invoice {invoice.InvoiceNumber} marked as paid.";
        return RedirectToAction(nameof(Invoices));
    }

    // ── User Management ───────────────────────────────────────────────────────
    public async Task<IActionResult> Users(CancellationToken ct)
    {
        var users = await _db.Users.OrderBy(u => u.FullName).ToListAsync(ct);
        return View(users);
    }

    [HttpGet]
    public IActionResult InviteUser() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> InviteUser(string fullName, string email, string role, string password, CancellationToken ct)
    {
        var existing = await _db.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Email == email && u.TenantId == _tenant.TenantId, ct);
        if (existing is not null) { TempData["Error"] = "A user with this email already exists."; return View(); }

        if (!Enum.TryParse<UserRole>(role, out var userRole)) userRole = UserRole.SalesRep;
        var user = AppUser.Create(_tenant.TenantId, fullName, email, _hasher.Hash(password), userRole);
        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = $"User {fullName} added.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeactivateUser(Guid id, CancellationToken ct)
    {
        var user = await _db.Users.FindAsync(new object[] { id }, ct);
        if (user is null) return NotFound();
        if (user.Id.ToString() == _tenant.UserId) { TempData["Error"] = "Cannot deactivate your own account."; return RedirectToAction(nameof(Users)); }
        user.Deactivate();
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = $"{user.FullName} deactivated.";
        return RedirectToAction(nameof(Users));
    }

    // ── Reports ───────────────────────────────────────────────────────────────
    public async Task<IActionResult> Reports(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var orders = await _db.Orders.ToListAsync(ct);
        var leads = await _db.Leads.ToListAsync(ct);
        var dispatches = await _db.Dispatches.ToListAsync(ct);
        var invoices = await _db.Invoices.ToListAsync(ct);
        var carriers = await _db.Carriers.ToListAsync(ct);

        // Revenue last 12 months
        var revenueByMonth = Enumerable.Range(0, 12)
            .Select(i => now.AddMonths(-i))
            .Select(d => new
            {
                Month = d.ToString("MMM yy"),
                Revenue = orders
                    .Where(o => o.Status == Domain.Enums.OrderStatus.Delivered
                        && o.CreatedAt.Year == d.Year && o.CreatedAt.Month == d.Month)
                    .Sum(o => o.QuotedPrice),
                Count = orders.Count(o => o.CreatedAt.Year == d.Year && o.CreatedAt.Month == d.Month)
            })
            .Reverse()
            .ToList();

        // Lead source breakdown
        var leadsBySource = leads
            .GroupBy(l => l.Source.ToString())
            .Select(g => new { Source = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToList();

        // Conversion funnel
        var conversionFunnel = new[]
        {
            new { Stage = "Total Leads", Count = leads.Count },
            new { Stage = "Contacted", Count = leads.Count(l => l.Status >= Domain.Enums.LeadStatus.Contacted) },
            new { Stage = "Quoted", Count = leads.Count(l => l.Status >= Domain.Enums.LeadStatus.Quoted) },
            new { Stage = "Converted", Count = leads.Count(l => l.Status == Domain.Enums.LeadStatus.Converted) },
        };

        // Carrier performance
        var carrierPerf = carriers.Select(c => new
        {
            c.Name,
            Deliveries = dispatches.Count(d => d.CarrierId == c.Id && d.Status == Domain.Enums.DispatchStatus.Delivered),
            OnTime = dispatches.Count(d => d.CarrierId == c.Id && d.Status == Domain.Enums.DispatchStatus.Delivered
                && d.ActualDelivery.HasValue && d.ScheduledPickup.AddDays(14) >= d.ActualDelivery.Value),
            c.Rating
        }).OrderByDescending(c => c.Deliveries).ToList();

        // Invoice summary
        var invoiceSummary = new
        {
            TotalOutstanding = invoices.Where(i => i.Status == Domain.Enums.InvoiceStatus.Pending).Sum(i => i.TotalAmount),
            TotalPaid = invoices.Where(i => i.Status == Domain.Enums.InvoiceStatus.Paid).Sum(i => i.TotalAmount),
            Overdue = invoices.Count(i => i.Status == Domain.Enums.InvoiceStatus.Pending && i.DueDate < now),
        };

        ViewBag.RevenueByMonth = revenueByMonth;
        ViewBag.LeadsBySource = leadsBySource;
        ViewBag.ConversionFunnel = conversionFunnel;
        ViewBag.CarrierPerformance = carrierPerf;
        ViewBag.InvoiceSummary = invoiceSummary;
        ViewBag.TotalRevenue = orders.Where(o => o.Status == Domain.Enums.OrderStatus.Delivered).Sum(o => o.QuotedPrice);
        ViewBag.AvgOrderValue = orders.Any() ? orders.Average(o => o.QuotedPrice) : 0;
        ViewBag.ConversionRate = leads.Any() ? (double)orders.Count / leads.Count * 100 : 0;

        return View();
    }

    // ── Pricing Rules ─────────────────────────────────────────────────────────
    public async Task<IActionResult> PricingRules(CancellationToken ct)
    {
        var rule = await _db.PricingRules.FirstOrDefaultAsync(ct);
        if (rule is null)
        {
            rule = PricingRule.CreateDefault(_tenant.TenantId);
            _db.PricingRules.Add(rule);
            await _db.SaveChangesAsync(ct);
        }
        return View(rule);
    }
}

public class RequireRoleAttribute : Microsoft.AspNetCore.Mvc.Filters.ActionFilterAttribute
{
    private readonly string _role;
    public RequireRoleAttribute(string role) => _role = role;

    public override void OnActionExecuting(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context)
    {
        var role = GetSession(context.HttpContext, "UserRole");
        if (role != _role)
        {
            context.Result = new Microsoft.AspNetCore.Mvc.RedirectToActionResult("Index", "Dashboard", null);
        }
        base.OnActionExecuting(context);
    }

    private static string GetSession(HttpContext ctx, string key)
    {
        ctx.Session.TryGetValue(key, out var bytes);
        return bytes is null ? string.Empty : System.Text.Encoding.UTF8.GetString(bytes);
    }
}
