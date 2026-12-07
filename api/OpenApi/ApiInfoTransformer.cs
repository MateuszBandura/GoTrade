using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace api.OpenApi;

// The header of the OpenAPI document - Scalar shows it above the endpoint list.
// Things that apply to the whole API and fit on no single endpoint go here (Description is Markdown).
public class ApiInfoTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Info = new OpenApiInfo
        {
            Title = "GoTrade API",
            Version = "v1",
            Description = """
                Pokémon GO trade marketplace for Poznań: trainers post what they have and want,
                the app finds mutual matches.

                ## Authentication
                - **Access token** (JWT, 15 min) comes in the body of `login` / `register` / `refresh`.
                  Send it as `Authorization: Bearer <token>`. In this page: paste it into the Bearer field.
                - **Refresh token** (14 days) is an HttpOnly cookie, sent only to `/api/account/*`.
                  Every `refresh` replaces it. Here the browser handles it on its own -
                  call `login`, then `refresh` works.

                ## Errors
                - `400`: validation errors (`ValidationProblemDetails`).
                - `401`: no token, expired token or wrong credentials.
                - `500`: `{ "statusCode", "message", "details" }` - `details` (stack trace) in Development only.

                ## Sprites
                `spriteName` fields are file stems: `/sprites/{spriteName}.icon.png`,
                shiny `/sprites/{spriteName}.s.icon.png`. `null` = no sprite exists.
                """,
        };

        return Task.CompletedTask;
    }
}
