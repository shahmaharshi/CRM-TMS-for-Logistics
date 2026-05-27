using AutoTransport.Application.Interfaces;
using AutoTransport.Domain.Entities;
using AutoTransport.Infrastructure.ExternalApis;
using AutoTransport.Infrastructure.Persistence;
using AutoTransport.Web.Middleware;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoTransport.Web.Controllers;

[RequireAuth]
public class QuotesController : Controller
{
    private readonly AppDbContext _db;
    private readonly GoogleMapsService _maps;
    private readonly PdfQuoteService _pdfService;
    private readonly INotificationService _notify;
    private readonly ITenantContext _tenant;
    private readonly ILogger<QuotesController> _logger;

    public QuotesController(AppDbContext db, GoogleMapsService maps, PdfQuoteService pdfService,
        INotificationService notify, ITenantContext tenant, ILogger<QuotesController> logger)
    {
        _db = db; _maps = maps; _pdfService = pdfService;
        _notify = notify; _tenant = tenant; _logger = logger;
    }

    // ── Quote Calculator ──────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> Calculator(Guid? leadId, CancellationToken ct)
    {
        var rule = await _db.PricingRules.FirstOrDefaultAsync(ct)
            ?? PricingRule.CreateDefault(_tenant.TenantId);

        ViewBag.PricingRule = rule;
        ViewBag.LeadId = leadId;

        if (leadId.HasValue)
        {
            var lead = await _db.Leads.FindAsync(new object[] { leadId.Value }, ct);
            ViewBag.Lead = lead;
        }

        return View();
    }

    [HttpPost]
    public async Task<IActionResult> CalculatePrice([FromBody] CalculatePriceRequest req, CancellationToken ct)
    {
        var distance = await _maps.GetDistanceAsync(req.Pickup, req.Delivery, ct);
        var miles = distance?.Miles ?? EstimateMiles(req.Pickup, req.Delivery);

        var rule = await _db.PricingRules.FirstOrDefaultAsync(ct)
            ?? PricingRule.CreateDefault(_tenant.TenantId);

        var total = 0m;
        var breakdown = new List<object>();

        foreach (var v in req.Vehicles)
        {
            var price = rule.Calculate(miles, v.Type, v.IsRunning, req.IsEnclosed);
            total += price;
            breakdown.Add(new { v.Make, v.Model, v.Year, v.Type, v.IsRunning, Price = price });
        }

        return Json(new
        {
            miles = Math.Round(miles, 0),
            distanceText = distance?.Text ?? $"{miles:N0} mi (estimated)",
            durationMinutes = Math.Round(distance?.Minutes ?? 0, 0),
            vehicles = breakdown,
            total = Math.Round(total, 0),
            isEnclosed = req.IsEnclosed
        });
    }

    // ── Create Quote ──────────────────────────────────────────────────────────
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromBody] CreateQuoteRequest req, CancellationToken ct)
    {
        var quote = Quote.Create(_tenant.TenantId, req.LeadId, req.CustomerName,
            req.CustomerEmail, req.Pickup, req.Delivery, req.Miles, req.BaseAmount, req.IsEnclosed);

        foreach (var (v, i) in req.Vehicles.Select((v, i) => (v, i)))
        {
            var qv = QuoteVehicle.Create(quote.Id, v.Make, v.Model, v.Year, v.Type, v.IsRunning, v.Price, i);
            _db.QuoteVehicles.Add(qv);
        }

        quote.UpdateAmounts(req.BaseAmount, req.Adjustments, req.Notes);
        _db.Quotes.Add(quote);
        await _db.SaveChangesAsync(ct);

        return Json(new { success = true, quoteId = quote.Id });
    }

    // ── Edit Quote ────────────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
    {
        var quote = await _db.Quotes.Include(q => q.Vehicles).FirstOrDefaultAsync(q => q.Id == id, ct);
        if (quote is null) return NotFound();
        return View(quote);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, decimal baseAmount, decimal adjustments, string? notes, CancellationToken ct)
    {
        var quote = await _db.Quotes.FindAsync(new object[] { id }, ct);
        if (quote is null) return NotFound();
        quote.UpdateAmounts(baseAmount, adjustments, notes);
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = "Quote updated.";
        return RedirectToAction(nameof(Preview), new { id });
    }

    // ── PDF Preview ───────────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> Preview(Guid id, CancellationToken ct)
    {
        var quote = await _db.Quotes.Include(q => q.Vehicles).FirstOrDefaultAsync(q => q.Id == id, ct);
        if (quote is null) return NotFound();
        return View(quote);
    }

    [HttpGet]
    public async Task<IActionResult> PreviewHtml(Guid id, CancellationToken ct)
    {
        var quote = await _db.Quotes.Include(q => q.Vehicles).FirstOrDefaultAsync(q => q.Id == id, ct);
        if (quote is null) return NotFound();

        var model = new QuoteHtmlModel(
            quote.QuoteNumber, quote.CustomerName, quote.CustomerEmail,
            quote.PickupLocation, quote.DeliveryLocation, quote.EstimatedMiles,
            quote.IsEnclosed, quote.TotalAmount, quote.Notes,
            quote.CreatedAt, quote.ValidUntil,
            quote.Vehicles.Select(v => new QuoteVehicleModel(v.Make, v.Model, v.Year, v.Type, v.IsRunning, v.Price)).ToList()
        );

        var html = _pdfService.GenerateQuoteHtml(model);
        return Content(html, "text/html");
    }

    // ── Send Quote ────────────────────────────────────────────────────────────
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Send(Guid id, CancellationToken ct)
    {
        var quote = await _db.Quotes.Include(q => q.Vehicles).FirstOrDefaultAsync(q => q.Id == id, ct);
        if (quote is null) return NotFound();

        var model = new QuoteHtmlModel(
            quote.QuoteNumber, quote.CustomerName, quote.CustomerEmail,
            quote.PickupLocation, quote.DeliveryLocation, quote.EstimatedMiles,
            quote.IsEnclosed, quote.TotalAmount, quote.Notes,
            quote.CreatedAt, quote.ValidUntil,
            quote.Vehicles.Select(v => new QuoteVehicleModel(v.Make, v.Model, v.Year, v.Type, v.IsRunning, v.Price)).ToList()
        );

        var html = _pdfService.GenerateQuoteHtml(model);

        await _notify.SendEmailAsync(quote.CustomerEmail,
            $"Your Auto Transport Quote {quote.QuoteNumber} — ${quote.TotalAmount:N0}",
            html, ct);

        quote.MarkSent();
        await _db.SaveChangesAsync(ct);

        // Update lead quote
        var lead = await _db.Leads.FindAsync(new object[] { quote.LeadId }, ct);
        if (lead is not null) { lead.SetQuote(quote.TotalAmount); await _db.SaveChangesAsync(ct); }

        TempData["Success"] = $"Quote {quote.QuoteNumber} sent to {quote.CustomerEmail}.";
        return RedirectToAction(nameof(Preview), new { id });
    }

    // ── Distance API endpoint for frontend ───────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> GetDistance(string pickup, string delivery, CancellationToken ct)
    {
        var result = await _maps.GetDistanceAsync(pickup, delivery, ct);
        if (result is null) return Json(new { error = "Could not calculate distance" });
        return Json(new { miles = Math.Round(result.Miles, 0), text = result.Text, minutes = Math.Round(result.Minutes, 0) });
    }

    private static double EstimateMiles(string pickup, string delivery) => 500; // fallback
}

// Request models
public record CalculatePriceRequest(string Pickup, string Delivery, bool IsEnclosed,
    List<VehicleCalcItem> Vehicles);
public record VehicleCalcItem(string Make, string Model, int Year, string Type, bool IsRunning);
public record CreateQuoteRequest(Guid LeadId, string CustomerName, string CustomerEmail,
    string Pickup, string Delivery, double Miles, decimal BaseAmount, decimal Adjustments,
    bool IsEnclosed, string? Notes, List<QuoteVehicleItem> Vehicles);
public record QuoteVehicleItem(string Make, string Model, int Year, string Type, bool IsRunning, decimal Price);
