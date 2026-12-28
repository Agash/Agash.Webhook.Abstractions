using System.Net;

namespace Agash.Webhook.Abstractions;

/// <summary>Creates the results a webhook handler returns.</summary>
public static class WebhookHandleResult
{
    /// <summary>A genuine delivery with its event, answered with 200.</summary>
    /// <typeparam name="TEvent">The provider's event type.</typeparam>
    /// <param name="webhookEvent">The event.</param>
    /// <param name="isKnownEvent">Whether the library knows the event's type.</param>
    /// <returns>The result.</returns>
    public static WebhookHandleResult<TEvent> Accepted<TEvent>(
        TEvent webhookEvent,
        bool isKnownEvent = true
    )
        where TEvent : class
    {
        ArgumentNullException.ThrowIfNull(webhookEvent);
        return new()
        {
            Response = WebhookResponse.Empty((int)HttpStatusCode.OK),
            IsAuthenticated = true,
            IsKnownEvent = isKnownEvent,
            Event = webhookEvent,
        };
    }

    /// <summary>A genuine delivery without an event the library can hand on.</summary>
    /// <typeparam name="TEvent">The provider's event type.</typeparam>
    /// <param name="reason">Why there is no event.</param>
    /// <param name="isKnownEvent">Whether the library knows the event's type.</param>
    /// <param name="statusCode">
    /// The status to answer with. 200 tells the sender not to deliver it again; 400 says the content was wrong.
    /// </param>
    /// <returns>The result.</returns>
    public static WebhookHandleResult<TEvent> Unread<TEvent>(
        string reason,
        bool isKnownEvent = false,
        int statusCode = (int)HttpStatusCode.BadRequest
    )
        where TEvent : class
    {
        ArgumentException.ThrowIfNullOrEmpty(reason);
        return new()
        {
            Response = WebhookResponse.Empty(statusCode),
            IsAuthenticated = true,
            IsKnownEvent = isKnownEvent,
            FailureReason = reason,
        };
    }

    /// <summary>A request that did not prove to be a delivery of the provider.</summary>
    /// <typeparam name="TEvent">The provider's event type.</typeparam>
    /// <param name="statusCode">The status to answer with, such as 401 for a wrong signature.</param>
    /// <param name="reason">Why it was refused.</param>
    /// <returns>The result.</returns>
    public static WebhookHandleResult<TEvent> Rejected<TEvent>(int statusCode, string reason)
        where TEvent : class
    {
        ArgumentException.ThrowIfNullOrEmpty(reason);
        return new() { Response = WebhookResponse.Empty(statusCode), FailureReason = reason };
    }
}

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
