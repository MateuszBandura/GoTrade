using System.Linq.Expressions;
using api.Data;
using api.DTOs;
using api.Entities;
using api.Enums;
using api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace api.Services;

// The database has the last word on the listing rules (CHECKs, the composite costume FK) -
// but a rule it enforces surfaces as an exception = a 500. So the service checks the same rules
// first and answers with a 400 that says what's wrong. The ones a CHECK can't express
// (Max availability lives in another table) exist ONLY here. See NotesDB.txt, TradeListing.
public class ListingService(AppDbContext db) : IListingService
{
    // What "my listings" means everywhere: GetMine shows exactly what Remove can remove
    private static readonly ListingStatus[] OpenStatuses = [ListingStatus.Active, ListingStatus.Paused];

    // One projection for both reading the list and returning a new listing.
    // An Expression (not a Func): EF translates it into SQL - the navigations become JOINs,
    // and only the columns used here are read.
    private static readonly Expression<Func<TradeListing, ListingDto>> ToDto = l => new ListingDto
    {
        Id = l.Id,
        Kind = l.Kind,
        Status = l.Status,
        // Registration always sets it; the ! is only for IdentityUser's nullable type
        TrainerUsername = l.Trainer.User.UserName!,
        PokemonId = l.PokemonId,
        PokemonName = l.Pokemon.Name,
        DexNumber = l.Pokemon.DexNumber,
        // A chosen costume has its own sprite (already falling back to the form's at import)
        SpriteName = l.PokemonCostume != null ? l.PokemonCostume.SpriteName : l.Pokemon.SpriteName,
        IsShiny = l.IsShiny,
        HasCostume = l.HasCostume,
        CostumeId = l.CostumeId,
        CostumeName = l.PokemonCostume != null ? l.PokemonCostume.Costume.DisplayName : null,
        MaxType = l.MaxType,
        HasBackground = l.HasBackground,
        Notes = l.Notes,
        CreatedAt = l.CreatedAt,
    };

    public async Task<List<ListingDto>> GetMineAsync(string trainerId)
    {
        return await db.TradeListings
            .Where(l => l.TrainerId == trainerId && OpenStatuses.Contains(l.Status))
            // Id as a tie-breaker: two listings from the same instant keep a stable order
            .OrderByDescending(l => l.CreatedAt)
            .ThenByDescending(l => l.Id)
            .Select(ToDto)
            .ToListAsync();
    }

    public async Task<List<ListingDto>> GetActiveOfTrainerAsync(string trainerId)
    {
        return await db.TradeListings
            .Where(l => l.TrainerId == trainerId && l.Status == ListingStatus.Active)
            .OrderByDescending(l => l.CreatedAt)
            .ThenByDescending(l => l.Id)
            .Select(ToDto)
            .ToListAsync();
    }

    public async Task<List<ListingDto>> GetActiveAsync(ListingFilters filters, string? excludeTrainerId)
    {
        // Only Active: Paused means "not now" - the author still sees it under their own listings
        var query = db.TradeListings.Where(l => l.Status == ListingStatus.Active);

        // Conditional Where: EF builds the SQL from what was added, so a missing filter
        // simply isn't in the WHERE (no "kind IS NULL OR ..." tricks). Each Where adds an AND
        if (filters.Kind is not null)
            query = query.Where(l => l.Kind == filters.Kind);
        if (filters.Shiny is not null)
            query = query.Where(l => l.IsShiny == filters.Shiny);
        if (filters.Costume is not null)
            query = query.Where(l => l.HasCostume == filters.Costume);
        if (filters.Background is not null)
            query = query.Where(l => l.HasBackground == filters.Background);
        // A list -> SQL "MaxType" = ANY (@max): one of them (OR) inside this one filter
        if (filters.Max is { Count: > 0 })
            query = query.Where(l => l.MaxType != null && filters.Max.Contains(l.MaxType.Value));
        // A JOIN to Pokemon: the species is on the form, not on the listing
        if (filters.DexNumber is not null)
            query = query.Where(l => l.Pokemon.DexNumber == filters.DexNumber);
        if (excludeTrainerId is not null)
            query = query.Where(l => l.TrainerId != excludeTrainerId);

        // TODO: paging (the next step) - this returns every Active listing
        return await query
            .OrderByDescending(l => l.CreatedAt)
            .ThenByDescending(l => l.Id)
            .Select(ToDto)
            .ToListAsync();
    }

    public async Task<ServiceResult<ListingDto>> CreateAsync(string trainerId, CreateListingDto dto)
    {
        // [Required] already rejected nulls before we got here
        var pokemonId = dto.PokemonId!.Value;
        var kind = dto.Kind!.Value;

        // Unreleased counts as unknown - the catalog doesn't offer those either
        var pokemon = await db.Pokemon
            .Where(p => p.Id == pokemonId && p.IsReleased)
            .Select(p => new
            {
                p.DynamaxAvailable,
                p.GigantamaxAvailable,
                HasCostumes = p.PokemonCostumes.Any(),
            })
            .SingleOrDefaultAsync();
        if (pokemon is null)
            return Fail(nameof(dto.PokemonId), "No released Pokemon with this id.");

        // Collect every broken rule, not just the first - the form can mark all fields at once
        var errors = new List<FieldError>();

        // A Have is one real Pokemon: each attribute is known (same rule as CK_TradeListing_HaveAttributesSet)
        if (kind == ListingKind.Have)
        {
            const string requiredForHave = "Required for a Have listing.";
            if (dto.IsShiny is null) errors.Add(new(nameof(dto.IsShiny), requiredForHave));
            if (dto.HasCostume is null) errors.Add(new(nameof(dto.HasCostume), requiredForHave));
            if (dto.MaxType is null) errors.Add(new(nameof(dto.MaxType), requiredForHave));
            if (dto.HasBackground is null) errors.Add(new(nameof(dto.HasBackground), requiredForHave));
        }

        // Only costumes we know about: a form without any in our data can't be "in a costume"
        // (Armored Mewtwo is a form AND a costume at once - it's its own row, with no costumes).
        // No CHECK can do this one - the costumes live in another table
        if (dto.HasCostume == true && !pokemon.HasCostumes)
            errors.Add(new(nameof(dto.HasCostume), "This Pokemon has no costumes."));

        // A Have is one real Pokemon, so its costume is a specific one from the list.
        // (On a Want, no CostumeId = any costume.) Same rule as CK_TradeListing_HaveCostumeChosen
        if (kind == ListingKind.Have && dto.HasCostume == true && pokemon.HasCostumes && dto.CostumeId is null)
            errors.Add(new(nameof(dto.CostumeId), "A Have with a costume must say which one."));

        if (dto.CostumeId is not null)
        {
            // Same rule as CK_TradeListing_CostumeRequiresHasCostume
            if (dto.HasCostume != true)
                errors.Add(new(nameof(dto.CostumeId), "A costume requires hasCostume = true."));

            // Same rule as the composite FK (PokemonId, CostumeId) -> PokemonCostume
            var formHasCostume = await db.PokemonCostumes
                .AnyAsync(pc => pc.PokemonId == pokemonId && pc.CostumeId == dto.CostumeId);
            if (!formHasCostume)
                errors.Add(new(nameof(dto.CostumeId), "This Pokemon has no such costume."));
        }

        // No CHECK can do this one - the availability lives in the Pokemon table.
        // Shiny is deliberately NOT checked: shinyAvailable comes from a stale source (pogoapi)
        if (dto.MaxType == MaxType.Dynamax && !pokemon.DynamaxAvailable)
            errors.Add(new(nameof(dto.MaxType), "This Pokemon can't be Dynamax."));
        if (dto.MaxType == MaxType.Gigantamax && !pokemon.GigantamaxAvailable)
            errors.Add(new(nameof(dto.MaxType), "This Pokemon can't be Gigantamax."));

        // The game as of 2026-12: Dynamax / Gigantamax Pokemon come without costumes.
        // A fact about today's game, not a law of the data - so only here (no CHECK, no migration).
        // If Niantic ever releases one, delete this rule and its mirror in the client's listing form
        if ((dto.MaxType is MaxType.Dynamax or MaxType.Gigantamax) && dto.HasCostume == true)
            errors.Add(new(nameof(dto.MaxType), "Dynamax / Gigantamax Pokemon have no costumes."));

        if (errors.Count > 0) return ServiceResult<ListingDto>.Fail(errors);

        var listing = new TradeListing
        {
            TrainerId = trainerId,
            PokemonId = pokemonId,
            Kind = kind,
            IsShiny = dto.IsShiny,
            HasCostume = dto.HasCostume,
            CostumeId = dto.CostumeId,
            MaxType = dto.MaxType,
            HasBackground = dto.HasBackground,
            // "   " is not a note
            Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
        };
        db.TradeListings.Add(listing);
        await db.SaveChangesAsync();

        // Read it back through the same projection: names and sprite come from the joined tables
        var created = await db.TradeListings
            .Where(l => l.Id == listing.Id)
            .Select(ToDto)
            .SingleAsync();
        return ServiceResult<ListingDto>.Ok(created);
    }

    public async Task<bool> RemoveAsync(string trainerId, int listingId)
    {
        // TODO (with trades): may a listing tied to a Proposed / Accepted trade be removed?
        // Decide next to the NotesDB rule "a listing used in a trade can't be edited"
        // ExecuteUpdate = one UPDATE ... WHERE straight in the database, without loading the row first.
        // The WHERE does the ownership check too: someone else's listing simply matches 0 rows
        var updated = await db.TradeListings
            .Where(l => l.Id == listingId && l.TrainerId == trainerId && OpenStatuses.Contains(l.Status))
            .ExecuteUpdateAsync(s => s
                .SetProperty(l => l.Status, ListingStatus.Removed)
                .SetProperty(l => l.UpdatedAt, DateTime.UtcNow));

        return updated == 1;
    }

    public async Task<bool> SetStatusAsync(string trainerId, int listingId, ListingStatus status)
    {
        // The DTO already lets only these two through; this guards future callers (trades, tests)
        // from using it as a back door around RemoveAsync and its rules. A programming error -> 500
        if (status is not (ListingStatus.Active or ListingStatus.Paused))
            throw new ArgumentOutOfRangeException(nameof(status), status, "Only Active or Paused can be set here.");

        // TODO (with trades): may a listing tied to a Proposed / Accepted trade be paused? Same
        // question as in RemoveAsync - decide both next to the NotesDB "used in a trade" rule
        // Same WHERE as RemoveAsync: only the caller's own, only Active / Paused.
        // Setting the status a listing already has still matches the row - a harmless repeat, not an error
        var updated = await db.TradeListings
            .Where(l => l.Id == listingId && l.TrainerId == trainerId && OpenStatuses.Contains(l.Status))
            .ExecuteUpdateAsync(s => s
                .SetProperty(l => l.Status, status)
                .SetProperty(l => l.UpdatedAt, DateTime.UtcNow));

        return updated == 1;
    }

    private static ServiceResult<ListingDto> Fail(string field, string message) =>
        ServiceResult<ListingDto>.Fail([new FieldError(field, message)]);
}
