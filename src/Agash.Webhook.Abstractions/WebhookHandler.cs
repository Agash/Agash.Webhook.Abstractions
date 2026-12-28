using System.Net;

namespace Agash.Webhook.Abstractions;

/// <summary>
/// The base of a provider's handler. It refuses what cannot be a delivery (another method than POST, another
/// content type than the provider sends) and leaves the check and the reading to the provider.
/// </summary>
/// <typeparam name="TEvent">The provider's event type.</typeparam>
/// <typeparam name="TOptions">What a check needs per delivery, such as the signing secret.</typeparam>
public abstract class WebhookHandler<TEvent, TOptions> : IWebhookHandler<TEvent, TOptions>
    where TEvent : class
    where TOptions : class
{
    // RFC 9110, section 15.5.6: a 405 response names the methods the resource supports.
    private static readonly Dictionary<string, string[]> _allowPost = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        ["Allow"] = ["POST"],
    };

    /// <summary>Gets the media type of the provider's deliveries.</summary>
    protected virtual string MediaType => "application/json";

    /// <inheritdoc/>
    public Task<WebhookHandleResult<TEvent>> HandleAsync(
        WebhookRequest request,
        TOptions options,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(options);
        cancellationToken.ThrowIfCancellationRequested();

        if (!string.Equals(request.Method, "POST", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(
                new WebhookHandleResult<TEvent>
                {
                    Response = new WebhookResponse
                    {
                        StatusCode = (int)HttpStatusCode.MethodNotAllowed,
                        Headers = _allowPost,
                    },
                    FailureReason =
                        $"A webhook is delivered with POST; this request used {request.Method}.",
                }
            );
        }

        return request.HasContentType(MediaType)
            ? HandleDeliveryAsync(request, options, cancellationToken)
            : Task.FromResult(
                WebhookHandleResult.Rejected<TEvent>(
                    (int)HttpStatusCode.UnsupportedMediaType,
                    $"The content type is '{request.ContentType}'; deliveries have '{MediaType}'."
                )
            );
    }

    /// <summary>Checks that a delivery is genuine and reads its event.</summary>
    /// <param name="request">A POST request with the provider's media type.</param>
    /// <param name="options">The options of the endpoint that received it.</param>
    /// <param name="cancellationToken">Cancels the handling.</param>
    /// <returns>The response to send back, and the event when the delivery held one.</returns>
    protected abstract Task<WebhookHandleResult<TEvent>> HandleDeliveryAsync(
        WebhookRequest request,
        TOptions options,
        CancellationToken cancellationToken
    );
}
