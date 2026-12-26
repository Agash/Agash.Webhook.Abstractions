using System.Security.Cryptography;
using System.Text;

namespace Agash.Webhook.Abstractions;

/// <summary>
/// Checks the proof a delivery carries. Every comparison takes the same time wherever the values differ, so the
/// time an answer takes tells nothing about the expected value.
/// </summary>
public static class WebhookSignature
{
    /// <summary>Checks an HMAC sent as Base64.</summary>
    /// <param name="algorithm">The hash algorithm of the HMAC.</param>
    /// <param name="secret">The shared secret, used as UTF-8.</param>
    /// <param name="signature">The signature the delivery carries.</param>
    /// <param name="content">The signed content, in parts that follow each other.</param>
    /// <returns><see langword="true"/> when the signature belongs to the content.</returns>
    public static bool IsBase64Hmac(
        HashAlgorithmName algorithm,
        string secret,
        string? signature,
        params ReadOnlySpan<ReadOnlyMemory<byte>> content
    )
    {
        ArgumentException.ThrowIfNullOrEmpty(secret);
        if (string.IsNullOrWhiteSpace(signature))
        {
            return false;
        }

        byte[] sent = new byte[signature.Length];
        return Convert.TryFromBase64String(signature, sent, out int length)
            && IsHmac(algorithm, secret, sent.AsSpan(0, length), content);
    }

    /// <summary>Checks an HMAC sent as hexadecimal digits, in either case.</summary>
    /// <param name="algorithm">The hash algorithm of the HMAC.</param>
    /// <param name="secret">The shared secret, used as UTF-8.</param>
    /// <param name="signature">The signature the delivery carries.</param>
    /// <param name="content">The signed content, in parts that follow each other.</param>
    /// <returns><see langword="true"/> when the signature belongs to the content.</returns>
    public static bool IsHexHmac(
        HashAlgorithmName algorithm,
        string secret,
        string? signature,
        params ReadOnlySpan<ReadOnlyMemory<byte>> content
    )
    {
        ArgumentException.ThrowIfNullOrEmpty(secret);
        if (string.IsNullOrWhiteSpace(signature))
        {
            return false;
        }

        byte[] sent = new byte[signature.Length / 2];
        return Convert.FromHexString(signature, sent, out _, out int length)
                == System.Buffers.OperationStatus.Done
            && IsHmac(algorithm, secret, sent.AsSpan(0, length), content);
    }

    /// <summary>Compares a token a delivery carries with the expected one.</summary>
    /// <param name="expected">The token agreed with the provider.</param>
    /// <param name="sent">The token the delivery carries.</param>
    /// <returns><see langword="true"/> when both are the same.</returns>
    public static bool IsToken(string expected, string? sent)
    {
        ArgumentException.ThrowIfNullOrEmpty(expected);
        return sent is not null
            && CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected),
                Encoding.UTF8.GetBytes(sent)
            );
    }

    private static bool IsHmac(
        HashAlgorithmName algorithm,
        string secret,
        ReadOnlySpan<byte> sent,
        ReadOnlySpan<ReadOnlyMemory<byte>> content
    )
    {
        using var hmac = IncrementalHash.CreateHMAC(algorithm, Encoding.UTF8.GetBytes(secret));
        foreach (ReadOnlyMemory<byte> part in content)
        {
            hmac.AppendData(part.Span);
        }

        return CryptographicOperations.FixedTimeEquals(hmac.GetHashAndReset(), sent);
    }
}
