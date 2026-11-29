# Phase 1 Haiku 11-image pilot results — 2026-11-29

**Status:** Executed successfully; extraction reliability issues identified.  
**Repository baseline:** `main` at `4c5330fabd0db99c21ef16aaf7a6105fe909dc83`  
**Pilot branch:** `experiment/phase1-haiku-11-image-run-20261129`  
**Pilot commit:** `eb30232e152d0b35efb56d66b52f1a6db7cfd0a7`  
**GitHub Actions run:** [46231168653 — Phase 1 Haiku 11-image invoice pilot](https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46231168653)

## Protocol and controls

- Used the existing encrypted S01-S11 pilot bundle. Decryption verified all 11 source files, SHA-256 hashes, dimensions and byte lengths before calling a model. The files were stored under the runner's temporary directory and removed by the successful cleanup step.
- All 11 samples were processed serially by the existing `SalesInvoiceCaptureService` and direct Anthropic Messages client.
- Model: `claude-haiku-5-5`; prompt: `sales-invoice-vision-v2`; schema: `sales-invoice-schema-v1`.
- Existing retry/time budgets were retained (up to two Haiku attempts, 12 seconds per attempt, 25-second total provider budget).
- Gemini and Groq sales shadow flags were explicitly disabled in the in-memory pilot configuration. Haiku was the only reader.
- No prompt, schema, image preparation, inference-effort, production configuration, UI, sale-posting or accounting changes were made.
- The runner emitted only sample IDs, metadata, token counts, field-presence counts, line counts, warning/review counts, timings, statuses and cost estimates. It did not emit image pixels, extracted values, prompts, raw response bodies, customer PII or base64. No artifacts or raw-response replay records were created.
- A per-request conservative spend guard was active. It stopped a request if the reserved worst-case amount would exceed the authorised US$5 cap.

## Aggregate result

| Measure | Result |
|---|---:|
| Samples attempted / processed | 11 / 11 |
| Haiku extraction completed | 9 / 11 |
| Haiku timeout after both attempts | 2 / 11 |
| Anthropic request attempts dispatched by the client | 13 (9 completed responses; 4 timed out) |
| Attempts / retries | 13 / 2 |
| Input tokens | 52,749 |
| Output tokens | 14,762 |
| Average elapsed time (all samples) | 10,886 ms |
| Warning count | 21 |
| Review issue count | 52 |
| Estimated API cost | **US$0.0126559** |
| Authorised cost cap | US$5.00 |
| Requests blocked by spend guard | 0 |
| Dataset cleanup step | Passed |

The cost estimate uses returned Anthropic token usage for completed responses: 52,749 input tokens × US$0.10/MTok plus 14,762 output tokens × US$0.50/MTok = US$0.0126559. These are Anthropic's published Haiku 5.5 rates for prompts up to 100,000 tokens ([official pricing](https://platform.claude.com/docs/en/about-claude/pricing); [model overview](https://platform.claude.com/docs/en/models/haiku-5-5/overview)). The four timed-out request attempts returned no usage data, so their actual charge cannot be established from this run's response data. They are not counted as zero-cost proof.

All nine successful extractions returned an editable `NeedsAttention` draft. That is not a test failure; review is expected. Two samples returned no extraction because both bounded attempts timed out.

## Per-sample, privacy-safe results

Field columns indicate whether the output contained a value, not whether that value was correct. A missing subtotal or tax value may be genuinely absent from the source. All gold labels remain pending.

| Sample | Haiku outcome | API calls | Latency ms | Rows | Invoice no. | Date | Customer | Mobile | Total | Qty rows | Rate rows | Amount rows | Warnings | Review issues |
|---|---|---:|---:|---:|---|---|---|---|---|---:|---:|---:|---:|---:|
| S01 | success / review | 1 | 8,053 | 1 | yes | yes | yes | yes | yes | 1 | 0 | 1 | 1 | 1 |
| S02 | success / review | 1 | 7,403 | 1 | yes | yes | yes | yes | yes | 0 | 0 | 1 | 2 | 3 |
| S03 | success / review | 1 | 6,287 | 1 | yes | no | yes | no | no | 0 | 0 | 1 | 3 | 12 |
| S04 | success / review | 1 | 7,969 | 1 | yes | no | yes | yes | no | 1 | 0 | 0 | 3 | 6 |
| S05 | success / review | 1 | 11,440 | 1 | yes | no | no | yes | yes | 1 | 0 | 1 | 1 | 5 |
| S06 | success / review | 1 | 5,719 | 1 | yes | no | yes | yes | yes | 1 | 0 | 1 | 1 | 3 |
| S07 | success / review | 1 | 10,835 | 2 | yes | no | yes | yes | yes | 2 | 0 | 2 | 1 | 4 |
| S08 | success / review | 1 | 7,590 | 1 | yes | yes | yes | yes | yes | 0 | 0 | 1 | 2 | 2 |
| S09 | success / review | 1 | 6,450 | 1 | yes | yes | yes | no | yes | 1 | 0 | 1 | 1 | 2 |
| S10 | timeout / no draft | 2 | 24,008 | 0 | no | no | no | no | no | 0 | 0 | 0 | 3 | 7 |
| S11 | timeout / no draft | 2 | 24,001 | 0 | no | no | no | no | no | 0 | 0 | 0 | 3 | 7 |

**Interpretation:** S01-S09 completed on the first attempt. S10 and S11, the two larger-dimension files (1152×1536; 95,676 and 89,012 source bytes), timed out on both attempts. The other nine files were 864×1536. This is a correlation in an 11-sample pilot, not proof that dimensions or file size caused the timeouts. Each timeout was a client-side attempt cancellation; no complete Anthropic usage payload or response request ID was recorded for those attempts. Do not infer a specific HTTP status or provider-side root cause.

Across successful drafts, no row contained a populated `unitPrice` field. That must not automatically be classified as an error: the existing prompt explicitly leaves a genuinely blank source Rate cell empty. The independent human transcription must determine whether each source has a Rate value before scoring it.

## Accuracy and limitations

- **No accuracy percentage is reported.** The gold-label register and field-level labels remain `pending`; the existing provisional descriptions, row counts, dates and totals are not ground truth.
- This is the requested 11-image pilot cohort, not a statistically representative sample or a holdout. It can expose operational failures and obvious completeness concerns, but cannot support a production accuracy claim.
- The nine successful responses show structural extraction completion, not correctness. Presence counts are not exact-match scores.
- The run's xUnit integration test passed because the complete 11-image cohort was exercised within the spend cap and cleanup completed; this is not an accuracy pass.

## Findings and next work

1. **P1 reliability issue — S10/S11 timeout:** inspect request timing, network wait and Anthropic response behavior for these two samples. Add safe per-attempt timing/status telemetry where a completed response exists, and preserve cancellation distinctions. Do not change retry policy or model settings until the timeout cause is better understood.
2. **Human-label adjudication:** independently transcribe the 11 images, especially S03's total/date, S10's physical row count and distinction between the printed total and nearby annotation, and S11's row count/quantities. Keep genuinely unclear fields as `uncertain` or `unreadable`; do not force a label.
3. **Completeness analysis:** once labels are verified, compare physical row count and critical header/quantity/amount fields to the nine successful responses. Do not treat missing source Rate as a model error where the original Rate cell is blank.
4. **Secure replay remains open:** no access-controlled raw-response store with retention/deletion controls exists in this work. Do not start persisting raw model responses in logs, CI artifacts or Git.
5. **Phase 1 is not closed.** Complete timeout diagnosis, label review, a privacy/telemetry review and a reusable baseline result record. Do not start Phase 2 until the Phase 1 exit evidence is satisfied.

No production deployment, merge or production configuration update was performed.


## Follow-up timeout instrumentation

After the pilot, the Haiku client was updated on the same non-production branch to log response-header wait, response-body read duration and total HTTP elapsed time. Cancellation before response headers and cancellation during body read now have distinct privacy-safe log events. Pre-header network failures log exception type/status/timing without the exception message. No response content or request payload is added to logs.

Focused unit tests cover cancellation before headers, network failure before headers without exception-message leakage, and timing metadata on a successful exchange. These tests have been added but **not executed**: the current execution container does not have the .NET SDK and could not reach GitHub for a source checkout. No CI workflow was run. The exact owner-side command is:

`dotnet test tests/Rbos.UnitTests/Rbos.UnitTests.csproj --configuration Release --filter FullyQualifiedName~AnthropicHaikuClientTests`

This instrumentation is not retrospective: the original S10/S11 attempts remain unclassified by transport phase because these log events did not exist during run #46231168653. A future S10/S11-only diagnostic run would still require explicit paid-call authorization. No additional provider request has been made.


## S10/S11 timeout diagnostic reruns — 2026-11-29

Two controlled reruns were performed after the 11-image baseline, using only S10 and S11, Haiku 5.5, the same prompt/schema and the original two-attempt/12-second timeout policy. Gemini and Groq remained disabled.

- First rerun: [Actions #46233039329](https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46233039329). It exercised S10/S11 with four request attempts total and passed the harness/cleanup, but a reporting gap meant the in-memory phase-timing events were not emitted to the job log. Both samples again timed out. The per-run reserved exposure was US$0.32.
- Instrumented rerun: [Actions #46233256629](https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46233256629). The runner was corrected to emit only the safe HTTP phase events (no request/response content), and the spend guard was changed not to buffer the response body. It again processed only S10 and S11, with four request attempts total, and passed the test harness and cleanup.

**Transport-phase result:** all four attempts in the instrumented rerun ended in cancellation **before Anthropic response headers were received**:

| Sample | Attempt | Elapsed to cancellation | Response headers | HTTP status / request ID | Response body |
|---|---:|---:|---|---|---|
| S10 | 1 | 11,901 ms | Not received | None | Not read |
| S10 | 2 | 12,002 ms | Not received | None | Not read |
| S11 | 1 | 11,998 ms | Not received | None | Not read |
| S11 | 2 | 11,998 ms | Not received | None | Not read |

This proves the client did not reach response headers within the 12-second attempt budget. It rules out response-body reading and JSON/schema parsing as the timeout stage for these requests. It does **not** distinguish DNS resolution, TCP connection, TLS handshake, request upload, intermediary/network delay or Anthropic server-side response wait because all of these remain inside the pre-header `HttpClient.SendAsync` interval. No HTTP status, provider request ID or token usage was returned. Do not attribute the failure to Anthropic server load or to image size without further evidence.

### Diagnostic budget and handling

- Instrumented rerun: 4 requests × US$0.08 conservative reservation = US$0.32; per-run cap US$0.68; zero requests blocked by the guard.
- First rerun: 4 requests × US$0.08 reservation = US$0.32.
- The reusable manual S10/S11 diagnostic workflow is now capped at the remaining US$0.36 per run (maximum four reserved requests) so a future explicitly approved rerun cannot exceed the original US$1 cumulative diagnostic authorization. No further paid run is planned.
- **Cumulative reserved exposure across both reruns: US$0.64**, below the user-approved additional US$1 ceiling. These are reservations, not confirmed charges. Because all attempts were cancelled before returning usage, actual provider charges for the eight requests cannot be determined from the API responses. Do not report the actual cost as zero.
- Both runs decrypted the original encrypted S01–S11 bundle to ephemeral runner storage and passed the cleanup step. Only S10/S11 were sent to Haiku. There were no Gemini/Groq calls, raw-response artifacts or production calls.
- Both xUnit workflow invocations passed as runner/harness tests: they proved the two samples were processed, the cap was not exceeded and cleanup completed. They did **not** pass extraction and do not establish accuracy.

### Conclusion

S10/S11 have a repeatable pre-response-header timeout under the current authenticated image Messages path and 12-second attempt budget. Increasing timeouts or changing models is not yet justified. The no-cost runner probes show DNS/TCP/TLS establishment and a synthetic unauthenticated POST are fast, but do not reproduce a valid authenticated image request. The remaining delay is therefore specific to that request path; without a response header/request ID, it cannot be split further into image-specific upload, intermediary or provider-side wait. No additional paid model call is authorised by these results.


## No-cost network and focused unit-test follow-up — 2026-11-29

- Actions run [#46233527562](https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46233527562): DNS 42.15 ms, TCP 17.70 ms, TLS 21.16 ms, unauthenticated `HEAD /` response in 113.07 ms (`404 Not Found`). Focused Anthropic client tests: 9 passed.
- Actions run [#46233622788](https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46233622788): DNS 3.70 ms, TCP 1.81 ms, TLS 4.89 ms, `HEAD /` response in 62.22 ms. A synthetic 120,117-byte `POST /v1/messages` using a deliberately invalid placeholder key received `400 Bad Request` in 3.28 ms. No real API key, customer invoice content or model inference was used. Focused Anthropic client tests: 9 passed.
- These no-cost checks make general runner DNS/TCP/TLS connectivity and generic HTTP POST transport unlikely explanations for the 12-second S10/S11 failures. They do not reproduce the valid authenticated image request, so they cannot attribute the remaining delay to image-specific parsing/upload, an intermediary or Anthropic model queue/inference.
- No additional Haiku/Gemini/Groq model calls were made in these no-cost runs. General `rbos-ci` was not triggered.


## First-pass source-label review and deterministic tests — 2026-11-29

The original S01–S11 photos have been reconciled to the encrypted sample IDs by source byte length/dimensions and visually reviewed at full resolution. See [source mapping and review notes](./handwritten-sales-bill-source-mapping-and-review-notes-2026-11-29.md) and [first-pass field/row label CSV](./handwritten-sales-bill-first-pass-label-review-2026-11-29.csv). The CSV has 203 entries: 80 pending, 81 uncertain and 42 not-present. No label has been marked verified; no second reviewer/adjudicator has signed off. Descriptions and identifiers that cannot be read accurately are left blank and marked uncertain, rather than guessed.

Readable first-pass document-level observations include S01-S09 invoice numbers 459, 450, 451, 452, 453, 454, 455, 456, 457 and totals ₹17,500, ₹11,000, ₹7,500, ₹17,400, ₹15,800, ₹17,500, ₹23,000, ₹15,800, ₹12,800 respectively. Their dates look like 6/11/2026 except S04/S05 (5/11/2026); S03's year/date remains uncertain. S07 has two visible rows. S10 has invoice 468 and printed TOTAL ₹10,020, distinct from the ₹10,000 signatory-area note. S11 shows a printed total ₹5,000 and ten visible row entries, but its invoice header/date and row boundaries need confirmation.

Focused mocked regression evidence:
- [Run #46234365741](https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46234365741): second Haiku attempt timeout → enabled Gemini fallback contract test passed 1/1.
- [Run #46234508422](https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46234508422): combined focused suite passed 10/10 (nine AnthropicHaikuClientTests plus the timeout/fallback contract regression) after the final code cleanup.
- These tests involve mocked handlers only. No provider calls were made. General `rbos-ci` was not run.

**Phase 1 decision remains open:** the operational Haiku baseline, timeout investigation and focused tests are now evidenced, but the 203-entry source transcription draft still requires independent human adjudication; no exact-match accuracy is yet reportable. Secure raw-response replay is not implemented and the required retention/deletion decision remains open. The approved 11-image pilot is not a statistically representative benchmark or untouched holdout. Do not begin Phase 2 until these closure decisions are recorded.
