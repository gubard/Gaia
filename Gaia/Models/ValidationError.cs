using System.Net;
using Gaia.Services;

namespace Gaia.Models;

public abstract class ValidationError;

public sealed class HttpStatusCodeValidationError
    : ValidationError,
        IObjectPropertyStringValueGetter
{
    public HttpStatusCodeValidationError(HttpStatusCode statusCode, Uri uri, string content)
    {
        StatusCode = statusCode;
        Uri = uri;
        Content = content;
    }

    public HttpStatusCode StatusCode { get; }
    public Uri Uri { get; }
    public string Content { get; }

    public string? FindStringValue(string propertyName)
    {
        return propertyName switch
        {
            nameof(StatusCode) => $"{StatusCode}({(int)StatusCode})",
            nameof(Uri) => Uri.AbsoluteUri,
            nameof(Content) => Content,
            _ => null,
        };
    }
}

public sealed class ValidationErrors : ValidationError
{
    public ValidationErrors(ValidationError[] errors)
    {
        Errors = errors;
    }

    public ReadOnlyMemory<ValidationError> Errors { get; }
}

public sealed class StringValidationError : ValidationError
{
    public StringValidationError(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public override string ToString()
    {
        return Value;
    }
}

public sealed class FileCorruptedValidationError : ValidationError
{
    public FileCorruptedValidationError(string path)
    {
        Path = path;
    }

    public string Path { get; }

    public override string ToString()
    {
        return $"File corrupted \"{Path}\"";
    }
}

public sealed class ConnectionValidationError : ValidationError, IObjectPropertyStringValueGetter
{
    public ConnectionValidationError(string resource, string message)
    {
        Resource = resource;
        Message = message;
    }

    public string Resource { get; }
    public string Message { get; }

    public override string ToString()
    {
        return $"Can't connect to \"{Resource}\"";
    }

    public string? FindStringValue(string propertyName)
    {
        return propertyName switch
        {
            nameof(Resource) => Resource,
            nameof(Message) => Message,
            _ => null,
        };
    }
}

public sealed class UnauthorizedValidationError : ValidationError
{
    public override string ToString()
    {
        return "App unauthorized";
    }
}

public sealed class FixedSizeValidationError : ValidationError
{
    public FixedSizeValidationError(uint fixedSize, uint actualSize)
    {
        FixedSize = fixedSize;
        ActualSize = actualSize;
    }

    public uint ActualSize { get; }
    public uint FixedSize { get; }
}

public sealed class ContainsInvalidValueValidationError<T> : ValidationError
{
    public ContainsInvalidValueValidationError(T invalidValue, T[] validValues)
    {
        InvalidValue = invalidValue;
        ValidValues = validValues;
    }

    public T InvalidValue { get; }
    public T[] ValidValues { get; }
}

public sealed class ExceptionsValidationError : ValidationError
{
    public ExceptionsValidationError(Exception[] exceptions)
    {
        Exceptions = exceptions;
    }

    public IReadOnlyList<Exception> Exceptions { get; }

    public override string ToString()
    {
        return string.Join(", ", Exceptions.Select(x => x.Message));
    }
}
