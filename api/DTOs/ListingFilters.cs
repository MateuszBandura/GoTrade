using System.ComponentModel.DataAnnotations;
using api.Enums;
using Microsoft.AspNetCore.Mvc;

namespace api.DTOs;

/// <summary>
/// Filters of the public listing list, bound from the query string:
/// ?kind=Have&amp;shiny=true&amp;max=Dynamax&amp;max=Gigantamax&amp;dexNumber=25.
/// A missing filter doesn't filter. Different filters combine with AND.
/// </summary>
/// <remarks>
/// The filters are literal: they match what the listing SAYS. A Want with "shiny: don't care"
/// (null) is not returned for shiny=true - "could this Have satisfy that Want" is matching, not filtering.
/// </remarks>
// [FromQuery(Name)]: camelCase in the URL, the OpenAPI document and the 400 error keys,
// like the JSON everywhere else (binding itself would be case-insensitive anyway)
public class ListingFilters
{
    /// <summary>Have or Want.</summary>
    [FromQuery(Name = "kind")]
    public ListingKind? Kind { get; set; }

    [FromQuery(Name = "shiny")]
    public bool? Shiny { get; set; }

    /// <summary>true = in a costume (any one), false = without a costume.</summary>
    [FromQuery(Name = "costume")]
    public bool? Costume { get; set; }

    [FromQuery(Name = "background")]
    public bool? Background { get; set; }

    /// <summary>Any of these values (OR), e.g. max=Dynamax&amp;max=Gigantamax.</summary>
    [FromQuery(Name = "max")]
    public List<MaxType>? Max { get; set; }

    /// <summary>A species: every form of it (25 = Pikachu and all its forms).</summary>
    [Range(1, int.MaxValue)]
    [FromQuery(Name = "dexNumber")]
    public int? DexNumber { get; set; }
}
