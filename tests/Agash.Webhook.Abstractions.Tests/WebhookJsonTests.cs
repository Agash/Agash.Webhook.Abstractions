using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Agash.Webhook.Abstractions.Tests;

[TestClass]
public sealed partial class WebhookJsonTests
{
    private const string Twice = """{"amount":1,"amount":2}""";

    [TestMethod]
    public void Deserialize_KeyTwice_IsRefusedWhateverTheOptionsSay()
    {
        byte[] json = Encoding.UTF8.GetBytes(Twice);

        _ = Assert.ThrowsExactly<JsonException>(() =>
            WebhookJson.Deserialize(json, LenientJson.Default.Payment)
        );
        _ = Assert.ThrowsExactly<JsonException>(() =>
            WebhookJson.Deserialize(Twice, LenientJson.Default.Payment)
        );
        _ = Assert.ThrowsExactly<JsonException>(() =>
            WebhookJson.Deserialize(json, StrictJson.Default.Payment)
        );
        _ = Assert.ThrowsExactly<JsonException>(() => WebhookJson.Parse(json));
    }

    [TestMethod]
    public void Deserialize_Payload_IsReadWithTheOptionsOfItsType()
    {
        const string Json = """{"total_amount":"5"}""";

        Payment expected = new(0, 5);
        Assert.AreEqual(expected, WebhookJson.Deserialize(Json, LenientJson.Default.Payment));
        Assert.AreEqual(
            expected,
            WebhookJson.Deserialize(Encoding.UTF8.GetBytes(Json), LenientJson.Default.Payment)
        );
        Assert.AreEqual(
            "5",
            WebhookJson.Parse(Encoding.UTF8.GetBytes(Json)).GetProperty("total_amount").GetString()
        );
    }

    internal sealed record Payment(int Amount, int TotalAmount);

    [JsonSourceGenerationOptions(
        PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = false,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    )]
    [JsonSerializable(typeof(Payment))]
    private sealed partial class LenientJson : JsonSerializerContext;

    [JsonSourceGenerationOptions(
        PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = false,
        AllowDuplicateProperties = false
    )]
    [JsonSerializable(typeof(Payment))]
    private sealed partial class StrictJson : JsonSerializerContext;
}
