using AutoTransport.Application.Interfaces;
using AutoTransport.Domain.Entities;
using AutoTransport.Infrastructure.ExternalApis;
using AutoTransport.Infrastructure.Persistence;
using AutoTransport.Web.Middleware;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace AutoTransport.Web.Controllers;

[RequireAuth]
public class CarriersV2Controller : Controller
{
    private readonly AppDbContext _db;
    private readonly FmcsaService _fmcsa;
    private readonly IAuditLogRepository _auditRepo;
    private readonly ITenantContext _tenant;
    private readonly IConfiguration _config;

    public CarriersV2Controller(AppDbContext db, FmcsaService fmcsa,
        IAuditLogRepository auditRepo, ITenantContext tenant, IConfiguration config)
    {
        _db = db; _fmcsa = fmcsa; _auditRepo = auditRepo;
        _tenant = tenant; _config = config;
    }

    // ── FMCSA DOT Lookup (AJAX endpoint) ─────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> LookupDot(string dotNumber, CancellationToken ct)
    {
        var apiKey = _config["Fmcsa:ApiKey"] ?? "";
        if (string.IsNullOrEmpty(apiKey))
            return Json(new { error = "FMCSA API key not configured. Add Fmcsa:ApiKey to appsettings.json. Get your free key at https://mobile.fmcsa.dot.gov/developer/home.page" });

        var info = await _fmcsa.LookupByDotAsync(dotNumber, apiKey, ct);
        if (info is null)
            return Json(new { error = $"No carrier found for DOT {dotNumber}. Verify the number at safer.fmcsa.dot.gov" });

        return Json(new
        {
            legalName = info.LegalName,
            dbaName = info.DbaName,
            mcNumber = info.McNumber,
            phone = info.Phone,
            address = info.PhysicalAddress,
            authorityStatus = info.AuthorityStatus,
            safetyRating = info.SafetyRating,
            isOutOfService = info.IsOutOfService,
            hasAuthority = info.HasActiveMcAuthority,
            insuranceStatus = info.InsuranceStatus,
            warning = info.IsOutOfService ? "⚠️ This carrier is OUT OF SERVICE — do not assign loads" : null
        });
    }

    // ── Update carrier insurance ──────────────────────────────────────────────
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateInsurance(Guid id, string provider, DateTime expiry, CancellationToken ct)
    {
        var carrier = await _db.Carriers.FindAsync(new object[] { id }, ct);
        if (carrier is null) return NotFound();
        carrier.UpdateInsurance(provider, expiry);
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = "Insurance information updated.";
        return RedirectToAction("Details", "Carriers", new { id });
    }

    // ── Update carrier rating ─────────────────────────────────────────────────
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateRating(Guid id, decimal rating, CancellationToken ct)
    {
        var carrier = await _db.Carriers.FindAsync(new object[] { id }, ct);
        if (carrier is null) return NotFound();
        if (rating < 1 || rating > 5) { TempData["Error"] = "Rating must be between 1 and 5."; return RedirectToAction("Details", "Carriers", new { id }); }
        carrier.UpdateRating(rating);
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = "Carrier rating updated.";
        return RedirectToAction("Details", "Carriers", new { id });
    }
}
