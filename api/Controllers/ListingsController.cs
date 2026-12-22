using api.DTOs;
using api.Extensions;
using api.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

// The public side of listings: browsing works without logging in, like the Pokemon catalog.
// A trainer's OWN listings (add, remove, Paused ones) live under /api/trainers/me/listings.
public class ListingsController(IListingService listingService) : BaseApiController
{
    /// <summary>Active listings of other trainers.</summary>
    /// <remarks>
    /// Newest first. No login needed: without an Authorization header you get everyone's listings.
    /// With a valid token the caller's own listings are left out (they are under /api/trainers/me/listings).
    ///
    /// Filters (all optional, combined with AND; they match what the listing says, so a Want with
    /// "don't care" (null) doesn't match shiny=true):
    /// - kind: Have or Want
    /// - shiny, costume, background: true or false
    /// - max: Dynamax, Gigantamax or None; repeat it for "any of these" (max=Dynamax&amp;max=Gigantamax)
    /// - dexNumber: a species, every form of it (25 = Pikachu)
    /// </remarks>
    /// <response code="400">A filter has a value it can't take (kind=Trade, max=Huge, dexNumber=0...).</response>
    /// <response code="401">An Authorization header was sent, but its token is invalid or expired. Refresh and retry.</response>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<ListingDto>>> GetListings([FromQuery] ListingFilters filters)
    {
        // A guest sends no header. A header whose token failed means a logged-in user with an
        // expired token: answering as to a guest would mix their own listings in, silently.
        // A 401 lets the client's jwtInterceptor refresh and retry, like on any protected endpoint.
        // Challenge() = the JWT scheme's own 401, with WWW-Authenticate: Bearer error="invalid_token"
        if (Request.Headers.Authorization.Count > 0 && User.Identity?.IsAuthenticated != true)
            return Challenge();

        // [FromQuery] on a class: each property is its own query parameter (?kind=Have&shiny=true).
        // Bad values never get here - the binder answers 400 for kind=foo or max=7 (not in the enum),
        // [Range] for dexNumber=0; enum values match case-insensitively (have / Have)
        return await listingService.GetActiveAsync(filters, User.FindUserId());
    }
}
