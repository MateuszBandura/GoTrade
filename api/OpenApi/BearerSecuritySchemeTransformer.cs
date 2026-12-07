using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace api.OpenApi;

// Tells the document "this API takes a JWT in the Authorization header".
// Scalar reads it and shows a field for the token, then adds the header to its requests.
// This only DECLARES the scheme - which endpoints need it is AuthorizeOperationTransformer's job.
public class BearerSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    public const string SchemeName = "Bearer";

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes[SchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http, // "Authorization: <scheme> <token>"
            Scheme = "bearer",
            BearerFormat = "JWT",           // only informative
            Description = "The `token` from login / register / refresh (valid 15 minutes).",
        };

        return Task.CompletedTask;
    }
}
