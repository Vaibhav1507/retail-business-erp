# Current programme dashboard and decision record — 2026-11-30 (reconciled)

**Repository:** `Vaibhav1507/retail-business-erp`  
**Current main:** `e0764f3fcb7e43afc53453f53a84d5cd90fd7798`  
**Programme scope:** Existing synchronous handwritten customer sales-bill import in Generate Invoice (`#/sell/bill`) only.  
**Programme owner:** RBOS product owner.  
**Coordinator:** ChatGPT. Product Manager is the lead perspective; Reality Checker is the challenger. These are review lenses, not autonomous agents or write permissions.

> This is the current status snapshot and takes precedence over older dated statements retained below. The five-phase scope and exit criteria remain unchanged.

## Executive status

**Phase 2 is not engineering-complete.** The image-preparation component and benchmark harness are implemented, and a controlled performance-only pilot ran successfully. However, live sales-invoice orchestration still sends original uploads to providers and does not call the new preparation component. Several hardening and privacy-evidence gates also remain. Keep PR #133 in draft and do not advance to Phase 3.

## Phase dashboard

| Phase | Current status | Owner | Evidence | Blockers / next action | Exit criteria |
|---|---|---|---|---|---|
| **1 — Baseline, instrumentation and reliability** | **Closed by owner acceptance; limitations remain** | RBOS product owner | PR #131 merged; PR #132 closed out/merged at `1dde72719ea82490ae3eb256490c48c80bb5a418`. S01–S11 integrity and Haiku pilot recorded; 9 structured results, 2 timeouts; focused tests 10/10. | No Phase 1 reopening. Retain caveats: 11-image development cohort, no holdout, 203 label-draft entries with zero independently verified, no raw-response replay store, no live fallback accuracy comparison, S10/S11 timeout root cause unresolved. | Explicit owner acceptance of pilot limitations. This is not accuracy certification. |
| **2 — Image preparation and intelligent cropping** | **In progress — engineering blockers; performance pilot executed; accuracy unvalidated** | Existing Phase 2 implementation chat; independent reviewer after corrections | PR #133 open/draft; current head `2a61cee8a691f5315f419a4fde86789009c3a630`. Component, selectors, Haiku/Groq adapter support, six-variant runner and redaction script exist. Current-head CI #46288690421 passed all three jobs. Performance run #46289204881 completed 66/66 rows. | Critical: production capture service does not invoke `SalesInvoiceImagePreparation`; PDF page enumeration/text extraction precedes the page/dimension caps; two EXIF orientations fall back; final serialized request size is not guarded; redaction has not been independently inspected; reviewer IDs are not checked for distinctness. Reconcile branch with current main and fix only Phase 2 scope. | Prepared inputs wired through the existing configured provider attempts, safe original fallback, PDF/EXIF/provider limits and telemetry; edge/service tests; independent code/privacy review; redaction sign-off; reproducible per-sample benchmark and documented accuracy-label limitations. No accuracy gain may be claimed from the performance-only run. |
| **3 — Prompt/schema and effort optimisation** | **Not started — gated by Phase 2** | Separate Phase 3 chat after Phase 2 exit | Locked programme requires Part A prompt+schema first, then Part B supported effort settings. | Do not begin; no prompt, schema or effort changes in Phase 2. | Versioned, controlled comparisons with source-backed verified scoring, supported effort values, row completeness, silent errors, latency, tokens and cost. |
| **4 — Stronger validation and review intelligence** | **Not started — gated by Phase 3** | Separate Phase 4 chat | Locked validation scope and current review/posting contract. | Do not bring validation redesign into Phase 2. Preserve source values, editability and explicit sale confirmation. | Validation matrix, provenance states, field warnings, regression tests and proof sale confirmation remains authoritative. |
| **5 — Integrated accuracy/performance acceptance** | **Not started — gated by Phases 1–4 and suitable holdout** | Separate Phase 5 chat | Fixed gates: critical exact accuracy ≥98%; silent unflagged critical errors ≤0.5%; end-to-end p95 ≤12s; p99 ≤25s. | Eleven samples are development-only and have no untouched holdout. Establish an independently labelled holdout before broad accuracy claims. | Full baseline-vs-final and holdout report with all fixed gates, failure taxonomy and latency/cost breakdown. Merge and deployment remain separate. |

## Live PR, branch and CI facts

- PR: [#133 — Phase 2 image preparation](https://github.com/Vaibhav1507/retail-business-erp/pull/133), open, draft, not merged, GitHub reports mergeable.
- Head branch: `feature/phase2-sales-invoice-image-preparation`.
- Current head: `2a61cee8a691f5315f419a4fde86789009c3a630` (latest commit fixes benchmark runner spend-summary property names).
- PR base SHA / common merge base: `1dde72719ea82490ae3eb256490c48c80bb5a418`; current main: `e0764f3fcb7e43afc53453f53a84d5cd90fd7798`.
- Live compare semantics: feature branch is **62 commits ahead and 3 commits behind** current main. The initial independent report reversed these values. Reconcile the branch before a further review; GitHub currently reports mergeable, but the head is stale against main.
- Changed files: 18; +1,532 / −62.
- Formal PR reviews: none; review threads: none.
- Current-head full CI [#46288690421](https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46288690421): frontend, backend and PostgreSQL integration jobs all succeeded.
- Dataset-code workflow [#46288690442](https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46288690442): code/test job succeeded; decrypt-and-verify was skipped. Do not claim a fresh encrypted-dataset verification from this PR run.
- Older CI #46259263486 is not the current-head gate; use #46288690421 for the present PR head.

## Phase 2 implementation already present

1. `SalesInvoiceImagePreparation` creates lossless full-page PNGs and overlapping header (0–40%), product-table (18–90%) and footer/totals (62–100%) regions, with deterministic OriginalOnly / FullPageOnly / region-augmented variants.
2. Raster/PDF dimension, pixel, page, prepared-image and raw aggregate-payload limits plus safe preparation fallback exist. PDF pages are rendered one at a time. No deskew, sharpening, contrast adjustment or blind upscaling was introduced; retain this conservative decision.
3. `AnthropicHaikuClient` accepts prepared image blocks; `GroqVisionClient` has opt-in two-image page pairing while preserving its default three-image batching for other callers.
4. A Phase 2 runner reuses the production Haiku client, prompt and schema. It has six variants, performance-only and accuracy modes, an explicit manual-call gate, a USD 3 reservation ceiling, metrics-only output and temporary-file cleanup.
5. The redaction script and synthetic unit tests exist. The tests check that mask centres are black and input bytes are unchanged; they do **not** prove privacy or financial-field preservation on the actual S01–S11 photographs.

**Important:** provider adapter support is not production integration. `SalesInvoiceCaptureService` does not call `SalesInvoiceImagePreparation.Prepare` or `SelectVariant`. Its current orchestration passes `mime, bytes` to Haiku, Gemini and Groq; the Haiku adapter is called without `preparedImages`. Gemini has no prepared-image path in this PR. The benchmark runner is currently the only confirmed caller of preparation.

## Controlled performance-only pilot — completed

Workflow [#46289204881](https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46289204881) succeeded. Logs confirm 66/66 sample–variant rows, metrics-only output and removal of decrypted, redacted and result directories. No artifacts were attached.

Fixed experiment: Haiku 5.5, `sales-invoice-vision-v2`, `sales-invoice-schema-v1`, 8,192 output-token limit, two attempts, 12-second per-attempt timeout, 20-second total budget; no Gemini, Groq or OCR.

| Variant | Responses | Median total | P95 total |
|---|---:|---:|---:|
| OriginalOnly | 9/11 | 7,949 ms | 20,001 ms |
| FullPageOnly | 8/11 | 8,593 ms | 21,018 ms |
| FullPageAndHeader | 9/11 | 8,849 ms | 21,018 ms |
| FullPageAndProductTable | 9/11 | 9,288 ms | 21,020 ms |
| FullPageAndFooterTotals | 9/11 | 8,956 ms | 21,019 ms |
| FullPageAndAllRegions | 9/11 | 8,952 ms | 21,022 ms |

- Reserved exposure: **USD 1.58**; returned-usage estimate: **USD 0.079140**; configured cap: USD 3.00. Returned usage is not a billing statement; timed-out calls may have unreturned usage.
- The p95 values are from only 11 samples per variant and cluster near the timeout budget. They are not stable production latency/SLO estimates.
- The run was **performance-only**: it loaded no ground-truth labels and produced no exact-match, description CER, row-count accuracy, unsupported-value or silent-error conclusions. The response counts do not indicate extraction correctness.
- OriginalOnly vs FullPageOnly also includes the redacted-source PNG re-encoding/preparation difference. Use crop conditions vs FullPageOnly for the primary crop comparisons.
- This run occurred before independent image-by-image redaction sign-off was recorded. Treat its measurements as provisional operational data for redaction version `rbos-sales-bills-redaction-v1`; do not make further provider calls until a human privacy review confirms the redacted images preserve required business fields and remove PII.

## Independent review reconciliation

### Confirmed against current PR code

| Finding | Evidence | Decision |
|---|---|---|
| **Production integration absent — critical** | `SalesInvoiceCaptureService.cs:148–187, 450–470` sends the original `mime, bytes` into provider attempts; no preparation call exists. | Block engineering closure. Wire preparation through the existing provider attempts with safe original-input fallback and service-level tests. |
| **PDF limits are applied after text extraction** | `SalesInvoiceImagePreparation.cs:92–100` calls `PdfPageReader.Read` before checking page count/dimensions. `PdfPageReader.cs:10–24` opens the PDF, enumerates pages and reads all words. | Add bounded PDF inspection before per-page text extraction/rendering. |
| **Two EXIF orientations are not transformed** | `SalesInvoiceImagePreparation.cs:238–239` returns fallback for `LeftTop` and `RightBottom`. | Implement and test all eight orientations, or preserve an explicit, observable fallback with test evidence and a documented limitation. |
| **Final serialized provider request size is not enforced** | Anthropic `AnthropicHaikuClient.cs:144–157` computes/logs JSON byte count then sends without a size gate. Groq `GroqVisionClient.cs:240–260` serializes and sends without a final request-size gate. Prep limits raw image bytes, not the complete base64 + JSON request. | Verify current official provider constraints; enforce per-image, image-count and final serialized request bounds before network transmission. Do not invent a limit. |
| **Gemini prepared-image integration is absent** | The production capture service still calls `RunGeminiAttemptAsync(..., mime, bytes, ...)`; its Gemini request is built from the original document. No prepared-region Gemini input path is in PR #133. | Complete only if the agreed Phase 2 design requires Gemini to receive prepared images; preserve its existing feature flag, call count, model and selection behaviour. |
| **Preparation observability is not in production** | There is no production call to preparation, so preparation duration, page count, outcome/fallback reason and prepared payload bytes are not recorded. | Add privacy-safe structured metadata when wiring; never log invoice values, image bytes, base64 or prompts with customer data. |
| **Redaction tests do not validate real images** | `test_redact_benchmark_images.py:15–30` builds uniform synthetic images and checks mask-centre pixels/source immutability. | Require actual-image visual inspection and sign-off; do not treat existing tests as privacy proof. |
| **Reviewer identity gate does not prove distinct people** | `Phase2Runner/Program.cs:243–270` requires two non-empty IDs and verified status but does not reject equal reviewer and second-reviewer identities. | Add distinct identity enforcement and an auditable human adjudication record before accuracy mode. |

### Needs evidence / investigation, not yet confirmed defects

- Whether S11's full-width bottom mask removes the printed TOTAL/footer; whether S10's lower masks remove the signatory-area annotation; whether any PII remains outside masks. The benchmark already transmitted redacted images, but no independent visual review of all 11 outputs against originals is recorded. This is an unresolved privacy/data-fidelity risk, not proof of a leak.
- Actual Anthropic/Gemini/Groq model image-count and complete request-size limits, and applicable data retention/data-use terms for the accounts used. Code lacks a final serialized-size guard; a provider rejection or retention outcome has not been demonstrated here.
- SkiaSharp 4.150.1 native/runtime availability in the final Cloud Run container. CI passed a container build without push; runtime execution of the image path in that container is not established.
- Corrupt/encrypted/hostile PDFs, cancellation during enumeration/rendering, large page trees and memory behaviour have not been demonstrated with tests. The preflight ordering defect is confirmed; exploitability/severity for a given PDF is not measured.
- Landscape/unusual invoice crop usefulness and any accuracy benefit. Percentage-based regions are an intentional initial baseline; full-page context mitigates crop omission. Do not introduce adaptive cropping or tonal transforms without verified evidence.
- Cleanup under hard runner termination/interruption, and the duplicate `Program` compiler warning reported by the implementation chat. Verify from exact logs/build output before treating either as a blocker.
- p95/p99 significance: the 11-sample performance pilot is too small to support service-level conclusions.

## Duplicate-work controls

- Do not rebuild the Phase 1 encrypted cohort, repeat S01–S11 image receipt, or reopen the accepted Phase 1 raw-response replay/50–100-image pilot limitations.
- Do not reimplement the image preparation class, six deterministic selectors, benchmark runner, redaction script, manual workflow gate or prepared Haiku/Groq client overloads; these already exist.
- Do not rerun the Phase 2 performance pilot or trigger CI without an explicit reason/authorization. The current-head CI and first performance-only run are already recorded.
- Existing Anthropic tests already cover original image requests, prepared-image block construction, the original-image per-image base64 guard, HTTP 400 safe diagnostics, and cancellation/response timing. Existing Groq tests cover standard three-image batching and prepared two-image page pairing. Add only missing boundary/production-orchestration coverage.
- Do not build adaptive cropping, deskew, sharpening, upscaling, prompt/schema changes, inference-effort comparisons, Phase 4 validation intelligence, UI changes, supplier/purchase workflows or accounting changes in Phase 2.

## Priority instruction — Phase 2 implementation chat

**One task: make PR #133 a genuinely integrated and bounded Phase 2 implementation, not another benchmark harness iteration.**

1. Reconcile the feature branch against current `main` (62 ahead / 3 behind) and record the changed-base diff. Update the PR body and Phase 2 handover so they state the actual head, current CI run and completed performance-only run; remove the stale claim that no benchmark ran. Do not merge the PR.
2. Wire one preparation pass into `SalesInvoiceCaptureService`. Pass prepared full-page-plus-region images to the intended existing provider paths (Haiku and Gemini; Groq's existing paired full-page/overview contract only when Groq is already enabled). If preparation fails, use the original input once through the existing path. Preserve provider flags, model pins, call count, order/selection, retries/timeouts, prompts/schema, validation, evidence retention, tenant isolation and explicit human posting. No new provider activation or production config.
3. Before sending, bound PDF metadata/page inspection and prevent expensive page text extraction/rendering before page/file/dimension limits. Add safe handling and focused tests for corrupt/encrypted, >24-page, mixed-dimension and cancellation cases.
4. Complete all eight EXIF orientation mappings and fixture tests (or document/test an explicit fallback for any unsupported mirrored mode).
5. Enforce provider-specific image count, per-image and final serialized JSON request-size limits after base64 encoding, using current official provider constraints. Add only missing HTTP/timeout/boundary tests. Add privacy-safe preparation outcome, reason, timing and size metadata.
6. Add reviewer-ID distinctness and a durable, minimal human adjudication record before accuracy mode can accept labels.
7. Stop before any further provider call. The performance-only run already consumed USD 1.58 reserved exposure; redaction sign-off is pending. No more paid calls are authorised by this instruction. Do not change provider credentials, flags, runtime settings or secrets. Do not run CI, merge or deploy. Run only focused local tests and report exact commands/results.

**Deliverables:** updated PR head and branch comparison; production request-flow trace; tests for wiring/fallback/PDF/EXIF/request bounds; redaction-review status; corrected benchmark/CI documentation; no unsupported accuracy claims.

## Focused instruction — Independent Quality Review chat

Wait for the implementation chat to provide its corrected commit SHA and exact changed-file list. Then perform a read-only re-review of that exact head, not a repeat of the original broad review.

- Prove through code and service-level tests that prepared images reach Haiku and Gemini, and the Groq pair path is only used when its existing flag is enabled. Verify original-input fallback, one preparation per request, unchanged provider selection/call policy, tenant-scoped original evidence and explicit review/posting boundary.
- Recheck PDF preflight order, all eight EXIF cases, dimensions/page/pixel bounds, cancellation and safe fallback.
- Recheck provider per-image/image-count/final serialized request guards after base64 serialization against official constraints; inspect HTTP 413/429/5xx/timeout and bounded-response behaviour only where current tests do not already cover it.
- Verify that preparation telemetry is privacy-safe. Confirm no invoice values, raw outputs, customer PII, image bytes, base64 or credentials are logged or uploaded.
- Inspect the actual redacted S01–S11 outputs against originals through an authorised private route, including S10/S11 totals/annotations and every potential residual PII region. If those originals/outputs are not accessible, mark this **BLOCKED**; do not infer that a script passing means images are safe. No provider call is needed for this review.
- Verify the reviewer-ID gate rejects identical identities and that the actual ground-truth workflow remains a two-human process. Do not mark labels verified yourself or substitute AI agreement for a human reviewer.
- Review new edge/service test evidence, current-head CI when the owner has run it, native SkiaSharp runtime evidence, and exact branch reconciliation. Do not rerun CI, modify files, trigger provider calls, merge or deploy.

Return a concise `PASS / BLOCK / NEEDS EVIDENCE` report with severity, exact source/test references, and any remaining corrections. Do not create a competing implementation branch or reopen accepted Phase 1 decisions.

## Coordination and decision rules

- Product Manager lead lens: keep the work to Phase 2's user outcome and locked boundaries. Reality Checker challenger: no phase closure or release claim without exact evidence.
- ChatGPT remains the single programme coordinator. Reconcile both chat reports against GitHub before changing status.
- Keep component code, production service integration, CI, visual/privacy evidence, performance benchmark, accuracy validation, phase closure, merge and deployment as separate states.
- Do not advance Phase 3 until Phase 2 exit evidence is complete or the owner explicitly records a changed exit decision.
- Preserve data minimisation, authorised source access, no plaintext bill images/raw provider outputs/PII/API keys in Git, no extracted values in ordinary logs, and transient deletion of benchmark files.
- No new provider calls, credential/config changes, production migrations, merge or deployment by implication.

---

> Historical execution records follow. They are retained for audit; the snapshot and assignments above supersede earlier statements where they conflict.

## Phase 1 exit decision — accepted and closed (2026-11-29)

**Owner decision:** Phase 1 is closed. The owner explicitly accepts the limitations below for this 11-image pilot and authorises progression to Phase 2. These are recorded as known limitations, not outstanding Phase 1 gates.

### Accepted pilot limitations
- The cohort is the existing 11 invoices only. It is a pilot sample, not a statistically representative benchmark; there is no untouched holdout and no statistical accuracy claim.
- The first-pass source-label CSV is a review aid only (203 entries: 80 pending, 81 uncertain, 42 not-present; zero independently verified). No exact-match accuracy score is claimed. This does not block Phase 2's engineering evaluation; any metric requiring verified ground truth must be reported as unavailable.
- Raw provider responses will not be retained for this pilot. No secure raw-response replay store will be built. Existing privacy-safe metadata/timing telemetry is the evidence boundary.
- Haiku operational results are recorded separately from fallback selection. No live Gemini/Groq fallback accuracy comparison was performed; the mocked timeout-to-Gemini-fallback contract test passed.
- S10/S11 authenticated image Messages requests timed out before response headers in the diagnostic runs. The precise cause is unknown; no further paid diagnostics are planned.
- No production configuration, deployment or migration was changed. No full repository CI run is claimed.

### Phase 1 evidence accepted
- Encrypted S01-S11 dataset integrity verification passed.
- The 11-image Haiku-only pilot completed: 9 structured results and 2 timeouts.
- Focused Anthropic client tests passed 9/9; the mocked second-attempt-timeout to enabled-Gemini-fallback regression passed 1/1; combined focused suite passed 10/10.
- Privacy-safe request phase timing and request-size/stop-reason telemetry are implemented.
- First-pass S01-S11 source mapping and label-review draft are recorded in the linked source map and CSV.

**Exit status: CLOSED by owner acceptance of the above limitations.** Phase 2 is authorised to begin. Phase 2 must preserve these caveats: use the 11 existing images; do not invent verified labels or accuracy scores; compare image-input variants on identical samples; report engineering/latency/resource outcomes where ground truth is unavailable. Full-page context must always accompany header, product-table and footer/totals crops. Keep prompt/schema, model/effort, validation, UI, provider order/fallback, accounting and posting unchanged.

# Handwritten sales-invoice accuracy — execution handover

**Programme:** [Handwritten sales-invoice accuracy improvement programme](./handwritten-sales-invoice-accuracy-programme.md)  
**Status:** Phase 1 closed by owner acceptance; Phase 2 engineering implementation complete on PR #133; independent review, redaction verification and controlled performance-only comparison pending; Phases 3–5 gated  
**Last updated:** 2026-11-30  
**Repository:** `Vaibhav1507/retail-business-erp`  
**Current `main`:** `e0764f3fcb7e43afc53453f53a84d5cd90fd7798` (30 November 2026; includes Phase 1 close-out PR #132 and later documentation/UX follow-ups)  
**Latest Phase 2 working branch:** `feature/phase2-sales-invoice-image-preparation`  
**Latest Phase 2 tested head:** `6d56b2982e40ef6188a0bd76e420d41d9c6e0c7f` (PR #133; 62 commits ahead / 3 behind current main)  
**Pilot runner source commit:** `eb30232e152d0b35efb56d66b52f1a6db7cfd0a7` (later commits add result documentation, register status and manual workflow gating)  
**Pilot run:** [GitHub Actions #46231168653](https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46231168653) — completed successfully

> **Current checkpoint supersedes older execution-state statements below.** Earlier sections are retained as design/history unless explicitly updated. In particular, the S01–S11 source archive is now in the repository as encrypted ciphertext and the real Haiku-only pilot has run. Do not use the old “no source archive accessible/no provider call/no test execution” checkpoint as the current state.

## Latest S10/S11 timeout diagnostic — 2026-11-29

**Current diagnostic branch:** `experiment/phase1-s10-s11-timeout-diagnostic-logs-20261129`  
**Instrumented run:** [GitHub Actions #46233256629](https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46233256629) — success (diagnostic harness + cleanup)  
**Initial rerun:** [GitHub Actions #46233039329](https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46233039329) — success (diagnostic harness + cleanup; phase events were not emitted by the first version of the runner)

- Only S10 and S11 were processed. Haiku 5.5 was the sole provider; `sales-invoice-vision-v2` and `sales-invoice-schema-v1` were unchanged; the existing two-attempt/12-second retry and 25-second total provider budget were retained. Gemini/Groq were disabled.
- Across the two reruns, 8 Anthropic request attempts were dispatched (4 per run). Each run's harness completed successfully and removed decrypted files from ephemeral runner storage.
- The instrumented run emitted the following safe phase events. Every attempt was cancelled before response headers were received:

| Sample | Attempt | Elapsed | Result |
|---|---:|---:|---|
| S10 | 1 | 11,901 ms | Cancelled before response headers |
| S10 | 2 | 12,002 ms | Cancelled before response headers |
| S11 | 1 | 11,998 ms | Cancelled before response headers |
| S11 | 2 | 11,998 ms | Cancelled before response headers |

- There were no HTTP status codes, Anthropic request IDs, response bodies or returned token usage on any of the four instrumented attempts. No body-read or structured-JSON parsing stage was reached. This is stronger than the earlier generic timeout finding, but it does not identify which sub-stage inside `HttpClient.SendAsync` consumed the time.
- The pre-header interval still combines DNS, TCP connect, TLS handshake, request upload and network/intermediary/Anthropic server wait. Do not infer Anthropic server slowness, a 400 response or image-dimension causality without more evidence.
- The first diagnostic run reserved US$0.32 (4 × US$0.08); the second reserved US$0.32 (4 × US$0.08). **Cumulative reserved exposure: US$0.64 of the approved additional US$1.00.** Both run-level caps held and zero requests were blocked. These are conservative reservations, not confirmed provider charges. Actual charges are unknown because the API returned no usage for the cancelled attempts.
- The first diagnostic harness had a reporting defect: it retained phase log messages in memory but did not print them. The second run corrected this and also changed the spend guard not to buffer/consume the response body, so the measured header wait is not distorted by the guard.
- The integration runner reported `Test Run Successful` in both workflows because the two selected samples completed the harness, reserved budget remained under cap and cleanup passed. Both sample extractions still failed with `timeout` and provider `None`; this is not an extraction or accuracy pass.
- Both one-use push triggers were disabled after their respective runs; future executions require manual confirmation. No further paid call is planned or authorised by this diagnostic result.

### Diagnostic decision

The repeatable failure is **before response headers**. The next reliability step is a no-cost network-path diagnostic from the same hosted runner (DNS resolution, TCP connect and TLS handshake to the Anthropic API host), with no authenticated Messages request. If those timings are normal, request upload/intermediary/server wait remains the unresolved portion. Do not change provider, image preprocessing, prompt/schema or retry policy based only on this evidence.

## Latest no-cost network and unit-test evidence — 2026-11-29

**Workflow run #46233527562:** [No-paid DNS/TCP/TLS probe + focused tests](https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46233527562)  
**Follow-up run #46233622788:** [Synthetic unauthenticated Messages route probe + focused tests](https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46233622788)

- First hosted-runner probe: DNS 42.15 ms, TCP connect 17.70 ms, TLS handshake 21.16 ms, unauthenticated `HEAD /` first response byte 113.07 ms (`404 Not Found`, expected for the API root).
- Follow-up hosted-runner probe: DNS 3.70 ms, TCP 1.81 ms, TLS 4.89 ms, `HEAD /` first response byte 62.22 ms. A synthetic 120,117-byte `POST /v1/messages` with an intentionally invalid placeholder key received `400 Bad Request` after 3.28 ms. No real API key, customer data or model invocation was involved.
- The focused `AnthropicHaikuClientTests` suite passed **9/9** in both no-cost workflows. This includes the three new timing/cancellation/privacy tests, plus the existing request/schema/size/key tests. These were mocked unit tests; no provider calls were made.
- Interpretation: basic DNS/TCP/TLS connectivity from the hosted runner is healthy, and the public POST route can return an immediate error for a synthetic unauthenticated request. This makes generic runner connectivity an unlikely explanation for the earlier 12-second delays. It does not reproduce a valid authenticated image extraction, and cannot prove whether that path is delayed by image-specific request handling, upload, intermediary behavior or server-side model queue/inference.
- No further Anthropic Messages calls were made after the two S10/S11 diagnostic reruns. General `rbos-ci` was not triggered. The no-cost workflow's automatic push trigger has been disabled; future runs require explicit manual confirmation.

### Updated reliability conclusion

The verified evidence now separates the problem into two parts: (1) DNS/TCP/TLS and a generic unauthenticated HTTP request are fast from the hosted runner; (2) the real authenticated image Messages calls for S10/S11 are cancelled before response headers at approximately 12 seconds. The remaining suspect is specific to the authenticated image Messages request path, but the evidence is not sufficient to name image decoding, request upload, rate limiting, model queueing or inference as the root cause. No HTTP response or request ID was obtained from the timed-out calls.

## Latest Phase 1 label and deterministic-test checkpoint — 2026-11-29

**Working branch:** `experiment/phase1-phase1-close-nonpaid-checks-20261129`  
**Final focused test run:** [GitHub Actions #46234508422](https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46234508422) — success

### Provisional source mapping and label draft

- Reconciled all S01-S11 opaque sample IDs to the user's original camera filenames using the exact source byte lengths and dimensions verified during encrypted bundle integrity checking. The source-to-file mapping is recorded in [S01-S11 source mapping and review notes](./handwritten-sales-bill-source-mapping-and-review-notes-2026-11-29.md). All original uploads have a `.jpg` camera filename, but their actual encoded payloads are WebP; no image was recompressed or added to Git.
- Visually inspected all 11 originals at full resolution and created [a first-pass field/row label CSV](./handwritten-sales-bill-first-pass-label-review-2026-11-29.csv) containing 203 field-level entries: 80 `pending`, 81 `uncertain`, and 42 `not_present`. No label is marked `verified`; reviewer and verification timestamps are blank and all second-review states are pending.
- Clear first-pass invoice/header readings are recorded as pending, not gold truth. Exact handwritten descriptions/model/serial strings are left blank and marked uncertain where they cannot be confidently transcribed. S10's row count is recorded as uncertain (first-pass visual count 14); S11 shows ten visible row entries, still awaiting independent row-boundary confirmation.
- S10's printed TOTAL box is ₹10,020. A separate ₹10,000 annotation near the authorised-signature area is preserved separately and must not replace the printed total. S11's printed TOTAL box is ₹5,000.
- Customer names, mobiles, addresses, GSTINs and other personal identifiers have been excluded from the draft. Source photos remain outside Git.

### Focused regression tests

- The separate mocked regression [Actions #46234365741](https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46234365741) passed `HaikuSecondAttemptTimeout_IsReportedAndSelectsEnabledGeminiFallback` (1/1). This verifies that a first transient failure followed by the second internal attempt timeout is classified as Haiku `timeout` and existing Gemini fallback selection proceeds when enabled.
- After small cleanup changes to the pilot spend guard and Haiku stop-reason nullability, the combined focused suite [Actions #46234508422](https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46234508422) passed **10/10**: nine `AnthropicHaikuClientTests` and the timeout/fallback contract regression.
- These tests use mocked handlers. No provider API calls were made in either test workflow. The live S10/S11 extraction diagnostics remain the separate two paid runs recorded above.
- The one-shot push trigger for the final focused test workflow has been disabled after the run; it now requires manual opt-in. The no-cost diagnostic workflow triggers are also manually gated. The live timeout workflow triggers require manual confirmation and default to false.

### Current evidence-based Phase 1 status

- **Completed:** encrypted dataset integrity; 11-image Haiku-only operational pilot; privacy-safe per-attempt response-header/body phase timing; S10/S11 pre-header timeout diagnosis; no-cost DNS/TCP/TLS/HTTP probes; all 9 client tests plus the fallback regression (10/10); first-pass S01-S11 source mapping/label draft; sanitized result report and handover.
- **Still open:** independent owner/second-reviewer adjudication of the pending/uncertain fields and row boundaries; exact extraction accuracy scoring; a documented decision on whether secure raw-response replay is necessary and, if so, an approved restricted store/retention/deletion design; privacy/telemetry review and final Phase 1 exit decision.
- The pre-header delay is isolated to the valid authenticated image Messages path; basic runner DNS/TCP/TLS and an invalid-key synthetic Messages POST are fast. Root cause is still not fully attributed. No additional paid Anthropic calls are planned; the two diagnostic reruns reserved US$0.64 cumulatively of the approved US$1 maximum, but actual charge is unknown because timed-out requests returned no usage.
- **Phase 1 remains in progress. Phase 2 remains gated.** No PR, merge, production config change, deployment or migration has been performed.

## Latest Phase 1 execution — 2026-11-29

### What actually ran

- PR #131 merged the Phase 1 instrumentation and encrypted-dataset integrity controls into `main` at `4c5330fabd0db99c21ef16aaf7a6105fe909dc83`.
- Created a dedicated pilot branch from that exact `main` commit. Added `tests/Rbos.UnitTests/AnthropicHaikuPilotIntegrationTests.cs` and `.github/workflows/phase1-haiku-11-image-pilot.yml`.
- GitHub Actions run #46231168653 verified/decrypted exactly S01–S11 into ephemeral runner storage, then passed all 11 through the current `SalesInvoiceCaptureService` with direct Haiku 5.5 only.
- Effective experiment settings: model `claude-haiku-5-5`, prompt `sales-invoice-vision-v2`, schema `sales-invoice-schema-v1`, no effort override, Gemini shadow disabled and Groq shadow disabled. Existing 2-attempt/12-second Haiku retry and 25-second service budget were retained.
- All 11 provider calls were serial. The runner emitted only sample IDs, status, dimensions, byte counts, token counts, field-presence counts, line counts, timing, warning/review counts and cost. No extracted invoice values, raw provider responses, prompts, images, base64 or customer PII were emitted or stored as artifacts.
- Dataset verification and post-run deletion of `$RUNNER_TEMP/rbos-handwritten-bills` both passed. No production endpoint/configuration was touched.

### Measured outcome

| Measure | Result |
|---|---:|
| Samples processed | 11 / 11 |
| Haiku structured extraction completed | 9 / 11 |
| Haiku timed out after both attempts | 2 / 11 (S10, S11) |
| Anthropic request attempts / Haiku attempts / retries | 13 / 13 / 2 (9 responses; 4 client-side timeouts) |
| Input / output tokens | 52,749 / 14,762 |
| Mean elapsed time across all samples | 10,886 ms |
| Warnings / review issues | 21 / 52 |
| Estimated spend from returned usage | US$0.0126559 |
| Approved spend ceiling | US$5.00 |
| Requests blocked by cap | 0 |
| Accuracy score | Not calculated — gold labels still pending |

S01–S09 completed on the first attempt and returned `NeedsAttention` review drafts. S10 and S11 (both 1152×1536, 95,676 and 89,012 source bytes) each made two attempts and timed out at approximately 24 seconds, returning no extraction. S01–S09 are 864×1536 and completed. This is only an observed association in an 11-sample pilot; it does not prove image dimensions/size caused the timeouts. No completed response, status code, token usage or request ID was available for the timed-out attempts.

Across successful drafts, all nine had a product-row description and amount; six of nine successful samples had quantity populated for every extracted row (S02, S03 and S08 had no quantity value); **none** had a non-null `unitPrice`. The current prompt explicitly leaves a genuinely blank source Rate cell empty, so do not treat that absence as a model error without checking the original field. Invoice numbers were present in all nine; dates in four; customer names in eight; customer phones in seven; grand totals in seven. These are presence counts only and are not exact-match accuracy.

All nine successful outputs were marked `NeedsAttention`, which is the editable human-review state, not a provider failure. The test itself passed because all samples were attempted, the budget cap was respected and cleanup succeeded. It did not pass an accuracy threshold.

Full privacy-safe sample metrics are in [Haiku pilot results 2026-11-29](./handwritten-sales-bill-haiku-pilot-results-2026-11-29.md).

### Timeout-diagnostic instrumentation follow-up — 2026-11-29

The pilot branch now adds privacy-safe timing around the direct Anthropic HTTP exchange:

- Time from SendAsync start until response headers are received, including HTTP status and request ID when present.
- Time spent reading the response body and total request elapsed time.
- A distinct warning if cancellation occurs before response headers versus during response-body reading.
- A distinct pre-header network-failure warning with exception type, available HTTP status and elapsed time; it does not log the exception message.
- Body-read network failures record exception type, HTTP status/request ID when available and phase timings.
- No request body, prompt, extracted value, raw response, provider error body, key or invoice content is logged.

Focused unit tests were added for cancellation before headers, pre-header network failure without exception-message leakage, and timing metadata on successful responses. The full `AnthropicHaikuClientTests` suite was executed in Actions runs #46233527562 and #46233622788: **9 passed, 0 failed**. These tests use mocked handlers and make no provider calls. General `rbos-ci` remains untriggered.

The new instrumentation was executed in the two diagnostic workflows listed above. It established that all four attempts were cancelled before response headers. The separate no-cost runner probes measured DNS/TCP/TLS and a generic unauthenticated POST as fast. The remaining delay is specific to the authenticated image Messages path, but the exact internal cause is not proven.

**Code changes on this branch:** `src/Rbos.Api/Application/AnthropicHaikuClient.cs`, `tests/Rbos.UnitTests/AnthropicHaikuClientTests.cs`.
**Test command for the owner:** `dotnet test tests/Rbos.UnitTests/Rbos.UnitTests.csproj --configuration Release --filter FullyQualifiedName~AnthropicHaikuClientTests`.
### Current branch validation checkpoint — 2026-11-29

- Added privacy-safe pre-header and response-body timing/classification in `AnthropicHaikuClient` and focused tests for cancellation before headers, pre-header network failure without exception-message leakage and successful response timing.
- Added a capped S10/S11-only diagnostic selector; the test runner emits only sample IDs and safe HTTP phase metadata. It no longer buffers the response body in the spend guard.
- The S10/S11 live diagnostic was executed twice (#46233039329 and #46233256629). All four attempts in the instrumented run were cancelled before headers at approximately 12 seconds. DNS/TCP/TLS and a synthetic invalid-key Messages route were fast in no-cost runs #46233527562/#46233622788. No valid authenticated image request returned headers or a request ID, so the remaining provider-path cause is not proven.
- `AnthropicHaikuClientTests` passed 9/9 in #46233527562 and #46233622788. `HaikuSecondAttemptTimeout_IsReportedAndSelectsEnabledGeminiFallback` passed 1/1 in #46234365741. The final combined focused run #46234508422 passed 10/10 after cleanup changes to the pilot runner and stop-reason nullability. No general `rbos-ci` workflow was run.
- Two extra S10/S11 diagnostic runs dispatched 8 requests and reserved US$0.64 cumulatively against the user-approved additional US$1.00 maximum. The actual charges for timed-out requests are unknown because no usage data was returned. No further paid calls are planned.
- No production config change, merge, migration or deployment resulted.

### Source-label review checkpoint — 2026-11-29

The original eleven photos were re-opened at full resolution. Their camera filename to S01-S11 mapping is now reconciled against the exact byte lengths and dimensions in the verified encrypted-bundle receipt and is recorded in `handwritten-sales-bill-source-mapping-and-review-notes-2026-11-29.md`. A 203-entry first-pass draft is in `handwritten-sales-bill-first-pass-label-review-2026-11-29.csv`. This is a single AI-assisted visual pass, not an independent human review: 80 entries remain pending, 81 uncertain and 42 not-present; none is marked verified. Use it as a review draft only.

Visual review confirms the important adjudication points already flagged in the register: the Monika cohort is predominantly single-row; the sample corresponding to invoice 455 visibly has two physical product rows; S10 / invoice 468 has a printed TOTAL of ₹10,020 and a separate handwritten ₹10,000 annotation near the signature; and the S11 Anil bill shows a ₹5,000 total with a dense multi-row table. S03's date/total and the exact S10/S11 row boundaries still require careful owner review.

Customer names, mobile numbers and addresses are not copied into the review notes. The gold-label CSV remains pending; uncertainty is not converted into an estimated or inferred value.
### Phase 1 issues and exit status

1. **Reliability finding:** S10/S11 each reproduced two timeouts. All four instrumented attempts were cancelled before response headers after approximately 12 seconds. Basic runner DNS/TCP/TLS and a synthetic invalid-key Messages POST are fast; the exact cause inside the authenticated image Messages path remains unproven. There was no HTTP status, request ID or token usage. Do not infer a 400 or an Anthropic server-side root cause.
2. **Gold labels:** the 203-entry first-pass draft has 80 pending, 81 uncertain and 42 not-present entries; none is verified. Independent owner/second-reviewer transcription and adjudication remain required, especially S03's date, S10's 14-row first-pass count and S11's row boundaries/amounts. Keep genuinely ambiguous/unreadable fields out of exact-match scoring. Do not use model output as gold truth.
3. **Accuracy:** not scoreable. The 11-image cohort is the user-approved pilot, not statistically representative and not a holdout. The programme's 50–100 target remains aspirational for future statistical confidence; it is not a prerequisite for running this existing pilot.
4. **Secure replay:** no access-controlled raw-response replay store, audit/retention controls or verified deletion workflow exists. Raw model outputs were not retained. Do not introduce raw response logging or CI artifacts as a shortcut.
5. **Telemetry/cost:** the 11-image pilot recorded successful-response token usage. The two S10/S11 diagnostic reruns reserved US$0.64 cumulatively against the approved additional US$1.00 cap; no usage was returned for the eight timed-out attempts, so actual charges are unknown.
6. **Current decision:** Phase 1 remains **in progress**. Do not start Phase 2 until the timeout investigation, independent label adjudication, telemetry/privacy review and Phase 1 exit decision are documented.

### Next concrete actions

- Diagnose S10/S11 attempt timeouts without changing the current prompt/schema/model/effort or retry policy prematurely. Add/verify privacy-safe per-attempt duration and response/error classification sufficient to distinguish connect, request upload, server wait, response read and client cancellation.
- Independently complete the S01–S11 field/row labels; preserve uncertain/unreadable/not-present states. Do not score uncertain fields.
- Review the pilot harness and this report in a PR; retain it as a manually gated, non-production benchmark tool. No further live provider calls unless separately authorized under the same US$5 cumulative cap.
- Confirm whether the existing V2 source evidence and data-use terms authorize any needed redacted replay. Keep raw-response storage disabled until a secure store and retention/deletion policy are explicitly approved.
- Update the benchmark register with the execution status, but keep every gold-label status pending.
- After these checks, make an explicit Phase 1 exit decision. Phase 2 is not authorized by the successful runner completion alone.

**No merge, production deployment, production secret/configuration change or migration was performed as part of this pilot.**

## 1. Locked five-phase plan

The order and boundaries are user-approved and locked. Do not reorder, merge, expand or renegotiate phases.

1. **Phase 1 — Baseline, instrumentation and reliability.** Establish a representative, human-labelled benchmark; deterministic validation; replay-grade privacy-safe telemetry; reliability tests; separate Haiku and fallback baselines.
2. **Phase 2 — Image preparation and intelligent cropping.** Preserve full-page context and add separate header, product-table and footer/totals crops. Full page always accompanies crops; crops supplement and never replace it.
3. **Phase 3 — Prompt/schema and model-effort optimisation.** Version prompt/schema together, then evaluate supported Haiku effort settings with all other variables fixed.
4. **Phase 4 — Stronger validation and review intelligence.** Detect uncertainty and inconsistencies without speculative correction; preserve source values and human review.
5. **Phase 5 — Integrated accuracy and performance acceptance.** Evaluate the complete pipeline against the untouched holdout and original baseline.

Each phase is executed in a separate chat. This handover and the programme document are the continuity source of truth. Phase 2 must not begin until Phase 1 exit evidence is complete.

## 2. Current repository and implementation baseline

- Phase 1 implementation started from the then-current `main` at `16b7d3ba05b1d45dbf9da48bdbf58a5a31ae4a41`; current `main` is now `4c5330fabd0db99c21ef16aaf7a6105fe909dc83` after PR #131 merged.
- The programme and this handover were already present on `main`; the previous handover's "not started" status was accurate at the start of this execution.
- PRs #125, #126 and #127 are represented in current `main`. Haiku 5.5 remains the primary reader. Gemini Hydrogen and Groq Qwen 3.8 27B are independent parallel readers; Gemini is first fallback and Groq second fallback when enabled.
- Current repository `src/Rbos.Api/appsettings.json`: `Gemini:SalesInvoiceShadowEnabled=true`; `Groq:SalesInvoiceShadowEnabled=false`. The actual Cloud Run environment overrides, runtime secrets, Gemini account tier and production flag values were not accessible through the connected repository tools and are **not verified**. Do not infer production state from appsettings.
- The current prompt version is `sales-invoice-vision-v2`. A schema version identifier was added in the Phase 1 branch as `sales-invoice-schema-v1`.
- The API remains synchronous: `POST /api/sales/invoice-image-extract`; it stores original source evidence before extraction, returns an editable draft, and does not post a sale.

## 3. Source-of-truth documents and files inspected

Read from current `main`:
- `docs/ux/RBOS-UI-UX-WORKFLOW.md`
- `docs/quality/handwritten-sales-invoice-accuracy-programme.md`
- `docs/quality/handwritten-sales-bill-benchmark-v2.md`
- `docs/quality/handwritten-sales-invoice-parallel-vision-handover.md`
- `docs/ux/handwritten-sales-invoice-extraction-v2-design.md`
- `docs/ux/handwritten-sales-bill-import-accuracy.md`
- `docs/ux/invoice-handwritten-import-ux-refinement.md`
- `docs/ux/BILLING-SALES-HANDOFF.md`

Implementation/configuration/tests inspected:
- `src/Rbos.Api/Application/SalesInvoiceCaptureService.cs`
- `src/Rbos.Api/Application/AnthropicHaikuClient.cs`
- `src/Rbos.Api/SalesInvoiceCaptureEndpoints.cs`
- `src/Rbos.Api/Application/SalesInvoiceEvidenceService.cs`
- `src/Rbos.Api/appsettings.json`
- `web/src/SalesInvoiceCapture.tsx`
- `web/src/GenerateInvoice.tsx`
- `tests/Rbos.UnitTests/AnthropicHaikuClientTests.cs`
- `tests/Rbos.UnitTests/SalesInvoiceCaptureContractTests.cs`
- `tests/Rbos.UnitTests/Rbos.UnitTests.csproj`

Historical note: the initial Phase 1 implementation branch was created from its then-current `main`. PR #131 was subsequently merged. The separate pilot branch now contains the live runner, sanitized report and documentation; no PR was opened for it and no merge/deployment was performed.

## 4. Complete extraction flow traced

1. **Frontend intake:** `SalesInvoiceCapture.tsx` accepts JPEG, PNG, WebP or PDF up to 8 MiB. It calls `apiBinary` synchronously, requires a returned `sourceDocumentId`, then forwards only `extraction`, `warnings`, `reviewIssues`, document ID and MIME type to `GenerateInvoice.tsx`. It does not consume provider-comparison metadata.
2. **API upload:** `SalesInvoiceCaptureEndpoints.cs` enforces the 8 MiB request limit, resolves the authenticated user and tenant, reads the multipart/body bytes, checks MIME and file signature, and stores the original source through `SalesInvoiceEvidenceService` before starting extraction. Buffers are zeroed after use.
3. **Provider orchestration:** `SalesInvoiceCaptureService.ExtractAsync` applies a 25-second bounded total provider budget. Haiku, enabled Gemini and enabled Groq readers run concurrently against the same original bytes. Haiku wins whenever its extraction passes the structural usable-lines predicate; otherwise Gemini wins if usable, then Groq. Backup-derived drafts are marked for review.
4. **Haiku retry:** `ExtractWithHaikuRetryAsync` allows two attempts, each with a bounded attempt token (default 12 seconds, clamped to 5–12). It retries one transient Anthropic status/network failure or an internal attempt timeout. Non-transient 4xx errors, refusal, malformed JSON and incomplete structured output do not get a second attempt. External request cancellation propagates.
5. **Exception/fallback behaviour:** Haiku attempt timeout is converted by `RunHaikuAttemptAsync` to provider status `timeout` when the caller's HTTP request itself was not cancelled. A transient first attempt followed by a second attempt timeout therefore reaches provider selection and may select Gemini. If the original HTTP request is cancelled, cancellation is not converted to fallback. Provider failures do not expose raw bodies in ordinary logs.
6. **Validation and result:** `NormalizeForReview` normalizes bounded fields and provenance. `BuildReviewIssues` checks missing header/line values, date shape, positive quantity/rate, discount bounds, serial count/duplicates, identifier duplicates, IMEI check digit, simple line arithmetic, subtotal+tax and line-sum consistency. It warns without auto-correcting. The initial `HasUsableLines` predicate is intentionally weaker: one line with description/model and a positive quantity/amount is enough to call a provider result usable; this does not prove row completeness.
7. **Frontend review/posting:** `GenerateInvoice.tsx` stores the editable extraction and review issues, shows warnings/field issues, lets the operator edit extracted rows, then transfers reviewed lines into the existing manual bill flow. The existing sale POST and server-side posting rules remain the authority. Discard calls the evidence discard endpoint. No extraction response posts a sale.

## 5. Phase 1 implementation on the working branch

### Files changed

- `src/Rbos.Api/Application/AnthropicHaikuClient.cs`
  - Captures raw input byte count, base64 document byte count and serialized JSON request-body byte count.
  - Returns stop reason and request-size telemetry with the parsed extraction and token usage.
  - Logs model, media type and request sizes without logging image bytes, base64, prompts, extracted values or raw provider responses.
  - Preserves a safe provider error type and logs incomplete stop reasons.
  - Adds a local preflight for the direct Anthropic API's 10,000,000-byte base64 image ceiling. Oversized image payloads are rejected before the HTTP request rather than knowingly sending a request that exceeds the per-image limit. PDFs are not subject to this image-only check.
- `src/Rbos.Api/Application/SalesInvoiceCaptureService.cs`
  - Adds explicit schema version `sales-invoice-schema-v1`.
  - Logs input bytes/MIME, prompt/schema versions, Haiku model, the fact that no effort override is sent (`not_specified_model_default`), shadow activation flags, provider statuses, selected provider, timings, retry attempts/outcomes, request/token metadata, validation issue count and field paths, final state and trace ID.
  - Makes the final second-attempt timeout path explicit: internal attempt timeout is logged and rethrown to the outer provider boundary; external cancellation is preserved.
- `tests/Rbos.UnitTests/AnthropicHaikuClientTests.cs`
  - Adds assertions for stop reason and request-size telemetry.
  - Adds a no-network test that rejects an image whose base64 representation exceeds the direct API per-image ceiling.
- `tests/Rbos.UnitTests/SalesInvoiceCaptureContractTests.cs`
  - Adds a regression test for first-attempt transient failure followed by second-attempt timeout, asserting the timeout status and enabled Gemini fallback selection.

### Not implemented yet

- Secure persistence of raw model responses for offline replay. Raw responses can contain customer/business-sensitive content. There is no approved, verified secure replay store and retention policy in the current implementation. Do **not** put raw responses into ordinary logs, Git, CI artifacts or an unreviewed database field.
- Image width/height/dimension telemetry. The current request path records MIME and byte sizes but does not decode dimensions. Anthropic's published maximum image dimensions are 8,000 × 8,000; the current upload path does not pre-validate those dimensions.
- An immutable per-extraction telemetry record joining every attempt, raw response, final extraction and validation result in a restricted replay store.
- A reproducible cost calculation. Token counts are captured where providers return them, but a date-stamped price schedule and complete per-attempt cost calculation have not been added.
- A human-label adjudication workflow. The 11-image Haiku-only pilot runner and sanitized result report were added on the dedicated pilot branch; no raw response replay store was added.

## 6. Deterministic validation baseline

The current implementation already has inexpensive deterministic checks in `BuildReviewIssues`; Phase 1 did not add speculative correction or change accounting rules.

Covered today:
- Missing invoice number, date, customer name/mobile and total.
- Date must be normalized to `yyyy-MM-dd`.
- Missing product description/model, non-positive quantity and missing/non-positive selling rate, while preserving explicit source `not_present` rate status.
- Discount greater than quantity × unit price.
- Serial count greater than quantity, invalid serial formatting and duplicate serial/identifier across rows.
- IMEI check digit only when the identifier is classified as IMEI.
- Simple quantity × unit price versus line amount mismatch when no discount/GST explains it.
- Subtotal + tax versus total and sum of line amounts versus subtotal, with a one-rupee tolerance and warning language that allows discounts/rounding.

Known measurement gaps:
- These checks detect selected inconsistencies; they do not establish that a value matches the source.
- The structural usable-lines predicate can accept an incomplete multi-row invoice.
- Row omissions/extra rows cannot be measured without a verified physical-row gold label.
- No generic auto-correction was introduced. Existing sale calculations/posting remain authoritative.

## 7. Benchmark methodology, corpus and data handling

### Existing corpus status

- Existing register: `docs/quality/handwritten-sales-bill-benchmark-register-v1.csv`.
- Existing gold-label template: `docs/quality/handwritten-sales-bill-gold-labels-template-v1.csv`.
- Existing result template: `docs/quality/handwritten-sales-bill-run-results-template-v1.csv`.
- The historical register records 11 received source bills: S01–S09 Monika Electronics and S10–S11 Anil Sports & Stationery.
- Seven historical app-output comparisons are recorded: MONIKA-001–005 and ANIL-001–002. Their source descriptions, uncertain characters, row counts and totals are explicitly provisional. The gold-label status for the source register remains `pending`; there is no verified gold set and no valid numeric accuracy result.
- S06–S09 were explicitly excluded from the earlier seven-case comparison cohort by the prior user decision. Preserve that historic exclusion for app-output comparisons; do not silently relabel those cases as prior baseline runs.
- Source images are not in Git as plaintext. The encrypted S01-S11 bundle is present at `experiments/handwritten-bill-benchmark/private-dataset-v1.enc`; the pilot workflow decrypted and verified it in ephemeral runner storage, then removed the plaintext. The 2026-11-29 Haiku-only execution is recorded in the linked pilot report.

### Target benchmark and split

- Target 50–100 distinct invoices, including handwritten, printed and mixed Hindi/English bills; multiple Indian retail layouts; different physical row counts; single/multi-page documents where relevant; and clear, rotated, low-light, blurred and compressed phone photos.
- Keep the existing 11-case corpus as a historical development/regression cohort, not as a verified holdout.
- For the new labelled cohort, freeze a stratified 80/20 development/holdout split **before** any Phase 2–4 tuning. At 50–100 total cases, holdout size is 10–20. Assign stable opaque IDs; do not expose holdout labels to implementers until Phase 5.
- Each source document needs a manual transcription of every physical row in source order and all measurable header/financial fields. Record verbatim and normalized values separately. Use the statuses `verified`, `uncertain`, `unreadable`, `not_present`, `not_applicable`, `pending`.
- Two human reviewers independently label critical fields and row boundaries; resolve disagreements through an adjudicator. Preserve reviewer IDs and UTC timestamps. Exclude uncertain values from exact-match scoring; unreadable and not-present fields remain explicit negative/inventory labels.
- Exclude customer name, mobile, address, GSTIN, signatures and other personal identifiers from benchmark labels and from any external-model payload unless a separately approved requirement makes a field indispensable. Mask these regions on derived provider copies; preserve the original only in its separately controlled source-evidence store.
- Do not use model agreement, model confidence, valid JSON or plausible output as gold truth.

### Reproducible metrics

Report separately for Haiku-primary selections and each selected fallback:
- Critical-field exact match: invoice number, date, quantity, unit rate when present, line amount, subtotal, tax and printed grand total.
- Product-row precision/recall and row completeness/omission rate, using physical rows and source order.
- Verbatim description character error rate, reported separately from exact match.
- Identifier exact match and duplicate/row-attribution errors.
- Silent critical error rate: incorrect critical values with no corresponding review issue/warning.
- Validation detection rate and false-positive rate against adjudicated labels.
- Transport/structured success rate and fallback frequency by provider/error class.
- Per-attempt and end-to-end p50/p95/p99 latency; input/output tokens; actual cost using the price schedule valid on the run date.
- Publish denominators and label coverage; do not pool unverified/uncertain fields into the accuracy denominator.

### Secure storage and retention requirements

- Never commit original or unredacted customer bills, labels containing PII, raw provider responses, credentials or base64 to Git.
- Keep originals in the existing tenant-scoped evidence lifecycle; benchmark copies must be separately approved, encrypted at rest and in transit, access-logged and private. Use opaque sample IDs and keep the ID-to-source mapping separate from labels/results.
- Only the programme owner and explicitly assigned label reviewers should have least-privilege access. No public links, general developer access, GitHub Actions artifacts or broad shared drives.
- Store redacted provider-input copies and labels in a private restricted location. Remove customer names, phone numbers, addresses, GSTINs, signatures and unrelated personal data before any external provider call. Preserve only the fields required for the agreed extraction benchmark.
- Proposed retention for derived benchmark images, labels and raw replay responses: delete within 90 days after Phase 5 acceptance, or earlier on source-owner deletion request; legal/business policy may require a shorter period. This is a proposal, not an activated retention policy. Obtain owner/business approval and verify deletion capability before collecting or storing new data.
- Raw model response retention remains disabled until the secure store, encryption, tenant/access boundary, audit trail and deletion process are implemented and approved.

## 8. Reliability findings

### Haiku second-attempt timeout

- Code inspection shows the second attempt timeout is caught at the outer `RunHaikuAttemptAsync` boundary when the original HTTP request has not been cancelled. It is reported as Haiku `timeout`, after which the provider selector can choose enabled Gemini/Groq fallback. External request cancellation still propagates.
- A focused regression test was added for a first transient 502 followed by a second-attempt timeout and a successful enabled Gemini fallback.
- **Test status:** the dedicated 11-image live runner executed successfully. It reproduced two second-attempt timeouts on S10/S11. The separate deterministic service regression test for first-attempt transient failure followed by second-attempt timeout should still be run in the appropriate focused suite.

### Large Anthropic image requests

- RBOS accepts raw uploads up to 8 MiB. The Anthropic client base64-encodes the complete image and embeds it in JSON.
- Base64 expansion is approximately 4/3: an 8 MiB source becomes approximately 10.67 MiB of base64 before JSON overhead.
- Current official Anthropic direct API documentation specifies a 10 MB base64-encoded per-image ceiling, an 8,000 × 8,000 pixel maximum dimension and a 32 MB standard Messages request ceiling. See [Anthropic Vision limits](https://platform.claude.com/docs/en/build-with-claude/vision#request-limits) and [Anthropic API request limits/errors](https://platform.claude.com/docs/en/api/errors#request-size-limits).
- A 5 MB raw photo encodes to about 6.67 MB and is below the per-image byte ceiling. The size-based boundary is approximately 7.5 MB raw (exact threshold depends on provider MB interpretation); the current 8 MiB upload ceiling admits images that exceed it.
- The Phase 1 branch adds a conservative 10,000,000-byte base64 preflight. Such an image is rejected locally before the Anthropic HTTP request; the service classifies the Haiku attempt as failed and may use the already-enabled fallback. The original upload/evidence remains unchanged.
- This establishes a deterministic request-size boundary, not the cause of any historical HTTP 400. No historical Anthropic production request logs or request IDs were available here. An 8,000 × 8,000 dimension violation remains possible because dimensions are not currently inspected. The exact historical >5 MB failure cause is therefore unproven.

### Fallback contamination and runtime flags

- The main `appsettings.json` sets Gemini shadow enabled and Groq shadow disabled. Gemini can run in parallel with Haiku and can be selected if Haiku is unusable.
- The service records Haiku/Gemini/Groq statuses, selected provider and latency. Phase 1 adds clearer retry and selection telemetry.
- This is enough to distinguish provider selection for newly instrumented requests, but there is no verified benchmark traffic or production log sample to quantify fallback contamination.
- Actual Cloud Run environment values, runtime Anthropic credential availability, Gemini account tier/quota and production activation flags were not verified. Do not infer them from repository defaults. No live provider call or production config change was made.

## 9. Tests, CI and release status

Tests added/updated:
- Anthropic client request-size and stop-reason telemetry assertions.
- Preflight rejection for an encoded image above the Anthropic per-image limit, asserting no HTTP request is sent.
- Second Haiku attempt timeout followed by Gemini fallback selection.

Existing focused tests inspected:
- Anthropic request schema, image/PDF content block, token usage, safe HTTP 400 diagnostics and credential fallback.
- Provider selection priority, shadow activation flags, comparison privacy, concurrency, prompt version, schema and validation behaviour.

**Execution status (latest evidence at the top of this handover is authoritative):**
- GitHub Actions #46233527562 and #46233622788 ran `AnthropicHaikuClientTests`: **9 passed, 0 failed**. These tests are mocked and make no provider calls.
- S10/S11 instrumented diagnostic run #46233256629 compiled and executed the selected live integration test; the test harness passed, but both sample extractions timed out before response headers. This is an operational failure finding, not an extraction pass.
- No general `rbos-ci` suite was triggered. The exact-head focused client tests passed 9/9, and the separate `SalesInvoiceCaptureContractTests` transient-first-attempt/second-timeout fallback regression passed 1/1; the combined focused run passed 10/10 in Actions run #46234508422.
- No merge, deployment, production config/secret/IAM change, provider activation change or database migration was performed.

Focused test commands:
```bash
dotnet test tests/Rbos.UnitTests/Rbos.UnitTests.csproj --configuration Release --filter FullyQualifiedName~AnthropicHaikuClientTests
dotnet test tests/Rbos.UnitTests/Rbos.UnitTests.csproj --configuration Release --filter FullyQualifiedName~SalesInvoiceCaptureContractTests
```

## 10. Phase 1 completion ledger

| Requirement | Status | Evidence / remaining work |
|---|---|---|
| Locked five-phase plan preserved | Done | Programme unchanged |
| Read workflow/design/decision/handover docs | Done | Section 3 |
| Trace full extraction flow | Done | Section 4 |
| Basic deterministic validation | Existing implementation verified | Section 6; no accounting changes |
| Haiku request size, stop reason, schema/config and retry telemetry | Implemented and covered by focused client tests | PR #131 plus diagnostic branch; 9 client tests passed; combined exact-head suite 10/10 |
| Per-attempt/fallback/validation logs | Implemented; response-header/body phase timings added | S10/S11 run confirms cancellation before headers; combined client/fallback suite 10/10 passed |
| Secure raw response storage for replay | Not implemented | Still requires approved restricted store and retention/deletion policy; raw responses not retained |
| Source image dimensions | Implemented for PNG/JPEG/WebP header inspection | Pilot emitted source dimensions; no image transformation performed |
| Existing 11-image pilot cohort | Executed | S01–S11 integrity verified and Haiku-only extraction run completed; larger 50–100 cohort is future aspiration, not a closure gate |
| Human-verified labels and holdout | Pending | Independently adjudicate S01–S11; 11-image pilot has no statistically meaningful or untouched 20% holdout |
| Haiku/fallback baseline metrics | Haiku operational baseline measured; accuracy pending | 9/11 Haiku responses, 2/11 timeouts; Gemini/Groq baseline not run; exact-match accuracy awaits gold labels |
| Second-attempt timeout regression | Passed | `HaikuSecondAttemptTimeout_IsReportedAndSelectsEnabledGeminiFallback`; run #46234365741 1/1 and combined run #46234508422 10/10 |
| Large-image boundary | Code guard and test executed | AnthropicHaikuClientTests passed; historical HTTP 400 root cause remains unproven |
| Full `rbos-ci` / merge / deployment | Not run / not authorized | Targeted no-cost/focused workflows only; no full CI, PR, merge or deployment |

## 11. Known limitations and decisions

- Do not change the primary model, effort setting, prompt semantics, provider order, UI, accounting/posting rules, tenant isolation or evidence lifecycle as part of Phase 1.
- No image cropping or image preparation was implemented. Phase 2 remains the first place to change image inputs.
- The new `sales-invoice-schema-v1` is a telemetry identifier for the current schema contract, not a schema redesign.
- The 10,000,000-byte base64 guard is an Anthropic image-only boundary. Do not apply it to PDFs or silently compress/crop originals.
- The raw response must not be logged. Secure replay storage is an explicit outstanding acceptance item, not something to work around with logs.
- Provider comparison/peer agreement is diagnostic only and never replaces human labels.
- No baseline accuracy percentage, silent-error rate, row-completeness score, latency percentile or cost claim is valid until a labelled benchmark is frozen and actually run.
- Gemini Free Tier data-use approval is documented in PR #126, but account tier/quota and current production runtime configuration still need separate verification before interpreting any live data.
- Do not run CI, merge or deploy without explicit instruction.

## 12. Complete instructions for Phase 2

**Phase 2 objective:** evaluate image preparation and intelligent cropping against the Phase 1 baseline, using the locked strategy: original full-page context plus separate header, product-table and footer/totals crops.

Before Phase 2 implementation:
1. Re-read `docs/ux/RBOS-UI-UX-WORKFLOW.md`, this handover, the accuracy programme, the V2 design and parallel-vision handover from current `main`.
2. Verify current branch/main/PR state and inspect the exact current `SalesInvoiceCaptureService`, `AnthropicHaikuClient`, Gemini/Groq adapters, source-evidence persistence and tests. Do not assume the Phase 1 branch has been merged.
3. Close the Phase 1 gaps first: run the focused timeout/fallback regression test; independently adjudicate S01–S11 labels; document the absence of a statistically representative holdout (the 50–100 sample target is deferred future expansion, not a prerequisite); decide whether secure raw-response replay is necessary and approve a restricted store/retention policy before enabling it; complete the privacy/telemetry review; and record the Haiku-only operational baseline separately from any future fallback run. Do not change prompts, image inputs or effort until this phase exit decision is documented.
4. Preserve the original uploaded bill bytes and current evidence lifecycle immutably. Never overwrite original evidence with processed images.
5. Build a deterministic, testable image-preparation component that can report source dimensions, orientation, output dimensions, encoding, byte sizes and transformation decisions. Keep derived images transient/model-input artifacts unless separately approved.
6. Implement the approved input strategy: send the full original page **and** distinct header, product-table and footer/totals crops. Full page must accompany every crop set; crops supplement, never replace, page context. Do not assume fixed row positions; derive regions from page geometry/layout and handle overlap conservatively.
7. Preserve page ordering and multi-page semantics. Do not crop across page boundaries or lose row continuation context. A missing/uncertain region must not be silently omitted.
8. Evaluate orientation correction, deskew, conservative enhancement, resizing, JPEG/WebP encoding quality and crop overlap as controlled variables. Never blindly upscale blurry/low-resolution photos. Inspect actual derived images.
9. Keep provider/model, prompt version, schema version, effort, validation and provider-selection policy fixed. Do not change prompt/schema, Haiku effort, provider order, fallback semantics, UI, accounting or posting rules in Phase 2.
10. Compare full-page-only against full-page-plus-header/table/footer crops on the same 11 development samples, with identical provider settings and adjudicated labels. The current 11-image cohort has **no untouched holdout** and is not statistically representative; report only pilot-cohort comparisons and do not claim holdout accuracy. A future holdout can only be created if a separate new cohort is supplied and approved.
11. Report per-sample exact critical-field accuracy, row precision/recall/completeness, silent errors, fallback frequency, input/output dimensions and bytes, per-attempt/total latency, tokens and cost. Include negative cases where crops reduce context or split rows.
12. Add focused unit/contract tests for crop geometry, orientation, boundaries, multi-page handling, row-order preservation, missing regions, source immutability and provider request assembly. Run local focused tests; do not run CI unless explicitly asked.
13. Update this handover with exact branch/commit, files changed, test results, benchmark sample IDs, comparison results, risks and the chosen image-preparation settings. Do not merge or deploy without separate authorization.

**Phase 2 acceptance:** the complete-page-plus-regions pipeline must be deterministic, preserve the original evidence, have reproducible benchmark comparisons and show measured benefit without a material increase in silent errors. If no improvement is demonstrated, retain the simpler full-page path and document the evidence.


## 11. Historical live execution checkpoint — 2026-11-29 (superseded by the latest Phase 1 execution at the top of this file)

### Repository state verified

- Current `main`: `16b7d3ba05b1d45dbf9da48bdbf58a5a31ae4a41`.
- Current Phase 1 branch head: `389f1fa59daf2ed7ac16370797e136383696712c`.
- The feature branch is 11 commits ahead of `main`, zero commits behind; its Phase 1 code commit remains `9e366144d838b46baba11120c54945b9c2a6e403`, followed by handover-only updates.
- No PR exists for this branch. No CI, merge, deployment, production configuration change or provider request was initiated.
- PRs #125, #126 and #127 are merged into current `main`. PR #126 records the owner's approval of Gemini Developer API Free Tier data-use terms for the experiment and the enabled repository shadow flag. The actual Google AI Studio account tier, model entitlement and quota are still unverified; repository appsettings is not proof of production Cloud Run configuration.

### Benchmark source availability and existing automation

- A recursive Git tree inspection found no S01–S11 source photographs or benchmark image archive in the repository. The only invoice-like image under Git is the unrelated E2E fixture `web/e2e/test-invoice.png`; it is not the handwritten source corpus.
- This was an initial availability checkpoint and is superseded. The user re-supplied all 11 originals; they are now mapped one-to-one to S01–S11 using the exact byte lengths/dimensions in the verified encrypted dataset. The mapping is documented in `handwritten-sales-bill-source-mapping-and-review-notes-2026-11-29.md`.
- The first-pass 203-field/row label CSV is `handwritten-sales-bill-first-pass-label-review-2026-11-29.csv`; 80 entries are pending, 81 uncertain and 42 not-present. No field is marked verified. The historical seven app-output comparisons remain provisional and distinct from the complete 11-image pilot cohort.
- Original camera photos remain outside Git as plaintext. Only the AES-256-GCM encrypted dataset is stored in the public repository; it is decrypted on an ephemeral runner and deleted after execution. Do not mistake encrypted-ciphertext availability for an approved private source/replay store.
- The existing `.github/workflows/handwritten-bill-model-benchmark.yml` is not an acceptable Phase 1 baseline as-is: it downloads exactly 11 samples, runs Haiku 5.5 followed by Gemini 3.8 Flash sequentially, and its manual input explicitly authorises up to 22 paid requests. Current `main` instead uses the shared Gemini Hydrogen model for the shadow reader. The workflow produces extracted-field/metrics artifacts with seven-day retention; that is not an approved secure replay store. It was not run.

### Phase 1 implementation and evidence status

- The existing Phase 1 branch code adds Anthropic input/base64/request-body byte telemetry, stop-reason/token capture, safe HTTP diagnostics, a preflight guard for base64-encoded images above 10,000,000 bytes, prompt/schema identifiers, provider statuses/selection, retry/timeout outcomes, timings and final validation-state logging.
- The existing inexpensive deterministic review checks were confirmed in the service. They warn on selected missing/implausible/inconsistent fields and do not silently correct values or bypass the normal sale-posting gate.
- Gemini and Groq clients already emit token-usage logs, but the service does not consolidate all provider attempt metadata into one immutable, extraction-correlated replay record. No raw-response persistence, secure replay store, retention/deletion enforcement, dated per-attempt cost calculator or full accuracy report is implemented. PNG/JPEG/WebP source dimensions are now read from image headers and included in pilot telemetry; the original source bytes are not transformed.
- The 10,000,000-byte base64 preflight makes an image-size rejection deterministic. Source dimensions are now captured for PNG/JPEG/WebP, but there is not yet an 8,000×8,000 dimension rejection guard. No historical Anthropic request IDs/logs were available to prove the cause of the reported HTTP 400s.
- The second internal Haiku attempt timeout is classified as a provider timeout when the original caller request has not been cancelled, allowing the existing fallback selector to proceed. The regression test for transient first-attempt failure followed by second-attempt timeout passed in Actions run #46234365741 (1/1) and again in combined focused run #46234508422.
- Focused client tests passed 9/9 in Actions runs #46233527562 and #46233622788. The timeout/fallback contract test passed 1/1 in #46234365741. The combined exact-head focused suite passed 10/10 in #46234508422. No full repository `rbos-ci` workflow was run.
- A Haiku-only 11-image pilot is measured (9/11 structured extractions, 2/11 timeouts). No Gemini/Groq output comparison or live fallback accuracy baseline was run; the mocked fallback selection regression passed.

### Privacy and approval gates

- The 90-day derived-data/raw-response retention stated earlier in this handover remains a proposal, not an approved retention policy. Do not persist raw responses until the owner/business retention decision, encryption, least-privilege access, audit trail and deletion capability are approved and verified.
- PR #126 documents approval of Gemini Free Tier data-use terms for the experiment; actual account tier, model access and quota still need verification in Google AI Studio before assuming zero-cost or making live calls.
- This was a historical checkpoint before the user-approved 11-image Haiku pilot. Subsequent live calls are recorded above: the 11-image pilot plus two S10/S11 diagnostic reruns. Cumulative reserved exposure for the two additional reruns was US$0.64 of the approved US$1.00, but actual charge is unknown because timed-out calls returned no usage. No production endpoint/configuration was changed.

### Phase 1 exit decision

**Phase 1 remains in progress and has not met its exit criteria. Phase 2 image-processing implementation and accuracy tuning must not start yet.**

The remaining evidence gates are:
1. The 11 original images are now available, mapped and included in the operational pilot. Do not request 50–100 invoices as a prerequisite; this is the owner-approved 11-image cohort. It has no untouched holdout and supports no statistically representative accuracy claim.
2. Obtain independent owner/second-reviewer adjudication of the 203-entry first-pass draft. Resolve S03 date/total, S10 printed total/row boundaries, S11 row boundaries and all unclear product descriptions/model/identifiers. Keep uncertain/unreadable/not-present states explicit.
3. Decide whether the programme truly requires raw-response replay for this pilot. If required, obtain approval for the restricted store, data sharing, retention and deletion policy, then implement and review encryption/access/audit controls. Until then raw responses remain unretained; do not use ordinary logs or CI artifacts as a shortcut.
4. Complete a privacy/telemetry review of the phase timing logs and the public encrypted-bundle/key separation. Source dimension metadata is now captured for raster inputs. Do not change image preparation, prompt/schema, model or effort yet.
5. Haiku-only operational baseline is recorded. No live Gemini/Groq fallback baseline was run; the mocked fallback selection test passed. Decide whether a separate provider fallback run is necessary and authorise it explicitly before any further provider calls.
6. Make an explicit Phase 1 exit decision with the above limitations. Phase 2 remains gated until this review is complete.

Do not claim accuracy, reliability closure or Phase 1 completion until those gates have evidence.


### Source image receipt update — 2026-11-29

The owner supplied the final missing image for the current 11-bill batch. The complete batch is now visually available in this conversation and maps to the existing IDs S01–S11; no new IDs are created. The final upload is S10 / ANIL-002 (bill no. 468), not a twelfth sample. Its printed TOTAL box appears to show ₹10,020; the separate handwritten ₹10,000 note near the signatory is a different source region and must not overwrite the total. The item table is dense and soft-focused; source row count, verbatim descriptions, quantities, rates and line amounts remain pending human transcription/adjudication.

The 11 images are sufficient to start a **small preliminary development-batch review**. They are not sufficient for a statistically reliable benchmark or the originally planned untouched 20% holdout. Treat any single-review transcription as provisional, exclude uncertain fields from exact-match scoring, and expand the corpus when further invoices become available. The photos remain outside Git and must be placed in an approved private store before repeatable automated benchmark runs or provider replay.


## Historical Phase 1 execution checkpoint — 2026-11-29 (superseded by the latest Phase 1 execution at the top of this file)

### 11-image pilot corpus

- All 11 source image bytes are available in the current execution container and mapped to stable IDs S01-S11: nine Monika Electronics and two Anil Sports & Stationery.
- The source images were not uploaded to Git in plaintext. The GitHub repository is confirmed **public**. An AES-256-GCM encrypted bundle and a separate key file have been created in the current execution workspace. The bundle is available to the owner as a downloadable file; the GitHub connector cannot upload binary files or set repository Actions secrets. The ciphertext still needs to be added at `experiments/handwritten-bill-benchmark/private-dataset-v1.enc`, and its 64-character hex key must be saved as repository Actions secret `HANDWRITTEN_BILLS_AES256_KEY`.
- Added crypto/decryption/integrity code, three unit tests, pinned dataset dependencies, PR code-test workflow and manual decrypt/verify workflow. The workflow does not call Anthropic/Gemini/Groq, does not upload artifacts and prints only sample IDs/dimensions/byte lengths.
- Local deterministic tests were run with Python 3.12 environment and the pinned dependency versions available in the execution environment: `python -m unittest -v` — 3 passed, 0 failed. The first run exposed a test assertion-message mismatch; corrected it and reran successfully. This is local Python validation, not GitHub Actions CI.
- Dataset encryption key is stored only in a separate local file and is not in Git. The owner must upload the encrypted bundle and configure the Actions secret before the manual integrity workflow can pass.
- As repository visibility is public, ciphertext is public. Confidentiality depends on the randomly generated 256-bit key remaining secret. Deleting the ciphertext from the latest tree does not remove it from Git history; key destruction provides cryptographic erasure.

### Benchmark labels and cohort reconciliation

- Added a provisional initial-label draft for S01-S11. It contains no customer name, phone, address or GSTIN. It is explicitly not gold truth and must not be scored until independent review/adjudication.
- Corrected S03 provisional amount from the register's obvious 750 typo to 7500, retaining an uncertainty note.
- Reconciled S06-S09: these are included in the 11-image pilot dataset. Their earlier exclusion was from the historical seven-case app-output comparison only; no historic app output exists for them. They remain in the pilot dataset and are not falsely marked excluded from all evaluation.
- S10 / ANIL-002: main TOTAL box provisionally ₹10,020; separate signatory-area note provisionally ₹10,000. Keep these distinct. S10 and S11 item-level labels remain incomplete.

### Current extraction architecture and provider safety

- Current V2 source-of-truth is Haiku 5.5 primary, with Gemini 4 Hydrogen and Groq Qwen 3.8 27B parallel shadow readers behind explicit flags; no production flags are changed by this work.
- Real customer bills must not be sent to Gemini Free Tier; V2 requires approved paid data-use terms. Groq requires account-level Zero Data Retention before real customer invoices. The legacy Haiku-vs-Gemini runner still targets Gemini 3.8 Flash sequentially and can make up to 22 requests; it is not the current architecture and was not run.
- The synthetic Haiku smoke workflow was executed once and failed its synthetic invoice-number assertion (expected `SMOKE-001`, actual empty string) after the API key passed the missing-secret guard; this is not an authentication failure. The real 11-image Haiku-only pilot then completed with 9/11 structured extractions and 2/11 timeouts. This remains an operational pilot, not an accuracy baseline because gold labels are pending.

### Remaining Phase 1 exit gates

1. Owner adds the encrypted bundle to the feature branch at the documented path and saves the key as Actions secret; then manually runs the dataset integrity workflow.
2. Open the PR and review exact-head GitHub Actions CI; fix any code/build/test failures.
3. Obtain a second human label review/adjudication. In particular resolve S03 total, header dates/references, all S10/S11 row counts/values and ambiguous product/model/identifier text.
4. Add enough representative invoices to reach 50-100 before claiming a robust benchmark or creating the stratified untouched 20% holdout. The current 11 are a pilot development batch only.
5. Approve an explicit retention/deletion policy and implement encrypted, access-controlled raw-response replay storage. No raw model response persistence is enabled.
6. Complete image-dimension and full per-attempt telemetry correlation for Gemini/Groq, including effective config, usage, request IDs, status, retries, timing, selected provider and validation outcome.
7. Run an approved Haiku-primary baseline separately from any fallback-selected outcomes after confirming provider billing/data-use authorization. Do not run the legacy Gemini 3.8 Flash workflow as a substitute.

**Phase 1 status: partially implemented, not complete. Phase 2 remains gated.** CI, owner key setup, independent label review, secure raw-response replay, complete attempt telemetry and live baseline evidence remain outstanding.


## Dataset integrity correction — 2026-11-29

- Owner has configured repository Actions secret HANDWRITTEN_BILLS_AES256_KEY (reported by owner; GitHub does not expose secret values for read-back). The 2026-11-29 ephemeral runner successfully decrypted and verified the exact 11-image bundle.
- Cross-verification of the supplied 602,823-byte encrypted bundle succeeded locally using AES-256-GCM authentication. The ZIP contains exactly S01-S11 and a manifest; every image SHA-256, byte length and dimension matches the manifest.
- The image payloads are WebP, despite the ZIP members being named .jpg. The validator now detects actual image format from bytes, accepts JPEG/PNG/WebP, checks dimensions and byte lengths, and extracts using the correct extension without recompressing source bytes.
- The encrypted bundle is added to this Phase 1 PR branch as experiments/handwritten-bill-benchmark/private-dataset-v1.enc by reusing the existing ciphertext Git blob; it is not re-encrypted.
- Local dataset tests: 4 passed, 0 failed. The actual encrypted 11-image bundle was decrypted and verified locally; all 11 are WebP. No image content or key is emitted by test output.
- The dataset integrity workflow was manually run after PR #131 merged: Actions run #46229214507 completed successfully. It performs no provider calls. The separate Haiku 11-image run is Actions run #46231168653 and is documented above.
- The 11-image pilot is an operational Haiku baseline, not an accuracy-scored benchmark. The first-pass labels remain pending/uncertain, and the 11-sample cohort has no untouched holdout or statistical accuracy claim. Phase 1 remains in progress; Phase 2 remains gated.

## Historical CI follow-up — 2026-11-29 (superseded by the latest Phase 1 execution at the top of this file)

- PR #131 is merged to `main` at `4c5330fabd0db99c21ef16aaf7a6105fe909dc83`. The pilot harness/results are on `experiment/phase1-haiku-11-image-run-20261129`; this branch is being prepared for review. No production deployment was performed.
- The first dataset-code CI run (#46228477524) failed only because the validator error text said “11 JPEGs” while the test expected the format-neutral “11 images”. The archive itself decrypted and validated in the first two tests; the failure was an assertion-message mismatch, not a cryptographic or image-validation failure.
- Corrected the validator message to be format-neutral in commit `9bb558bb9079af3761daf988ecd5f8d21e0b6276`.
- Follow-up dataset integrity PR run #46228724701 completed successfully: dataset unit tests passed and the tracked-plaintext guard passed. The decrypt-and-verify job was skipped because this was a pull-request event; the manual `workflow_dispatch` job has not yet been run.
- The regular RBOS CI run #46228724710 is still in progress at this checkpoint. Frontend job passed; backend and PostgreSQL integration jobs are still running. Do not report full CI as green until both finish successfully.
- The GitHub Actions secret is reported by the owner as configured; secret values cannot be read back. After PR #131 is merged to make the workflow available on the default branch, the owner must run “Handwritten sales-bill dataset integrity” manually with `verify_encrypted_dataset=true`. That verifies the actual repository ciphertext with the configured secret on an ephemeral runner.
- This integrity workflow performs no model/API calls, uploads no artifacts and does not produce an accuracy baseline.
- Phase 1 remains incomplete: the 11-image pilot labels are pending human adjudication; timeout root cause and full privacy/telemetry review remain open; secure raw-response replay remains disabled. A larger 50–100 corpus is aspirational for future statistical confidence, not a blocker to use the existing 11-image pilot. Phase 2 remains gated.
