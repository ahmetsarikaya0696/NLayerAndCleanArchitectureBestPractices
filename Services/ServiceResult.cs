using System.Net;
using System.Text.Json.Serialization;

namespace App.Services;

/// <summary>
/// Success may carry warnings. Only failures represent unsuccessful operations.
/// Result creation is centralized in the factory methods.
/// </summary>
public abstract record ServiceResult<T>
{
    private ServiceResult() { }

    public sealed record Succeeded : ServiceResult<T>
    {
        internal Succeeded(
            T? value, bool hasValue, string? info,
            IReadOnlyList<string> warnings, HttpStatusCode code, string? createdUrl = null)
        {
            ResultRules.EnsureSuccess(code);
            ResultRules.EnsureWarningsCanBeReturned(warnings, code);
            Value = value;
            HasValue = hasValue;
            Info = info;
            WarningMessages = warnings;
            Code = code;
            CreatedUrl = createdUrl;
        }

        public T? Value { get; }
        public bool HasValue { get; }
        public string? Info { get; }
        public IReadOnlyList<string> WarningMessages { get; }
        public HttpStatusCode Code { get; }
        public string? CreatedUrl { get; }
    }

    public sealed record Failed : ServiceResult<T>
    {
        internal Failed(T? partialValue, bool hasPartialValue,
            IReadOnlyList<string> errors, HttpStatusCode code)
        {
            ResultRules.EnsureFailure(code);
            if (errors.Count == 0)
                throw new ArgumentException("At least one error is required.", nameof(errors));

            PartialValue = partialValue;
            HasPartialValue = hasPartialValue;
            Errors = errors;
            Code = code;
        }

        public T? PartialValue { get; }
        public bool HasPartialValue { get; }
        public IReadOnlyList<string> Errors { get; }
        public HttpStatusCode Code { get; }
    }

    // Keep existing read-only result access while avoiding mutable, contradictory states.
    public T? Data => this switch
    {
        Succeeded { HasValue: true } success => success.Value,
        Failed { HasPartialValue: true } failure => failure.PartialValue,
        _ => default
    };

    [JsonIgnore]
    public bool HasData => this switch
    {
        Succeeded success => success.HasValue,
        Failed failure => failure.HasPartialValue,
        _ => false
    };

    public string? Message => this switch
    {
        Succeeded success => success.Info,
        Failed failure => failure.Errors[0],
        _ => null
    };

    public bool IsSuccess => this is Succeeded;

    [JsonIgnore]
    public bool IsFail => !IsSuccess;

    // Retain the pre-existing error collection contract.
    public IReadOnlyList<string>? ErrorMessages =>
        this is Failed failure ? failure.Errors : null;

    public IReadOnlyList<string> Warnings =>
        this is Succeeded success ? success.WarningMessages : Array.Empty<string>();

    [JsonIgnore]
    public MessageTypeEnum MessageType => this switch
    {
        Succeeded { WarningMessages.Count: > 0 } => MessageTypeEnum.Warning,
        Succeeded => MessageTypeEnum.Success,
        Failed => MessageTypeEnum.Error,
        _ => MessageTypeEnum.Error
    };

    [JsonIgnore]
    public HttpStatusCode StatusCode => this switch
    {
        Succeeded success => success.Code,
        Failed failure => failure.Code,
        _ => HttpStatusCode.InternalServerError
    };

    [JsonIgnore]
    public string? UrlAsCreated => this is Succeeded success ? success.CreatedUrl : null;

    public static ServiceResult<T> Success(
        T data, HttpStatusCode statusCode = HttpStatusCode.OK)
        => new Succeeded(data, true, null, [], statusCode);

    public static ServiceResult<T> Success(
        T data, string message, HttpStatusCode statusCode = HttpStatusCode.OK)
        => new Succeeded(data, true, message, [], statusCode);

    public static ServiceResult<T> SuccessAsCreated(T data, string url)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);
        return new Succeeded(data, true, null, [], HttpStatusCode.Created, url);
    }

    public static ServiceResult<T> SuccessWithWarnings(
        T data, IEnumerable<string> warnings, string? message = null,
        HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        var items = ResultRules.SnapshotMessages(warnings, nameof(warnings));
        return new Succeeded(data, true, message ?? items[0], items, statusCode);
    }

    /// <summary>A warning is a successful operation, never a failure.</summary>
    public static ServiceResult<T> Warning(
        T data, string message, HttpStatusCode statusCode = HttpStatusCode.OK)
        => SuccessWithWarnings(data, [message], message, statusCode);

    /// <summary>
    /// Compatibility overload for a successful operation with a warning but no payload.
    /// HasData is false even if T is a value type.
    /// </summary>
    public static ServiceResult<T> Warning(
        string message, HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        var messages = ResultRules.SnapshotMessages([message], nameof(message));
        return new Succeeded(default, false, message, messages, statusCode);
    }

    public static ServiceResult<T> Fail(
        List<string> errorMessages, HttpStatusCode statusCode = HttpStatusCode.BadRequest)
        => new Failed(default, false,
            ResultRules.SnapshotMessages(errorMessages, nameof(errorMessages)), statusCode);

    public static ServiceResult<T> Fail(
        string errorMessage, HttpStatusCode statusCode = HttpStatusCode.BadRequest)
        => new Failed(default, false,
            ResultRules.SnapshotMessages([errorMessage], nameof(errorMessage)), statusCode);

    public static ServiceResult<T> Fail(
        T data, string message, HttpStatusCode statusCode = HttpStatusCode.BadRequest)
        => new Failed(data, true,
            ResultRules.SnapshotMessages([message], nameof(message)), statusCode);
}

public abstract record ServiceResult
{
    private ServiceResult() { }

    public sealed record Succeeded : ServiceResult
    {
        internal Succeeded(string? info, IReadOnlyList<string> warnings, HttpStatusCode code)
        {
            ResultRules.EnsureSuccess(code);
            ResultRules.EnsureWarningsCanBeReturned(warnings, code);
            Info = info;
            WarningMessages = warnings;
            Code = code;
        }

        public string? Info { get; }
        public IReadOnlyList<string> WarningMessages { get; }
        public HttpStatusCode Code { get; }
    }

    public sealed record Failed : ServiceResult
    {
        internal Failed(IReadOnlyList<string> errors, HttpStatusCode code)
        {
            ResultRules.EnsureFailure(code);
            if (errors.Count == 0)
                throw new ArgumentException("At least one error is required.", nameof(errors));

            Errors = errors;
            Code = code;
        }

        public IReadOnlyList<string> Errors { get; }
        public HttpStatusCode Code { get; }
    }

    public string? Message => this switch
    {
        Succeeded success => success.Info,
        Failed failure => failure.Errors[0],
        _ => null
    };

    public bool IsSuccess => this is Succeeded;

    [JsonIgnore]
    public bool IsFail => !IsSuccess;

    public IReadOnlyList<string>? ErrorMessages =>
        this is Failed failure ? failure.Errors : null;

    public IReadOnlyList<string> Warnings =>
        this is Succeeded success ? success.WarningMessages : Array.Empty<string>();

    [JsonIgnore]
    public MessageTypeEnum MessageType => this switch
    {
        Succeeded { WarningMessages.Count: > 0 } => MessageTypeEnum.Warning,
        Succeeded => MessageTypeEnum.Success,
        Failed => MessageTypeEnum.Error,
        _ => MessageTypeEnum.Error
    };

    [JsonIgnore]
    public HttpStatusCode StatusCode => this switch
    {
        Succeeded success => success.Code,
        Failed failure => failure.Code,
        _ => HttpStatusCode.InternalServerError
    };

    public static ServiceResult Success(HttpStatusCode statusCode = HttpStatusCode.OK)
        => new Succeeded(null, [], statusCode);

    public static ServiceResult Success(
        string message, HttpStatusCode statusCode = HttpStatusCode.OK)
        => new Succeeded(message, [], statusCode);

    public static ServiceResult SuccessWithWarnings(
        IEnumerable<string> warnings, string? message = null,
        HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        var items = ResultRules.SnapshotMessages(warnings, nameof(warnings));
        return new Succeeded(message ?? items[0], items, statusCode);
    }

    public static ServiceResult Warning(
        string message, HttpStatusCode statusCode = HttpStatusCode.OK)
        => SuccessWithWarnings([message], message, statusCode);

    public static ServiceResult Fail(
        List<string> errorMessages, HttpStatusCode statusCode = HttpStatusCode.BadRequest)
        => new Failed(ResultRules.SnapshotMessages(errorMessages, nameof(errorMessages)), statusCode);

    public static ServiceResult Fail(
        string errorMessage, HttpStatusCode statusCode = HttpStatusCode.BadRequest)
        => new Failed(ResultRules.SnapshotMessages([errorMessage], nameof(errorMessage)), statusCode);
}

internal static class ResultRules
{
    internal static void EnsureSuccess(HttpStatusCode code)
    {
        if ((int)code is < 200 or >= 300)
            throw new ArgumentOutOfRangeException(nameof(code), "Successful results require a 2xx status.");
    }

    internal static void EnsureFailure(HttpStatusCode code)
    {
        if ((int)code is < 400 or >= 600)
            throw new ArgumentOutOfRangeException(nameof(code), "Failed results require a 4xx or 5xx status.");
    }

    internal static void EnsureWarningsCanBeReturned(IReadOnlyList<string> warnings, HttpStatusCode code)
    {
        ArgumentNullException.ThrowIfNull(warnings);
        if (warnings.Count > 0 && code is HttpStatusCode.NoContent or HttpStatusCode.ResetContent)
            throw new ArgumentException("A 204/205 response cannot return warnings.", nameof(code));
    }

    internal static IReadOnlyList<string> SnapshotMessages(IEnumerable<string> values, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(values, parameterName);
        var copy = values.ToArray();
        if (copy.Length == 0 || copy.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Provide at least one non-empty message.", parameterName);

        return Array.AsReadOnly(copy);
    }
}
