# Phase 2 — handwritten sales-bill image-input benchmark

**Status:** runner and redaction workflow prepared; paid execution is gated on independent label adjudication and explicit workflow authorization.

## 1. Question and scope

Measure whether the Phase 2 image-preparation pipeline improves handwritten sales-bill extraction when the model and extraction contract remain fixed. This is an image-input experiment, not a provider/model comparison.

The benchmark uses the 11-image S01–S11 development cohort. It is not a statistically representative holdout and must not support broad accuracy claims.

## 2. Fixed inference contract

- Provider: Anthropic only.
- Model: `claude-haiku-5-5`.
- Prompt: `sales-invoice-vision-v2`, reused directly from `SalesInvoiceCaptureService.ExtractionPrompt`.
- Schema: `sales-invoice-schema-v1`, reused from `SalesInvoiceCaptureService.BuildAnthropicResponseJsonSchema()`.
- Maximum output tokens: 8,192.
- No temperature, effort or thinking parameter is added; the request shape remains the current production client request.
- Attempt policy: maximum 2 attempts, 12 seconds per attempt, 20-second total budget.
- No Gemini or Groq calls. No OCR, prompt, schema, model, validation or UI changes.

The runner references the production `Rbos.Api` assembly and uses the actual `SalesInvoiceImagePreparation.Prepare`, `SelectVariant` and `AnthropicHaikuClient` implementations.

## 3. Six paired image-input variants

Each sample is evaluated under all six variants, with a deterministic rotated order across samples:

1. **OriginalOnly** — redacted source PNG, no derivatives.
2. **FullPageOnly** — lossless prepared full-page image.
3. **FullPageAndHeader** — full page plus overlapping header crop.
4. **FullPageAndProductTable** — full page plus product-table crop.
5. **FullPageAndFooterTotals** — full page plus footer/totals crop.
6. **FullPageAndAllRegions** — full page plus all three crops.

All prepared variants retain the full page. The primary crop comparison is each full-page-plus-crop condition against **FullPageOnly**. OriginalOnly is a redacted-source baseline; it is also subject to lossless PNG re-encoding for privacy redaction, so OriginalOnly versus FullPageOnly includes the full-page preparation/encoding step.

## 4. Privacy and source handling

- The encrypted S01–S11 archive remains the repository source of truth. Decryption happens only in an ephemeral GitHub runner using the existing `HANDWRITTEN_BILLS_AES256_KEY` secret.
- The redaction script creates transient PNG copies. It masks customer names, addresses, customer phone fields, GSTIN/Aadhaar fields, printed customer-care phone numbers and signatures.
- Invoice number/date, product rows, financial columns, printed TOTAL and the distinct S10 signatory-area amount annotation are retained.
- Original source bytes are never modified. Only redacted PNGs are passed to Haiku.
- No decrypted images, redacted images or raw model outputs are uploaded as artifacts or committed. The workflow publishes metrics only and deletes all temporary files.
- Customer name, customer phone, GSTIN and annotation labels are excluded from scoring.

## 5. Gold-label gate

The first-pass review file currently contains 203 entries: 80 pending, 81 uncertain and 42 not-present; there are zero independently verified entries.

The runner refuses to make any provider call unless:
- every sample S01–S11 has at least one verified non-PII label;
- each verified field has reviewer, second reviewer, second-review status `verified`, and a UTC verification timestamp.

Pending, uncertain, unreadable and not-present values are not treated as correct labels. The workbook and redacted source-review PDF generated in the current ChatGPT workspace are intended to support the two-reviewer adjudication. After adjudication, update the CSV in this branch before dispatching the workflow.

## 6. Metrics

Metrics-only output records:
- per-sample/per-variant success, retries, timeout/error status and latency;
- preparation time, image count, prepared payload bytes and provider JSON request bytes;
- input/output tokens and estimated cost using the applicable Haiku 5.5 token tier;
- exact-match accuracy on verified fields, description character error rate, and physical row-count accuracy;
- unsupported values for labels adjudicated not-present/unreadable;
- critical mismatches and whether the existing review-issue builder flags them.

No extracted field values are written to CSV, logs, Actions summary or artifacts. Review-flag coverage is diagnostic, not proof that all silent errors are caught.

## 7. Cost and authorization

Anthropic's published Haiku 5.5 API list price is USD 0.10 per million input tokens and USD 0.50 per million output tokens for prompts up to 100K tokens; the over-100K tier is USD 0.50 / USD 2.50 per million respectively. See [Anthropic Haiku pricing](https://www.anthropic.com/claude/haiku).

The runner reserves USD 0.02 per attempt. With 66 sample/variant pairs and at most 2 attempts each, maximum reserved request exposure is USD 2.64. The workflow hard-caps the configured reservation budget at USD 3.00. Returned token usage is used to estimate cost; a timed-out request may have usage that the API did not return, so this is not a billing statement.

The workflow is manual, defaults paid authorization to false, and only runs from `feature/phase2-sales-invoice-image-preparation`. No paid request is made until the owner explicitly checks the authorization input.

## 8. Interpretation and exit criteria

- Report paired per-sample differences, not only cohort averages.
- A crop condition is useful only if it improves verified field/row outcomes without increasing unsupported values or critical silent errors beyond the agreed tolerance.
- Include latency and request-payload overhead; do not accept an accuracy lift that creates unacceptable latency or payload growth.
- Keep all uncertain labels out of exact-match denominators.
- If labels remain too sparse to score descriptions, report that limitation rather than substituting model agreement or catalogue plausibility.
- The 11-image cohort is a development pilot. A broader independent holdout is required before claiming general accuracy improvement.
