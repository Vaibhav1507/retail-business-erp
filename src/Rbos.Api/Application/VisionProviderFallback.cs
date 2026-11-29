using System.Diagnostics;
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Rbos.Api.Application;

/// <summary>One bounded, privacy-safe direct vision-provider attempt.</summary>
public sealed record VisionProviderAttempt(
    string Provider,
    string Model,
    int TimeoutSeconds,
    Func<CancellationToken, Task<JsonNode?>> Execute);

public sealed class VisionProviderRefusalException(string message) : Exception(message);


/// <summary>
/// Runs provider attempts in their declared order. A response is accepted only when the
/// feature-specific validator says it contains useful structured data.
/// </summary>
public static class VisionProviderFallback
{
    public static int GeminiTimeoutSeconds(IConfiguration cfg) =>
        Math.Clamp(cfg.GetValue("AiPerformance:GeminiAttemptTimeoutSeconds", 18), 5, 60);

    public static int GroqTimeoutSeconds(IConfiguration cfg) =>
        Math.Clamp(cfg.GetValue("AiPerformance:GroqAttemptTimeoutSeconds", 12), 5, 45);

    // Single source of truth for Gemini extraction models across all four extraction workflows.
    public const string DefaultGeminiModel = "gemini-4-hydrogen";
    public const string DefaultGeminiFallbackModel = "gemini-3.8-flash";
    public const string DefaultGeminiLastResortModel = "gemini-3.5-flash-lite";

    public static string GetGeminiModel(IConfiguration cfg) =>
        ReadModel(cfg["Gemini:Model"], DefaultGeminiModel);

    public static bool IsHydrogenModel(string? model) =>
        IsModel(model, DefaultGeminiModel);

    public static string? GetStructuredThinkingLevel(string? model)
    {
        if (IsModel(model, DefaultGeminiModel) || IsModel(model, DefaultGeminiFallbackModel))
            return "LOW";

        // Flash-Lite already defaults to MINIMAL, which is appropriate for this
        // latency-sensitive last-resort extraction path.
        if (IsModel(model, DefaultGeminiLastResortModel))
            return "MINIMAL";

        return null;
    }

    public static bool SupportsSamplingOverrides(string? model) =>
        !IsModel(model, DefaultGeminiModel) &&
        !IsModel(model, DefaultGeminiFallbackModel) &&
        !IsModel(model, DefaultGeminiLastResortModel);

    public static void ApplyStructuredGenerationSettings(JsonObject generationConfig, string model)
    {
        var thinkingLevel = GetStructuredThinkingLevel(model);
        if (thinkingLevel is not null)
            generationConfig["thinkingConfig"] = new JsonObject { ["thinkingLevel"] = thinkingLevel };

        // Sampling overrides are ignored by the pinned Gemini 3.x/4 model chain.
        // Preserve the legacy deterministic temperature only for other model IDs.
        if (SupportsSamplingOverrides(model))
            generationConfig["temperature"] = 0;
    }

    static bool IsModel(string? model, string expected) =>
        string.Equals(model?.Trim(), expected, StringComparison.OrdinalIgnoreCase);

    public static IReadOnlyList<string> GeminiModels(IConfiguration cfg)
    {
        var values = new[]
        {
            GetGeminiModel(cfg),
            ReadModel(cfg["Gemini:FallbackModel"], DefaultGeminiFallbackModel),
            ReadModel(cfg["Gemini:LastResortModel"], DefaultGeminiLastResortModel)
        };
        return values.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    // Keep the existing feature entry points so orchestration and task-specific prompts remain untouched.
    public static IReadOnlyList<string> InvoiceGeminiModels(IConfiguration cfg) => GeminiModels(cfg);
    public static IReadOnlyList<string> ItemTagGeminiModels(IConfiguration cfg) => GeminiModels(cfg);
    public static IReadOnlyList<string> SalesInvoiceGeminiModels(IConfiguration cfg) => GeminiModels(cfg);

    static string ReadModel(string? configured, string fallback)
    {
        static bool Obsolete(string? model) =>
            string.Equals(model?.Trim(), "gemini-flash-latest", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(model?.Trim(), "gemini-2.5-flash-lite", StringComparison.OrdinalIgnoreCase);

        return string.IsNullOrWhiteSpace(configured) || Obsolete(configured)
            ? fallback
            : configured.Trim();
    }

    public static async Task<JsonNode?> ExecuteAsync(
        string feature,
        IReadOnlyList<VisionProviderAttempt> attempts,
        Func<JsonNode?, bool> isUsable,
        ILogger logger,
        CancellationToken ct,
        TimeSpan? totalBudget = null,
        bool skipProviderOnRateLimit = false)
    {
        var budget = totalBudget ?? TimeSpan.FromSeconds(60);
        budget = TimeSpan.FromMilliseconds(Math.Clamp(budget.TotalMilliseconds, 1000, 120_000));
        var chainTimer = Stopwatch.StartNew();
        var unavailableProviders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var attempt in attempts)
        {
            ct.ThrowIfCancellationRequested();
            if (unavailableProviders.Contains(attempt.Provider))
                continue;

            var remainingBudget = budget - chainTimer.Elapsed;
            if (remainingBudget <= TimeSpan.Zero) break;
            var configuredAttemptBudget = TimeSpan.FromSeconds(Math.Clamp(attempt.TimeoutSeconds, 5, 60));
            var totalBudgetLimitsThisAttempt = remainingBudget <= configuredAttemptBudget;
            var attemptBudget = TimeSpan.FromMilliseconds(
                Math.Min(configuredAttemptBudget.TotalMilliseconds, remainingBudget.TotalMilliseconds));
            var timer = Stopwatch.StartNew();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(attemptBudget);

            try
            {
                var result = await attempt.Execute(timeout.Token);
                timer.Stop();
                if (result is not null && isUsable(result))
                {
                    logger.LogInformation(
                        "Vision extraction succeeded. Feature {Feature}, provider {Provider}, model {Model}, latency {LatencyMs}ms",
                        feature, attempt.Provider, attempt.Model, timer.ElapsedMilliseconds);
                    return result;
                }

                logger.LogWarning(
                    "Vision provider returned empty or unusable structured output. Feature {Feature}, provider {Provider}, model {Model}, latency {LatencyMs}ms",
                    feature, attempt.Provider, attempt.Model, timer.ElapsedMilliseconds);
            }
            catch (VisionProviderRefusalException)
            {
                timer.Stop();
                logger.LogWarning(
                    "Vision provider refused the extraction. Feature {Feature}, provider {Provider}, model {Model}, latency {LatencyMs}ms",
                    feature, attempt.Provider, attempt.Model, timer.ElapsedMilliseconds);
                return null;
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                timer.Stop();
                logger.LogWarning(
                    "Vision provider attempt timed out. Feature {Feature}, provider {Provider}, model {Model}, timeout {TimeoutMs}ms, latency {LatencyMs}ms",
                    feature, attempt.Provider, attempt.Model, attemptBudget.TotalMilliseconds, timer.ElapsedMilliseconds);
                // When the request budget was shorter than the provider timeout, this
                // cancellation consumed the remaining chain budget. Do not start another
                // provider with a few milliseconds left (or invoke a non-cooperative task).
                if (totalBudgetLimitsThisAttempt) break;
            }
            catch (HttpRequestException e)
            {
                timer.Stop();
                logger.LogWarning(
                    "Vision provider attempt failed. Feature {Feature}, provider {Provider}, model {Model}, HTTP {StatusCode}, latency {LatencyMs}ms",
                    feature, attempt.Provider, attempt.Model, (int?)e.StatusCode, timer.ElapsedMilliseconds);

                // Credential/permission/billing errors apply to every model under this provider.
                // Do not spend the request budget repeating the same bad key on fallback models.
                if (e.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.PaymentRequired ||
                    (skipProviderOnRateLimit && e.StatusCode == HttpStatusCode.TooManyRequests))
                    unavailableProviders.Add(attempt.Provider);
            }
            catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException)
            {
                timer.Stop();
                logger.LogWarning(
                    "Vision provider attempt returned an invalid response. Feature {Feature}, provider {Provider}, model {Model}, error type {ErrorType}, latency {LatencyMs}ms",
                    feature, attempt.Provider, attempt.Model, e.GetType().Name, timer.ElapsedMilliseconds);
            }
        }

        logger.LogWarning(
            "Vision provider chain exhausted or budget reached. Feature {Feature}, attempts configured {AttemptCount}, total latency {TotalLatencyMs}ms, budget {BudgetMs}ms",
            feature, attempts.Count, chainTimer.ElapsedMilliseconds, budget.TotalMilliseconds);
        return null;
    }
}
