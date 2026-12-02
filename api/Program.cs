
using System.Text;
using api.Data;
using api.Data.Import;
using api.Entities;
using api.Interfaces;
using api.Middleware;
using api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace api;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddControllers();
        builder.Services.AddCors();
        builder.Services.AddDbContext<AppDbContext>(opt =>
        {
            opt.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
        });
        builder.Services.AddIdentityCore<AppUser>(opt =>
        {
            opt.User.RequireUniqueEmail = true;
        }).AddEntityFrameworkStores<AppDbContext>()
        .AddSignInManager();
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
        builder.Services.AddScoped<PokemonImporter>();

        // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
        //builder.Services.AddOpenApi(); // Add this line to add OpenAPI support (Useful for documentation)

        var app = builder.Build();

        // `dotnet run -- import` -> run the importer and exit, the API does not start
        if (args.Contains("import"))
        {
            using var scope = app.Services.CreateScope();
            var importer = scope.ServiceProvider.GetRequiredService<PokemonImporter>();
            await importer.RunAsync();
            return;
        }

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            // app.MapOpenApi();
        }

        // First in the pipeline, so it catches exceptions from everything after it.
        // It doesn't clear the response, so the CORS headers added further down stay on the 500
        // and the browser lets Angular read the error body
        app.UseMiddleware<ExceptionMiddleware>();

        app.UseHttpsRedirection();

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
