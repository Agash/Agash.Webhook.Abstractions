using System.Collections.Frozen;

namespace Agash.Webhook.Abstractions;

/// <summary>Header names are case-insensitive (RFC 9110, section 5.1), and HTTP/2 sends them in lower case.</summary>
internal static class WebhookHeaders
{
    /// <summary>Copies headers into a map that finds a name in any case; names that differ only in case are joined.</summary>
    public static FrozenDictionary<string, string[]> Of(
        IReadOnlyDictionary<string, string[]> headers
    ) =>
        headers
            .GroupBy(static header => header.Key, StringComparer.OrdinalIgnoreCase)
            .ToFrozenDictionary(
                static group => group.Key,
                static group => group.SelectMany(static header => header.Value).ToArray(),
                StringComparer.OrdinalIgnoreCase
            );
}
