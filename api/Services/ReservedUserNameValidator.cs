using api.Entities;
using Microsoft.AspNetCore.Identity;

namespace api.Services;

// "me" is a route segment, not a username: /api/trainers/me/... is always the logged-in trainer
// (a literal segment wins over {username} in routing), so a trainer called "Me" would have
// a profile nobody can open. Identity runs every IUserValidator on CreateAsync and UpdateAsync,
// next to its own (unique username, allowed characters).
// The error comes back in Identity's shape ({ code, description }), like "username taken" -
// the register form already puts codes containing "UserName" under the username field
public class ReservedUserNameValidator : IUserValidator<AppUser>
{
    // Every literal segment directly under /api/trainers/ belongs here - nothing enforces it,
    // so a new one added to TrainersController must be added to this list too
    private static readonly string[] Reserved = ["me"];

    public Task<IdentityResult> ValidateAsync(UserManager<AppUser> manager, AppUser user)
    {
        // Compared the way Identity compares usernames, so "ME" and "Me" are caught too
        var normalized = manager.NormalizeName(user.UserName);
        var isReserved = Reserved.Any(r => manager.NormalizeName(r) == normalized);

        return Task.FromResult(isReserved
            ? IdentityResult.Failed(new IdentityError
            {
                Code = "ReservedUserName",
                Description = $"Username '{user.UserName}' is reserved.",
            })
            : IdentityResult.Success);
    }
}
