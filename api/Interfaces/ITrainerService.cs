using api.DTOs;

namespace api.Interfaces;

// Trainers as other people see them. A username from the URL is matched case-insensitively,
// the way Identity compares usernames (NormalizedUserName): "OJEJ" finds "ojej"
public interface ITrainerService
{
    // The public profile; null = no trainer with this username
    Task<TrainerProfileDto?> GetProfileAsync(string username);

    // The trainer's Id, for the services that work by Id (listings); null = no such trainer
    Task<string?> FindIdAsync(string username);
}
