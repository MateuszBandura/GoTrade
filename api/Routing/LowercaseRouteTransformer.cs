namespace api.Routing;

// Turns route tokens to lowercase: [controller] in "api/[controller]" -> PokemonController = "pokemon".
// Used by RouteTokenTransformerConvention (Program.cs), so it changes the routes themselves - and with
// them the paths in the OpenAPI document. Not cosmetic: the refresh cookie has Path=/api/account and
// cookie paths are case-sensitive, so a request to /api/Account/refresh would go without the cookie.
public class LowercaseRouteTransformer : IOutboundParameterTransformer
{
    public string? TransformOutbound(object? value) => value?.ToString()?.ToLowerInvariant();
}
