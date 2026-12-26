
using System.Text;
using System.Text.Json.Serialization;
using api.Data;
using api.Data.Import;
using api.Entities;
using api.Interfaces;
using api.Middleware;
using api.OpenApi;
using api.Routing;
using api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

namespace api;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Lowercase routes everywhere: [controller] -> "account", "pokemon" (see LowercaseRouteTransformer)
        builder.Services.AddControllers(opt =>
                opt.Conventions.Add(new RouteTokenTransformerConvention(new LowercaseRouteTransformer())))
            // Enums as their names in JSON ("kind": "Have"), both ways - not as numbers ("kind": 0).
            // allowIntegerValues: false - otherwise "kind": 7 would be read as a value the enum doesn't have
            .AddJsonOptions(opt => opt.JsonSerializerOptions.Converters.Add(
                new JsonStringEnumConverter(allowIntegerValues: false)));
        // The same again for the OpenAPI generator: it reads these global options, not the MVC ones above.
        // Without it the document would describe enums as integers while the API sends strings
        builder.Services.ConfigureHttpJsonOptions(opt =>
            opt.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
        // ...and lowercase URLs the app GENERATES itself (Url.Action, CreatedAtAction)
        builder.Services.AddRouting(opt => opt.LowercaseUrls = true);
        builder.Services.AddCors();
        builder.Services.AddDbContext<AppDbContext>(opt =>
        {
            opt.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
        });
        builder.Services.AddIdentityCore<AppUser>(opt =>
        {
            opt.User.RequireUniqueEmail = true;
        }).AddEntityFrameworkStores<AppDbContext>()
        .AddSignInManager()
        // Rejects "me" as a username - see the class
        .AddUserValidator<ReservedUserNameValidator>();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(opt =>
            {
                var key = builder.Configuration["TokenKey"] ?? throw new Exception("Unable to get token key");
                opt.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    // Default is 5 minutes of tolerance - a 15-minute token would live 20
                    ClockSkew = TimeSpan.Zero
                };
            });
        builder.Services.AddScoped<ITokenService, TokenService>();
        builder.Services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        builder.Services.AddScoped<IPokemonService, PokemonService>();
        builder.Services.AddScoped<IListingService, ListingService>();
        builder.Services.AddScoped<ITrainerService, TrainerService>();
        builder.Services.AddScoped<PokemonImporter>();

        // Builds the OpenAPI document from the controllers, DTOs and /// comments (served in Development only)
        // Transformers = our edits to the generated document (api/OpenApi/)
        builder.Services.AddOpenApi(opt =>
        {
            opt.AddDocumentTransformer<ApiInfoTransformer>();
            opt.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
            opt.AddOperationTransformer<AuthorizeOperationTransformer>();
        });

        // gzip/brotli for JSON. The browser says what it can unpack (Accept-Encoding), and HttpClient
        // in Angular gets plain JSON - nothing changes on the client. The catalog: ~200 KB -> ~25 KB
        builder.Services.AddResponseCompression(opt =>
        {
            // Off by default because of BREACH: over HTTPS, the SIZE of a compressed response can leak
            // a secret in it (token) if attacker-chosen text sits next to it. /api/account (the only
            // responses with tokens) is excluded in the pipeline below
            opt.EnableForHttps = true;
            opt.Providers.Add<BrotliCompressionProvider>(); // first = preferred when the browser takes both
            opt.Providers.Add<GzipCompressionProvider>();
        });

        var app = builder.Build();

        // `dotnet run -- import` -> run the importer and exit, the API does not start
        if (args.Contains("import"))
        {
            using var scope = app.Services.CreateScope();
            var importer = scope.ServiceProvider.GetRequiredService<PokemonImporter>();
            await importer.RunAsync();
            return;
        }

        // API docs, Development only - production shouldn't hand out a map of the API
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();              // the document: /openapi/v1.json
            app.MapScalarApiReference(opt => opt   // the page that reads it: /scalar
                .WithTitle("GoTrade API")
                // Code samples in what the client actually uses (default is curl)
                .WithDefaultHttpClient(ScalarTarget.JavaScript, ScalarClient.Fetch)
                .AddPreferredSecuritySchemes(BearerSecuritySchemeTransformer.SchemeName)
                // Keep the pasted token across page reloads (it lives 15 minutes anyway)
                .EnablePersistentAuthentication());
        }

        // First in the pipeline, so it catches exceptions from everything after it.
        // It doesn't clear the response, so the CORS headers added further down stay on the 500
        // and the browser lets Angular read the error body
        app.UseMiddleware<ExceptionMiddleware>();

        app.UseHttpsRedirection();

        // Early, so it wraps every response after it. UseWhen = this middleware only for matching
        // requests: everything except /api/account (BREACH, see AddResponseCompression).
        // PNG sprites are skipped by MIME type - they're compressed already
        app.UseWhen(ctx => !ctx.Request.Path.StartsWithSegments("/api/account"),
            branch => branch.UseResponseCompression());

        // Sprites: /sprites/pm25.icon.png. Two folders behind one URL - the composite provider asks them
        // in order, so a hand-made file in Sprites/manual beats the downloaded one in Sprites/pogo.
        // Before CORS/auth: a static file ends the request here, and <img> needs neither.
        var spriteDirs = new[]
        {
            SpriteSettings.ManualDir(app.Environment.ContentRootPath),
            SpriteSettings.PogoDir(app.Environment.ContentRootPath),
        };
        foreach (var dir in spriteDirs) Directory.CreateDirectory(dir); // PhysicalFileProvider throws on a missing folder

        app.UseStaticFiles(new StaticFileOptions
        {
            RequestPath = SpriteSettings.RequestPath,
            FileProvider = new CompositeFileProvider(spriteDirs.Select(d => new PhysicalFileProvider(d))),
            // Sprites almost never change - the browser may reuse them for a week without asking
            OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "public, max-age=604800",
        });

        // Angular dev server is another origin. Before auth: the preflight OPTIONS has no token.
        // AllowCredentials: without it the browser won't send or accept the refresh cookie cross-origin
        app.UseCors(options => options
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            .WithOrigins("http://localhost:4200", "https://localhost:4200"));

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();

        app.Run();
    }
}
