namespace api.Errors;

// The JSON body of a 500 response, written by ExceptionMiddleware
public class ApiException(int statusCode, string message, string? details)
{
    public int StatusCode { get; set; } = statusCode;
    public string Message { get; set; } = message;
    public string? Details { get; set; } = details;
}
