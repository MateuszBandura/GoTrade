using api.DTOs;
using api.Services;

namespace api.Interfaces;

// A trainer's own listings. trainerId always comes from the token (User.GetUserId()),
// so every method works only on the caller's listings.
public interface IListingService
{
    // Active and Paused listings, newest first. Removed / Fulfilled ones are history, not shown here
    Task<List<ListingDto>> GetMineAsync(string trainerId);

    // The created listing, or the broken rules (unknown Pokemon, Have without attributes,
    // costume this form doesn't have, Max this form can't do)
    Task<ServiceResult<ListingDto>> CreateAsync(string trainerId, CreateListingDto dto);

    // Soft delete (Status = Removed). false = no such Active/Paused listing of THIS trainer -
    // someone else's listing looks exactly like a missing one
    Task<bool> RemoveAsync(string trainerId, int listingId);
}
