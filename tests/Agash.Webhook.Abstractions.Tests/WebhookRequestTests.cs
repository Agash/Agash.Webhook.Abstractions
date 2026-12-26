namespace Agash.Webhook.Abstractions.Tests;

[TestClass]
public sealed class WebhookRequestTests
{
    [TestMethod]
    public void Headers_WhenNotSupplied_DefaultToEmpty()
    {
        WebhookRequest request = new()
        {
            Method = "POST",
            Path = "/webhooks/test",
            Body = default,
        };

        Assert.IsEmpty(request.Headers);
    }

    [TestMethod]
    public void GetFirstHeaderValue_WhenHeaderHasValues_ReturnsFirst()
    {
        WebhookRequest request = Build(headers: new() { ["X-Signature"] = ["sig-one", "sig-two"] });

        Assert.AreEqual("sig-one", request.GetFirstHeaderValue("X-Signature"));
    }

    [TestMethod]
    public void GetFirstHeaderValue_IsCaseInsensitive()
    {
        WebhookRequest request = Build(headers: new() { ["X-Signature"] = ["sig"] });

        Assert.AreEqual("sig", request.GetFirstHeaderValue("x-signature"));
    }

    [TestMethod]
    public void GetFirstHeaderValue_WhenHeaderMissing_ReturnsNull()
    {
        Assert.IsNull(Build().GetFirstHeaderValue("X-Absent"));
    }

    [TestMethod]
    public void GetFirstHeaderValue_WhenHeaderPresentButEmpty_ReturnsNull()
    {
        WebhookRequest request = Build(headers: new() { ["X-Signature"] = [] });

        Assert.IsNull(request.GetFirstHeaderValue("X-Signature"));
    }

    [TestMethod]
    public void Headers_SetFromCaseSensitiveMap_AreFoundInAnyCase()
    {
        // HTTP/2 sends header names in lower case.
        WebhookRequest request = Build(
            headers: new() { ["x-signature"] = ["one"], ["X-Signature"] = ["two"] }
        );

        Assert.AreEqual("one", request.GetFirstHeaderValue("X-SIGNATURE"));
        Assert.HasCount(2, request.Headers["X-Signature"]);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    public void GetFirstHeaderValue_WhenNameIsNullOrEmpty_Throws(string? name)
    {
        // ! A caller without nullable checks can pass null.
        _ = Assert.Throws<ArgumentException>(() => Build().GetFirstHeaderValue(name!));
    }

    [TestMethod]
    [DataRow("application/json")]
    [DataRow("APPLICATION/JSON")]
    [DataRow("application/json; charset=utf-8")]
    [DataRow("application/json ;charset=utf-8")]
    public void HasContentType_SameMediaType_ReturnsTrue(string contentType) =>
        Assert.IsTrue(Build(contentType).HasContentType("application/json"));

    [TestMethod]
    [DataRow(null)]
    [DataRow("text/plain")]
    [DataRow("application/json-patch+json")]
    public void HasContentType_OtherMediaType_ReturnsFalse(string? contentType) =>
        Assert.IsFalse(Build(contentType).HasContentType("application/json"));

    private static WebhookRequest Build(
        string? contentType = null,
        Dictionary<string, string[]>? headers = null
    ) =>
        new()
        {
            Method = "POST",
            Path = "/webhooks/test",
            ContentType = contentType,
            Body = new byte[] { 1, 2, 3 },
            Headers = headers ?? [],
        };
}
