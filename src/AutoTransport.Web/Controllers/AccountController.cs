using AutoTransport.Application.Interfaces;
using AutoTransport.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace AutoTransport.Web.Controllers;

public class AccountController : Controller
{
    private readonly IUserRepository _userRepo;
    private readonly IPasswordHasher _hasher;
    private readonly IAuditLogRepository _auditRepo;
    private readonly ILogger<AccountController> _logger;

    public AccountController(IUserRepository userRepo, IPasswordHasher hasher,
        IAuditLogRepository auditRepo, ILogger<AccountController> logger)
    {
        _userRepo = userRepo; _hasher = hasher;
        _auditRepo = auditRepo; _logger = logger;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (HttpContext.Session.GetString("UserId") != null)
            return RedirectToAction("Index", "Dashboard");
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _userRepo.GetByEmailAsync(model.Email, model.TenantId);
        if (user is null || !user.IsActive || !_hasher.Verify(model.Password, user.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "Invalid email, password, or company ID.");
            return View(model);
        }

        user.RecordLogin();
        await _userRepo.UpdateAsync(user);
        await _userRepo.SaveChangesAsync();

        HttpContext.Session.SetString("UserId", user.Id.ToString());
        HttpContext.Session.SetString("UserName", user.FullName);
        HttpContext.Session.SetString("UserRole", user.Role.ToString());
        HttpContext.Session.SetString("TenantId", user.TenantId);

        var audit = Domain.Entities.AuditLog.Create(user.TenantId, "AppUser", user.Id.ToString(),
            "Login", user.Id.ToString(), user.FullName, ipAddress: HttpContext.Connection.RemoteIpAddress?.ToString());
        await _auditRepo.AddAsync(audit);
        await _auditRepo.SaveChangesAsync();

        _logger.LogInformation("User {Email} logged in for tenant {Tenant}", model.Email, model.TenantId);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Login");
    }
}
