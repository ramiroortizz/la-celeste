namespace LaCeleste.Application.Common;

public sealed class Result<T>
{
    private Result(bool isSuccess, T? value, string? errorCode, IDictionary<string, string[]> errors)
    {
        IsSuccess = isSuccess;
        Value = value;
        ErrorCode = errorCode;
        Errors = errors;
    }

    public bool IsSuccess { get; }

    public T? Value { get; }

    public string? ErrorCode { get; }

    public IDictionary<string, string[]> Errors { get; }

    public static Result<T> Success(T value) =>
        new(true, value, null, new Dictionary<string, string[]>());

    public static Result<T> Failure(string errorCode) =>
        new(false, default, errorCode, new Dictionary<string, string[]>());

    public static Result<T> Invalid(IDictionary<string, string[]> errors) =>
        new(false, default, "validation_failed", errors);
}