using System.Collections.Frozen;

namespace Agash.Webhook.Abstractions;

/// <summary>
/// An inbound webhook request, independent of the web framework that received it: an ASP.NET Core endpoint, an
/// <c>HttpListener</c> or a test creates one.
/// </summary>
public sealed class WebhookRequest
{
    /// <summary>Gets the HTTP method, such as <c>POST</c>.</summary>
    public required string Method { get; init; }

    /// <summary>Gets the request path, such as <c>/webhooks/kofi</c>.</summary>
    public required string Path { get; init; }

    /// <summary>Gets the query string as it arrived, or <see langword="null"/> when there is none.</summary>
    public string? QueryString { get; init; }

    /// <summary>Gets the content type with its parameters, or <see langword="null"/> when there is none.</summary>
    public string? ContentType { get; init; }

    /// <summary>
    /// Gets the headers with all their values. The headers it is set from are copied, and names are found in any
    /// case.
    /// </summary>
    public IReadOnlyDictionary<string, string[]> Headers
    {
        get;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            field = WebhookHeaders.Of(value);
        }
    } = FrozenDictionary<string, string[]>.Empty;

    /// <summary>Gets the body as it arrived, the bytes a signature covers.</summary>
    public required ReadOnlyMemory<byte> Body { get; init; }

    /// <summary>Finds a header's first value.</summary>
    /// <param name="name">The header's name, in any case.</param>
    /// <returns>The value, or <see langword="null"/> when the header is missing.</returns>
    public string? GetFirstHeaderValue(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        return Headers.TryGetValue(name, out string[]? values) && values is [string first, ..]
            ? first
            : null;
    }

    /// <summary>Compares the content type's media type, without parameters such as <c>charset</c>.</summary>
    /// <param name="mediaType">The media type to compare with, such as <c>application/json</c>.</param>
    /// <returns><see langword="true"/> when the request has this media type.</returns>
    public bool HasContentType(string mediaType)
    {
        ArgumentException.ThrowIfNullOrEmpty(mediaType);

        // RFC 9110, section 8.3.1: the parameters follow a semicolon, with optional white space before it.
        ReadOnlySpan<char> contentType = ContentType;
        int parameters = contentType.IndexOf(';');
        ReadOnlySpan<char> own = parameters < 0 ? contentType : contentType[..parameters];
        return own.Trim().Equals(mediaType, StringComparison.OrdinalIgnoreCase);
    }
}
