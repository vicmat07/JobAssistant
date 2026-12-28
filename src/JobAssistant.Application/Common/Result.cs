using System.Diagnostics.CodeAnalysis;

namespace JobAssistant.Application.Common;

public enum ErrorType
{
    Validation,
    NotFound,
    Conflict
}

public sealed record Error(ErrorType Type, string Message)
{
    /// <summary>Validation messages keyed by property name.</summary>
    public IDictionary<string, string[]> Details { get; init; } = new Dictionary<string, string[]>();

    public static Error NotFound(string message) => new(ErrorType.NotFound, message);

    public static Error Conflict(string message) => new(ErrorType.Conflict, message);

    public static Error Validation(string property, string message) =>
        Validation(new Dictionary<string, string[]> { [property] = [message] });

    public static Error Validation(IDictionary<string, string[]> details) =>
        new(ErrorType.Validation, "One or more validation errors occurred.") { Details = details };
}

public sealed class Result<T>
{
    private Result(T? value, Error? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }

    public Error? Error { get; }

    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Error error) => new(default, error);
}
