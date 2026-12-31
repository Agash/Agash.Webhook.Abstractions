# Agash.Webhook

What webhook receivers have in common, for .NET provider libraries and the apps that use them.

| Package | Holds |
| --- | --- |
| `Agash.Webhook.Abstractions` | Request, response, result, handler and signature checks. No web framework. |
| `Agash.Webhook.AspNetCore` | Maps a handler to an ASP.NET Core endpoint. |

Both run on .NET 11 and .NET 10 and are ready for Native AOT.

## Write a handler

Derive from `WebhookHandler<TEvent, TOptions>`. The base refuses requests that cannot be a delivery (another method
than POST, another content type), so the handler starts at the signature:

```csharp
using System.Security.Cryptography;
using Agash.Webhook.Abstractions;

public sealed class ShopWebhookHandler : WebhookHandler<ShopEvent, ShopWebhookOptions>
{
    protected override Task<WebhookHandleResult<ShopEvent>> HandleDeliveryAsync(
        WebhookRequest request, ShopWebhookOptions options, CancellationToken cancellationToken)
    {
        string? signature = request.GetFirstHeaderValue("X-Shop-Signature");
        if (!WebhookSignature.IsBase64Hmac(HashAlgorithmName.SHA256, options.Secret, signature, request.Body))
        {
            return Task.FromResult(WebhookHandleResult.Rejected<ShopEvent>(401, "The signature is wrong."));
        }

        ShopEvent? shopEvent = WebhookJson.Deserialize(request.Body.Span, ShopJson.Default.ShopEvent);
        return Task.FromResult(
            shopEvent is null
                ? WebhookHandleResult.Unread<ShopEvent>("The body is empty.")
                : WebhookHandleResult.Accepted(shopEvent));
    }
}
```

- `Accepted` holds an event, `Unread` is a genuine delivery without one, `Rejected` did not prove to be genuine.
- `FailureReason` is for your log. It is never sent to the caller.
- `WebhookJson` reads the body and refuses a key that appears twice, whatever the options of your types say. `Parse`
  is for event types you do not know.
- `LenientEnumConverter<TEnum>` reads enum names in any style. A name the service added later becomes the value 0,
  so declare that one as `Unknown`.
- `WebhookSignature` checks HMACs in Base64 or hexadecimal and plain tokens, always in constant time.
- Header names are found in any case.

## Receive in ASP.NET Core

```csharp
builder.Services.AddSingleton<IWebhookHandler<ShopEvent, ShopWebhookOptions>, ShopWebhookHandler>();

app.MapWebhook<ShopEvent, ShopWebhookOptions>(
    "/webhooks/shop",
    new ShopWebhookOptions { Secret = secret },
    (shopEvent, context, ct) => queue.WriteAsync(shopEvent, ct).AsTask());
```

When one address serves several accounts, resolve the options for each request:

```csharp
app.MapWebhook("/webhooks/shop/{shop}", new WebhookEndpointOptions<ShopEvent, ShopWebhookOptions>
{
    ResolveOptionsAsync = (context, ct) => shops.FindAsync(context.GetRouteValue("shop"), ct),
    OnEventAsync = (shopEvent, context, ct) => queue.WriteAsync(shopEvent, ct).AsTask(),
    OnResultAsync = (result, context, ct) => log.WriteAsync(result.FailureReason, ct),
});
```

Another host reads its own request into a `WebhookRequest`, calls `HandleAsync` and writes `result.Response`.

## Development

```bash
dotnet test --solution Agash.Webhook.Abstractions.slnx
```
