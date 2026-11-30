namespace MIA_API_4LR.Common;

public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    Unauthorized
}

public sealed class Result<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public string? Error { get; }
    public ErrorType ErrorType { get; }

    private Result(bool isSuccess, T? value, string? error, ErrorType errorType)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
        ErrorType = errorType;
    }

    public static Result<T> Success(T value) => new(true, value, null, default);

    public static Result<T> Failure(ErrorType errorType, string error) => new(false, default, error, errorType);
}
