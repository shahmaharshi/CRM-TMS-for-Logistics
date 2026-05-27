using System.ComponentModel.DataAnnotations;

namespace AutoTransport.Web.Models;

public class LoginViewModel
{
    [Required] public string TenantId { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
    public string? ReturnUrl { get; set; }
}
