using api.DTOs;
using api.Extensions;
using api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

// "me" = the logged-in trainer; /api/trainers/{username}/... = anyone's public profile.
// The literal "me" segment wins over a {username} parameter in routing, so both can live here
// (and registration rejects the username "me" - ReservedUserNameValidator).
// [Authorize] on the class = secure by default: a new action is protected unless it opts out
// with [AllowAnonymous], as the public profile endpoints do.
[Authorize]
public class TrainersController(IListingService listingService, ITrainerService trainerService)
    : BaseApiController
{
    /// <summary>A trainer's public profile.</summary>
    /// <remarks>
    /// No login needed. The username is matched case-insensitively; the response has the stored
    /// spelling. The friend code is never part of it.
    /// </remarks>
    /// <param name="username">The trainer's username.</param>
    /// <response code="404">No trainer with this username.</response>
    [AllowAnonymous]
    [HttpGet("{username}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TrainerProfileDto>> GetProfile(string username)
    {
        var profile = await trainerService.GetProfileAsync(username);

        return profile is null ? NotFound() : profile;
    }

    /// <summary>A trainer's Active listings.</summary>
    /// <remarks>
    /// No login needed. Newest first; Paused ones are left out, as in the public list.
    /// A trainer without listings gets an empty list - a 404 means the trainer doesn't exist.
    /// </remarks>
    /// <param name="username">The trainer's username (case-insensitive).</param>
    /// <response code="404">No trainer with this username.</response>
    [AllowAnonymous]
    [HttpGet("{username}/listings")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<ListingDto>>> GetTrainerListings(string username)
    {
        var trainerId = await trainerService.FindIdAsync(username);
        if (trainerId is null) return NotFound();

        return await listingService.GetActiveOfTrainerAsync(trainerId);
    }

    /// <summary>The logged-in trainer's listings.</summary>
    /// <remarks>Active and Paused ones, newest first. Removed listings are not returned.</remarks>
    [HttpGet("me/listings")]
    public async Task<ActionResult<List<ListingDto>>> GetMyListings()
    {
        return await listingService.GetMineAsync(User.GetUserId());
    }

    /// <summary>Adds a listing for the logged-in trainer.</summary>
    /// <remarks>
    /// A Have must set isShiny, hasCostume, maxType and hasBackground. On a Want, null = don't care.
    /// Shiny is not checked against the catalog; Dynamax / Gigantamax are.
    /// </remarks>
    /// <response code="201">Created; the body is the new listing.</response>
    /// <response code="400">
    /// Broken rules, as ValidationProblemDetails keyed by field: unknown Pokemon, a Have without
    /// its attributes, a costume this form doesn't have, a Max this form can't do.
    /// </response>
    [HttpPost("me/listings")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ListingDto>> CreateMyListing(CreateListingDto dto)
    {
        var result = await listingService.CreateAsync(User.GetUserId(), dto);

        if (!result.Succeeded)
        {
            // Into ModelState -> the same 400 shape as the [Required] / [StringLength] errors
            foreach (var error in result.Errors)
                ModelState.AddModelError(error.Field, error.Message);
            return ValidationProblem();
        }

        // No Location header: there is no "GET one listing" endpoint (yet) to point at
        return StatusCode(StatusCodes.Status201Created, result.Value);
    }

    /// <summary>Pauses or resumes one of the logged-in trainer's listings.</summary>
    /// <remarks>
    /// Paused = left out of the public list; the author still sees it under their own listings.
    /// Setting the status the listing already has is not an error.
    /// </remarks>
    /// <param name="id">Listing Id.</param>
    /// <param name="dto">The new status: Paused or Active.</param>
    /// <response code="204">Status set.</response>
    /// <response code="400">The status is missing or isn't Active / Paused.</response>
    /// <response code="404">No such Active or Paused listing of this trainer (someone else's counts as missing).</response>
    [HttpPatch("me/listings/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> SetMyListingStatus(int id, UpdateListingStatusDto dto)
    {
        // Status.Value is safe: [Required] already turned a missing one into a 400
        var updated = await listingService.SetStatusAsync(User.GetUserId(), id, dto.Status!.Value);

        return updated ? NoContent() : NotFound();
    }

    /// <summary>Removes one of the logged-in trainer's listings.</summary>
    /// <remarks>A soft delete: the listing gets status Removed and disappears from the lists.</remarks>
    /// <param name="id">Listing Id.</param>
    /// <response code="204">Removed.</response>
    /// <response code="404">No such Active or Paused listing of this trainer (someone else's counts as missing).</response>
    [HttpDelete("me/listings/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> RemoveMyListing(int id)
    {
        var removed = await listingService.RemoveAsync(User.GetUserId(), id);

        return removed ? NoContent() : NotFound();
    }
}
