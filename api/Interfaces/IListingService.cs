using api.DTOs;
using api.Enums;
using api.Services;

namespace api.Interfaces;

// Listings. Wherever a trainerId appears it comes from the token (User.GetUserId() / FindUserId()),
// never from the request, so the "Mine" methods work only on the caller's listings.
public interface IListingService
{
    // The public list: Active listings of everyone, newest first, narrowed by the filters
    // (a null filter doesn't filter). excludeTrainerId = the logged-in caller, whose listings
    // have their own section in the UI
    Task<List<ListingDto>> GetActiveAsync(ListingFilters filters, string? excludeTrainerId);

    // Active and Paused listings, newest first. Removed / Fulfilled ones are history, not shown here
    Task<List<ListingDto>> GetMineAsync(string trainerId);

    // One trainer's Active listings, newest first - their public profile. Paused ones are left out,
    // as in the public list. trainerId comes from ITrainerService.FindIdAsync (a username in the URL)
    Task<List<ListingDto>> GetActiveOfTrainerAsync(string trainerId);

    // The created listing, or the broken rules (unknown Pokemon, Have without attributes,
    // costume this form doesn't have, Max this form can't do)
    Task<ServiceResult<ListingDto>> CreateAsync(string trainerId, CreateListingDto dto);

    // Soft delete (Status = Removed). false = no such Active/Paused listing of THIS trainer -
    // someone else's listing looks exactly like a missing one
    Task<bool> RemoveAsync(string trainerId, int listingId);

    // Pause / resume: status must be Paused or Active (the DTO rejects anything else with a 400,
    // and the service throws on anything else - a caller bug, not user input).
    // false = no such Active/Paused listing of THIS trainer, like RemoveAsync
    Task<bool> SetStatusAsync(string trainerId, int listingId, ListingStatus status);
}
