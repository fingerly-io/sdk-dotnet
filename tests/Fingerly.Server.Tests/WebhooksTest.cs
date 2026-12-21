using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace Fingerly.Tests;

public class WebhooksTest
{
    private const string Secret = "whsec_test";
    private const string Timestamp = "1800000000";

    private static readonly DateTimeOffset SignedAt =
        DateTimeOffset.FromUnixTimeSeconds(long.Parse(Timestamp, CultureInfo.InvariantCulture));

    private static readonly byte[] Payload =
        Encoding.UTF8.GetBytes("""{"id":"evt_1","type":"identification.completed","data":{}}""");

    [Fact]
    public void AcceptsAGenuineDelivery()
    {
        Assert.True(Webhooks.Verify(Secret, Payload, Timestamp, Sign(Secret), now: SignedAt));
    }

    [Fact]
    public void AcceptsEitherSignatureDuringARotation()
    {
        string header = Sign("whsec_previous") + "," + Sign(Secret);

        Assert.True(Webhooks.Verify(Secret, Payload, Timestamp, header, now: SignedAt));
        Assert.True(Webhooks.Verify(
            "whsec_previous", Payload, Timestamp, header, now: SignedAt));
    }

    [Fact]
    public void ToleratesWhitespaceBetweenRotatedSignatures()
    {
        string header = Sign("whsec_previous") + ", " + Sign(Secret);

        Assert.True(Webhooks.Verify(Secret, Payload, Timestamp, header, now: SignedAt));
    }

    [Fact]
    public void ReadsAtMostThirtyTwoCandidates()
    {
        string bad = Sign("whsec_other");
        string thirtyOne = string.Join(",", System.Linq.Enumerable.Repeat(bad, 31));
        string thirtyTwo = string.Join(",", System.Linq.Enumerable.Repeat(bad, 32));

        Assert.True(Webhooks.Verify(Secret, Payload, Timestamp, thirtyOne + "," + Sign(Secret), now: SignedAt));
        Assert.False(Webhooks.Verify(Secret, Payload, Timestamp, thirtyTwo + "," + Sign(Secret), now: SignedAt));
    }

    [Fact]
    public void RefusesATamperedPayload()
    {
        byte[] edited = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(Payload) + " ");

        Assert.False(Webhooks.Verify(Secret, edited, Timestamp, Sign(Secret), now: SignedAt));
    }

    [Fact]
    public void RefusesTheWrongSecret()
    {
        Assert.False(Webhooks.Verify(
            "whsec_other", Payload, Timestamp, Sign(Secret), now: SignedAt));
    }

    [Fact]
    public void RefusesASignatureOverADifferentTimestamp()
    {
        // The timestamp is signed, so moving it invalidates the digest even
        // though the body is untouched.
        Assert.False(Webhooks.Verify(
            Secret, Payload, "1800000001", Sign(Secret), now: SignedAt));
    }

    [Theory]
    [InlineData(301)]
    [InlineData(-301)]
    public void RefusesADeliveryOutsideTheReplayWindow(int driftSeconds)
    {
        Assert.False(Webhooks.Verify(
            Secret, Payload, Timestamp, Sign(Secret),
            now: SignedAt.AddSeconds(driftSeconds)));
    }

    [Theory]
    [InlineData(300)]
    [InlineData(-300)]
    public void AcceptsADeliveryAtTheEdgeOfTheWindow(int driftSeconds)
    {
        Assert.True(Webhooks.Verify(
            Secret, Payload, Timestamp, Sign(Secret),
            now: SignedAt.AddSeconds(driftSeconds)));
    }

    [Fact]
    public void HonoursAnExplicitTolerance()
    {
        Assert.True(Webhooks.Verify(
            Secret, Payload, Timestamp, Sign(Secret),
            tolerance: TimeSpan.FromHours(1), now: SignedAt.AddMinutes(30)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("sha256=")]
    [InlineData("sha256=zz")]
    [InlineData("nonsense")]
    [InlineData("sha1=0000000000000000000000000000000000000000000000000000000000000000")]
    public void RefusesAMalformedSignatureWithoutThrowing(string? signature)
    {
        Assert.False(Webhooks.Verify(Secret, Payload, Timestamp, signature, now: SignedAt));
    }

    [Fact]
    public void RefusesAnUppercaseDigest()
    {
        // Fingerly sends lowercase hex; anything else is not our signature.
        Assert.False(Webhooks.Verify(
            Secret, Payload, Timestamp, Sign(Secret).ToUpperInvariant(), now: SignedAt));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-number")]
    [InlineData("-1800000000")]
    [InlineData("1800000000.5")]
    [InlineData("99999999999999999999999")]
    public void RefusesAMalformedTimestampWithoutThrowing(string? timestamp)
    {
        Assert.False(Webhooks.Verify(Secret, Payload, timestamp, Sign(Secret), now: SignedAt));
    }

    [Fact]
    public void RefusesMissingInputWithoutThrowing()
    {
        Assert.False(Webhooks.Verify(null, Payload, Timestamp, Sign(Secret), now: SignedAt));
        Assert.False(Webhooks.Verify("", Payload, Timestamp, Sign(Secret), now: SignedAt));
        Assert.False(Webhooks.Verify(Secret, null, Timestamp, Sign(Secret), now: SignedAt));
    }

    [Fact]
    public void RefusesANegativeTolerance()
    {
        Assert.False(Webhooks.Verify(
            Secret, Payload, Timestamp, Sign(Secret),
            tolerance: TimeSpan.FromSeconds(-1), now: SignedAt));
    }

    [Fact]
    public void ParsesACompletedIdentificationIntoTheEvent()
    {
        WebhookEvent delivery = Webhooks.Parse(Encoding.UTF8.GetBytes(Fixtures.Named("webhook_completed").Json));

        Assert.Equal(WebhookEventTypes.IdentificationCompleted, delivery.Type);
        Assert.Equal(1, delivery.Version);
        Assert.Equal(new DateTimeOffset(2026, 9, 17, 12, 0, 0, TimeSpan.Zero), delivery.CreatedAt);
        EventObject ev = Assert.IsType<EventObject>(delivery.Event);
        Assert.True(ev.Visitor.Identifiable);
        Assert.Equal(delivery.Data.GetProperty("request_id").GetString(), ev.RequestId);
        Assert.Equal(delivery.Data.GetRawText(), ev.Raw.GetRawText());
        Assert.Null(delivery.Refusal);
    }

    [Fact]
    public void ParsesASuspectVisitorIntoTheEvent()
    {
        WebhookEvent delivery = Webhooks.Parse(Encoding.UTF8.GetBytes(Fixtures.Named("webhook_suspect").Json));

        Assert.Equal(WebhookEventTypes.VisitorSuspect, delivery.Type);
        EventRisk risk = Assert.IsType<EventRisk>(delivery.Event?.Risk);
        Assert.Equal(SuspectLevels.High, risk.Level);
        Assert.True(risk.Score >= risk.Threshold);
    }

    [Fact]
    public void ParsesARefusalIntoTheRefusal()
    {
        WebhookEvent delivery = Webhooks.Parse(Encoding.UTF8.GetBytes(Fixtures.Named("webhook_refused").Json));

        Assert.Equal(WebhookEventTypes.IdentificationRefused, delivery.Type);
        Assert.Null(delivery.Event);
        Refusal refusal = Assert.IsType<Refusal>(delivery.Refusal);
        Assert.Equal(RefusalReasons.RateLimited, refusal.Reason);
        Assert.Equal(429, refusal.Status);
        Assert.Equal(1, refusal.RetryAfterSeconds);
        Assert.Equal(RateLimitScopes.Key, refusal.Scope);
        Assert.Equal(2, refusal.Suppressed);
        Assert.Equal("01a0a7f3-2c18-7a40-9b2e-5d6f8a1c3e07", refusal.SdkKeyId);
    }

    [Fact]
    public void RefusesADeliveryWhoseDataDoesNotFitItsType()
    {
        string completed = Fixtures.Named("webhook_completed").Json;
        var body = System.Text.Json.Nodes.JsonNode.Parse(completed)!.AsObject();
        body["data"]!.AsObject().Remove("visitor");
        Assert.Throws<FingerlyException>(() => Webhooks.Parse(Encoding.UTF8.GetBytes(body.ToJsonString())));

        body = System.Text.Json.Nodes.JsonNode.Parse(Fixtures.Named("webhook_refused").Json)!.AsObject();
        body["data"] = null;
        Assert.Throws<FingerlyException>(() => Webhooks.Parse(Encoding.UTF8.GetBytes(body.ToJsonString())));

        // An envelope missing one of its own keys is not a delivery either.
        body = System.Text.Json.Nodes.JsonNode.Parse(completed)!.AsObject();
        body.Remove("organization_id");
        Assert.Throws<FingerlyException>(() => Webhooks.Parse(Encoding.UTF8.GetBytes(body.ToJsonString())));
    }

    [Fact]
    public void RefusesToParseSomethingThatIsNotAnEnvelope()
    {
        Assert.Throws<FingerlyException>(() => Webhooks.Parse(Encoding.UTF8.GetBytes("<html>")));
        Assert.Throws<ArgumentNullException>(() => Webhooks.Parse(null!));
    }

    /// <summary>
    /// Signs the way Fingerly does, computed here rather than borrowed from
    /// the SDK, so the test cannot agree with a mistake.
    /// </summary>
    private static string Sign(string secret)
    {
        byte[] prefix = Encoding.UTF8.GetBytes(Timestamp + ".");
        var signed = new byte[prefix.Length + Payload.Length];
        Buffer.BlockCopy(prefix, 0, signed, 0, prefix.Length);
        Buffer.BlockCopy(Payload, 0, signed, prefix.Length, Payload.Length);

        using var mac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return "sha256=" + Convert.ToHexString(mac.ComputeHash(signed)).ToLowerInvariant();
    }
}
