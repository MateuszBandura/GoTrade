namespace api.Services;

// A rule broken by the request, tied to the request field it's about
public record FieldError(string Field, string Message);

// The outcome of a service call that can be refused by a business rule:
// either a value, or the list of broken rules. Not an exception - a refused request is a normal
// outcome, not a crash. The controller turns Errors into a 400 with the same shape as
// [Required] / [StringLength] errors (ValidationProblemDetails), so the client handles both the same way.
public class ServiceResult<T>
{
    public T? Value { get; private init; }

    public IReadOnlyList<FieldError> Errors { get; private init; } = [];

    public bool Succeeded => Errors.Count == 0;

    public static ServiceResult<T> Ok(T value) => new() { Value = value };

    public static ServiceResult<T> Fail(IReadOnlyList<FieldError> errors) => new() { Errors = errors };
}
