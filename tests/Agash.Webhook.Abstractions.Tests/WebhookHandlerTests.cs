namespace Agash.Webhook.Abstractions.Tests;

[TestClass]
public sealed class WebhookHandlerTests
{
    private readonly EchoHandler _handler = new();

    public required TestContext TestContext { get; init; }

    [TestMethod]
    public async Task HandleAsync_Delivery_ReachesTheProvider()
    {
        WebhookHandleResult<string> result = await HandleAsync("POST", "application/json");

        Assert.AreEqual("secret", result.Event);
        Assert.IsTrue(result.IsAuthenticated);
        Assert.IsTrue(result.IsKnownEvent);
        Assert.AreEqual(200, result.Response.StatusCode);
    }

    [TestMethod]
    public async Task HandleAsync_OtherMethod_NamesPostInAllow()
    {
        WebhookHandleResult<string> result = await HandleAsync("GET", "application/json");

        Assert.AreEqual(405, result.Response.StatusCode);
        Assert.AreSequenceEqual(["POST"], result.Response.Headers["Allow"]);
        AssertRefused(result);
    }

    [TestMethod]
    public async Task HandleAsync_OtherMediaType_IsRefused()
    {
        WebhookHandleResult<string> result = await HandleAsync("POST", "text/plain");

        Assert.AreEqual(415, result.Response.StatusCode);
        AssertRefused(result);
    }

    [TestMethod]
    public void Unread_GenuineDelivery_KeepsTheReason()
    {
        var result = WebhookHandleResult.Unread<string>("No such event.", statusCode: 200);

        Assert.IsTrue(result.IsAuthenticated);
        Assert.IsFalse(result.IsKnownEvent);
        Assert.IsNull(result.Event);
        Assert.AreEqual("No such event.", result.FailureReason);
        Assert.AreEqual(200, result.Response.StatusCode);
    }

    private static void AssertRefused(WebhookHandleResult<string> result)
    {
        Assert.IsFalse(result.IsAuthenticated);
        Assert.IsNull(result.Event);
        Assert.IsNotNull(result.FailureReason);
    }

    private Task<WebhookHandleResult<string>> HandleAsync(string method, string contentType) =>
        _handler.HandleAsync(
            new()
            {
                Method = method,
                Path = "/webhook",
                ContentType = contentType,
                Body = default,
            },
            "secret",
            TestContext.CancellationToken
        );

    private sealed class EchoHandler : WebhookHandler<string, string>
    {
        protected override Task<WebhookHandleResult<string>> HandleDeliveryAsync(
            WebhookRequest request,
            string options,
            CancellationToken cancellationToken
        ) => Task.FromResult(WebhookHandleResult.Accepted(options));
    }
}
