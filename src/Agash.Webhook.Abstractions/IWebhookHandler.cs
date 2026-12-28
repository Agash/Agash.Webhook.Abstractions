namespace Agash.Webhook.Abstractions;

/// <summary>
/// Handles a provider's webhook deliveries: checks that a delivery is genuine and turns it into a typed event.
/// </summary>
/// <typeparam name="TEvent">The provider's event type.</typeparam>
/// <typeparam name="TOptions">What a check needs per delivery, such as the signing secret.</typeparam>
public interface IWebhookHandler<TEvent, in TOptions>
    where TEvent : class
{
    /// <summary>Handles one delivery.</summary>
    /// <param name="request">The delivery.</param>
    /// <param name="options">The options of the endpoint that received it.</param>
    /// <param name="cancellationToken">Cancels the handling.</param>
    /// <returns>The response to send back, and the event when the delivery held one.</returns>
    Task<WebhookHandleResult<TEvent>> HandleAsync(
        WebhookRequest request,
        TOptions options,
        CancellationToken cancellationToken = default
    );
}
