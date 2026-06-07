namespace MacroLicense.Application.Common;

public class Result
{
    protected Result(bool succeeded, string code, string message)
    {
        Succeeded = succeeded;
        Code = code;
        Message = message;
    }

    public bool Succeeded { get; }
    public string Code { get; }
    public string Message { get; }

    public static Result Success() => new(true, "OK", "OK");
    public static Result Failure(string code, string message) => new(false, code, message);
}

public sealed class Result<T> : Result
{
    private Result(bool succeeded, string code, string message, T? value)
        : base(succeeded, code, message)
    {
        Value = value;
    }

    public T? Value { get; }

    public static Result<T> Success(T value) => new(true, "OK", "OK", value);
    public static new Result<T> Failure(string code, string message) => new(false, code, message, default);
}
