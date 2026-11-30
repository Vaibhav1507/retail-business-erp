using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Rbos.Api.Application;

namespace Rbos.UnitTests;

public sealed class AnthropicHaikuClientTests
{
    [Fact]
    public async Task Sends_original_image_with_messages_schema_and_parses_usage()
    {
        HttpRequestMessage? sent = null;
        string? sentBody = null;
        var handler = new TestHandler(async request =>
        {
            sent = request;
            sentBody = await request.Content!.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"model":"claude-haiku-5-5","stop_reason":"end_turn","content":[{"type":"text","text":"{\u0022invoiceNumber\u0022:\u0022A-001\u0022}"}],"usage":{"input_tokens":321,"output_tokens":45}}""",
                    Encoding.UTF8, "application/json")
            };
        });
        using var http = new HttpClient(handler);
        var client = Client(http);

        var result = await client.ExtractAsync(
            "image/jpeg",
            [0xFF, 0xD8, 0xFF, 0xD9],
            new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject
                {
                    ["amount"] = new JsonObject { ["type"] = "number", ["minimum"] = 0, ["maximum"] = 1000 },
                    ["lines"] = new JsonObject { ["type"] = "array", ["maxItems"] = 10, ["items"] = new JsonObject { ["type"] = "string" } }
                },
                ["required"] = new JsonArray("amount", "lines"),
                ["additionalProperties"] = false
            },
            "Read the original sales bill. Return the schema fields.",
            CancellationToken.None);

        Assert.NotNull(sent);
        Assert.Equal("https://api.anthropic.com/v1/messages", sent!.RequestUri!.ToString());
        Assert.Equal("test-anthropic-key", sent.Headers.GetValues("x-api-key").Single());
        Assert.Equal("2023-06-01", sent.Headers.GetValues("anthropic-version").Single());
        var json = JsonNode.Parse(sentBody!)!;
        Assert.Equal("claude-haiku-5-5", json["model"]!.GetValue<string>());
        Assert.Equal("json_schema", json["output_config"]!["format"]!["type"]!.GetValue<string>());
        Assert.Null(json["output_config"]!["format"]!["schema"]!["properties"]!["amount"]!["minimum"]);
        Assert.Null(json["output_config"]!["format"]!["schema"]!["properties"]!["amount"]!["maximum"]);
        Assert.Null(json["output_config"]!["format"]!["schema"]!["properties"]!["lines"]!["maxItems"]);
        Assert.Equal("image", json["messages"]![0]!["content"]![0]!["type"]!.GetValue<string>());
        Assert.Equal("image/jpeg", json["messages"]![0]!["content"]![0]!["source"]!["media_type"]!.GetValue<string>());
        Assert.Equal("Read the original sales bill. Return the schema fields.",
            json["messages"]![0]!["content"]![1]!["text"]!.GetValue<string>());
        Assert.Equal("A-001", result!.Extraction["invoiceNumber"]!.GetValue<string>());
        Assert.Equal(321, result.InputTokens);
        Assert.Equal(45, result.OutputTokens);
        Assert.Equal("end_turn", result.StopReason);
        Assert.Equal(4, result.InputBytes);
        Assert.Equal(8, result.Base64DocumentBytes);
        Assert.True(result.RequestBodyBytes > result.Base64DocumentBytes);
    }

    [Fact]
    public async Task Sends_full_page_and_each_region_crop_without_resending_raster_original()
    {
        string? sentBody = null;
        var handler = new TestHandler(async request =>
        {
            sentBody = await request.Content!.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"stop_reason":"end_turn","content":[{"type":"text","text":"{}"}],"usage":{"input_tokens":1,"output_tokens":1}}""",
                    Encoding.UTF8, "application/json")
            };
        });
        using var http = new HttpClient(handler);
        var client = Client(http);
        var prepared = new[]
        {
            new SalesInvoicePreparedImage(1, "full_page", "image/png", [1, 2, 3], 120, 200),
            new SalesInvoicePreparedImage(1, "header", "image/png", [4, 5, 6], 120, 80),
            new SalesInvoicePreparedImage(1, "product_table", "image/png", [7, 8, 9], 120, 144),
            new SalesInvoicePreparedImage(1, "footer_totals", "image/png", [10, 11, 12], 120, 76)
        };

        var result = await client.ExtractAsync(
            "image/jpeg", [0xFF, 0xD8, 0xFF, 0xD9], new JsonObject(),
            "Read the prepared invoice views.", CancellationToken.None, prepared);

        var content = JsonNode.Parse(sentBody!)!["messages"]![0]!["content"]!.AsArray();
        Assert.Equal(5, content.Count);
        Assert.All(content.Take(4), block =>
        {
            Assert.Equal("image", block!["type"]!.GetValue<string>());
            Assert.Equal("image/png", block["source"]!["media_type"]!.GetValue<string>());
        });
        Assert.Equal("Read the prepared invoice views.", content[4]!["text"]!.GetValue<string>());
        Assert.Equal(0, result!.Base64DocumentBytes);
    }

    [Fact]
    public async Task RejectsImageWhoseBase64EncodingExceedsAnthropicPerImageLimitBeforeSending()
    {
        var requestCount = 0;
        var handler = new TestHandler(_ =>
        {
            Interlocked.Increment(ref requestCount);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        });
        using var http = new HttpClient(handler);
        var client = Client(http);
        var imageBytes = new byte[7_500_001];

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            client.ExtractAsync("image/jpeg", imageBytes, new JsonObject(), "Read the bill.", CancellationToken.None));

        Assert.Equal(0, requestCount);
    }

    [Fact]
    public async Task RejectsPreparedImageAboveTheDocumentedBase64LimitBeforeSending()
    {
        var calls = 0;
        var handler = new TestHandler(_ =>
        {
            calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        });
        using var http = new HttpClient(handler);
        var prepared = new[] { new SalesInvoicePreparedImage(1, "full_page", "image/png", new byte[7_500_001], 100, 100) };

        var error = await Assert.ThrowsAsync<ProviderRequestLimitException>(() =>
            Client(http).ExtractAsync("image/jpeg", [0xFF, 0xD8, 0xFF, 0xD9], new JsonObject(),
                "Read the bill.", CancellationToken.None, prepared));

        Assert.Equal("Anthropic", error.Provider);
        Assert.Equal("per_image_base64_size", error.LimitName);
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task RejectsMoreThanOneHundredPreparedImagesBeforeSending()
    {
        var calls = 0;
        var handler = new TestHandler(_ =>
        {
            calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        });
        using var http = new HttpClient(handler);
        var prepared = Enumerable.Range(0, 101)
            .Select(index => new SalesInvoicePreparedImage(1, $"region_{index}", "image/png", [1], 1, 1))
            .ToArray();

        var error = await Assert.ThrowsAsync<ProviderRequestLimitException>(() =>
            Client(http).ExtractAsync("image/jpeg", [0xFF, 0xD8, 0xFF, 0xD9], new JsonObject(),
                "Read the bill.", CancellationToken.None, prepared));

        Assert.Equal("image_count", error.LimitName);
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task RejectsSerializedMessagesRequestAboveThirtyTwoMegabytesBeforeSending()
    {
        var calls = 0;
        var handler = new TestHandler(_ =>
        {
            calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        });
        using var http = new HttpClient(handler);
        var prepared = Enumerable.Range(0, 4)
            .Select(index => new SalesInvoicePreparedImage(1, $"region_{index}", "image/png", new byte[6_000_000], 100, 100))
            .ToArray();

        var error = await Assert.ThrowsAsync<ProviderRequestLimitException>(() =>
            Client(http).ExtractAsync("image/jpeg", [0xFF, 0xD8, 0xFF, 0xD9], new JsonObject(),
                "Read the bill.", CancellationToken.None, prepared));

        Assert.Equal("serialized_request_size", error.LimitName);
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task Logs_cancellation_before_response_headers_without_logging_prompt_or_invoice_content()
    {
        var logger = new CapturingLogger<AnthropicHaikuClient>();
        using var http = new HttpClient(new CancellationBeforeHeadersHandler());
        var client = Client(http, logger);
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client.ExtractAsync("image/jpeg", [0xFF, 0xD8, 0xFF], new JsonObject(),
                "private test prompt", cancellation.Token));

        Assert.Contains(logger.Messages, message =>
            message.Contains("did not receive response headers before cancellation", StringComparison.Ordinal));
        Assert.Contains(logger.Messages, message =>
            message.Contains("request token cancelled True", StringComparison.Ordinal));
        Assert.DoesNotContain("private test prompt", string.Join("\n", logger.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Logs_network_failure_before_response_headers_without_logging_exception_message()
    {
        var logger = new CapturingLogger<AnthropicHaikuClient>();
        var handler = new TestHandler(_ =>
            Task.FromException<HttpResponseMessage>(new HttpRequestException("synthetic network detail")));
        using var http = new HttpClient(handler);
        var client = Client(http, logger);

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            client.ExtractAsync("image/jpeg", [0xFF, 0xD8, 0xFF], new JsonObject(),
                "private test prompt", CancellationToken.None));

        Assert.Contains(logger.Messages, message =>
            message.Contains("request failed before response headers", StringComparison.Ordinal));
        Assert.DoesNotContain("synthetic network detail", string.Join("\n", logger.Messages), StringComparison.Ordinal);
        Assert.DoesNotContain("private test prompt", string.Join("\n", logger.Messages), StringComparison.Ordinal);
    }
    [Fact]
    public async Task Logs_response_header_wait_and_body_read_elapsed_times_on_success()
    {
        var logger = new CapturingLogger<AnthropicHaikuClient>();
        var handler = new TestHandler(async _ =>
        {
            await Task.Delay(15);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Headers = { { "request-id", "req_timing_001" } },
                Content = new StringContent(
                    """{"stop_reason":"end_turn","content":[{"type":"text","text":"{}"}],"usage":{"input_tokens":1,"output_tokens":1}}""",
                    Encoding.UTF8, "application/json")
            };
        });
        using var http = new HttpClient(handler);
        var client = Client(http, logger);

        await client.ExtractAsync("image/jpeg", [0xFF, 0xD8, 0xFF], new JsonObject(),
            "Read the bill.", CancellationToken.None);

        Assert.Contains(logger.Messages, message =>
            message.Contains("response headers received", StringComparison.Ordinal) &&
            message.Contains("req_timing_001", StringComparison.Ordinal));
        Assert.Contains(logger.Messages, message =>
            message.Contains("response body read completed", StringComparison.Ordinal) &&
            message.Contains("headers wait", StringComparison.Ordinal) &&
            message.Contains("body read", StringComparison.Ordinal));
    }
    [Fact]
    public async Task Sends_pdf_as_a_document_block_without_image_mime_rewriting()
    {
        HttpRequestMessage? sent = null;
        string? sentBody = null;
        var handler = new TestHandler(async request =>
        {
            sent = request;
            sentBody = await request.Content!.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"stop_reason":"end_turn","content":[{"type":"text","text":"{}"}],"usage":{"input_tokens":1,"output_tokens":1}}""",
                    Encoding.UTF8, "application/json")
            };
        });
        using var http = new HttpClient(handler);
        var client = Client(http);

        await client.ExtractAsync("application/pdf", Encoding.ASCII.GetBytes("%PDF-1.7"), new JsonObject(),
            "Read PDF.", CancellationToken.None);

        var json = JsonNode.Parse(sentBody!)!;
        Assert.Equal("document", json["messages"]![0]!["content"]![0]!["type"]!.GetValue<string>());
        Assert.Equal("application/pdf", json["messages"]![0]!["content"]![0]!["source"]!["media_type"]!.GetValue<string>());
    }

    [Fact]
    public async Task Empty_http_400_body_surfaces_safe_request_diagnostics_without_key_or_payload()
    {
        var handler = new TestHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Headers = { { "request-id", "req_test_001" } },
            Content = new StringContent("")
        }));
        using var http = new HttpClient(handler);
        var client = Client(http);

        var error = await Assert.ThrowsAsync<AnthropicApiException>(() =>
            client.ExtractAsync("image/jpeg", [0xFF, 0xD8, 0xFF], new JsonObject(), "prompt with private data", CancellationToken.None));

        Assert.Equal(HttpStatusCode.BadRequest, error.StatusCode);
        Assert.Equal("req_test_001", error.RequestId);
        Assert.False(error.IsTransient);
        Assert.DoesNotContain("test-anthropic-key", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("private data", error.Message, StringComparison.Ordinal);
    }


    [Fact]
    public async Task Falls_back_to_environment_key_when_configured_key_is_blank()
    {
        string? sentApiKey = null;
        var handler = new TestHandler(request =>
        {
            sentApiKey = request.Headers.GetValues("x-api-key").Single();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"stop_reason":"end_turn","content":[{"type":"text","text":"{}"}],"usage":{"input_tokens":1,"output_tokens":1}}""",
                    Encoding.UTF8, "application/json")
            });
        });
        using var http = new HttpClient(handler);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Anthropic:ApiKey"] = "   ",
                ["ANTHROPIC_API_KEY"] = "fallback-anthropic-key"
            })
            .Build();
        var client = new AnthropicHaikuClient(http, configuration, NullLogger<AnthropicHaikuClient>.Instance);

        Assert.True(client.Available);
        var result = await client.ExtractAsync(
            "image/jpeg", [0xFF, 0xD8, 0xFF], new JsonObject(), "Read the bill.", CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("fallback-anthropic-key", sentApiKey);
    }

    [Fact]
    public void Missing_secret_keeps_haiku_provider_unavailable()
    {
        var configuration = new ConfigurationBuilder().Build();
        using var http = new HttpClient(new TestHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK))));
        var client = new AnthropicHaikuClient(http, configuration, NullLogger<AnthropicHaikuClient>.Instance);
        Assert.False(client.Available);
    }

    static AnthropicHaikuClient Client(HttpClient http) => Client(http, NullLogger<AnthropicHaikuClient>.Instance);

    static AnthropicHaikuClient Client(HttpClient http, Microsoft.Extensions.Logging.ILogger<AnthropicHaikuClient> logger)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Anthropic:ApiKey"] = "test-anthropic-key",
                ["Anthropic:SalesInvoiceModel"] = "claude-haiku-5-5",
                ["Anthropic:ApiVersion"] = "2023-06-01"
            })
            .Build();
        return new AnthropicHaikuClient(http, configuration, logger);
    }

    sealed class CancellationBeforeHeadersHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }

    sealed class CapturingLogger<T> : Microsoft.Extensions.Logging.ILogger<T>
    {
        public List<string> Messages { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(Microsoft.Extensions.Logging.LogLevel logLevel) => true;
        public void Log<TState>(Microsoft.Extensions.Logging.LogLevel logLevel,
            Microsoft.Extensions.Logging.EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Messages.Add(formatter(state, exception));
    }

    sealed class TestHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            send(request);
    }
}
