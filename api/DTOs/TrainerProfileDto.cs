using api.Enums;

namespace api.DTOs;

/// <summary>A trainer's public profile. Never the friend code - that one stays private.</summary>
public class TrainerProfileDto
{
    public string Username { get; set; } = string.Empty;

    /// <summary>Null = the trainer hasn't set it.</summary>
    public Team? Team { get; set; }

    /// <summary>Null = the trainer hasn't set it.</summary>
    public int? Level { get; set; }

    /// <summary>When the account was created, UTC.</summary>
    public DateTime MemberSince { get; set; }
}
