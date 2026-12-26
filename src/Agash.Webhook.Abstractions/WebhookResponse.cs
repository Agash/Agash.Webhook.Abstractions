using System.Collections.Frozen;
using System.Text;

namespace Agash.Webhook.Abstractions;

/// <summary>The response to a webhook request, independent of the web framework that sends it.</summary>
public sealed class WebhookResponse
{
    /// <summary>Gets the HTTP status code; 200 unless set.</summary>
    public int StatusCode { get; init; } = 200;

    /// <summary>Gets the body's content type, or <see langword="null"/> when there is no body.</summary>
    public string? ContentType { get; init; }

    /// <summary>Gets the headers to add. The headers it is set from are copied, and names are found in any case.</summary>
    public IReadOnlyDictionary<string, string[]> Headers
    {
        get;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            field = WebhookHeaders.Of(value);
        }
    } = FrozenDictionary<string, string[]>.Empty;

    /// <summary>Gets the body; empty for none.</summary>
    public ReadOnlyMemory<byte> Body { get; init; }

    /// <summary>Creates a response without a body.</summary>
    /// <param name="statusCode">The HTTP status code.</param>
    /// <returns>The response.</returns>
    public static WebhookResponse Empty(int statusCode) => new() { StatusCode = statusCode };

    /// <summary>Creates a plain text response, for example to answer a provider's verification challenge.</summary>
    /// <param name="statusCode">The HTTP status code.</param>
    /// <param name="content">The text, sent as UTF-8.</param>
    /// <returns>The response.</returns>
    public static WebhookResponse PlainText(int statusCode, string content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return new()
        {
            StatusCode = statusCode,
            ContentType = "text/plain; charset=utf-8",
            Body = Encoding.UTF8.GetBytes(content),
        };
    }
}
