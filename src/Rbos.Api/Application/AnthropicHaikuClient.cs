using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Rbos.Api.Application;

public sealed record AnthropicSalesInvoiceResult(
    JsonNode Extraction,
    string Model,
    int InputTokens,
    int OutputTokens,
    string? RequestId,
    string StopReason,
    int InputBytes,
    int Base64DocumentBytes,
    int RequestBodyBytes);

public sealed class AnthropicApiException(
    string message,
    HttpStatusCode? statusCode,
    string? requestId,
    bool isTransient,
    string? errorType) : HttpRequestException(message, null, statusCode)
{
    public string? RequestId { get; } = requestId;
    public bool IsTransient { get; } = isTransient;
    public string? ErrorType { get; } = errorType;
}

/// <summary>
/// Direct Anthropic Messages API client for handwritten sales-bill extraction.
/// It sends the original image/PDF and a constrained JSON schema. OCR text is
/// intentionally not accepted by this client, so independent OCR cannot prime Haiku.
/// </summary>
public sealed class AnthropicHaikuClient(
    HttpClient http,
    IConfiguration configuration,
    ILogger<AnthropicHaikuClient> logger)
{
    const string MessagesEndpoint = "https://api.anthropic.com/v1/messages";
    const string DefaultApiVersion = "2023-06-01";
    const int MaxBase64ImageBytes = 10_000_000; // Anthropic first-party API: 10 MB per image, base64 encoded.
    const int MaxImagesPerRequest = 100; // Haiku context tier: 200k-token model request cap.
    const int MaxSerializedRequestBytes = 32_000_000; // Standard direct Messages API endpoint limit.

    public string Model =>
        configuration["Anthropic:SalesInvoiceModel"] ??
        configuration["Anthropic:Model"] ??
        "claude-haiku-5-5";

    private string? ConfiguredApiKey =>
        !string.IsNullOrWhiteSpace(configuration["Anthropic:ApiKey"])
            ? configuration["Anthropic:ApiKey"]
            : configuration["ANTHROPIC_API_KEY"];

    public bool Available => !string.IsNullOrWhiteSpace(ConfiguredApiKey);

    public async Task<AnthropicSalesInvoiceResult?> ExtractAsync(
        string mime,
        byte[] originalDocument,
        JsonObject responseSchema,
        string extractionPrompt,
        CancellationToken cancellationToken,
        IReadOnlyList<SalesInvoicePreparedImage>? preparedImages = null)
    {
        var apiKey = ConfiguredApiKey;
        if (string.IsNullOrWhiteSpace(apiKey)) return null;
        if (originalDocument.Length is 0 or > 8 * 1024 * 1024)
            throw new ArgumentOutOfRangeException(nameof(originalDocument), "The source document must be between 1 byte and 8 MB.");
        if (mime is not ("image/jpeg" or "image/png" or "image/webp" or "application/pdf"))
            throw new ArgumentOutOfRangeException(nameof(mime), "Unsupported Anthropic vision media type.");

        var includeOriginalDocument = preparedImages is not { Count: > 0 };
        var base64Document = includeOriginalDocument ? Convert.ToBase64String(originalDocument) : "";
        var base64DocumentBytes = Encoding.UTF8.GetByteCount(base64Document);
        if (includeOriginalDocument && mime.StartsWith("image/", StringComparison.Ordinal) &&
            base64DocumentBytes > MaxBase64ImageBytes)
        {
            logger.LogWarning(
                "Anthropic sales-invoice image rejected before request. Encoded image bytes {Base64DocumentBytes} exceed the direct API per-image limit {MaxBase64ImageBytes}.",
                base64DocumentBytes, MaxBase64ImageBytes);
            throw new ArgumentOutOfRangeException(
                nameof(originalDocument),
                "The encoded image exceeds Anthropic's direct Messages API per-image limit.");
        }

        var content = new JsonArray();
        if (preparedImages is { Count: > 0 })
        {
            if (preparedImages.Count > MaxImagesPerRequest)
                throw new ProviderRequestLimitException("Anthropic", "image_count");
            foreach (var image in preparedImages)
            {
                var encodedLength = ((long)image.Bytes.Length + 2) / 3 * 4;
                if (encodedLength > MaxBase64ImageBytes)
                    throw new ProviderRequestLimitException("Anthropic", "per_image_base64_size");
            }
            // All pages are represented by full-page lossless images plus their regions.
            // The untouched PDF remains in tenant-scoped evidence storage, not model payloads.
            foreach (var image in preparedImages)
            {
                cancellationToken.ThrowIfCancellationRequested();
                content.Add(new JsonObject
                {
                    ["type"] = "image",
                    ["source"] = new JsonObject
                    {
                        ["type"] = "base64",
                        ["media_type"] = image.MimeType,
                        ["data"] = Convert.ToBase64String(image.Bytes)
                    }
                });
            }
        }
        else
        {
            var source = new JsonObject
            {
                ["type"] = "base64",
                ["media_type"] = mime,
                ["data"] = base64Document
            };
            content.Add(mime == "application/pdf"
                ? new JsonObject { ["type"] = "document", ["source"] = source }
                : new JsonObject { ["type"] = "image", ["source"] = source });
        }
        content.Add(new JsonObject { ["type"] = "text", ["text"] = extractionPrompt });
        var body = new JsonObject
        {
            ["model"] = Model,
            ["max_tokens"] = Math.Clamp(configuration.GetValue("Anthropic:SalesInvoiceMaxOutputTokens", 8192), 1024, 16384),
            ["messages"] = new JsonArray(new JsonObject
            {
                ["role"] = "user",
                ["content"] = content
            }),
            ["output_config"] = new JsonObject
            {
                ["format"] = new JsonObject
                {
                    ["type"] = "json_schema",
                    ["schema"] = RemoveUnsupportedSchemaConstraints(responseSchema)
                }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, MessagesEndpoint);
        request.Headers.TryAddWithoutValidation("x-api-key", apiKey);
        request.Headers.TryAddWithoutValidation(
            "anthropic-version",
            configuration["Anthropic:ApiVersion"] ?? DefaultApiVersion);
        var requestBody = body.ToJsonString();
        var requestBodyBytes = Encoding.UTF8.GetByteCount(requestBody);
        if (requestBodyBytes > MaxSerializedRequestBytes)
            throw new ProviderRequestLimitException("Anthropic", "serialized_request_size");
        request.Content = new StringContent(requestBody, Encoding.UTF8, "application/json");

        logger.LogInformation(
            "Anthropic sales-invoice request prepared. Model {Model}, media type {MediaType}, input bytes {InputBytes}, base64 document bytes {Base64DocumentBytes}, JSON request bytes {RequestBodyBytes}",
            Model, mime, originalDocument.Length, base64DocumentBytes, requestBodyBytes);

        // Time response headers and body separately; these measurements contain no invoice content.
        var requestTimer = Stopwatch.StartNew();
        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning(
                "Anthropic Messages request did not receive response headers before cancellation. Elapsed {ElapsedMs}ms, request token cancelled {RequestTokenCancelled}.",
                requestTimer.ElapsedMilliseconds, cancellationToken.IsCancellationRequested);
            throw;
        }
        catch (HttpRequestException error)
        {
            logger.LogWarning(
                "Anthropic Messages request failed before response headers. Exception type {ErrorType}, HTTP status {StatusCode}, elapsed {ElapsedMs}ms.",
                error.GetType().Name, error.StatusCode is null ? null : (int)error.StatusCode.Value,
                requestTimer.ElapsedMilliseconds);
            throw;
        }
        using var responseLifetime = response;
        var headersWaitMs = requestTimer.ElapsedMilliseconds;
        var requestId = response.Headers.TryGetValues("request-id", out var requestIds)
            ? requestIds.FirstOrDefault()
            : null;
        logger.LogInformation(
            "Anthropic Messages response headers received. HTTP {StatusCode}, request {RequestId}, headers wait {HeadersWaitMs}ms.",
            (int)response.StatusCode, requestId, headersWaitMs);
        string responseText;
        var responseBodyTimer = Stopwatch.StartNew();
        try
        {
            responseText = await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning(
                "Anthropic Messages response body was not fully read before cancellation. HTTP {StatusCode}, request {RequestId}, headers wait {HeadersWaitMs}ms, body read elapsed {BodyReadElapsedMs}ms, total elapsed {TotalElapsedMs}ms, request token cancelled {RequestTokenCancelled}.",
                (int)response.StatusCode, requestId, headersWaitMs, responseBodyTimer.ElapsedMilliseconds,
                requestTimer.ElapsedMilliseconds, cancellationToken.IsCancellationRequested);
            throw;
        }
        catch (Exception error) when (error is HttpRequestException or IOException)
        {
            logger.LogWarning(
                "Anthropic Messages response body read failed. Exception type {ErrorType}, HTTP {StatusCode}, request {RequestId}, headers wait {HeadersWaitMs}ms, body read elapsed {BodyReadElapsedMs}ms, total elapsed {TotalElapsedMs}ms.",
                error.GetType().Name, (int)response.StatusCode, requestId, headersWaitMs,
                responseBodyTimer.ElapsedMilliseconds, requestTimer.ElapsedMilliseconds);
            throw;
        }
        var responseBodyReadMs = responseBodyTimer.ElapsedMilliseconds;
        var responseBytes = Encoding.UTF8.GetByteCount(responseText);
        logger.LogInformation(
            "Anthropic Messages response body read completed. HTTP {StatusCode}, request {RequestId}, response bytes {ResponseBytes}, headers wait {HeadersWaitMs}ms, body read {BodyReadMs}ms, total elapsed {TotalElapsedMs}ms.",
            (int)response.StatusCode, requestId, responseBytes, headersWaitMs, responseBodyReadMs,
            requestTimer.ElapsedMilliseconds);

        if (!response.IsSuccessStatusCode)
        {
            var (errorType, errorMessage) = ReadSafeError(responseText);
            var status = response.StatusCode;
            var transient = IsTransientStatus((int)status);
            logger.LogWarning(
                "Anthropic Messages request failed. HTTP {StatusCode}, error type {ErrorType}, request {RequestId}, response bytes {ResponseBytes}, transient {Transient}, headers wait {HeadersWaitMs}ms, body read {BodyReadMs}ms, total elapsed {TotalElapsedMs}ms",
                (int)status, errorType ?? "unknown", requestId, responseBytes, transient, headersWaitMs, responseBodyReadMs, requestTimer.ElapsedMilliseconds);
            var detail = string.IsNullOrWhiteSpace(errorMessage)
                ? $"Anthropic Messages API returned HTTP {(int)status} with an empty or unreadable error body."
                : $"Anthropic Messages API returned HTTP {(int)status}: {errorMessage}";
            throw new AnthropicApiException(detail, status, requestId, transient, errorType);
        }

        JsonObject root;
        try
        {
            root = JsonNode.Parse(responseText) as JsonObject
                ?? throw new JsonException("Anthropic Messages response was not an object.");
        }
        catch (JsonException)
        {
            logger.LogWarning("Anthropic Messages API returned an invalid JSON envelope. Request {RequestId}, response bytes {ResponseBytes}",
                requestId, Encoding.UTF8.GetByteCount(responseText));
            throw new InvalidDataException("Anthropic returned an unreadable response envelope.");
        }

        var stopReason = root["stop_reason"]?.GetValue<string>();
        if (string.Equals(stopReason, "refusal", StringComparison.OrdinalIgnoreCase))
            throw new VisionProviderRefusalException("Anthropic declined the sales-invoice extraction request.");
        if (!string.Equals(stopReason, "end_turn", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning(
                "Anthropic sales-invoice response was incomplete. Stop reason {StopReason}, request {RequestId}.",
                stopReason ?? "missing", requestId);
            throw new InvalidDataException("Anthropic did not finish the structured extraction response.");
        }

        var text = (root["content"] as JsonArray)?
            .OfType<JsonObject>()
            .Where(block => string.Equals(block["type"]?.GetValue<string>(), "text", StringComparison.Ordinal))
            .Select(block => block["text"]?.GetValue<string>())
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

        if (string.IsNullOrWhiteSpace(text))
            throw new InvalidDataException("Anthropic returned no structured sales-invoice content.");

        JsonNode extraction;
        try
        {
            extraction = JsonNode.Parse(text)
                ?? throw new JsonException("Structured extraction was null.");
        }
        catch (JsonException)
        {
            throw new InvalidDataException("Anthropic returned invalid structured sales-invoice JSON.");
        }

        var inputTokens = SafeTokenCount(root["usage"]?["input_tokens"]);
        var outputTokens = SafeTokenCount(root["usage"]?["output_tokens"]);
        logger.LogInformation(
            "Anthropic sales-invoice extraction completed. Model {Model}, stop reason {StopReason}, input tokens {InputTokens}, output tokens {OutputTokens}, request {RequestId}, headers wait {HeadersWaitMs}ms, body read {BodyReadMs}ms, total elapsed {TotalElapsedMs}ms",
            Model, stopReason, inputTokens, outputTokens, requestId, headersWaitMs, responseBodyReadMs, requestTimer.ElapsedMilliseconds);

        return new AnthropicSalesInvoiceResult(
            extraction, Model, inputTokens, outputTokens, requestId, stopReason!,
            originalDocument.Length, base64DocumentBytes, requestBodyBytes);
    }

    static JsonObject RemoveUnsupportedSchemaConstraints(JsonObject schema)
    {
        var clone = (JsonObject)schema.DeepClone();
        StripUnsupportedConstraints(clone);
        return clone;
    }

    static void StripUnsupportedConstraints(JsonNode node)
    {
        if (node is JsonObject obj)
        {
            foreach (var key in new[] { "minimum", "maximum", "exclusiveMinimum", "exclusiveMaximum",
                         "multipleOf", "minLength", "maxLength", "patternProperties", "maxItems", "uniqueItems" })
                obj.Remove(key);
            foreach (var child in obj.ToArray())
                if (child.Value is not null) StripUnsupportedConstraints(child.Value);
        }
        else if (node is JsonArray array)
        {
            foreach (var child in array)
                if (child is not null) StripUnsupportedConstraints(child);
        }
    }

    static int SafeTokenCount(JsonNode? value)
    {
        try { return Math.Clamp(value?.GetValue<int>() ?? 0, 0, 10_000_000); }
        catch (InvalidOperationException) { return 0; }
        catch (FormatException) { return 0; }
    }

    static (string? Type, string? Message) ReadSafeError(string responseText)
    {
        if (string.IsNullOrWhiteSpace(responseText)) return (null, null);
        try
        {
            var error = JsonNode.Parse(responseText)?["error"];
            var type = Clip(error?["type"]?.GetValue<string>(), 80);
            var message = Clip(error?["message"]?.GetValue<string>(), 240);
            return (type, message);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException)
        {
            return (null, null);
        }
    }

    static string? Clip(string? value, int max) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim()[..Math.Min(value.Trim().Length, max)];

    static bool IsTransientStatus(int statusCode) =>
        statusCode is 408 or 425 or 429 or 500 or 502 or 503 or 504 or 529;
}
