using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Rbos.Api.Application;

namespace Rbos.UnitTests;

/// <summary>
/// Controlled Phase 1 pilot: runs the current production extraction service on S01-S11,
/// with Haiku as the only enabled provider. Output is restricted to non-PII metrics.
/// The workflow decrypts the source images into ephemeral runner storage and deletes them.
/// </summary>
public sealed class AnthropicHaikuPilotIntegrationTests
{
    const decimal SpendCapUsd = 5m;
    const int MaxContextTokens = 1_000_000;
    const int MaxOutputTokens = 8_192;
    const decimal HighTierInputUsdPerMillion = 0.50m;
    const decimal HighTierOutputUsdPerMillion = 2.50m;

    [Fact]
    [Trait("Category", "AnthropicLiveIntegration")]
    public async Task Runs_all_eleven_private_pilot_images_through_haiku_only()
    {
        if (!string.Equals(
                Environment.GetEnvironmentVariable("RBOS_ENABLE_ANTHROPIC_11_IMAGE_PILOT"),
                "true", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Skipped: paid 11-image pilot runs only from its dedicated GitHub Actions workflow.");
            return;
        }

        var apiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
        Assert.False(string.IsNullOrWhiteSpace(apiKey), "The ANTHROPIC_API_KEY Actions secret is required.");

        var imageDirectory = Environment.GetEnvironmentVariable("RBOS_HANDWRITTEN_BILLS_DIR");
        Assert.False(string.IsNullOrWhiteSpace(imageDirectory), "The ephemeral decrypted image directory is required.");
        Assert.True(Directory.Exists(imageDirectory), "The decrypted image directory was not created.");

        var files = Directory.GetFiles(imageDirectory)
            .Where(path => Regex.IsMatch(Path.GetFileName(path), @"^S(?:0[1-9]|1[01])\.(?:jpg|jpeg|png|webp)$", RegexOptions.IgnoreCase))
            .OrderBy(path => Path.GetFileNameWithoutExtension(path), StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(11, files.Length);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Anthropic:ApiKey"] = apiKey,
                ["Anthropic:SalesInvoiceModel"] = "claude-haiku-5-5",
                ["Anthropic:ApiVersion"] = "2023-06-01",
                ["Anthropic:SalesInvoiceMaxOutputTokens"] = MaxOutputTokens.ToString(CultureInfo.InvariantCulture),
                ["Gemini:SalesInvoiceShadowEnabled"] = "false",
                ["Groq:SalesInvoiceShadowEnabled"] = "false",
                ["AiPerformance:SalesInvoiceTotalProviderBudgetSeconds"] = "25",
                ["AiPerformance:SalesInvoiceHaikuAttemptTimeoutSeconds"] = "12"
            })
            .Build();

        var messages = new ConcurrentQueue<string>();
        var anthropicLogger = new PilotLogger<AnthropicHaikuClient>(messages);
        var serviceLogger = new PilotLogger<SalesInvoiceCaptureService>(messages);
        var groqLogger = new PilotLogger<GroqVisionClient>(messages);

        using var budgetHandler = new AnthropicSpendGuardHandler(
            new HttpClientHandler(), SpendCapUsd, MaxContextTokens, MaxOutputTokens,
            HighTierInputUsdPerMillion, HighTierOutputUsdPerMillion);
        using var http = new HttpClient(budgetHandler) { Timeout = TimeSpan.FromSeconds(60) };
        using var groqHttp = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        var haiku = new AnthropicHaikuClient(http, configuration, anthropicLogger);
        var groq = new GroqVisionClient(groqHttp, configuration, groqLogger);
        var service = new SalesInvoiceCaptureService(http, haiku, groq, configuration, serviceLogger);

        var processed = 0;
        var failed = 0;
        var totalInputTokens = 0;
        var totalOutputTokens = 0;
        var totalAttempts = 0;
        var totalRetries = 0;
        var totalLatencyMs = 0L;
        var totalWarnings = 0;
        var totalReviewIssues = 0;

        foreach (var file in files)
        {
            var sampleId = Path.GetFileNameWithoutExtension(file);
            messages.Clear();
            var requestsBefore = budgetHandler.RequestCount;
            var spendBefore = budgetHandler.SpentUsd;
            var bytes = await File.ReadAllBytesAsync(file);
            var mime = MimeFromExtension(Path.GetExtension(file));
            var dimensions = SalesInvoiceCaptureService.TryGetImageDimensions(mime, bytes);
            var timer = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                var result = await service.ExtractAsync(mime, bytes, Guid.NewGuid(), CancellationToken.None);
                timer.Stop();

                var logMessages = messages.ToArray();
                var value = result.Value is null ? null : System.Text.Json.JsonSerializer.SerializeToNode(result.Value) as JsonObject;
                var extraction = value?["extraction"] as JsonObject;
                var lines = extraction?["lines"] as JsonArray ?? [];
                var provider = value?["provider"] as JsonObject;
                var attempts = value?["providerComparison"]?["providers"] as JsonArray ?? [];
                var haikuAttempt = attempts.OfType<JsonObject>()
                    .FirstOrDefault(item => string.Equals(Text(item["name"]), "Anthropic", StringComparison.Ordinal));
                var warnings = value?["warnings"] as JsonArray ?? [];
                var issues = value?["reviewIssues"] as JsonArray ?? [];
                var usage = logMessages.Select(ParseUsage).Where(item => item is not null).Select(item => item!).ToArray();
                var inputTokens = usage.Sum(item => item.InputTokens);
                var outputTokens = usage.Sum(item => item.OutputTokens);
                var attemptCount = logMessages.Count(message => message.Contains("Haiku sales-invoice attempt started.", StringComparison.Ordinal));
                var requestCount = budgetHandler.RequestCount - requestsBefore;
                var latencyMs = Long(haikuAttempt?["latencyMs"]);
                var extractionStatus = Text(value?["status"]) ?? "no_result";

                totalInputTokens += inputTokens;
                totalOutputTokens += outputTokens;
                totalAttempts += attemptCount;
                totalRetries += Math.Max(0, attemptCount - 1);
                totalLatencyMs += latencyMs;
                totalWarnings += warnings.Count;
                totalReviewIssues += issues.Count;
                processed++;
                if (result.Error is not null || !string.Equals(Text(provider?["name"]), "Anthropic", StringComparison.Ordinal))
                    failed++;

                var perSampleCost = budgetHandler.SpentUsd - spendBefore;
                Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new
                {
                    sampleId,
                    outcome = result.Error is null ? extractionStatus : "service_error",
                    provider = Text(provider?["name"]) ?? "None",
                    model = Text(provider?["model"]) ?? "None",
                    haikuStatus = Text(haikuAttempt?["status"]) ?? "not_reported",
                    sourceBytes = bytes.Length,
                    imageWidth = dimensions?.Width,
                    imageHeight = dimensions?.Height,
                    apiRequests = requestCount,
                    attempts = attemptCount,
                    retries = Math.Max(0, attemptCount - 1),
                    inputTokens,
                    outputTokens,
                    latencyMs,
                    requestIds = usage.Select(item => item.RequestId).Where(item => !string.IsNullOrWhiteSpace(item)).Distinct().ToArray(),
                    invoiceNumberPresent = Present(extraction?["invoiceNumber"]),
                    datePresent = Present(extraction?["date"]),
                    customerNamePresent = Present(extraction?["customerName"]),
                    customerPhonePresent = Present(extraction?["customerPhone"]),
                    subtotalPresent = Present(extraction?["subtotal"]),
                    taxPresent = Present(extraction?["taxAmount"]),
                    totalPresent = Present(extraction?["total"]),
                    lineCount = lines.Count,
                    linesWithDescription = lines.OfType<JsonObject>().Count(line => Present(line["description"])),
                    linesWithQuantity = lines.OfType<JsonObject>().Count(line => Present(line["quantity"])),
                    linesWithUnitPrice = lines.OfType<JsonObject>().Count(line => Present(line["unitPrice"])),
                    linesWithAmount = lines.OfType<JsonObject>().Count(line => Present(line["amount"])),
                    warningCount = warnings.Count,
                    reviewIssueCount = issues.Count,
                    estimatedCostUsd = decimal.Round(perSampleCost, 8)
                }));
            }
            catch (Exception error) when (error is not OutOfMemoryException and not OperationCanceledException)
            {
                timer.Stop();
                failed++;
                processed++;
                Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new
                {
                    sampleId,
                    outcome = "runner_error",
                    errorType = error.GetType().Name,
                    apiRequests = budgetHandler.RequestCount - requestsBefore,
                    estimatedCostUsd = decimal.Round(budgetHandler.SpentUsd - spendBefore, 8),
                    elapsedMs = timer.ElapsedMilliseconds
                }));
            }
        }

        Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new
        {
            eventName = "HAIKU_11_IMAGE_PILOT_TOTAL",
            sampleCount = files.Length,
            processed,
            failed,
            model = haiku.Model,
            promptVersion = SalesInvoiceCaptureService.ExtractionPromptVersion,
            schemaVersion = SalesInvoiceCaptureService.ExtractionSchemaVersion,
            shadowProvidersEnabled = false,
            apiRequests = budgetHandler.RequestCount,
            attempts = totalAttempts,
            retries = totalRetries,
            inputTokens = totalInputTokens,
            outputTokens = totalOutputTokens,
            averageLatencyMs = processed == 0 ? 0 : totalLatencyMs / processed,
            warningCount = totalWarnings,
            reviewIssueCount = totalReviewIssues,
            estimatedCostUsd = decimal.Round(budgetHandler.SpentUsd, 8),
            spendCapUsd = SpendCapUsd,
            budgetBlockedRequests = budgetHandler.BlockedRequests,
            accuracyScored = false,
            reasonAccuracyNotScored = "Gold labels are still pending independent human verification."
        }));

        Assert.Equal(11, processed);
        Assert.True(budgetHandler.SpentUsd <= SpendCapUsd, "The live pilot exceeded its authorized spend cap.");
    }

    static string MimeFromExtension(string extension) => extension.ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => throw new InvalidDataException("Unsupported pilot image extension.")
    };

    static string? Text(JsonNode? value)
    {
        try { return value?.GetValue<string>(); }
        catch (Exception error) when (error is InvalidOperationException or FormatException) { return null; }
    }

    static long Long(JsonNode? value)
    {
        try { return value?.GetValue<long>() ?? 0; }
        catch (Exception error) when (error is InvalidOperationException or FormatException) { return 0; }
    }

    static bool Present(JsonNode? value)
    {
        if (value is null) return false;
        try
        {
            if (value is JsonValue jsonValue && jsonValue.TryGetValue<string>(out var text))
                return !string.IsNullOrWhiteSpace(text);
        }
        catch (InvalidOperationException) { }
        return true;
    }

    static TokenUsage? ParseUsage(string message)
    {
        if (!message.Contains("Anthropic sales-invoice extraction completed.", StringComparison.Ordinal))
            return null;
        var match = Regex.Match(message,
            @"input tokens (?<input>\d+), output tokens (?<output>\d+), request (?<request>[^,\s]+)",
            RegexOptions.CultureInvariant);
        if (!match.Success) return null;
        return new TokenUsage(
            int.Parse(match.Groups["input"].Value, CultureInfo.InvariantCulture),
            int.Parse(match.Groups["output"].Value, CultureInfo.InvariantCulture),
            match.Groups["request"].Value);
    }

    sealed record TokenUsage(int InputTokens, int OutputTokens, string RequestId);

    sealed class PilotLogger<T>(ConcurrentQueue<string> messages) : ILogger<T>
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => NoopScope.Instance;
        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel)) messages.Enqueue(formatter(state, exception));
        }
    }

    sealed class NoopScope : IDisposable
    {
        public static readonly NoopScope Instance = new();
        public void Dispose() { }
    }

    sealed class AnthropicSpendGuardHandler(
        HttpMessageHandler innerHandler,
        decimal spendCapUsd,
        int maxContextTokens,
        int maxOutputTokens,
        decimal highTierInputUsdPerMillion,
        decimal highTierOutputUsdPerMillion) : DelegatingHandler(innerHandler)
    {
        const decimal LowTierInputUsdPerMillion = 0.10m;
        const decimal LowTierOutputUsdPerMillion = 0.50m;

        readonly decimal _maxSingleRequestReserve =
            (maxContextTokens * highTierInputUsdPerMillion + maxOutputTokens * highTierOutputUsdPerMillion) / 1_000_000m;
        readonly object _gate = new();
        public int RequestCount { get; private set; }
        public int BlockedRequests { get; private set; }
        public decimal SpentUsd { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var model = await RequestProperty(request, "model", cancellationToken);
            var outputLimit = await RequestInteger(request, "max_tokens", cancellationToken);
            if (!string.Equals(model, "claude-haiku-5-5", StringComparison.Ordinal) ||
                outputLimit is null or > MaxOutputTokens)
                throw new InvalidOperationException("The pilot request does not match the capped Haiku configuration.");

            lock (_gate)
            {
                if (SpentUsd + _maxSingleRequestReserve > spendCapUsd)
                {
                    BlockedRequests++;
                    throw new PilotSpendCapReachedException();
                }
                RequestCount++;
            }

            var response = await base.SendAsync(request, cancellationToken);
            var content = response.Content;
            var body = await content.ReadAsByteArrayAsync(cancellationToken);
            if ((int)response.StatusCode is >= 200 and <= 299)
            {
                try
                {
                    var root = JsonNode.Parse(body);
                    var input = root?["usage"]?["input_tokens"]?.GetValue<int>() ?? 0;
                    var output = root?["usage"]?["output_tokens"]?.GetValue<int>() ?? 0;
                    var highTier = input > 100_000;
                    var inputRate = highTier ? highTierInputUsdPerMillion : LowTierInputUsdPerMillion;
                    var outputRate = highTier ? highTierOutputUsdPerMillion : LowTierOutputUsdPerMillion;
                    var cost = (input * inputRate + output * outputRate) / 1_000_000m;
                    lock (_gate) SpentUsd += cost;
                }
                catch (Exception error) when (error is System.Text.Json.JsonException or InvalidOperationException or FormatException)
                {
                    lock (_gate) SpentUsd += _maxSingleRequestReserve;
                }
            }

            var replacement = new ByteArrayContent(body);
            foreach (var header in content.Headers)
                replacement.Headers.TryAddWithoutValidation(header.Key, header.Value);
            response.Content = replacement;
            content.Dispose();
            return response;
        }

        static async Task<string?> RequestProperty(HttpRequestMessage request, string property, CancellationToken ct)
        {
            if (request.Content is null) return null;
            var body = JsonNode.Parse(await request.Content.ReadAsStringAsync(ct));
            try { return body?[property]?.GetValue<string>(); }
            catch (Exception error) when (error is InvalidOperationException or FormatException) { return null; }
        }

        static async Task<int?> RequestInteger(HttpRequestMessage request, string property, CancellationToken ct)
        {
            if (request.Content is null) return null;
            var body = JsonNode.Parse(await request.Content.ReadAsStringAsync(ct));
            try { return body?[property]?.GetValue<int>(); }
            catch (Exception error) when (error is InvalidOperationException or FormatException) { return null; }
        }
    }

    sealed class PilotSpendCapReachedException : InvalidOperationException
    {
        public PilotSpendCapReachedException()
            : base("The pilot's conservative request-level spend reserve reached the authorized cap.") { }
    }
}
