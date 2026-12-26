using Agash.Webhook.Abstractions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Agash.Webhook.AspNetCore;

/// <summary>Maps webhook handlers to endpoints.</summary>
public static class WebhookEndpointRouteBuilderExtensions
{
    /// <summary>
    /// Maps a POST endpoint to the registered <see cref="IWebhookHandler{TEvent, TOptions}"/>.
    /// </summary>
    /// <typeparam name="TEvent">The provider's event type.</typeparam>
    /// <typeparam name="TOptions">The handler's options.</typeparam>
    /// <param name="endpoints">The app's routes.</param>
    /// <param name="pattern">The route pattern.</param>
    /// <param name="options">What the endpoint does around the handler.</param>
    /// <returns>A builder for the endpoint's conventions.</returns>
    public static IEndpointConventionBuilder MapWebhook<TEvent, TOptions>(
        this IEndpointRouteBuilder endpoints,
        string pattern,
        WebhookEndpointOptions<TEvent, TOptions> options
    )
        where TEvent : class
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentException.ThrowIfNullOrEmpty(pattern);
        ArgumentNullException.ThrowIfNull(options);

        // A RequestDelegate: the overload that takes any delegate reflects over its signature.
        return endpoints.MapPost(pattern, context => ReceiveAsync(context, options));
    }

    /// <summary>
    /// Maps a POST endpoint whose deliveries are all verified with the same options, such as one account's secret.
    /// </summary>
    /// <typeparam name="TEvent">The provider's event type.</typeparam>
    /// <typeparam name="TOptions">The handler's options.</typeparam>
    /// <param name="endpoints">The route builder.</param>
    /// <param name="pattern">The route pattern.</param>
    /// <param name="options">What every delivery is verified with.</param>
    /// <param name="onEventAsync">Receives each verified event.</param>
    /// <returns>The endpoint, to add conventions to.</returns>
    public static IEndpointConventionBuilder MapWebhook<TEvent, TOptions>(
        this IEndpointRouteBuilder endpoints,
        string pattern,
        TOptions options,
        Func<TEvent, HttpContext, CancellationToken, Task> onEventAsync
    )
        where TEvent : class
        where TOptions : class
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(onEventAsync);
        return endpoints.MapWebhook(
            pattern,
            new WebhookEndpointOptions<TEvent, TOptions>
            {
                ResolveOptionsAsync = (_, _) => Task.FromResult(options),
                OnEventAsync = onEventAsync,
            }
        );
    }

    private static async Task ReceiveAsync<TEvent, TOptions>(
        HttpContext context,
        WebhookEndpointOptions<TEvent, TOptions> options
    )
        where TEvent : class
    {
        CancellationToken aborted = context.RequestAborted;
        IWebhookHandler<TEvent, TOptions> handler = context.RequestServices.GetRequiredService<
            IWebhookHandler<TEvent, TOptions>
        >();

        TOptions handlerOptions = await options
            .ResolveOptionsAsync(context, aborted)
            .ConfigureAwait(false);
        WebhookRequest request = await context
            .ReadWebhookRequestAsync(aborted)
            .ConfigureAwait(false);
        WebhookHandleResult<TEvent> result = await handler
            .HandleAsync(request, handlerOptions, aborted)
            .ConfigureAwait(false);

        if (result.Event is { } webhookEvent && options.OnEventAsync is { } onEvent)
        {
            await onEvent(webhookEvent, context, aborted).ConfigureAwait(false);
        }

        if (options.OnResultAsync is { } onResult)
        {
            await onResult(result, context, aborted).ConfigureAwait(false);
        }

        await context.WriteWebhookResponseAsync(result.Response, aborted).ConfigureAwait(false);
    }
}
