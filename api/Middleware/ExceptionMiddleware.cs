using System.Net;
using System.Text.Json;
using api.Errors;

namespace api.Middleware;

// Turns any unhandled exception into a 500 with a JSON body the client knows how to show.
// Conventional middleware (not IMiddleware): RequestDelegate comes in through the constructor.
public class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger, IHostEnvironment env)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{message}", ex.Message);

            context.Response.ContentType = "application/json";
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

            // Production gets a generic message only: the exception text can reveal internals
            // (table names, SQL, file paths) to anyone who triggers the error
            var response = env.IsDevelopment()
                ? new ApiException(context.Response.StatusCode, ex.Message, ex.StackTrace)
                : new ApiException(context.Response.StatusCode, "Internal server error", null);

            await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
        }
    }
}
