using System.ComponentModel.DataAnnotations;

namespace api.DTOs;

/// <summary>Login credentials.</summary>
public class LoginDto
{
    /// <summary>Accounts log in by email, not by username.</summary>
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}
