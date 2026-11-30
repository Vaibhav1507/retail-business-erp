using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Rbos.Api.Application;

internal static class Program
{
    const int MaxAttempts = 2;
    const int AttemptTimeoutSeconds = 12;
    const int TotalTimeoutSeconds = 20;
    const decimal ReservationPerAttemptUsd = 0.02m;
    const decimal HardMaximumBudgetUsd = 3.00m;
    const decimal InputPrice = 0.10m;
    const decimal OutputPrice = 0.50m;
    const decimal Over100kInputPrice = 0.50m;
    const decimal Over100kOutputPrice = 2.50m;

    static async Task<int> Main(string[] args)
    {
        try { await Run(args); return 0; }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Benchmark stopped safely: {ex.GetType().Name}");
            return 1;
        }
    }

    static async Task Run(string[] args)
    {
        var imagesDir = Path.GetFullPath(Arg(args, "--images"));
        var mode = Arg(args, "--mode", "accuracy").ToLowerInvariant();
        if (mode is not ("accuracy" or "performance-only"))
            throw new ArgumentException("Mode must be accuracy or performance-only.");
        var labelsPath = mode == "accuracy" ? Path.GetFullPath(Arg(args, "--labels")) : "";
        var outputDir = Path.GetFullPath(Arg(args, "--output"));
        var runLabel = Arg(args, "--run-label", "phase2-haiku-image-variants-v1");
        var maxSpend = decimal.Parse(Arg(args, "--max-spend-usd", "3.00"), CultureInfo.InvariantCulture);

        if (!string.Equals(Environment.GetEnvironmentVariable("BENCHMARK_PAID_CALLS_AUTHORIZED"), "true", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Paid benchmark calls are disabled.");
        if (maxSpend <= 0 || maxSpend > HardMaximumBudgetUsd)
            throw new InvalidOperationException("Spend cap must be between 0.01 and 3.00 USD.");
        if (!Directory.Exists(imagesDir))
            throw new DirectoryNotFoundException("Redacted image directory is missing.");
        if (mode == "accuracy" && !File.Exists(labelsPath))
            throw new FileNotFoundException("Adjudicated label file is missing.");

        // Performance-only mode deliberately makes no accuracy claim and does not
        // load, infer, or manufacture gold labels.
        var labels = mode == "accuracy" ? LoadLabels(labelsPath) : new List<Label>();
        var config = new ConfigurationBuilder()
            .AddEnvironmentVariables()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Anthropic:SalesInvoiceModel"] = "claude-haiku-5-5",
                ["Anthropic:SalesInvoiceMaxOutputTokens"] = "8192",
                ["Anthropic:ApiVersion"] = "2023-06-01"
            }).Build();
        using var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        var client = new AnthropicHaikuClient(http, config, NullLogger<AnthropicHaikuClient>.Instance);
        if (!client.Available || client.Model != "claude-haiku-5-5")
            throw new InvalidOperationException("Anthropic API key unavailable or pinned model mismatch.");
        if (SalesInvoiceCaptureService.ExtractionPromptVersion != "sales-invoice-vision-v2" ||
            SalesInvoiceCaptureService.ExtractionSchemaVersion != "sales-invoice-schema-v1")
            throw new InvalidOperationException("Prompt/schema version changed; re-review the benchmark protocol.");

        Directory.CreateDirectory(outputDir);
        var variants = Enum.GetValues<SalesInvoiceImageVariant>();
        var budget = new SpendGuard(maxSpend);
        var rows = new List<ResultRow>();
        var runOrder = 0;
        var stoppedForBudget = false;

        foreach (var sampleId in Enumerable.Range(1, 11).Select(i => $"S{i:00}"))
        {
            var path = Path.Combine(imagesDir, sampleId + ".png");
            if (!File.Exists(path)) throw new FileNotFoundException($"Redacted image missing for {sampleId}.");
            var source = await File.ReadAllBytesAsync(path);
            var prepared = SalesInvoiceImagePreparation.Prepare("image/png", source, includeGroqOverview: false);
            var order = variants.OrderBy(v => StableOrder(sampleId, v)).ToArray();

            foreach (var variant in order)
            {
                runOrder++;
                if (variant != SalesInvoiceImageVariant.OriginalOnly && prepared.UsedFallback)
                {
                    rows.Add(ResultRow.Skipped(sampleId, variant.ToString(), runOrder, source.Length, prepared.Outcome));
                    continue;
                }

                var selected = variant == SalesInvoiceImageVariant.OriginalOnly
                    ? null
                    : SalesInvoiceImagePreparation.SelectVariant(prepared.Images, variant);
                if (variant != SalesInvoiceImageVariant.OriginalOnly && (selected is null || selected.Count == 0))
                {
                    rows.Add(ResultRow.Skipped(sampleId, variant.ToString(), runOrder, source.Length, "variant_images_missing"));
                    continue;
                }

                var imageCount = selected?.Count ?? 1;
                var payloadBytes = selected?.Sum(x => (long)x.Bytes.Length) ?? source.LongLength;
                var prepMs = variant == SalesInvoiceImageVariant.OriginalOnly ? 0 : prepared.ElapsedMilliseconds;
                var watch = System.Diagnostics.Stopwatch.StartNew();
                AnthropicSalesInvoiceResult? response = null;
                var status = "failed";
                var errorType = "";
                int? httpStatus = null;
                string? requestId = null;
                var attempts = 0;
                using var total = new CancellationTokenSource(TimeSpan.FromSeconds(TotalTimeoutSeconds));

                for (var attempt = 1; attempt <= MaxAttempts; attempt++)
                {
                    attempts = attempt;
                    if (!budget.TryReserve())
                    {
                        status = "budget_exhausted";
                        stoppedForBudget = true;
                        break;
                    }
                    using var attemptCts = CancellationTokenSource.CreateLinkedTokenSource(total.Token);
                    attemptCts.CancelAfter(TimeSpan.FromSeconds(AttemptTimeoutSeconds));
                    try
                    {
                        response = await client.ExtractAsync(
                            "image/png", source,
                            SalesInvoiceCaptureService.BuildAnthropicResponseJsonSchema(),
                            SalesInvoiceCaptureService.ExtractionPrompt,
                            attemptCts.Token, selected);
                        status = response is null ? "no_result" : "success";
                        break;
                    }
                    catch (AnthropicApiException ex)
                    {
                        errorType = ex.ErrorType ?? nameof(AnthropicApiException);
                        httpStatus = ex.StatusCode is null ? null : (int)ex.StatusCode.Value;
                        requestId = ex.RequestId;
                        if (!ex.IsTransient || attempt == MaxAttempts) break;
                    }
                    catch (HttpRequestException ex)
                    {
                        errorType = ex.GetType().Name;
                        httpStatus = ex.StatusCode is null ? null : (int)ex.StatusCode.Value;
                        if (!IsTransient(ex.StatusCode) || attempt == MaxAttempts) break;
                    }
                    catch (OperationCanceledException)
                    {
                        errorType = "timeout";
                        status = "timeout";
                        if (total.IsCancellationRequested || attempt == MaxAttempts) break;
                    }
                    catch (Exception ex) when (ex is InvalidDataException or JsonException or InvalidOperationException or FormatException)
                    {
                        errorType = ex.GetType().Name;
                        status = "invalid_response";
                        break;
                    }
                }
                watch.Stop();

                requestId = response?.RequestId ?? requestId;
                var score = response is null || mode == "performance-only"
                    ? Score.Empty
                    : ScoreExtraction(sampleId, response.Extraction, labels);
                var inputTokens = response?.InputTokens ?? 0;
                var outputTokens = response?.OutputTokens ?? 0;
                var over100k = inputTokens > 100_000;
                var cost = inputTokens * (over100k ? Over100kInputPrice : InputPrice) / 1_000_000m
                    + outputTokens * (over100k ? Over100kOutputPrice : OutputPrice) / 1_000_000m;
                budget.AddReported(cost);
                rows.Add(new ResultRow(sampleId, variant.ToString(), runOrder, status, attempts,
                    prepMs, watch.ElapsedMilliseconds, prepMs + watch.ElapsedMilliseconds,
                    imageCount, payloadBytes, source.LongLength, response?.RequestBodyBytes ?? 0,
                    inputTokens, outputTokens, cost, score.Verified, score.Exact, score.DescriptionCer,
                    score.GoldRows, score.PredictedRows, score.RowCountExact, score.Unsupported,
                    score.CriticalErrors, score.CriticalFlagged, response?.StopReason ?? "",
                    errorType, httpStatus, requestId));

                if (stoppedForBudget) break;
            }
            if (stoppedForBudget) break;
        }

        await File.WriteAllTextAsync(Path.Combine(outputDir, "phase2-metrics.csv"), ToCsv(rows, mode), Encoding.UTF8);
        await File.WriteAllTextAsync(Path.Combine(outputDir, "summary.md"),
            BuildSummary(mode, runLabel, client.Model, rows, budget, stoppedForBudget), Encoding.UTF8);
        Console.WriteLine($"Completed {rows.Count}/66 sample-variant rows. Metrics only; no extracted values persisted.");
        Console.WriteLine($"Reserved request exposure: {budget.Reserved:0.0000} USD; returned-usage estimate: {budget.Reported:0.000000} USD.");
    }

    static int StableOrder(string sample, SalesInvoiceImageVariant variant)
    {
        var sampleNumber = int.Parse(sample.AsSpan(1), CultureInfo.InvariantCulture);
        return (sampleNumber * 5 + (int)variant) % 6;
    }

    static string Arg(string[] args, string name, string? fallback = null)
    {
        var i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] :
            fallback ?? throw new ArgumentException($"Missing argument {name}");
    }

    static bool IsTransient(HttpStatusCode? status) =>
        status is null || (int)status >= 500 || (int)status is 408 or 425 or 429;

    static List<string[]> ParseCsv(string text)
    {
        var rows = new List<string[]>();
        var row = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else cell.Append(c);
            }
            else if (c == '"') quoted = true;
            else if (c == ',') { row.Add(cell.ToString()); cell.Clear(); }
            else if (c is '\r' or '\n')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                row.Add(cell.ToString()); cell.Clear();
                if (row.Any(x => x.Length > 0)) rows.Add(row.ToArray());
                row.Clear();
            }
            else cell.Append(c);
        }
        if (quoted) throw new InvalidDataException("Unterminated CSV quote.");
        if (cell.Length > 0 || row.Count > 0) { row.Add(cell.ToString()); if (row.Any(x => x.Length > 0)) rows.Add(row.ToArray()); }
        return rows;
    }

    static List<Label> LoadLabels(string path)
    {
        var rows = ParseCsv(File.ReadAllText(path, Encoding.UTF8));
        if (rows.Count < 2) throw new InvalidDataException("Label CSV is empty.");
        var columns = rows[0].Select((x,i)=>(x,i)).ToDictionary(x=>x.x.Trim(),x=>x.i,StringComparer.OrdinalIgnoreCase);
        string Get(string[] row, string key) => columns.TryGetValue(key,out var i) && i < row.Length ? row[i].Trim() : "";
        foreach (var key in new[] { "sample_id","field_path","verbatim_value","normalized_value","label_status","reviewer","verified_at_utc","second_reviewer","second_review_status" })
            if (!columns.ContainsKey(key)) throw new InvalidDataException($"Missing label column {key}.");
        var labels = new List<Label>();
        foreach (var row in rows.Skip(1))
        {
            var status = Get(row,"label_status").ToLowerInvariant();
            if (status is not ("verified" or "pending" or "uncertain" or "unreadable" or "not_present" or "not_applicable"))
                throw new InvalidDataException($"Unsupported label status {status}.");
            var label = new Label(Get(row,"sample_id").ToUpperInvariant(),Get(row,"field_path"),
                Get(row,"verbatim_value"),Get(row,"normalized_value"),status,Get(row,"reviewer"),
                Get(row,"verified_at_utc"),Get(row,"second_reviewer"),Get(row,"second_review_status").ToLowerInvariant());
            if (label.Sample.Length == 0 || label.Path.Length == 0) continue;
            if (status == "verified" && (label.Reviewer.Length == 0 || label.VerifiedAt.Length == 0 ||
                label.SecondReviewer.Length == 0 || label.SecondStatus != "verified" ||
                string.Equals(label.Reviewer.Trim(), label.SecondReviewer.Trim(), StringComparison.OrdinalIgnoreCase) ||
                !IsExplicitUtcTimestamp(label.VerifiedAt)))
                throw new InvalidDataException($"Two distinct reviewers and a UTC adjudication timestamp are required for {label.Sample}/{label.Path}.");
            labels.Add(label);
        }
        var scored = labels.Where(x=>x.Status=="verified" && !Excluded(x.Path)).ToArray();
        if (scored.Length == 0) throw new InvalidDataException("No two-reviewer verified labels. No provider calls were made.");
        var covered = scored.Select(x=>x.Sample).ToHashSet(StringComparer.Ordinal);
        var missing = Enumerable.Range(1,11).Select(i=>$"S{i:00}").Where(x=>!covered.Contains(x)).ToArray();
        if (missing.Length > 0) throw new InvalidDataException("Every sample needs at least one verified non-PII label. Missing: "+string.Join(",",missing));
        return labels;
    }

    static bool IsExplicitUtcTimestamp(string value) =>
        DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var timestamp) &&
        timestamp.Offset == TimeSpan.Zero &&
        (value.EndsWith("Z", StringComparison.OrdinalIgnoreCase) || value.EndsWith("+00:00", StringComparison.Ordinal));

    static bool Excluded(string path) =>
        path.Contains("customerName",StringComparison.OrdinalIgnoreCase) ||
        path.Contains("customerPhone",StringComparison.OrdinalIgnoreCase) ||
        path.Contains("gstin",StringComparison.OrdinalIgnoreCase) ||
        path.StartsWith("annotation.",StringComparison.OrdinalIgnoreCase);

    static string? Value(JsonNode? extraction, string path)
    {
        if (path=="header.invoice_number") return Scalar(extraction?["invoiceNumber"]);
        if (path=="header.date") return Scalar(extraction?["date"]);
        if (path=="header.grand_total") return Scalar(extraction?["total"]);
        if (path=="header.subtotal") return Scalar(extraction?["subtotal"]);
        if (path=="header.tax_amount") return Scalar(extraction?["taxAmount"]);
        if (path=="document.line_count") return ((extraction?["lines"] as JsonArray)?.Count ?? 0).ToString(CultureInfo.InvariantCulture);
        var m=Regex.Match(path,@"^lines\[(\d+)\]\.([a-z_]+)$");
        if(!m.Success) return null;
        var index=int.Parse(m.Groups[1].Value,CultureInfo.InvariantCulture);
        var key=m.Groups[2].Value switch { "unit_rate"=>"unitPrice", _=>m.Groups[2].Value };
        var lines=extraction?["lines"] as JsonArray;
        return lines is null || index<0 || index>=lines.Count ? null : Scalar(lines[index]?[key]);
    }

    static string? Scalar(JsonNode? node)
    {
        if(node is null) return null;
        var value=node.ToString();
        return value.Length==0 ? null : value;
    }

    static string Clean(string? s) => Regex.Replace((s??"").Trim(),@"\s+"," ");
    static bool Equal(string path,string? actual,string expected)
    {
        if(actual is null) return false;
        if(path.EndsWith(".date",StringComparison.Ordinal))
        {
            var f=new[]{"yyyy-MM-dd","d/M/yyyy","dd/MM/yyyy","d-M-yyyy","dd-MM-yyyy"};
            var a=DateOnly.TryParseExact(actual.Trim(),f,CultureInfo.InvariantCulture,DateTimeStyles.None,out var ad);
            var e=DateOnly.TryParseExact(expected.Trim(),f,CultureInfo.InvariantCulture,DateTimeStyles.None,out var ed);
            return a && e ? ad==ed : Clean(actual)==Clean(expected);
        }
        if(path.Contains("quantity",StringComparison.Ordinal)||path.Contains("unit_rate",StringComparison.Ordinal)||
           path.EndsWith(".amount",StringComparison.Ordinal)||path.EndsWith("grand_total",StringComparison.Ordinal)||
           path.EndsWith("subtotal",StringComparison.Ordinal)||path.EndsWith("tax_amount",StringComparison.Ordinal)||
           path.EndsWith("line_count",StringComparison.Ordinal))
        {
            if(decimal.TryParse(actual,NumberStyles.Number,CultureInfo.InvariantCulture,out var a) &&
               decimal.TryParse(expected,NumberStyles.Number,CultureInfo.InvariantCulture,out var e)) return a==e;
        }
        return string.Equals(Clean(actual),Clean(expected),StringComparison.Ordinal);
    }

    static int Distance(string a,string b)
    {
        a=Clean(a); b=Clean(b);
        var prev=Enumerable.Range(0,b.Length+1).ToArray();
        var cur=new int[b.Length+1];
        for(var i=1;i<=a.Length;i++)
        {
            cur[0]=i;
            for(var j=1;j<=b.Length;j++)
                cur[j]=Math.Min(Math.Min(cur[j-1]+1,prev[j]+1),prev[j-1]+(a[i-1]==b[j-1]?0:1));
            (prev,cur)=(cur,prev);
        }
        return prev[b.Length];
    }

    static string ReviewField(string path)
    {
        if (path == "header.invoice_number") return "invoiceNumber";
        if (path == "header.date") return "date";
        if (path == "header.grand_total") return "total";
        if (path == "header.subtotal") return "subtotal";
        if (path == "header.tax_amount") return "taxAmount";
        var match = Regex.Match(path, @"^lines\[\d+\]\.([a-z_]+)$");
        if (!match.Success) return "";
        return match.Groups[1].Value == "unit_rate" ? "unitPrice" : match.Groups[1].Value;
    }

    static Score ScoreExtraction(string sample,JsonNode extraction,List<Label> labels)
    {
        var selected=labels.Where(x=>x.Sample==sample && !Excluded(x.Path)).ToArray();
        var verified=0; var exact=0; var dist=0; var chars=0; var unsupported=0; var critical=0; var flagged=0;
        var predicted=(extraction["lines"] as JsonArray)?.Count??0;
        int? gold=null; bool? rowExact=null;
        var normalized=SalesInvoiceCaptureService.NormalizeForReview(extraction);
        var issues=SalesInvoiceCaptureService.BuildReviewIssues(normalized);
        foreach(var label in selected)
        {
            var actual=Value(extraction,label.Path);
            if(label.Status=="verified")
            {
                var expected=label.Path.EndsWith(".description",StringComparison.Ordinal)?label.Verbatim:
                    string.IsNullOrWhiteSpace(label.Normalized)?label.Verbatim:label.Normalized;
                verified++;
                var match=Equal(label.Path,actual,expected);
                if(match) exact++;
                if(label.Path.EndsWith(".description",StringComparison.Ordinal))
                { dist+=Distance(expected,actual??""); chars+=Math.Max(1,Clean(expected).Length); }
                if(label.Path=="document.line_count" && int.TryParse(expected,out var count))
                { gold=count; rowExact=predicted==count; }
                var isCritical=label.Path is "header.invoice_number" or "header.date" or "header.grand_total" or "document.line_count" ||
                    label.Path.Contains(".quantity",StringComparison.Ordinal)||label.Path.Contains(".unit_rate",StringComparison.Ordinal)||label.Path.EndsWith(".amount",StringComparison.Ordinal);
                if(isCritical && !match)
                {
                    critical++;
                    var field=ReviewField(label.Path);
                    var lm=Regex.Match(label.Path,@"^lines\[(\d+)\]\.");
                    int? line=lm.Success?int.Parse(lm.Groups[1].Value,CultureInfo.InvariantCulture):null;
                    if(field.Length>0 && issues.Any(x=>x.Field==field && (line is null || x.LineIndex==line))) flagged++;
                }
            }
            else if(label.Status is "not_present" or "unreadable" or "not_applicable")
                if(!string.IsNullOrWhiteSpace(actual)) unsupported++;
        }
        return new Score(verified,exact,chars==0?null:(double)dist/chars,gold,predicted,rowExact,unsupported,critical,flagged);
    }

    static string Escape(string? value)
    {
        value??="";
        return value.Contains(',')||value.Contains('"')||value.Contains('\r')||value.Contains('\n')
            ? "\""+value.Replace("\"","\"\"")+"\"" : value;
    }

    static string ToCsv(List<ResultRow> rows, string mode)
    {
        var b=new StringBuilder();
        b.AppendLine("sample_id,variant,run_order,status,attempts,preparation_ms,provider_ms,total_ms,image_count,payload_bytes,source_bytes,request_body_bytes,input_tokens,output_tokens,reported_cost_estimate_usd,verified_fields_scored,verified_fields_exact,description_cer,gold_rows,predicted_rows,row_count_exact,unsupported_value_count,critical_error_count,critical_error_flagged_count,stop_reason,error_type,http_status,request_id");
        foreach(var r in rows)
        {
            var values=new List<object?> {r.Sample,r.Variant,r.Order,r.Status,r.Attempts,r.PrepMs,r.ProviderMs,r.TotalMs,r.ImageCount,r.PayloadBytes,r.SourceBytes,r.RequestBytes,r.InputTokens,r.OutputTokens,r.Cost};
            if (mode == "accuracy")
                values.AddRange(new object?[]{r.Verified,r.Exact,r.Cer?.ToString("0.0000",CultureInfo.InvariantCulture),r.GoldRows,r.PredictedRows,r.RowExact,r.Unsupported,r.Critical,r.Flagged});
            else
                values.AddRange(Enumerable.Repeat<object?>(null, 9));
            values.AddRange(new object?[]{r.StopReason,r.ErrorType,r.HttpStatus,r.RequestId});
            b.AppendLine(string.Join(",",values.Select(x=>Escape(Convert.ToString(x,CultureInfo.InvariantCulture)))));
        }
        return b.ToString();
    }

    static double? Percentile(IEnumerable<long> source,double p)
    {
        var values=source.OrderBy(x=>x).ToArray();
        if(values.Length==0) return null;
        return values[Math.Clamp((int)Math.Ceiling(p*values.Length)-1,0,values.Length-1)];
    }

    static string BuildSummary(string mode,string label,string model,List<ResultRow> rows,SpendGuard budget,bool stopped)
    {
        var b=new StringBuilder();
        b.AppendLine("# RBOS Phase 2 — Haiku image-input benchmark");
        b.AppendLine();
        b.AppendLine($"- Mode: {mode}");
        b.AppendLine($"- Run: {label}");
        b.AppendLine($"- Model: {model}");
        b.AppendLine($"- Prompt/schema: {SalesInvoiceCaptureService.ExtractionPromptVersion} / {SalesInvoiceCaptureService.ExtractionSchemaVersion}");
        b.AppendLine("- Cohort: S01–S11 (11-image pilot; not a representative holdout)");
        b.AppendLine("- Customer identity/contact/GSTIN/signatures were redacted before provider transmission.");
        b.AppendLine("- Raw provider outputs and source images are not persisted in results or artifacts.");
        b.AppendLine($"- Spend guard: {budget.Max:0.00} USD cap; {budget.Reserved:0.0000} USD reserved exposure; {budget.Reported:0.000000} USD estimated from returned token usage.");
        b.AppendLine("- Timed-out requests may have incurred usage not returned by the API; returned-usage estimate is not a billing statement.");
        b.AppendLine();
        if (mode == "performance-only")
        {
            b.AppendLine("**Performance-only run:** no gold labels were loaded and no accuracy, exact-match, description CER, row-count accuracy, unsupported-value, or critical-error conclusions are produced.");
            b.AppendLine();
            b.AppendLine("| Variant | Success | Other | Median total ms | P95 total ms | Avg payload bytes | Avg request bytes | Input tokens | Output tokens | Usage estimate USD |");
            b.AppendLine("|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
        }
        else
        {
            b.AppendLine("| Variant | Success | Other | Median total ms | P95 total ms | Avg payload bytes | Avg request bytes | Input tokens | Output tokens | Usage estimate USD | Verified exact | Description CER | Row count exact | Unsupported | Critical mismatches (flagged) |");
            b.AppendLine("|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
        }
        foreach(var variant in Enum.GetValues<SalesInvoiceImageVariant>())
        {
            var group=rows.Where(x=>x.Variant==variant.ToString()).ToArray();
            var ok=group.Where(x=>x.Status=="success").ToArray();
            var times=group.Where(x=>x.TotalMs>0).Select(x=>x.TotalMs).ToArray();
            var verified=group.Sum(x=>x.Verified); var exact=group.Sum(x=>x.Exact);
            var rowScored=group.Where(x=>x.RowExact.HasValue).ToArray();
            var rowExact=rowScored.Count(x=>x.RowExact==true);
            var critical=group.Sum(x=>x.Critical); var flagged=group.Sum(x=>x.Flagged);
            var payload=ok.Select(x=>(double)x.PayloadBytes).ToArray();
            var request=ok.Where(x=>x.RequestBytes>0).Select(x=>(double)x.RequestBytes).ToArray();
            var cer=group.Where(x=>x.Cer.HasValue).Select(x=>x.Cer!.Value).ToArray();
            var performanceCells = $"| {variant} | {ok.Length}/{group.Length} | {group.Length-ok.Length} | {Percentile(times,.50)?.ToString("0",CultureInfo.InvariantCulture)??"n/a"} | {Percentile(times,.95)?.ToString("0",CultureInfo.InvariantCulture)??"n/a"} | {(payload.Length==0?"n/a":payload.Average().ToString("0",CultureInfo.InvariantCulture))} | {(request.Length==0?"n/a":request.Average().ToString("0",CultureInfo.InvariantCulture))} | {group.Sum(x=>x.InputTokens)} | {group.Sum(x=>x.OutputTokens)} | {group.Sum(x=>x.Cost):0.000000}";
            if (mode == "performance-only") b.AppendLine(performanceCells + " |");
            else b.AppendLine(performanceCells + $" | {(verified==0?"n/a":$"{exact}/{verified} ({(double)exact/verified:P1})")} | {(cer.Length==0?"n/a":cer.Average().ToString("0.0000",CultureInfo.InvariantCulture))} | {(rowScored.Length==0?"n/a":$"{rowExact}/{rowScored.Length}")} | {group.Sum(x=>x.Unsupported)} | {critical} ({flagged} flagged) |");
        }
        b.AppendLine();
        b.AppendLine("## Interpretation guardrails");
        if (mode == "performance-only")
            b.AppendLine("- This run measures operational performance only. It cannot establish extraction accuracy or whether any variant is more correct.");
        else
            b.AppendLine("- Only labels marked verified after two independent reviews are scored. Pending, uncertain, unreadable and not-present labels are not positive ground truth.");
        b.AppendLine("- Compare crop variants primarily against full-page-only. Original-only is the redacted-source baseline.");
        b.AppendLine("- Provider agreement and model confidence are not ground-truth accuracy.");
        b.AppendLine("- The 11-image pilot is too small for broad statistical claims; report paired per-sample outcomes.");
        b.AppendLine($"- Completed rows: {rows.Count}/66. Stopped for spend guard: {stopped}.");
        return b.ToString();
    }

    sealed record Label(string Sample,string Path,string Verbatim,string Normalized,string Status,string Reviewer,string VerifiedAt,string SecondReviewer,string SecondStatus);
    sealed record Score(int Verified,int Exact,double? DescriptionCer,int? GoldRows,int PredictedRows,bool? RowCountExact,int Unsupported,int CriticalErrors,int CriticalFlagged)
    { public static Score Empty=>new(0,0,null,null,0,null,0,0,0); }
    sealed record ResultRow(string Sample,string Variant,int Order,string Status,int Attempts,long PrepMs,long ProviderMs,long TotalMs,int ImageCount,long PayloadBytes,long SourceBytes,int RequestBytes,int InputTokens,int OutputTokens,decimal Cost,int Verified,int Exact,double? Cer,int? GoldRows,int PredictedRows,bool? RowExact,int Unsupported,int Critical,int Flagged,string StopReason,string ErrorType,int? HttpStatus,string? RequestId)
    {
        public static ResultRow Skipped(string sample,string variant,int order,long bytes,string reason)=>
            new(sample,variant,order,"preparation_fallback",0,0,0,0,0,0,bytes,0,0,0,0m,0,0,null,null,0,null,0,0,0,"",reason,null,null);
    }
    sealed class SpendGuard(decimal max)
    {
        public decimal Max {get;}=max;
        public decimal Reserved {get;private set;}
        public decimal Reported {get;private set;}
        public bool TryReserve()
        {
            if(Reserved+Program.ReservationPerAttemptUsd>Max) return false;
            Reserved+=Program.ReservationPerAttemptUsd; return true;
        }
        public void AddReported(decimal value)=>Reported+=value;
    }
}
