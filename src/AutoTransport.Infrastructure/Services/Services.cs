using AutoTransport.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;

namespace AutoTransport.Infrastructure.Services;

public class TenantContext : ITenantContext
{
    public string TenantId { get; }
    public string UserId { get; }
    public string UserName { get; }
    public string UserRole { get; }

    public TenantContext(IHttpContextAccessor http)
    {
        var ctx = http.HttpContext;
        var user = ctx?.User;

        TenantId  = user?.FindFirst("tenant_id")?.Value  ?? GetSession(ctx, "TenantId");
        UserId    = user?.FindFirst("user_id")?.Value    ?? GetSession(ctx, "UserId");
        UserName  = user?.FindFirst("user_name")?.Value  ?? GetSession(ctx, "UserName");
        UserRole  = user?.FindFirst("user_role")?.Value  ?? GetSession(ctx, "UserRole");
    }

    // Manual session read — avoids the GetString extension method ambiguity
    private static string GetSession(HttpContext? ctx, string key)
    {
        if (ctx?.Session == null) return string.Empty;
        ctx.Session.TryGetValue(key, out var bytes);
        return bytes is null ? string.Empty : System.Text.Encoding.UTF8.GetString(bytes);
    }
}



// Marker hub class — used by Infrastructure to avoid circular dependency with Web layer
public class AppNotificationHub : Hub { }

public class NotificationService : INotificationService
{
    private readonly IHubContext<AppNotificationHub> _hub;
    private readonly IConfiguration _config;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(IHubContext<AppNotificationHub> hub, IConfiguration config, ILogger<NotificationService> logger)
    {
        _hub = hub; _config = config; _logger = logger;
    }

    public async Task SendRealTimeAsync(string tenantId, string @event, object payload, CancellationToken ct = default)
    {
        await _hub.Clients.Group($"tenant_{tenantId}").SendAsync(@event, payload, ct);
        _logger.LogInformation("SignalR [{Event}] sent to tenant {TenantId}", @event, tenantId);
    }

    public async Task SendEmailAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        try
        {
            using var client = new SmtpClient(_config["Smtp:Host"], int.Parse(_config["Smtp:Port"] ?? "587"))
            {
                Credentials = new NetworkCredential(_config["Smtp:Username"], _config["Smtp:Password"]),
                EnableSsl = true
            };
            using var mail = new MailMessage(_config["Smtp:FromEmail"]!, to, subject, body) { IsBodyHtml = true };
            await client.SendMailAsync(mail, ct);
        }
        catch (Exception ex) { _logger.LogError(ex, "Email failed to {To}", to); }
    }
}

public class PasswordHasher : IPasswordHasher
{
    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, 100_000, HashAlgorithmName.SHA256, 32);
        return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }

    public bool Verify(string password, string storedHash)
    {
        var parts = storedHash.Split(':');
        if (parts.Length != 2) return false;
        var salt = Convert.FromBase64String(parts[0]);
        var storedHashBytes = Convert.FromBase64String(parts[1]);
        var computedHash = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, 100_000, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(computedHash, storedHashBytes);
    }
}
