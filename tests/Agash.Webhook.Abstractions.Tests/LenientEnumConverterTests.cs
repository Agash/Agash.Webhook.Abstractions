using System.Text.Json;
using System.Text.Json.Serialization;

namespace Agash.Webhook.Abstractions.Tests;

[TestClass]
public sealed partial class LenientEnumConverterTests
{
    internal enum Kind
    {
        Unknown,
        ShopOrder,
        Donation,
    }

    [TestMethod]
    [DataRow("\"shop_order\"")]
    [DataRow("\"SHOP-ORDER\"")]
    [DataRow("\"Shop Order\"")]
    [DataRow("\"shopOrder\"")]
    public void Read_NameInAnyStyle_IsTheValue(string kind) =>
        Assert.AreEqual(Kind.ShopOrder, Read(kind).Kind);

    [TestMethod]
    [DataRow("\"commission\"")]
    [DataRow("\"\"")]
    [DataRow("\"1\"")]
    [DataRow("\"Donation,ShopOrder\"")]
    [DataRow("1")]
    [DataRow("true")]
    [DataRow("null")]
    [DataRow("""{"name":["shop_order"]}""")]
    [DataRow("""["shop_order"]""")]
    public void Read_AnythingElse_IsTheDefaultAndTheRestIsRead(string kind)
    {
        Sale sale = Read(kind);

        Assert.AreEqual(Kind.Unknown, sale.Kind);
        Assert.AreEqual(3, sale.Amount);
    }

    [TestMethod]
    public void Read_OptionalValue_TellsMissingFromUnknown()
    {
        Assert.IsNull(ReadOptional("null").Kind);
        Assert.AreEqual(Kind.Unknown, ReadOptional("\"commission\"").Kind);
    }

    [TestMethod]
    public void Write_Value_IsReadAgain()
    {
        string json = JsonSerializer.Serialize(new Sale(Kind.ShopOrder, 3), SaleJson.Default.Sale);

        Assert.AreEqual("""{"kind":"shop_order","amount":3}""", json);
    }

    private static Sale Read(string kind) =>
        JsonSerializer.Deserialize($$"""{"kind":{{kind}},"amount":3}""", SaleJson.Default.Sale)
        ?? throw new AssertFailedException("There is no sale.");

    private static OptionalSale ReadOptional(string kind) =>
        JsonSerializer.Deserialize($$"""{"kind":{{kind}}}""", SaleJson.Default.OptionalSale)
        ?? throw new AssertFailedException("There is no sale.");

    internal sealed record Sale(Kind Kind, int Amount);

    internal sealed record OptionalSale(Kind? Kind);

    [JsonSourceGenerationOptions(
        PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Converters = [typeof(LenientEnumConverter<Kind>)]
    )]
    [JsonSerializable(typeof(Sale))]
    [JsonSerializable(typeof(OptionalSale))]
    private sealed partial class SaleJson : JsonSerializerContext;
}
