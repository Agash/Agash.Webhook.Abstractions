namespace Agash.Webhook.Abstractions;

/// <summary>What came of handling a delivery. There is always a response, because the sender waits for one.</summary>
/// <typeparam name="TEvent">The provider's event type.</typeparam>
public sealed record WebhookHandleResult<TEvent>
    where TEvent : class
{
    /// <summary>Gets the response to send back.</summary>
    public required WebhookResponse Response { get; init; }

    /// <summary>Gets a value indicating whether the delivery proved to come from the provider.</summary>
    public bool IsAuthenticated { get; init; }

    /// <summary>Gets a value indicating whether the delivery's event type is one the library knows.</summary>
    public bool IsKnownEvent { get; init; }

    /// <summary>Gets the event; <see langword="null"/> when the delivery held none that could be read.</summary>
    public TEvent? Event { get; init; }

    /// <summary>
    /// Gets why there is no event, for the log of the receiver. It is not part of the response.
    /// </summary>
    public string? FailureReason { get; init; }
}
