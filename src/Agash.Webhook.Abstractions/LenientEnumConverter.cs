using System.Text.Json;
using System.Text.Json.Serialization;

namespace Agash.Webhook.Abstractions;

/// <summary>
/// Reads the names of an enum, whatever their case and however their words are separated (<c>shop_order</c>,
/// <c>SHOP-ORDER</c>, <c>Shop Order</c>). Anything else, such as a name the service added later, becomes the enum's
/// default value, so one new name does not cost the whole delivery. Declare that value as <c>Unknown</c>.
/// </summary>
/// <typeparam name="TEnum">The enum.</typeparam>
/// <remarks>
/// Name it in the <see cref="JsonSourceGenerationOptionsAttribute.Converters"/> of a generated context or in a
/// <see cref="JsonConverterAttribute"/>. Values are written in snake case.
/// </remarks>
public sealed class LenientEnumConverter<TEnum> : JsonConverter<TEnum>
    where TEnum : struct, Enum
{
    /// <inheritdoc/>
    public override TEnum Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    )
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            // An object or an array is passed over to its end; a number, a boolean or a null is one token.
            reader.Skip();
            return default;
        }

        string name = (reader.GetString() ?? string.Empty)
            .Replace("_", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal)
            .Replace(" ", string.Empty, StringComparison.Ordinal);

        // TryParse also takes numbers and lists of names, which are not names of the enum.
        return
            Enum.TryParse(name, ignoreCase: true, out TEnum value)
            && string.Equals(Enum.GetName(value), name, StringComparison.OrdinalIgnoreCase)
            ? value
            : default;
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteStringValue(JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString()));
    }
}
