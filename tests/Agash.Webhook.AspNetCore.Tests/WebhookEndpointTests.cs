using System.Text;
using Agash.Webhook.Abstractions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Agash.Webhook.AspNetCore.Tests;

[TestClass]
public sealed class WebhookEndpointTests
{
    [TestMethod]
    public async Task Endpoint_Delivery_RunsHandlerThenCallbacksThenAnswers()
    {
        List<string> seen = [];
        HttpContext context = await SendAsync(
            new()
            {
                ResolveOptionsAsync = static (context, _) =>
                    Task.FromResult(context.Request.Query["account"].ToString()),
                OnEventAsync = (text, _, _) => Add(seen, text),
                OnResultAsync = (result, _, _) => Add(seen, $"known: {result.IsKnownEvent}"),
            },
            "hello"
        );

        Assert.AreSequenceEqual(["POST /hook?account=7 7 yes hello", "known: True"], seen);
        Assert.AreEqual(StatusCodes.Status202Accepted, context.Response.StatusCode);
        Assert.AreEqual("text/plain; charset=utf-8", context.Response.ContentType);
        Assert.AreEqual("got it", BodyOf(context));
        Assert.AreEqual(6, context.Response.ContentLength);
        Assert.AreEqual("1", context.Response.Headers["X-Answer"].ToString());
    }

    [TestMethod]
    public async Task Endpoint_RefusedDelivery_ReportsResultWithoutEvent()
    {
        List<string> seen = [];
        HttpContext context = await SendAsync(
            new()
            {
                ResolveOptionsAsync = static (_, _) => Task.FromResult(string.Empty),
                OnEventAsync = (text, _, _) => Add(seen, text),
                OnResultAsync = (result, _, _) => Add(seen, result.FailureReason ?? "none"),
            },
            "hello"
        );

        Assert.AreSequenceEqual(["No account."], seen);
        Assert.AreEqual(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
        Assert.AreEqual(0, context.Response.ContentLength);
    }

    [TestMethod]
    public async Task Endpoint_SameOptionsForEveryDelivery_ReceivesTheEvent()
    {
        List<string> seen = [];
        HttpContext context = await SendToAsync(
            app => app.MapWebhook<string, string>("/hook", "7", (text, _, _) => Add(seen, text)),
            "hello"
        );

        Assert.AreSequenceEqual(["POST /hook?account=7 7 yes hello"], seen);
        Assert.AreEqual(StatusCodes.Status202Accepted, context.Response.StatusCode);
    }

    [TestMethod]
    public async Task WriteWebhookResponseAsync_NoContent_SendsNoLength()
    {
        DefaultHttpContext context = new();

        await context.WriteWebhookResponseAsync(WebhookResponse.Empty(204), CancellationToken.None);

        Assert.IsNull(context.Response.ContentLength);
    }

    [TestMethod]
    public async Task ReadWebhookRequestAsync_BufferedBody_IsReadWholeAndRewound()
    {
        DefaultHttpContext context = new();
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes("abc")) { Position = 2 };

        WebhookRequest request = await context.ReadWebhookRequestAsync(CancellationToken.None);

        Assert.AreEqual("abc", Encoding.UTF8.GetString(request.Body.Span));
        Assert.AreEqual("/", request.Path);
        Assert.IsNull(request.QueryString);
        Assert.AreEqual(0, context.Request.Body.Position);
    }

    private static Task Add(List<string> list, string text)
    {
        list.Add(text);
        return Task.CompletedTask;
    }

    private static Task<HttpContext> SendAsync(
        WebhookEndpointOptions<string, string> options,
        string body
    ) => SendToAsync(app => app.MapWebhook("/hook", options), body);

    private static async Task<HttpContext> SendToAsync(
        Func<IEndpointRouteBuilder, IEndpointConventionBuilder> map,
        string body
    )
    {
        WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
        _ = builder.Services.AddSingleton<IWebhookHandler<string, string>>(new TextHandler());
        await using WebApplication app = builder.Build();
        _ = map(app);
        Endpoint endpoint = Assert.ContainsSingle(
            ((IEndpointRouteBuilder)app).DataSources.SelectMany(static source => source.Endpoints)
        );

        DefaultHttpContext context = new() { RequestServices = app.Services };
        context.Request.Method = "POST";
        context.Request.Path = "/hook";
        context.Request.QueryString = new("?account=7");
        context.Request.ContentType = "text/plain";
        context.Request.Headers["x-flag"] = "yes";
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
        context.Response.Body = new MemoryStream();

        Assert.IsNotNull(endpoint.RequestDelegate);
        await endpoint.RequestDelegate(context);
        return context;
    }

    private static string BodyOf(HttpContext context) =>
        Encoding.UTF8.GetString(((MemoryStream)context.Response.Body).ToArray());

    private sealed class TextHandler : WebhookHandler<string, string>
    {
        protected override string MediaType => "text/plain";

        protected override Task<WebhookHandleResult<string>> HandleDeliveryAsync(
            WebhookRequest request,
            string options,
            CancellationToken cancellationToken
        ) =>
            Task.FromResult(
                options.Length == 0
                    ? WebhookHandleResult.Rejected<string>(401, "No account.")
                    : new()
                    {
                        Response = new()
                        {
                            StatusCode = 202,
                            ContentType = "text/plain; charset=utf-8",
                            Body = Encoding.UTF8.GetBytes("got it"),
                            Headers = new Dictionary<string, string[]>(StringComparer.Ordinal)
                            {
                                ["X-Answer"] = ["1"],
                                ["Content-Length"] = ["99"],
                            },
                        },
                        IsAuthenticated = true,
                        IsKnownEvent = true,
                        Event =
                            $"{request.Method} {request.Path}{request.QueryString} {options} "
                            + $"{request.GetFirstHeaderValue("X-Flag")} {Encoding.UTF8.GetString(request.Body.Span)}",
                    }
            );
    }
}
