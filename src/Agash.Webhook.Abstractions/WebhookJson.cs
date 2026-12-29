using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Agash.Webhook.Abstractions;

/// <summary>
/// Reads the JSON of a delivery. A key that appears twice in an object is refused, whatever the options of the type
/// say: a signature covers the whole body, and nobody would notice that one of the two values was dropped.
/// </summary>
public static class WebhookJson
{
    private static readonly JsonDocumentOptions _strictDocument = new()
    {
        AllowDuplicateProperties = false,
    };

    // The options of a provider's types, and the same ones with duplicates refused.
    private static readonly ConditionalWeakTable<
        JsonSerializerOptions,
        JsonSerializerOptions
    > _strict = [];

    /// <summary>Reads a body as a type.</summary>
    /// <typeparam name="T">The type.</typeparam>
    /// <param name="json">The body, in UTF-8.</param>
    /// <param name="typeInfo">How the type is read, from the provider's generated context.</param>
    /// <returns>The value; <see langword="null"/> for a JSON null.</returns>
    /// <exception cref="JsonException">The body is not JSON, does not fit the type or has a key twice.</exception>
    public static T? Deserialize<T>(ReadOnlySpan<byte> json, JsonTypeInfo<T> typeInfo) =>
        JsonSerializer.Deserialize(json, Strict(typeInfo));

    /// <summary>Reads JSON that a delivery carries as text, such as a field of a form.</summary>
    /// <typeparam name="T">The type.</typeparam>
    /// <param name="json">The text.</param>
    /// <param name="typeInfo">How the type is read, from the provider's generated context.</param>
    /// <returns>The value; <see langword="null"/> for a JSON null.</returns>
    /// <exception cref="JsonException">The text is not JSON, does not fit the type or has a key twice.</exception>
    public static T? Deserialize<T>(ReadOnlySpan<char> json, JsonTypeInfo<T> typeInfo) =>
        JsonSerializer.Deserialize(json, Strict(typeInfo));

    /// <summary>Reads a body whose shape is not known, such as that of a new event type.</summary>
    /// <param name="json">The body, in UTF-8.</param>
    /// <returns>The value.</returns>
    /// <exception cref="JsonException">The body is not JSON or has a key twice.</exception>
    public static JsonElement Parse(ReadOnlySpan<byte> json) =>
        JsonElement.Parse(json, _strictDocument);

    private static JsonTypeInfo<T> Strict<T>(JsonTypeInfo<T> typeInfo)
    {
        ArgumentNullException.ThrowIfNull(typeInfo);
        if (!typeInfo.Options.AllowDuplicateProperties)
        {
            return typeInfo;
        }

        JsonSerializerOptions options = _strict.GetValue(
            typeInfo.Options,
            static lenient => new JsonSerializerOptions(lenient)
            {
                AllowDuplicateProperties = false,
            }
        );
#if NET11_0_OR_GREATER
        return options.GetTypeInfo<T>();
#else
        return (JsonTypeInfo<T>)options.GetTypeInfo(typeof(T));
#endif
    }
}
