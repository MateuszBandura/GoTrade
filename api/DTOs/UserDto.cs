namespace api.DTOs;

// What we send back after a successful register/login. The client stores the
// token and attaches it as "Authorization: Bearer <token>" on later requests.

/// <summary>The logged-in user.</summary>
public class UserDto
{
    public string Username { get; set; } = string.Empty;

    /// <summary>Access token (JWT), valid 15 minutes. Send as "Authorization: Bearer &lt;token&gt;".</summary>
    public string Token { get; set; } = string.Empty;
}
