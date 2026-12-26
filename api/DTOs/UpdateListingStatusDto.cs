using System.ComponentModel.DataAnnotations;
using api.Enums;

namespace api.DTOs;

/// <summary>Pauses or resumes one of the logged-in trainer's listings.</summary>
public class UpdateListingStatusDto
{
    /// <summary>
    /// Paused = hidden from the public list (the author still sees it), Active = shown again.
    /// Removed is set by DELETE, Fulfilled will come with trades.
    /// </summary>
    // Nullable + [Required]: a plain enum would default to Active when the field is missing,
    // and a body without "status" would silently resume the listing.
    // null is in AllowedValues on purpose: a missing status is [Required]'s error, not a second message here
    [Required]
    [AllowedValues(null, ListingStatus.Active, ListingStatus.Paused,
        ErrorMessage = "Only Active or Paused can be set here.")]
    public ListingStatus? Status { get; set; }
}
