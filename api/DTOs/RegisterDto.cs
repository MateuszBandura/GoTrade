using System.ComponentModel.DataAnnotations;

namespace api.DTOs;

/// <summary>A new account. Creates the user and its trainer profile.</summary>
public class RegisterDto
{
    /// <summary>Shown to other trainers. Must be unique.</summary>
    [Required]
    public string Username { get; set; } = string.Empty;

    /// <summary>Used to log in. Must be unique.</summary>
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    /// <summary>6-50 characters, plus Identity's default rules (digit, upper and lower case, symbol).</summary>
    [Required]
    [StringLength(50, MinimumLength = 6)]
    public string Password { get; set; } = string.Empty;

    /// <summary>Pokémon GO friend code: exactly 12 digits, no spaces.</summary>
    [Required]
    [StringLength(12, MinimumLength = 12)]
    [RegularExpression(@"^\d{12}$", ErrorMessage = "Friend code must be 12 digits.")]
    public string FriendCode { get; set; } = string.Empty;

}
