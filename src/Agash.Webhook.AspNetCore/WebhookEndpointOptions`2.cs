using Agash.Webhook.Abstractions;
using Microsoft.AspNetCore.Http;

namespace Agash.Webhook.AspNetCore;

/// <summary>What a webhook endpoint does around its handler.</summary>
/// <typeparam name="TEvent">The provider's event type.</typeparam>
/// <typeparam name="TOptions">The handler's options.</typeparam>
public sealed class WebhookEndpointOptions<TEvent, TOptions>
    where TEvent : class
{
    /// <summary>
    /// Gets the callback that finds the handler's options for a request, so an app can keep a secret per account
    /// and pick it by a route value.
    /// </summary>
    public required Func<
        HttpContext,
        CancellationToken,
        Task<TOptions>
    > ResolveOptionsAsync { get; init; }

    /// <summary>
    /// Gets the callback that receives each event, before the response is sent. An exception from it answers the
    /// delivery with an error, and most providers then deliver it again.
    /// </summary>
    public Func<TEvent, HttpContext, CancellationToken, Task>? OnEventAsync { get; init; }

    /// <summary>
    /// Gets the callback that receives every result, refused deliveries included, before the response is sent.
    /// </summary>
    public Func<
        WebhookHandleResult<TEvent>,
        HttpContext,
        CancellationToken,
        Task
    >? OnResultAsync { get; init; }
}
