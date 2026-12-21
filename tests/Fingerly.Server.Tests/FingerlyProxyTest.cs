using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Fingerly.Tests;

public class FingerlyProxyTest
{
    private const string ProxyKey = "fly_px_production_proxy";
    private const string PublicKey = "fly_pk_production_browser";
    private const string ProxyPath = "/k7x2qm4a";

    [Fact]
    public void RefusesToStartWithoutAKey()
    {
        Assert.Throws<ArgumentException>(() => new FingerlyProxy(new FingerlyProxyOptions
        {
            ClientIp = _ => "203.0.113.7",
        }));
    }

    [Fact]
    public void RefusesToStartWithoutAClientIp()
    {
        Assert.Throws<ArgumentException>(() => new FingerlyProxy(new FingerlyProxyOptions
        {
            ProxyKey = ProxyKey,
        }));
    }

    [Fact]
    public void ProxyOptionsHaveNoSecretKey()
    {
        Assert.Null(typeof(FingerlyProxyOptions).GetProperty(
            "SecretKey",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic
                | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static
                | System.Reflection.BindingFlags.IgnoreCase));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void RefusesToStartWithoutAProxyKey(string? key)
    {
        ArgumentException failure = Assert.Throws<ArgumentException>(
            () => new FingerlyProxy(new FingerlyProxyOptions
            {
                ProxyKey = key,
                ClientIp = _ => "203.0.113.7",
            }));
        Assert.Contains("proxy key is required", failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("fly_sk_production_secret")]
    [InlineData("fly_pk_production_browser")]
    [InlineData("fly_px_sandbox_proxy")]          // an unknown environment
    [InlineData("fly_px_production_")]            // no suffix
    [InlineData("fly_px_production_proxy\n")]     // a trailing newline
    [InlineData("fly_px_production_pro xy")]
    [InlineData("nonsense")]
    public void RefusesAKeyThatIsNotAProxyKey(string key)
    {
        Assert.Throws<ArgumentException>(() => new FingerlyProxy(new FingerlyProxyOptions
        {
            ProxyKey = key,
            ClientIp = _ => "203.0.113.7",
        }));
    }

    [Theory]
    [InlineData("k7x2qm4a")]
    [InlineData("/k7x2qm4a?x=1")]
    [InlineData("/k7x2qm4a#x")]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("//")]
    [InlineData("/k7x2qm4a/")]
    [InlineData("/k7x2qm4a//")]
    [InlineData("//k7x2qm4a")]
    [InlineData("/a//b")]
    [InlineData("/./k7x2qm4a")]
    [InlineData("/a/../k7x2qm4a")]
    [InlineData("/k7%32qm4a")]
    [InlineData("/k7x2qm4a;x=1")]
    [InlineData("/{tenant}/k7x2qm4a")]
    public void RefusesAPathThatIsNotAPath(string path)
    {
        Assert.Throws<ArgumentException>(() => new FingerlyProxy(new FingerlyProxyOptions
        {
            ProxyKey = ProxyKey,
            Path = path,
            ClientIp = _ => "203.0.113.7",
        }));
    }

    [Fact]
    public void TakesThePathExactlyAsGiven()
    {
        using var proxy = new FingerlyProxy(new FingerlyProxyOptions
        {
            ProxyKey = ProxyKey,
            Path = ProxyPath,
            ClientIp = _ => "203.0.113.7",
        });

        Assert.Equal(ProxyPath, proxy.Path);
    }

    [Fact]
    public void RefusesANonPositiveBodyLimit()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FingerlyProxy(
            new FingerlyProxyOptions
            {
                ProxyKey = ProxyKey,
                MaxBodyBytes = 0,
                ClientIp = _ => "203.0.113.7",
            }));
    }

    [Theory]
    [InlineData(ProxyPath, true)]
    [InlineData(ProxyPath + "/", false)]                         // a trailing slash is another path
    [InlineData(ProxyPath + "//", false)]
    [InlineData("/" + ProxyPath, false)]                         // a doubled slash
    [InlineData(ProxyPath + "/admin", false)]                    // nothing under it
    [InlineData(ProxyPath + "/supplement", false)]               // retired supplement subpath
    [InlineData(ProxyPath + "/events/r1/supplement", false)]
    [InlineData(ProxyPath + "/api/v1/identify", false)]
    [InlineData("/k7x2qm4", false)]                              // a prefix of it
    [InlineData("/K7X2QM4A", false)]
    [InlineData("/other", false)]
    [InlineData("/", false)]
    [InlineData("", false)]
    public void RecognisesOnlyItsOnePath(string path, bool handled)
    {
        using FingerlyProxy proxy = Proxy("http://127.0.0.1:9");

        Assert.Equal(handled, proxy.Handles(path));
    }

    [Fact]
    public async Task AnswersWhereverTheHostRoutedItWhenNoPathIsSet()
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using var proxy = new FingerlyProxy(new FingerlyProxyOptions
        {
            ProxyKey = ProxyKey,
            Upstream = upstream.Origin,
            AllowInsecureLoopback = true,
            ClientIp = _ => "203.0.113.7",
        });

        ProxyRequest request = Post("/wherever/it/was/routed", "{}");
        request.AddHeader("X-API-Key", PublicKey);

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Null(proxy.Path);
        Assert.True(proxy.Handles("/anything"));
        Assert.Equal(200, result.Status);
        Assert.Equal("/api/v1/ingest", upstream.Requests[0].Path);
    }

    /// <summary>
    /// Kestrel throws while writing a response header holding a control or
    /// non-ASCII character, so relaying one would turn an answer into a
    /// crash log and an empty 500.
    /// </summary>
    [Theory]
    [InlineData("café")]
    [InlineData("a\u0001b")]
    public async Task DropsAnUpstreamHeaderTheHostCouldNotWrite(string value)
    {
        using var proxy = new FingerlyProxy(new FingerlyProxyOptions
        {
            ProxyKey = ProxyKey,
            Upstream = "http://127.0.0.1:9",
            AllowInsecureLoopback = true,
            ClientIp = _ => "203.0.113.7",
            Handler = new AnswerWithRequestId(value),
        });
        ProxyRequest request = Post("/anywhere", "{}");
        request.AddHeader("X-API-Key", PublicKey);

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(200, result.Status);
        Assert.DoesNotContain(
            result.Headers,
            header => string.Equals(header.Key, "X-Request-Id", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Headers, header => header.Key == "Cache-Control");
    }

    private sealed class AnswerWithRequestId : HttpMessageHandler
    {
        private readonly string _value;

        internal AnswerWithRequestId(string value) => _value = value;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(new byte[] { 0x7b, 0x7d }),
            };
            response.Headers.TryAddWithoutValidation("X-Request-Id", _value);
            return Task.FromResult(response);
        }
    }

    [Fact]
    public void RefusesATimeoutTooLongToBeADeadline()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FingerlyProxy(new FingerlyProxyOptions
        {
            ProxyKey = ProxyKey,
            ClientIp = _ => "203.0.113.7",
            Timeout = TimeSpan.MaxValue,
        }));
    }

    [Fact]
    public async Task ForwardsToTheIngestUrlWithTheVisitorMetadata()
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, """{"visitor_id":"v1"}""");
        using FingerlyProxy proxy = Proxy(upstream.Origin);

        ProxyRequest request = Post(ProxyPath, """{"payload":1}""", origin: null);
        request.AddHeader("X-API-Key", PublicKey);
        request.AddHeader("Origin", "https://shop.example");
        request.AddHeader("Host", "shop.example");
        request.AddHeader("User-Agent", "Mozilla/5.0");
        request.AddHeader("Idempotency-Key", "idem-1");
        request.AddHeader("Cookie", "session=secret");
        request.AddHeader("Authorization", "Bearer customer-token");

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(200, result.Status);
        RecordedRequest sent = upstream.Requests[0];
        Assert.Equal("POST", sent.Method);
        Assert.Equal("/api/v1/ingest", sent.Path);
        Assert.Equal("""{"payload":1}""", sent.Text);

        // The browser's public key travels on, alongside the proxy's own.
        Assert.Equal(PublicKey, sent.Header("X-API-Key"));
        Assert.Equal(ProxyKey, sent.Header("X-Fingerly-Proxy-Key"));
        Assert.Equal("203.0.113.7", sent.Header("X-Fingerly-Client-IP"));
        Assert.Equal("https://shop.example", sent.Header("X-Fingerly-Origin"));
        Assert.Equal("shop.example", sent.Header("X-Fingerly-Host"));
        Assert.Equal("Mozilla/5.0", sent.Header("X-Fingerly-User-Agent"));
        Assert.Equal("idem-1", sent.Header("Idempotency-Key"));
        Assert.Equal("dotnet/" + FingerlyClient.Version, sent.Header("X-Fingerly-Proxy-Version"));
        Assert.Equal("fingerly-dotnet/" + FingerlyClient.Version, sent.Header("User-Agent"));
        Assert.Equal("application/json", sent.Header("Content-Type"));

        // The customer's own credentials never leave their domain.
        Assert.Null(sent.Header("Cookie"));
        Assert.Null(sent.Header("Authorization"));
    }

    [Fact]
    public async Task PreservesRawBodyBytesVerbatimWithoutReencoding()
    {
        const string RawEnvelope = """{"v":3,"signals":{"price":142.50,"order":[2,1],"space":1 }}""";
        await using TestApi upstream = await TestApi.RespondAsync(
            200, """{"request_id":"abc","visitor_id":"v1"}""");
        using FingerlyProxy proxy = Proxy(upstream.Origin);

        ProxyRequest request = Post(ProxyPath, RawEnvelope);
        request.AddHeader("X-API-Key", PublicKey);

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(200, result.Status);
        Assert.Equal("/api/v1/ingest", upstream.Requests[0].Path);
        Assert.Equal(Encoding.UTF8.GetBytes(RawEnvelope), upstream.Requests[0].Body);
        Assert.Equal(RawEnvelope, upstream.Requests[0].Text);
    }

    [Fact]
    public async Task ForwardsToTheConfiguredVersionsIngestUrl()
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using var proxy = new FingerlyProxy(new FingerlyProxyOptions
        {
            ProxyKey = ProxyKey,
            Path = ProxyPath,
            ApiVersion = "v2",
            Upstream = upstream.Origin,
            AllowInsecureLoopback = true,
            ClientIp = _ => "203.0.113.7",
        });

        ProxyRequest request = Post(ProxyPath, "{}");
        request.AddHeader("X-API-Key", PublicKey);

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(200, result.Status);
        Assert.Equal("/api/v2/ingest", upstream.Requests[0].Path);
    }

    [Fact]
    public async Task RefusesAnythingButPost()
    {
        using FingerlyProxy proxy = Proxy("http://127.0.0.1:9");
        var request = new ProxyRequest("GET", ProxyPath);
        request.AddHeader("X-API-Key", PublicKey);

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(405, result.Status);
        Assert.Contains(result.Headers, header => header.Key == "Allow" && header.Value == "POST");
    }

    [Theory]
    [InlineData("POST", ProxyPath + "/admin")]
    [InlineData("POST", ProxyPath + "/supplement")]
    [InlineData("POST", ProxyPath + "/events/r1/supplement")]
    [InlineData("POST", "/other")]
    [InlineData("GET", "/other")]                                // the path is checked first
    public async Task RefusesAnyOtherPath(string method, string path)
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using FingerlyProxy proxy = Proxy(upstream.Origin);
        var request = new ProxyRequest(method, path)
        {
            Body = new MemoryStream(Encoding.UTF8.GetBytes("{}")),
        };
        request.AddHeader("X-API-Key", PublicKey);

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(404, result.Status);
        Assert.Equal("no-store", Values(result, "Cache-Control").Single());
        Assert.Empty(upstream.Requests);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("fly_sk_production_secret")]     // a server key from a browser
    [InlineData("fly_px_production_proxy")]      // the proxy key itself
    [InlineData("fly_pk_staging_browser")]       // another environment
    [InlineData("nonsense")]
    public async Task RefusesAKeyFromAnotherDeployment(string? presented)
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using FingerlyProxy proxy = Proxy(upstream.Origin);
        ProxyRequest request = Post(ProxyPath, "{}");
        request.AddHeader("X-API-Key", presented);

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(401, result.Status);
        Assert.Equal("text/plain; charset=utf-8", Values(result, "Content-Type").Single());
        Assert.Equal("no-store", Values(result, "Cache-Control").Single());
        Assert.Empty(upstream.Requests);
    }

    [Theory]
    [InlineData("fly_sk_production_secret")]
    [InlineData("fly_sk_staging_secret")]
    [InlineData("fly_sk_development_secret")]
    public async Task NeverForwardsASecretKeyUpstream(string secret)
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using FingerlyProxy proxy = Proxy(upstream.Origin);

        ProxyRequest refused = Post(ProxyPath, "{}");
        refused.AddHeader("X-API-Key", secret);
        ProxyResponse result = await proxy.HandleAsync(refused);

        Assert.Equal(401, result.Status);
        Assert.Equal("text/plain; charset=utf-8", Values(result, "Content-Type").Single());
        Assert.Equal("no-store", Values(result, "Cache-Control").Single());
        Assert.Empty(upstream.Requests);

        ProxyRequest accepted = Post(ProxyPath, "{}");
        accepted.AddHeader("X-API-Key", PublicKey);
        Assert.Equal(200, (await proxy.HandleAsync(accepted)).Status);

        Assert.Single(upstream.Requests);
        Assert.Equal(PublicKey, upstream.Requests[0].Header("X-API-Key"));
        Assert.Equal(ProxyKey, upstream.Requests[0].Header("X-Fingerly-Proxy-Key"));
        foreach (string value in upstream.Requests.SelectMany(sent => sent.Headers.Values))
        {
            Assert.DoesNotContain("fly_sk_", value, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task RefusesADeclaredBodyOverTheLimit()
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using FingerlyProxy proxy = Proxy(upstream.Origin, maxBodyBytes: 32);

        ProxyRequest request = Post(ProxyPath, new string('a', 64));
        request.AddHeader("X-API-Key", PublicKey);

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(413, result.Status);
        Assert.Empty(upstream.Requests);
    }

    [Fact]
    public async Task RefusesAStreamedBodyOverTheLimitWithoutBufferingItAll()
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using FingerlyProxy proxy = Proxy(upstream.Origin, maxBodyBytes: 32);

        // No declared length, so only reading can tell.
        var request = new ProxyRequest("POST", ProxyPath)
        {
            Body = new MemoryStream(Encoding.UTF8.GetBytes(new string('a', 4096))),
            ContentLength = -1,
        };
        request.AddHeader("X-API-Key", PublicKey);
        request.AddHeader("Origin", "https://shop.example");

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(413, result.Status);
        Assert.Empty(upstream.Requests);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("null")]
    [InlineData("unknown")]
    [InlineData("203.0.113.5, 198.51.100.1")]
    [InlineData("203.0.113.5:443")]
    [InlineData("[2001:db8::1]")]
    [InlineData("fe80::1%eth0")]
    [InlineData("127.1")]
    [InlineData("0x7f.0.0.1")]
    [InlineData("010.0.0.1")]
    [InlineData("256.1.1.1")]
    [InlineData("1.2.3")]
    [InlineData("1")]
    [InlineData("1:2:3:4:5:6:7:8:9")]
    [InlineData("1::2::3")]
    [InlineData("::ffff:1.2.3")]
    [InlineData("localhost")]
    [InlineData("203.0.113.5\n")]
    public async Task RefusesAnythingButOneIpLiteralFromClientIp(string? address)
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using var proxy = new FingerlyProxy(new FingerlyProxyOptions
        {
            ProxyKey = ProxyKey,
            Path = ProxyPath,
            Upstream = upstream.Origin,
            AllowInsecureLoopback = true,
            ClientIp = _ => address,
        });
        ProxyRequest request = Post(ProxyPath, "{}");
        request.AddHeader("X-API-Key", PublicKey);

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(500, result.Status);
        Assert.Equal(FingerlyProxy.NoClientIp, Encoding.UTF8.GetString(result.Body.ToArray()));
        Assert.Equal("no-store", Values(result, "Cache-Control").Single());
        Assert.Empty(upstream.Requests);
    }

    [Theory]
    [InlineData("203.0.113.5")]
    [InlineData("0.0.0.0")]
    [InlineData("2001:db8::1")]
    [InlineData("::1")]
    [InlineData("::ffff:203.0.113.5")]
    [InlineData("2001:DB8:0:0:8:800:200C:417A")]
    public async Task ForwardsEveryIpLiteral(string address)
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using var proxy = new FingerlyProxy(new FingerlyProxyOptions
        {
            ProxyKey = ProxyKey,
            Path = ProxyPath,
            Upstream = upstream.Origin,
            AllowInsecureLoopback = true,
            ClientIp = _ => address,
        });
        ProxyRequest request = Post(ProxyPath, "{}");
        request.AddHeader("X-API-Key", PublicKey);

        Assert.Equal(200, (await proxy.HandleAsync(request)).Status);
        Assert.Equal(address, upstream.Requests[0].Header("X-Fingerly-Client-IP"));
    }

    [Fact]
    public async Task RefusesAThrowingClientIpAndLogsTheMistakeOnce()
    {
        FingerlyProxy.ResetWarnings();
        var lines = new List<string>();
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using var proxy = new FingerlyProxy(new FingerlyProxyOptions
        {
            ProxyKey = ProxyKey,
            Path = ProxyPath,
            Upstream = upstream.Origin,
            AllowInsecureLoopback = true,
            ClientIp = _ => throw new InvalidOperationException("no such header"),
            Log = lines.Add,
        });

        for (int i = 0; i < 3; i++)
        {
            ProxyRequest request = Post(ProxyPath, "{}");
            request.AddHeader("X-API-Key", PublicKey);
            Assert.Equal(500, (await proxy.HandleAsync(request)).Status);
        }

        Assert.Contains(FingerlyProxy.NoClientIp, Assert.Single(lines), StringComparison.Ordinal);
        Assert.Empty(upstream.Requests);
    }

    [Fact]
    public async Task OffersThePeerAddressToTheCallback()
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using var proxy = new FingerlyProxy(new FingerlyProxyOptions
        {
            ProxyKey = ProxyKey,
            Path = ProxyPath,
            Upstream = upstream.Origin,
            AllowInsecureLoopback = true,
            ClientIp = request => request.Header("CF-Connecting-IP") ?? request.RemoteAddress,
        });
        ProxyRequest direct = Post(ProxyPath, "{}");
        direct.AddHeader("X-API-Key", PublicKey);
        direct.RemoteAddress = "198.51.100.7";

        Assert.Equal(200, (await proxy.HandleAsync(direct)).Status);
        Assert.Equal("198.51.100.7", upstream.Requests[0].Header("X-Fingerly-Client-IP"));
    }

    [Fact]
    public async Task RefusesAClientIpThatCouldInjectAHeader()
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using var proxy = new FingerlyProxy(new FingerlyProxyOptions
        {
            ProxyKey = ProxyKey,
            Path = ProxyPath,
            Upstream = upstream.Origin,
            AllowInsecureLoopback = true,
            ClientIp = _ => "203.0.113.7" + CarriageReturn + NewLine + "X-Admin: yes",
        });

        ProxyRequest request = Post(ProxyPath, "{}");
        request.AddHeader("X-API-Key", PublicKey);

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(500, result.Status);
        Assert.Empty(upstream.Requests);
    }

    [Fact]
    public async Task DropsAVisitorSuppliedHeaderThatCouldNotBeRepeated()
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using FingerlyProxy proxy = Proxy(upstream.Origin);

        ProxyRequest request = Post(ProxyPath, "{}", origin: null);
        request.AddHeader("X-API-Key", PublicKey);
        request.AddHeader("X-Fingerly-SDK-Platform", "ios");
        request.AddHeader("Content-Type", "text/plain" + Nul);
        request.AddHeader("Origin", "https://shop.example" + Bell);

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(200, result.Status);
        Assert.Equal("application/json", upstream.Requests[0].Header("Content-Type"));
        Assert.Null(upstream.Requests[0].Header("X-Fingerly-Origin"));
        Assert.Equal("ios", upstream.Requests[0].Header("X-Fingerly-SDK-Platform"));
    }

    [Fact]
    public async Task RelaysTheUpstreamAnswerUncacheable()
    {
        await using TestApi upstream = await TestApi.StartAsync(async context =>
        {
            context.Response.StatusCode = 201;
            context.Response.ContentType = "application/json";
            context.Response.Headers["Cache-Control"] = "public, max-age=600";
            await context.Response.WriteAsync("""{"visitor_id":"v1"}""");
        });
        using FingerlyProxy proxy = Proxy(upstream.Origin);

        ProxyRequest request = Post(ProxyPath, "{}");
        request.AddHeader("X-API-Key", PublicKey);

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(201, result.Status);
        Assert.Equal("""{"visitor_id":"v1"}""", Encoding.UTF8.GetString(result.Body.ToArray()));
        Assert.Equal(new[] { "no-store" }, Values(result, "Cache-Control"));
        Assert.Empty(Values(result, "Content-Length"));
        Assert.Empty(Values(result, "Transfer-Encoding"));
    }

    /// <summary>
    /// A content blocker can match a response header by name, so only an
    /// allowlist is relayed, and nothing on the page may name Fingerly.
    /// </summary>
    [Fact]
    public async Task RelaysOnlyTheAllowlistedHeaders()
    {
        await using TestApi upstream = await TestApi.StartAsync(async context =>
        {
            context.Response.StatusCode = 429;
            context.Response.ContentType = "application/json";
            context.Response.Headers["X-Request-Id"] = "req-1";
            context.Response.Headers["RateLimit-Limit"] = "100";
            context.Response.Headers["RateLimit-Remaining"] = "0";
            context.Response.Headers["Retry-After"] = "30";
            context.Response.Headers["Fingerly-Balance-Micros"] = "100";
            context.Response.Headers["X-Fingerly-Trace"] = "trace-1";
            context.Response.Headers["Set-Cookie"] = "a=b";
            context.Response.Headers["Vary"] = "Origin";
            await context.Response.WriteAsync("{}");
        });
        using FingerlyProxy proxy = Proxy(upstream.Origin);

        ProxyRequest request = Post(ProxyPath, "{}");
        request.AddHeader("X-API-Key", PublicKey);

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(429, result.Status);
        Assert.Equal(
            new[]
            {
                "cache-control", "content-type", "ratelimit-limit", "ratelimit-remaining",
                "retry-after", "x-request-id",
            },
            result.Headers.Select(header => header.Key.ToLowerInvariant()).OrderBy(name => name));
        Assert.Equal(new[] { "req-1" }, Values(result, "X-Request-Id"));
        Assert.Equal(new[] { "30" }, Values(result, "Retry-After"));
        Assert.DoesNotContain(
            result.Headers,
            header => header.Key.Contains("fingerly", StringComparison.OrdinalIgnoreCase)
                || header.Value.Contains("fingerly", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// A relayed body must be described by the headers that go with it. The
    /// client decodes the response, so repeating the upstream's
    /// <c>Content-Encoding</c> would label plain bytes as compressed.
    /// </summary>
    [Fact]
    public async Task DoesNotRepeatTheUpstreamContentEncoding()
    {
        const string Answer = """{"visitor_id":"v1"}""";
        await using TestApi upstream = await TestApi.StartAsync(async context =>
        {
            context.Response.StatusCode = 200;
            context.Response.ContentType = "application/json";
            context.Response.Headers.ContentEncoding = "gzip";
            using var compressed = new MemoryStream();
            using (var gzip = new GZipStream(compressed, CompressionMode.Compress, leaveOpen: true))
            {
                byte[] plain = Encoding.UTF8.GetBytes(Answer);
                gzip.Write(plain, 0, plain.Length);
            }
            await context.Response.Body.WriteAsync(compressed.ToArray());
        });
        using FingerlyProxy proxy = Proxy(upstream.Origin);

        ProxyRequest request = Post(ProxyPath, "{}");
        request.AddHeader("X-API-Key", PublicKey);

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Empty(Values(result, "Content-Encoding"));
        Assert.Equal(Answer, Encoding.UTF8.GetString(result.Body.ToArray()));
    }

    [Fact]
    public async Task RelaysABodilessStatusWithNoBody()
    {
        await using TestApi upstream = await TestApi.StartAsync(context =>
        {
            context.Response.StatusCode = 204;
            return Task.CompletedTask;
        });
        using FingerlyProxy proxy = Proxy(upstream.Origin);

        ProxyRequest request = Post(ProxyPath, "{}");
        request.AddHeader("X-API-Key", PublicKey);

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(204, result.Status);
        Assert.Equal(0, result.Body.Length);
    }

    [Fact]
    public async Task AnswersBadGatewayWhenFingerlyCannotBeReached()
    {
        using FingerlyProxy proxy = Proxy("http://127.0.0.1:9");

        ProxyRequest request = Post(ProxyPath, "{}");
        request.AddHeader("X-API-Key", PublicKey);

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(502, result.Status);
        Assert.Equal("Bad gateway", Encoding.UTF8.GetString(result.Body.ToArray()));
        Assert.Equal("text/plain; charset=utf-8", Values(result, "Content-Type").Single());
    }

    [Fact]
    public async Task AnswersGatewayTimeoutWhenFingerlyStalls()
    {
        await using TestApi upstream = await TestApi.StartAsync(async context =>
        {
            await context.Response.Body.FlushAsync();
            await Task.Delay(TimeSpan.FromSeconds(30), context.RequestAborted);
        });
        var lines = new List<string>();
        using var proxy = new FingerlyProxy(new FingerlyProxyOptions
        {
            ProxyKey = ProxyKey,
            Path = ProxyPath,
            Upstream = upstream.Origin,
            AllowInsecureLoopback = true,
            Timeout = TimeSpan.FromMilliseconds(300),
            ClientIp = _ => "203.0.113.7",
            Log = lines.Add,
        });

        ProxyRequest request = Post(ProxyPath, "{}");
        request.AddHeader("X-API-Key", PublicKey);

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(504, result.Status);
        Assert.Equal("Gateway timeout", Encoding.UTF8.GetString(result.Body.ToArray()));
        Assert.Equal("no-store", Values(result, "Cache-Control").Single());
        Assert.Single(lines);
    }

    /// <summary>Headers on time, then a trickle: the deadline still covers the body.</summary>
    [Fact]
    public async Task ATricklingAnswerCannotOutlastTheDeadline()
    {
        await using TestApi upstream = await TestApi.StartAsync(async context =>
        {
            context.Response.ContentLength = 1 << 20;
            for (int i = 0; i < 100; i++)
            {
                await context.Response.Body.WriteAsync(new byte[] { (byte)' ' }, context.RequestAborted);
                await context.Response.Body.FlushAsync(context.RequestAborted);
                await Task.Delay(50, context.RequestAborted);
            }
        });
        using var proxy = new FingerlyProxy(new FingerlyProxyOptions
        {
            ProxyKey = ProxyKey,
            Path = ProxyPath,
            Upstream = upstream.Origin,
            AllowInsecureLoopback = true,
            Timeout = TimeSpan.FromMilliseconds(400),
            ClientIp = _ => "203.0.113.7",
        });
        ProxyRequest request = Post(ProxyPath, "{}");
        request.AddHeader("X-API-Key", PublicKey);

        var watch = System.Diagnostics.Stopwatch.StartNew();
        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(504, result.Status);
        Assert.True(watch.ElapsedMilliseconds < 2000, $"took {watch.ElapsedMilliseconds} ms");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RefusesAnAnswerLargerThanFourMebibytes(bool declared)
    {
        byte[] big = new byte[(4 << 20) + 1];
        await using TestApi upstream = await TestApi.StartAsync(async context =>
        {
            context.Response.ContentType = "application/json";
            if (declared)
            {
                context.Response.ContentLength = big.Length;
            }
            try
            {
                await context.Response.Body.WriteAsync(big, context.RequestAborted);
            }
            catch (OperationCanceledException)
            {
                // The proxy stops reading at the limit.
            }
        });
        using FingerlyProxy proxy = Proxy(upstream.Origin);
        ProxyRequest request = Post(ProxyPath, "{}");
        request.AddHeader("X-API-Key", PublicKey);

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(502, result.Status);
        Assert.Equal("Bad gateway", Encoding.UTF8.GetString(result.Body.ToArray()));
    }

    [Fact]
    public async Task AThrowingLogHookStillAnswersBadGateway()
    {
        using var proxy = new FingerlyProxy(new FingerlyProxyOptions
        {
            ProxyKey = ProxyKey,
            Path = ProxyPath,
            Upstream = "http://127.0.0.1:9",
            AllowInsecureLoopback = true,
            ClientIp = _ => "203.0.113.7",
            Log = _ => throw new InvalidOperationException("broken logger"),
        });
        ProxyRequest request = Post(ProxyPath, "{}");
        request.AddHeader("X-API-Key", PublicKey);

        Assert.Equal(502, (await proxy.HandleAsync(request)).Status);
    }

    [Fact]
    public async Task AVisitorWhoLeavesCancelsTheUpstreamCall()
    {
        var hungUp = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using TestApi upstream = await TestApi.StartAsync(async context =>
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(30), context.RequestAborted);
            }
            catch (OperationCanceledException)
            {
                hungUp.TrySetResult(true);
            }
        });
        var lines = new List<string>();
        using var proxy = new FingerlyProxy(new FingerlyProxyOptions
        {
            ProxyKey = ProxyKey,
            Path = ProxyPath,
            Upstream = upstream.Origin,
            AllowInsecureLoopback = true,
            ClientIp = _ => "203.0.113.7",
            Log = lines.Add,
        });
        ProxyRequest request = Post(ProxyPath, "{}");
        request.AddHeader("X-API-Key", PublicKey);
        using var visitor = new System.Threading.CancellationTokenSource(TimeSpan.FromMilliseconds(300));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => proxy.HandleAsync(request, visitor.Token));

        Assert.True(await Task.WhenAny(hungUp.Task, Task.Delay(3000)) == hungUp.Task, "the upstream call outlived the visitor");
        Assert.Empty(lines);
    }

    [Fact]
    public async Task JoinsARepeatedHeaderRatherThanDroppingOne()
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using FingerlyProxy proxy = Proxy(upstream.Origin);

        ProxyRequest request = Post(ProxyPath, "{}", origin: null);
        request.AddHeader("x-api-key", PublicKey);
        request.AddHeader("Origin", "https://a.example");
        request.AddHeader("origin", "https://b.example");

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(200, result.Status);
        Assert.Equal(
            "https://a.example, https://b.example",
            upstream.Requests[0].Header("X-Fingerly-Origin"));
    }

    [Fact]
    public async Task RefusesAnOriginlessBrowserPostWithoutSynthesizingOrigin()
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using FingerlyProxy proxy = Proxy(upstream.Origin);

        ProxyRequest request = Post(ProxyPath, "{}", origin: null);
        request.AddHeader("X-API-Key", PublicKey);
        request.AddHeader("Host", "shop.example");
        request.AddHeader("Referer", "https://shop.example/checkout");

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(400, result.Status);
        Assert.Equal("no-store", Values(result, "Cache-Control").Single());
        Assert.Equal("application/json", Values(result, "Content-Type").Single());
        using var json = System.Text.Json.JsonDocument.Parse(result.Body.ToArray());
        Assert.Equal("missing_origin", json.RootElement.GetProperty("error").GetProperty("code").GetString());
        Assert.Empty(upstream.Requests);
    }

    [Theory]
    [InlineData("web")]
    [InlineData("browser")]
    [InlineData("IOS")]
    [InlineData(" ios ")]
    [InlineData("ios,android")]
    [InlineData("electron")]
    [InlineData("unknown")]
    public async Task DiscardsInvalidSdkPlatformValuesAndRejectsWithoutOrigin(string invalidPlatform)
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using FingerlyProxy proxy = Proxy(upstream.Origin);

        ProxyRequest request = Post(ProxyPath, "{}", origin: null);
        request.AddHeader("X-API-Key", PublicKey);
        request.AddHeader("X-Fingerly-SDK-Platform", invalidPlatform);
        request.AddHeader("Host", "shop.example");

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(400, result.Status);
        Assert.Equal("no-store", Values(result, "Cache-Control").Single());
        Assert.Empty(upstream.Requests);
    }

    [Fact]
    public async Task DiscardsRepeatedSmuggledSdkPlatformHeaders()
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using FingerlyProxy proxy = Proxy(upstream.Origin);

        ProxyRequest request = Post(ProxyPath, "{}", origin: null);
        request.AddHeader("X-API-Key", PublicKey);
        request.AddHeader("X-Fingerly-SDK-Platform", "ios");
        request.AddHeader("x-fingerly-sdk-platform", "android");

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(400, result.Status);
        Assert.Empty(upstream.Requests);
    }

    [Theory]
    [InlineData("ios")]
    [InlineData("android")]
    [InlineData("react-native")]
    [InlineData("react-native-ios")]
    [InlineData("react-native-android")]
    [InlineData("flutter")]
    [InlineData("flutter-ios")]
    [InlineData("flutter-android")]
    [InlineData("lynx-ios")]
    [InlineData("lynx-android")]
    [InlineData("capacitor")]
    [InlineData("kotlin-multiplatform")]
    public async Task ForwardsValidNativeSdkPlatformsWithoutOriginOrSynthesizedOrigin(string platform)
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, """{"visitor_id":"v_native"}""");
        using FingerlyProxy proxy = Proxy(upstream.Origin);

        ProxyRequest request = Post(ProxyPath, """{"v":3}""", origin: null);
        request.AddHeader("X-API-Key", PublicKey);
        request.AddHeader("x-FiNgErLy-SdK-pLaTfOrM", platform);
        request.AddHeader("Host", "shop.example");

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(200, result.Status);
        RecordedRequest sent = Assert.Single(upstream.Requests);
        Assert.Equal(platform, sent.Header("X-Fingerly-SDK-Platform"));
        Assert.Null(sent.Header("X-Fingerly-Origin"));
        Assert.Equal("shop.example", sent.Header("X-Fingerly-Host"));
    }

    [Fact]
    public async Task StripsAllCallerSpoofedFingerlyHeaders()
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using FingerlyProxy proxy = Proxy(upstream.Origin);

        ProxyRequest request = Post(ProxyPath, "{}", origin: null);
        request.AddHeader("X-API-Key", PublicKey);
        request.AddHeader("Origin", "https://shop.example");
        request.AddHeader("Host", "shop.example");
        request.AddHeader("X-Fingerly-Proxy-Key", "fly_px_production_attacker");
        request.AddHeader("X-Fingerly-Key", "fly_px_production_attacker");
        request.AddHeader("X-Fingerly-Client-IP", "198.51.100.250");
        request.AddHeader("X-Fingerly-Forwarded-For", "198.51.100.250");
        request.AddHeader("X-Fingerly-Origin", "https://evil.example");
        request.AddHeader("X-Fingerly-Host", "evil.example");
        request.AddHeader("X-Fingerly-Edge-TLS-Version", "TLSv1.3");
        request.AddHeader("X-Fingerly-Edge-TLS-Cipher", "SPOOF");
        request.AddHeader("X-Fingerly-Edge-HTTP-Proto", "HTTP/3");
        request.AddHeader("X-Fingerly-SDK-Platform", "web");
        request.AddHeader("X-Fingerly-Custom-Spoof", "1");

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(200, result.Status);
        RecordedRequest sent = Assert.Single(upstream.Requests);
        Assert.Equal(ProxyKey, sent.Header("X-Fingerly-Proxy-Key"));
        Assert.Equal("203.0.113.7", sent.Header("X-Fingerly-Client-IP"));
        Assert.Equal("https://shop.example", sent.Header("X-Fingerly-Origin"));
        Assert.Equal("shop.example", sent.Header("X-Fingerly-Host"));
        Assert.Null(sent.Header("X-Fingerly-Key"));
        Assert.Null(sent.Header("X-Fingerly-Forwarded-For"));
        Assert.Null(sent.Header("X-Fingerly-Edge-TLS-Version"));
        Assert.Null(sent.Header("X-Fingerly-Edge-TLS-Cipher"));
        Assert.Null(sent.Header("X-Fingerly-Edge-HTTP-Proto"));
        Assert.Null(sent.Header("X-Fingerly-SDK-Platform"));
        Assert.Null(sent.Header("X-Fingerly-Custom-Spoof"));
    }

    [Fact]
    public async Task ForwardsFetchMetadataAndClientHintHeaders()
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using FingerlyProxy proxy = Proxy(upstream.Origin);

        ProxyRequest request = Post(ProxyPath, "{}");
        request.AddHeader("X-API-Key", PublicKey);
        request.AddHeader("Idempotency-Key", "idem-v3-1");
        request.AddHeader("Sec-Fetch-Site", "same-origin");
        request.AddHeader("Sec-Fetch-Mode", "cors");
        request.AddHeader("Sec-Fetch-Dest", "empty");
        request.AddHeader("Sec-CH-UA", "\"Chromium\";v=\"130\"");
        request.AddHeader("Sec-CH-UA-Mobile", "?0");
        request.AddHeader("Sec-CH-UA-Platform", "\"macOS\"");

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(200, result.Status);
        RecordedRequest sent = Assert.Single(upstream.Requests);
        Assert.Equal("idem-v3-1", sent.Header("Idempotency-Key"));
        Assert.Equal("same-origin", sent.Header("Sec-Fetch-Site"));
        Assert.Equal("cors", sent.Header("Sec-Fetch-Mode"));
        Assert.Equal("empty", sent.Header("Sec-Fetch-Dest"));
        Assert.Equal("\"Chromium\";v=\"130\"", sent.Header("Sec-CH-UA"));
        Assert.Equal("?0", sent.Header("Sec-CH-UA-Mobile"));
        Assert.Equal("\"macOS\"", sent.Header("Sec-CH-UA-Platform"));
    }

    private const string Signature = "sig1=:dGVzdC1zaWduYXR1cmU=:";
    private const string SignatureInput =
        "sig1=(\"@authority\" \"signature-agent\");created=1735689600;keyid=\"k1\";alg=\"ed25519\";tag=\"web-bot-auth\"";
    private const string SignatureAgent = "\"https://chatgpt.com\"";

    private static ProxyRequest SignedPost(string signature, string agent)
    {
        ProxyRequest request = Post(ProxyPath, "{}");
        request.AddHeader("X-API-Key", PublicKey);
        request.AddHeader("Host", "shop.example");
        request.AddHeader("X-Custom-Token", "app-header");
        request.AddHeader("Signature", signature);
        request.AddHeader("Signature-Input", SignatureInput);
        request.AddHeader("Signature-Agent", agent);
        return request;
    }

    [Fact]
    public async Task ForwardsWebBotAuthHeadersUnchanged()
    {
        await using TestApi upstream = await TestApi.StartAsync(async context =>
        {
            context.Response.StatusCode = 200;
            context.Response.ContentType = "application/json";
            context.Response.Headers["X-Request-Id"] = "req-1";
            context.Response.Headers["Fingerly-Balance-Micros"] = "100";
            await context.Response.WriteAsync("""{"request_id":"req-1"}""");
        });
        using FingerlyProxy proxy = Proxy(upstream.Origin);

        ProxyResponse result = await proxy.HandleAsync(SignedPost(Signature, SignatureAgent));

        Assert.Equal(200, result.Status);
        Assert.Equal(new[] { "req-1" }, Values(result, "X-Request-Id"));
        Assert.Equal(new[] { "no-store" }, Values(result, "Cache-Control"));
        Assert.Empty(Values(result, "Fingerly-Balance-Micros"));
        Assert.Equal("""{"request_id":"req-1"}""", Encoding.UTF8.GetString(result.Body.ToArray()));
        RecordedRequest sent = Assert.Single(upstream.Requests);
        Assert.Equal(Signature, sent.Header("Signature"));
        Assert.Equal(SignatureInput, sent.Header("Signature-Input"));
        Assert.Equal(SignatureAgent, sent.Header("Signature-Agent"));
        Assert.Equal("shop.example", sent.Header("X-Fingerly-Host"));
        Assert.Null(sent.Header("X-Custom-Token"));
    }

    [Fact]
    public async Task DropsAWebBotAuthHeaderOverFourKibibytes()
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using FingerlyProxy proxy = Proxy(upstream.Origin);
        string atCap = "\"https://" + new string('a', 4096 - 10) + "\"";
        Assert.Equal(4096, atCap.Length);

        ProxyResponse result = await proxy.HandleAsync(
            SignedPost("sig1=:" + new string('A', 4097) + ":", atCap));

        Assert.Equal(200, result.Status);
        RecordedRequest sent = Assert.Single(upstream.Requests);
        Assert.Null(sent.Header("Signature"));
        Assert.Equal(SignatureInput, sent.Header("Signature-Input"));
        Assert.Equal(atCap, sent.Header("Signature-Agent"));
    }

    [Fact]
    public async Task RelaysRetryAfterOnConflictRequestInProgress()
    {
        await using TestApi upstream = await TestApi.StartAsync(async context =>
        {
            context.Response.StatusCode = 409;
            context.Response.ContentType = "application/json";
            context.Response.Headers["Retry-After"] = "1";
            context.Response.Headers["X-Request-Id"] = "req-409";
            await context.Response.WriteAsync("""{"error":{"code":"request_in_progress"}}""");
        });
        using FingerlyProxy proxy = Proxy(upstream.Origin);

        ProxyRequest request = Post(ProxyPath, "{}");
        request.AddHeader("X-API-Key", PublicKey);

        ProxyResponse result = await proxy.HandleAsync(request);

        Assert.Equal(409, result.Status);
        Assert.Equal(new[] { "1" }, Values(result, "Retry-After"));
        Assert.Equal(new[] { "req-409" }, Values(result, "X-Request-Id"));
        Assert.Equal(new[] { "no-store" }, Values(result, "Cache-Control"));
    }

    [Fact]
    public async Task HandlesConfiguredCrossOriginCorsPreflightAndPost()
    {
        await using TestApi upstream = await TestApi.RespondAsync(200, "{}");
        using var proxy = new FingerlyProxy(new FingerlyProxyOptions
        {
            ProxyKey = ProxyKey,
            Path = ProxyPath,
            AllowedOrigins = new[] { "https://app.example/" },
            Upstream = upstream.Origin,
            AllowInsecureLoopback = true,
            ClientIp = _ => "203.0.113.7",
        });

        var preflight = new ProxyRequest("OPTIONS", ProxyPath);
        preflight.AddHeader("Origin", "https://app.example");
        ProxyResponse preflightResult = await proxy.HandleAsync(preflight);

        Assert.Equal(204, preflightResult.Status);
        Assert.Equal(0, preflightResult.Body.Length);
        Assert.Equal(new[] { "https://app.example" }, Values(preflightResult, "Access-Control-Allow-Origin"));
        Assert.Equal(new[] { "Origin" }, Values(preflightResult, "Vary"));
        Assert.Contains(
            "x-fingerly-sdk-platform",
            Values(preflightResult, "Access-Control-Allow-Headers").Single(),
            StringComparison.Ordinal);
        // The agent's browser adds the Web Bot Auth headers itself and never preflights them.
        Assert.DoesNotContain(
            "signature",
            Values(preflightResult, "Access-Control-Allow-Headers").Single(),
            StringComparison.Ordinal);
        Assert.Contains(
            "retry-after",
            Values(preflightResult, "Access-Control-Expose-Headers").Single(),
            StringComparison.Ordinal);

        foreach (string? origin in new[] { "https://evil.example", null })
        {
            var refusedPreflight = new ProxyRequest("OPTIONS", ProxyPath);
            if (origin is not null)
            {
                refusedPreflight.AddHeader("Origin", origin);
            }
            ProxyResponse refused = await proxy.HandleAsync(refusedPreflight);
            Assert.Equal(405, refused.Status);
            Assert.Equal(new[] { "POST, OPTIONS" }, Values(refused, "Allow"));
            Assert.Empty(Values(refused, "Access-Control-Allow-Origin"));
        }

        ProxyRequest post = Post(ProxyPath, "{}", origin: "https://app.example");
        post.AddHeader("X-API-Key", PublicKey);
        ProxyResponse postResult = await proxy.HandleAsync(post);
        Assert.Equal(200, postResult.Status);
        Assert.Equal(new[] { "https://app.example" }, Values(postResult, "Access-Control-Allow-Origin"));
    }

    private const string CarriageReturn = "\r";
    private const string NewLine = "\n";
    private const string Nul = "\0";
    private const string Bell = "\a";

    private static IReadOnlyList<string> Values(ProxyResponse response, string name) =>
        response.Headers
            .Where(header => string.Equals(header.Key, name, StringComparison.OrdinalIgnoreCase))
            .Select(header => header.Value)
            .ToList();

    private static ProxyRequest Post(string path, string body, string? origin = "https://shop.example")
    {
        var request = new ProxyRequest("POST", path)
        {
            Body = new MemoryStream(Encoding.UTF8.GetBytes(body)),
            ContentLength = Encoding.UTF8.GetByteCount(body),
        };
        if (origin is not null)
        {
            request.AddHeader("Origin", origin);
        }
        return request;
    }

    private static FingerlyProxy Proxy(string upstream, long maxBodyBytes = 1 << 20) =>
        new(new FingerlyProxyOptions
        {
            ProxyKey = ProxyKey,
            Path = ProxyPath,
            Upstream = upstream,
            AllowInsecureLoopback = true,
            MaxBodyBytes = maxBodyBytes,
            ClientIp = _ => "203.0.113.7",
        });
}
