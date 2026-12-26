using System.Security.Cryptography;
using System.Text;

namespace Agash.Webhook.Abstractions.Tests;

[TestClass]
public sealed class WebhookSignatureTests
{
    // RFC 4231, section 4.3 (test case 2).
    private const string Secret = "Jefe";
    private const string Hex = "5bdcc146bf60754e6a042426089575c75a003f089d2739839dec58b964ec3843";

    private static readonly byte[] _content = Encoding.UTF8.GetBytes(
        "what do ya want for nothing?"
    );

    [TestMethod]
    public void IsHexHmac_RfcVector_IsAccepted()
    {
        Assert.IsTrue(WebhookSignature.IsHexHmac(HashAlgorithmName.SHA256, Secret, Hex, _content));
        Assert.IsTrue(
            WebhookSignature.IsHexHmac(
                HashAlgorithmName.SHA256,
                Secret,
                Hex.ToUpperInvariant(),
                _content
            )
        );
    }

    [TestMethod]
    public void IsBase64Hmac_ContentInParts_IsAccepted() =>
        Assert.IsTrue(
            WebhookSignature.IsBase64Hmac(
                HashAlgorithmName.SHA256,
                Secret,
                Convert.ToBase64String(Convert.FromHexString(Hex)),
                _content.AsMemory(0, 5),
                _content.AsMemory(5)
            )
        );

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("no signature at all")]
    [DataRow("5bdcc146")]
    [DataRow("00dcc146bf60754e6a042426089575c75a003f089d2739839dec58b964ec3843")]
    [DataRow("5bdcc146bf60754e6a042426089575c75a003f089d2739839dec58b964ec38430")]
    public void Hmac_WrongSignature_IsRefused(string? signature)
    {
        Assert.IsFalse(
            WebhookSignature.IsHexHmac(HashAlgorithmName.SHA256, Secret, signature, _content)
        );
        Assert.IsFalse(
            WebhookSignature.IsBase64Hmac(HashAlgorithmName.SHA256, Secret, signature, _content)
        );
    }

    [TestMethod]
    public void Hmac_OtherSecret_IsRefused() =>
        Assert.IsFalse(WebhookSignature.IsHexHmac(HashAlgorithmName.SHA256, "Jeff", Hex, _content));

    [TestMethod]
    [DataRow("token", true)]
    [DataRow("Token", false)]
    [DataRow("token2", false)]
    [DataRow("", false)]
    [DataRow(null, false)]
    public void IsToken_ComparesExactly(string? sent, bool expected) =>
        Assert.AreEqual(expected, WebhookSignature.IsToken("token", sent));

    [TestMethod]
    public void EmptySecret_Throws()
    {
        Assert.Throws<ArgumentException>(() => WebhookSignature.IsToken("", ""));
        Assert.Throws<ArgumentException>(() =>
            WebhookSignature.IsHexHmac(HashAlgorithmName.SHA256, "", Hex, _content)
        );
        Assert.Throws<ArgumentException>(() =>
            WebhookSignature.IsBase64Hmac(HashAlgorithmName.SHA256, "", Hex, _content)
        );
    }
}
