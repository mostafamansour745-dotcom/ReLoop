namespace ReLoop.Api.Services;

public enum ServiceErrorType
{
    NotFound,
    ValidationError,
    Conflict
}

public sealed record ServiceError(ServiceErrorType Type, string Message);

public sealed class ServiceResult<T>
{
    private ServiceResult(T value)
    {
        Value = value;
        IsSuccess = true;
    }

    private ServiceResult(ServiceError error)
    {
        Error = error;
        IsSuccess = false;
    }

    public bool IsSuccess { get; }
    public T? Value { get; }
    public ServiceError? Error { get; }

    public static ServiceResult<T> Success(T value) => new(value);
    public static ServiceResult<T> NotFound(string message = "Problem not found.") => new(new ServiceError(ServiceErrorType.NotFound, message));
    public static ServiceResult<T> Validation(string message) => new(new ServiceError(ServiceErrorType.ValidationError, message));
    public static ServiceResult<T> Conflict(string message) => new(new ServiceError(ServiceErrorType.Conflict, message));
}
