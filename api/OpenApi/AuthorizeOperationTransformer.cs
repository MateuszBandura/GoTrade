using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace api.OpenApi;

// Runs once per endpoint. Endpoints that need a login get a padlock in the document (and Scalar
// sends the Bearer token with them); public ones (the catalog, login itself) stay open.
// Without this, the scheme from BearerSecuritySchemeTransformer would be declared but used nowhere.
public class AuthorizeOperationTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        // [Authorize] on the action or its controller ends up in the endpoint metadata;
        // [AllowAnonymous] wins over it, the same way it does in the real pipeline
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        var requiresAuth = metadata.OfType<IAuthorizeData>().Any()
                           && !metadata.OfType<IAllowAnonymous>().Any();
        if (!requiresAuth) return Task.CompletedTask;

        operation.Security ??= [];
        operation.Security.Add(new OpenApiSecurityRequirement
        {
            // A reference to the scheme declared in the document, not a copy of it.
            // The list = OAuth scopes, unused by a plain JWT
            [new OpenApiSecuritySchemeReference(BearerSecuritySchemeTransformer.SchemeName, context.Document)] = [],
        });

        operation.Responses ??= new OpenApiResponses();
        operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Not logged in or the token expired." });

        return Task.CompletedTask;
    }
}
