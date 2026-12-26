using System.Runtime.CompilerServices;
using Agash.Webhook.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace Agash.Webhook.AspNetCore;

/// <summary>Reads webhook requests from ASP.NET Core and writes their responses.</summary>
public static class WebhookHttpContextExtensions
{
    /// <summary>Reads the current request with its whole body.</summary>
    /// <param name="context">The request's context.</param>
    /// <param name="cancellationToken">Cancels the reading.</param>
    /// <returns>The request. A buffered body is left at its start, for code that reads it again.</returns>
    public static async Task<WebhookRequest> ReadWebhookRequestAsync(
        this HttpContext context,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(context);

        HttpRequest request = context.Request;
        Rewind(request.Body);
        MemoryStream body = new();
        await using ConfiguredAsyncDisposable disposal = body.ConfigureAwait(false);
        await request.Body.CopyToAsync(body, cancellationToken).ConfigureAwait(false);
        Rewind(request.Body);

        return new()
        {
            Method = request.Method,
            Path = request.Path.HasValue ? request.Path.Value : "/",
            QueryString = request.QueryString.HasValue ? request.QueryString.Value : null,
            ContentType = request.ContentType,
            Headers = request.Headers.ToDictionary(
                static header => header.Key,
                static header =>
                    header.Value.Select(static value => value ?? string.Empty).ToArray(),
                StringComparer.OrdinalIgnoreCase
            ),
            Body = body.ToArray(),
        };
    }

    /// <summary>Writes a webhook response as the answer to the current request.</summary>
    /// <param name="context">The request's context.</param>
    /// <param name="response">The response.</param>
    /// <param name="cancellationToken">Cancels the writing.</param>
    /// <returns>A task that ends when the body is written.</returns>
    public static async Task WriteWebhookResponseAsync(
        this HttpContext context,
        WebhookResponse response,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(response);

        HttpResponse answer = context.Response;
        answer.StatusCode = response.StatusCode;
        foreach ((string name, string[] values) in response.Headers)
        {
            answer.Headers[name] = values;
        }

        // The response's own content type and length win over headers of the same name.
        if (!string.IsNullOrEmpty(response.ContentType))
        {
            answer.ContentType = response.ContentType;
        }

        _ = answer.Headers.Remove(HeaderNames.TransferEncoding);
        // RFC 9110, section 8.6: a 204 response carries no Content-Length.
        answer.ContentLength =
            response.StatusCode == StatusCodes.Status204NoContent ? null : response.Body.Length;
        if (!response.Body.IsEmpty)
        {
            await answer.Body.WriteAsync(response.Body, cancellationToken).ConfigureAwait(false);
        }
    }

    private static void Rewind(Stream body)
    {
        if (body.CanSeek)
        {
            body.Position = 0;
        }
    }
}
