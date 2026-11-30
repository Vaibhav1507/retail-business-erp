# Handwritten sales-invoice accuracy improvement programme

**Status:** User-approved, locked five-phase programme; Phase 1 closed by owner acceptance; Phase 2 in progress with production integration and safety blockers; performance-only pilot executed but accuracy validation not established; Phases 3–5 not started and gated  
**Approved:** 2026-11-29  
**Repository:** `Vaibhav1507/retail-business-erp`  
**Scope:** Existing synchronous handwritten customer sales-bill import in Generate Invoice (`#/sell/bill`)  
**Programme owner:** RBOS product owner  
**Execution model:** One phase per separate ChatGPT conversation, using the self-contained kickoff prompt in this document.

> This is a follow-on accuracy programme, not a rewrite of the current V2 release. The current provider, privacy, review/posting and UX contracts remain in force unless a phase explicitly evaluates a bounded change and records its evidence. This document records the user's later approval of the five-phase programme on 2026-11-29. It does not itself authorise paid provider calls, production configuration changes, merging, deployment, or changes to customer-data sharing. Every phase must respect the current V2 design and its Free-tier/privacy gates.

## Live delivery checkpoint — 2026-11-30

- Phase 1 remains closed by explicit owner acceptance of the 11-image pilot limitations.
- Phase 2's image-preparation component, deterministic variant selectors and benchmark harness exist on PR #133, but **engineering closure is not established**: the production `SalesInvoiceCaptureService` still passes the original upload to Haiku, Gemini and Groq and does not invoke `SalesInvoiceImagePreparation`.
- The Phase 2 performance-only run has now executed successfully (66/66 sample–variant rows; USD 1.58 reserved exposure; USD 0.079140 returned-usage estimate). It produces no accuracy, exact-match, row-completeness or silent-error evidence.
- The initial independent review confirms additional PDF, EXIF, provider payload, redaction-test and reviewer-identity gaps. Actual redaction completeness, provider limits/retention terms and runtime compatibility remain unverified.
- PR #133 remains open/draft; no formal PR review is submitted. Do not start Phase 3 until Phase 2 engineering and its documented evidence gates are met or the product owner explicitly records a changed exit decision.
- No prompt/schema/effort tuning, validation redesign, UI change, provider-order change, provider flag/configuration change, production change, merge or deployment is authorised by this status update.

## Owner-approved Phase 1 pilot cohort clarification — 2026-11-29

For the current Phase 1 execution and closure, the user explicitly selected the **existing 11 source images S01–S11** as the complete pilot cohort. Do not ask the user to supply 50–100 invoices again, and do not block use or pilot closure on obtaining additional invoices. The 50–100 sample target above is a future aspiration for broader statistical confidence, not a prerequisite for this 11-image pilot.

Use the full 11-image cohort for the Phase 1 operational/reliability baseline. Keep the historical seven app-output comparisons distinct and preserve the S06–S09 historical exclusion from those old comparisons. The 11-image pilot has no untouched holdout and must not be presented as statistically representative. Accuracy percentages require independently verified human labels; until labels are adjudicated, report only extraction success, field-presence, row-count, validation, reliability, latency and cost observations.

All other Phase 1 privacy, evidence, retention, deterministic-validation and human-review rules remain unchanged.
## 1. Read these source-of-truth documents first

Every new phase chat must read these from the current `main` branch before work:

1. `docs/ux/RBOS-UI-UX-WORKFLOW.md`
2. `docs/ux/handwritten-sales-invoice-extraction-v2-design.md`
3. `docs/quality/handwritten-sales-invoice-parallel-vision-handover.md`
4. `docs/quality/handwritten-sales-bill-benchmark-v2.md`
5. `docs/ux/handwritten-sales-bill-import-accuracy.md`
6. `docs/ux/invoice-handwritten-import-ux-refinement.md`
7. `docs/ux/BILLING-SALES-HANDOFF.md`
8. This programme: `docs/quality/handwritten-sales-invoice-accuracy-programme.md`
9. The continuing execution ledger: `docs/quality/handwritten-sales-invoice-accuracy-handover.md` (created with this programme; update it after every phase).

Read any newer linked document that supersedes one of these. Verify current `main`, open PRs, code, tests and runtime configuration from live sources. Do not assume the SHAs, PR state, deployment state, provider activation or file paths in older notes are still current.

## 2. Locked five-phase plan

The order and boundaries below are locked. Do not redesign or renegotiate the programme between phases. Record implementation constraints and evidence in the handover; do not silently expand scope.

### Phase 1 — Baseline, instrumentation and reliability

**Goal:** Establish a trustworthy, reproducible baseline before changing image handling, prompts, schemas or inference settings.

- Build a representative benchmark of 50–100 invoices where suitable source material can be lawfully and safely obtained. Keep 20% as an untouched holdout. Preserve the existing seven-case regression cohort and its verified/unverified label status; do not treat provisional labels as ground truth. Do not fabricate missing source documents or commit real bills/PII to Git.
- Define secure storage, redaction, access control, retention and deletion for source images and labels. Keep customer names, mobile numbers and addresses out of benchmark payloads unless explicitly approved and genuinely required.
- Add basic deterministic validation needed to measure silent errors before the baseline. Preserve the existing human-review and sale-posting gate.
- Add privacy-safe instrumentation sufficient for offline replay and analysis: model/provider and effective configuration, prompt/schema version, input type/size/dimensions, timings, usage tokens, retries, stop reasons, HTTP status/error class/request ID, fallback/selection state, validation flags and final result state. Store raw model outputs only in a secure, access-controlled benchmark/replay location with an explicit retention policy; never put invoice content, raw outputs, base64, prompts containing customer data, credentials or extracted values in ordinary application logs.
- Verify (do not assume) second-attempt timeout handling and whether larger images (especially >~5 MB) trigger Anthropic HTTP 400/request-size errors and silent fallback. Check encoded payload expansion and the exact API media-type limits against current provider documentation and actual request construction.
- Measure Haiku and fallback outcomes separately. Preserve the current provider activation flags, model pins, privacy rules and fallback semantics. Do not enable new provider calls just to collect a baseline without the required approval.

**Non-goals:** No cropping or image-preparation changes; no inference-effort changes; no prompt/schema tuning beyond reproducibility; no UI redesign; no accounting/posting changes; no production rollout.

**Exit evidence:** Benchmark protocol and label status, baseline results, reliability findings, telemetry/privacy review, tests, and a clear next-phase handover. Accuracy claims must distinguish verified labels from provisional/uncertain values.

### Phase 2 — Image preparation and intelligent cropping

**Goal:** Test whether carefully prepared source regions improve handwriting/row completeness without losing full-page context.

- Preserve the original uploaded bill immutably as evidence under the existing approved evidence lifecycle.
- Evaluate the original full page together with separate header, product-table and footer/totals crops. The full page always accompanies crops; crops supplement and never replace it.
- Evaluate orientation correction, deskew, dimensions/quality, conservative enhancement, compression, crop overlap/boundaries and multi-page handling only where supported by the current contract.
- Handle varied bill layouts and page geometry robustly. Do not assume fixed row positions, and do not blindly upscale blurry or low-resolution inputs.
- Compare full-page-only against full-page-plus-region crops and image-preparation variants using identical benchmark inputs and verified labels. Keep provider, prompt/schema, inference effort and validation fixed.
- Keep derived images as transient/model-input artifacts unless a separately approved retention rule says otherwise. Never replace the original evidence.

**Non-goals:** No prompt/schema, effort, validation, UI, accounting, provider-order or fallback changes. No crop-source UI or new review screen.

**Exit evidence:** Reproducible image-preparation settings, per-sample comparison, failure cases, resource/latency impact, tests and selected image-input strategy.

### Phase 3 — Prompt/schema and effort optimisation

**Goal:** Improve source-faithful extraction while changing one variable group at a time.

**Part A — prompt and schema together**
- Using the winning Phase 2 image pipeline, improve the prompt and its corresponding structured-output schema as one versioned change.
- Cover Indian handwritten, printed and mixed Hindi/English bills; Indian number/currency formats; ambiguous digits and decimal separators; overwritten, struck-through and ditto marks; wrapped/continuation rows; row boundaries; identifier-to-row attribution; and missing, unreadable or ambiguous values.
- Preserve verbatim source descriptions and identifiers. Do not catalogue-normalise, autocomplete, infer absent values, derive a blank Rate from Amount/Quantity, or confuse annotations with labelled printed totals.
- Align schema and prompt semantics for missing/unreadable/ambiguous values and provenance states. Reject malformed or incomplete structured output.

**Part B — inference effort**
- Only after selecting the winning prompt/schema, compare supported Haiku effort settings (Low, Medium, High, XHigh, Max) on identical benchmark images/crops with all other variables fixed.
- Verify current official Anthropic model/API documentation and the exact deployed model's supported effort controls before implementing. Do not assume every label is supported.
- Do not use legacy `budget_tokens` unless current provider documentation explicitly requires and supports it. Ensure thinking plus final output fit within `max_tokens`; capture stop reasons and truncation and reject incomplete JSON.
- Select production settings using verified accuracy, row completeness, silent errors, latency, token usage and cost—not a subjective preference.

**Non-goals:** No image-pipeline, validation, UI, provider-order, accounting or posting changes.

**Exit evidence:** Versioned prompt/schema comparison, effort comparison, exact model/config, source-backed scoring, token/cost/latency results and selected configuration.

### Phase 4 — Stronger validation and review intelligence

**Goal:** Detect and explain extraction uncertainty without inventing or silently correcting source values.

- Strengthen deterministic checks for missing/implausible date, customer and invoice number; descriptions; numeric fields; physical row completeness; duplicates; serial/IMEI; currency parsing; discounts; quantity/rate/line amount; subtotal, tax and printed grand total.
- Distinguish source-read, not-present, unreadable, ambiguous, inconsistent and user-corrected states.
- Produce field-level actionable warnings and identify affected rows/fields. Use provider disagreements only as review evidence, never as proof of correctness.
- Preserve source values. Do not auto-correct, calculate missing source values, or overwrite operator edits.
- Keep the existing editable draft/review and normal sale-confirmation/posting flow. Keep the UI mobile-first and accessible; do not redesign unrelated areas.
- Preserve tenant isolation, API contracts, invoice posting, GST/tax, stock, WAC, discounts, payments and all accounting rules.
- Explicitly defer source-crop display beside a flagged field and selective re-reading of flagged regions.

**Non-goals:** No source-crop UI, selective reread, automatic posting, accounting-rule changes or unrelated UI redesign.

**Exit evidence:** Deterministic validation matrix, field-level warnings, regression tests, privacy-safe diagnostics and proof that existing sale confirmation remains authoritative.

### Phase 5 — Integrated accuracy and performance acceptance

**Goal:** Evaluate the complete pipeline against the original baseline and decide release readiness.

- Compare the final pipeline with the original baseline using the full benchmark. Keep the 20% holdout untouched until final evaluation; do not tune against it.
- Report critical-field exact accuracy, numeric accuracy, product-row precision/recall, row completeness/omissions, silent unflagged critical errors, validation detection rate, fallback frequency, success rate, end-to-end latency and cost.
- Measure the complete user-visible path: image preparation, header/table/footer extraction, parallel calls/coordinator where applicable, retries, fallback, validation and result assembly.
- Where independent region calls are used, run them in parallel only when safe; verify merge correctness, row ordering, field ownership, consistency and duplicate/omitted-row handling.
- Re-evaluate end-to-end p95 target of 12 seconds and p99 target of 25 seconds.
- Acceptance gates:
  - Critical-field exact accuracy >=98%.
  - Silent, unflagged critical-field errors <=0.5%.
  - End-to-end p95 <=12 seconds.
  - End-to-end p99 <=25 seconds.
- Do not relax thresholds to declare success. If a gate fails, explain the measured gap, confidence/label limitations and evidence-based remediation.
- Complete failure analysis and a release-readiness recommendation. Keep merge and deployment separate.

**Non-goals:** No source-crop UI, selective reread, unrelated feature expansion, merge or deployment.

**Exit evidence:** Holdout results, full metric report, latency/cost analysis, failure taxonomy, acceptance-gate result and release-readiness handover.

## 3. Cross-phase engineering and safety rules

- One phase per separate ChatGPT conversation. Each phase prompt below is self-contained and requires live repository discovery.
- ChatGPT remains the primary engineering workspace and orchestrator. Use GitHub for repository reads/writes. Do not use Lovable to edit the repository.
- Read and follow `docs/ux/RBOS-UI-UX-WORKFLOW.md`; do not use the Product Design plugin/skill for RBOS. Figma is optional. This is primarily an extraction-quality/backend programme, not a visual redesign.
- Preserve the current V2 design's synchronous endpoint, source-evidence lifecycle, human review, explicit sale confirmation, tenant/security boundaries and accounting rules.
- Preserve current provider model pins, feature flags and Free-tier/privacy gates. No real customer bill may be sent to a provider whose data-use terms/account tier have not been explicitly approved. No paid provider calls or new spend without explicit approval. Do not place keys in chat, Git or logs.
- Never enable production flags, alter Secret Manager/IAM, run production migrations, deploy, merge or change production configuration without explicit authorisation.
- Do not run CI unless the user explicitly asks. Run appropriate local focused tests and report exact commands/results. The user checks CI.
- Do not ask the user to repeat known context. Inspect current main, branch/PR state, code, tests and docs. Ask only for a genuine missing permission or material product decision.
- Do not silently modify the locked plan. If the repository's current architecture creates a conflict, record it and preserve safety gates; do not change production behaviour as an incidental part of a phase.
- Do not commit real invoices, unredacted PII, API keys, raw provider payloads or benchmark images to Git.
- Maintain the handover ledger after each meaningful step and at phase completion.

---

# 4. Standalone kickoff prompts

Copy exactly one phase prompt into a new RBOS ChatGPT conversation. Each prompt includes enough context to continue without the previous chat.

## Phase 1 kickoff — baseline, instrumentation and reliability

You are continuing RBOS work in repository `Vaibhav1507/retail-business-erp`. Execute **Phase 1 only** of the user-approved five-phase handwritten sales-invoice accuracy programme in `docs/quality/handwritten-sales-invoice-accuracy-programme.md`.

Before work:
1. Read `docs/ux/RBOS-UI-UX-WORKFLOW.md` from current `main`.
2. Read the current `docs/ux/handwritten-sales-invoice-extraction-v2-design.md`, `docs/quality/handwritten-sales-invoice-parallel-vision-handover.md`, `docs/quality/handwritten-sales-bill-benchmark-v2.md`, `docs/ux/handwritten-sales-bill-import-accuracy.md`, `docs/ux/invoice-handwritten-import-ux-refinement.md`, `docs/ux/BILLING-SALES-HANDOFF.md`, this programme and `docs/quality/handwritten-sales-invoice-accuracy-handover.md`.
3. Inspect live current `main`, all relevant open/closed PRs, code, route, provider configuration, tests, commit history and runtime/deployment evidence available through authorised tools. Verify actual current state; do not trust old SHAs or summaries.
4. Identify the exact current extraction path and effective provider/model/flags. Do not assume Haiku is enabled in production, that shadow providers are enabled, or that old implementation descriptions remain current.

Execute Phase 1 using the owner-approved existing 11-image cohort S01–S11. Do not request 50–100 invoices as a prerequisite; the larger target is deferred future expansion for statistical confidence. Retain the seven-case historical regression cohort and its provisional/verified distinctions; securely handle and redact source material; add only the basic deterministic validation and privacy-safe replay instrumentation required for the pilot baseline; verify second-attempt timeout handling and possible >~5 MB Anthropic HTTP 400/payload-expansion issues; measure Haiku separately from any fallback outcomes. The 11-image cohort is not a holdout and must not be used to claim statistically representative accuracy.

Important boundaries:
- Do not crop or preprocess images differently.
- Do not tune prompts/schemas or inference effort.
- Do not redesign UI or change accounting/posting.
- Preserve current V2 provider pins, flags, privacy/data-use gates and human-review flow.
- No provider spend or real customer-data transmission without the necessary explicit approval. Never expose credentials or raw bill content in normal logs.
- Do not run CI unless the user explicitly asks. Do not merge, deploy, change production flags/secrets/IAM or run production migrations.

Update `docs/quality/handwritten-sales-invoice-accuracy-handover.md` with current phase/status, exact branch and commit, files inspected/changed, benchmark/label/storage methodology, measured baseline, reliability findings, tests actually run, risks and a complete next-phase instruction. Do not claim an accuracy score from provisional labels. Complete the phase's evidence and handover rather than stopping at a plan.

## Phase 2 kickoff — image preparation and intelligent cropping

You are continuing RBOS work in repository `Vaibhav1507/retail-business-erp`. Execute **Phase 2 only** of the user-approved five-phase handwritten sales-invoice accuracy programme in `docs/quality/handwritten-sales-invoice-accuracy-programme.md`.

Read current `main` versions of the RBOS workflow, V2 extraction design, parallel vision handover, benchmark V2, handwritten import accuracy contract, UX refinement, Billing & Sales handoff, programme and `docs/quality/handwritten-sales-invoice-accuracy-handover.md`. Inspect live code, PRs, tests, current provider path, image formats, evidence lifecycle and Phase 1 results. Do not ask the user to paste previous results; recover them from the handover and GitHub.

Implement and evaluate only Phase 2:
- Preserve the original bill immutably under the existing approved evidence lifecycle.
- Send the full page together with separate header, product-table and footer/totals crops; full page must always accompany crops.
- Evaluate orientation correction, deskew, image quality/dimensions, conservative enhancement, compression, crop boundaries/overlap and multi-page support where the current contract permits.
- Handle variable bill layouts; do not hard-code a single template or blindly upscale blurry images.
- Compare full-page-only and full-page-plus-crops/image-preparation variants on identical benchmark samples and verified labels. Keep provider, prompt/schema, effort and validation fixed.
- Treat derivatives as transient model inputs unless a separate approved retention rule exists.

Do not change prompts/schema, inference effort, validation, UI, provider order/fallback, accounting or posting. Preserve V2 privacy and provider activation gates; do not send real customer bills to an unapproved provider or incur unapproved spend. Do not enable production configuration, merge, deploy or run CI unless explicitly authorised.

Update the accuracy handover with exact code/branch/commit, image pipeline, benchmark methodology/results, tests run, privacy/retention, failure cases and next-phase instructions. If an implementation detail conflicts with current V2 contracts, document it and keep the safe existing behaviour; do not silently expand scope.

## Phase 3 kickoff — prompt/schema and effort optimisation

You are continuing RBOS work in repository `Vaibhav1507/retail-business-erp`. Execute **Phase 3 only** of the user-approved five-phase handwritten sales-invoice accuracy programme in `docs/quality/handwritten-sales-invoice-accuracy-programme.md`.

Read current `main` RBOS workflow, V2 extraction design, parallel vision handover, benchmark V2, handwritten import accuracy contract, UX refinement, Billing & Sales handoff, programme and accuracy handover. Inspect current code, tests, provider API contracts, current official Anthropic model documentation and Phase 1/2 evidence. Recover results from repository handover; do not ask the user to repeat them.

Part A: on the winning Phase 2 image-input pipeline, improve the extraction prompt and corresponding schema together as one versioned change. Cover Indian handwritten/printed/mixed Hindi-English bills, number/currency formats, ambiguous digits/decimals, overwritten/struck/ditto marks, wrapped/continuation rows, row boundaries, identifier attribution, and missing/unreadable/ambiguous states. Preserve verbatim source text and provenance. Never catalogue-normalise, infer absent values, derive a blank Rate from Amount/Quantity, or confuse annotations with labelled totals. Align schema nullability and provenance with the prompt; reject malformed/truncated output.

Part B: only after choosing the winning prompt/schema, compare supported Haiku effort levels Low, Medium, High, XHigh and Max using identical inputs/crops and all other variables fixed. Verify current official Anthropic documentation and exact model support first; do not assume labels are valid. Do not use legacy `budget_tokens` unless current docs explicitly support it. Ensure thinking and final output fit within `max_tokens`; capture stop reasons/truncation and reject incomplete JSON. Select based on gold-label accuracy, row completeness, silent errors, latency, tokens and cost.

Do not change image preparation, validation, UI, provider order, accounting or posting in this phase. Preserve current model pins, privacy gates, feature flags and review/posting boundary. Do not make paid calls or transmit real customer data without explicit approval. Do not run CI unless explicitly requested. No merge, deployment or production configuration changes.

Update the handover with prompt/schema versions, exact effort settings, documentation sources, controlled experiment results, files/commits, tests, limitations and complete Phase 4 kickoff guidance. If the model/provider API does not support a requested effort setting, record that and use only supported settings; do not fake a result.

## Phase 4 kickoff — stronger validation and review intelligence

You are continuing RBOS work in repository `Vaibhav1507/retail-business-erp`. Execute **Phase 4 only** of the user-approved five-phase handwritten sales-invoice accuracy programme in `docs/quality/handwritten-sales-invoice-accuracy-programme.md`.

Read current `main` RBOS workflow, V2 extraction design, parallel vision handover, benchmark V2, handwritten import accuracy contract, UX refinement, Billing & Sales handoff, programme and accuracy handover. Inspect the live extraction/review/posting code, current validators, DTO/schema, UI, tests, API contracts and Phase 1–3 results.

Strengthen deterministic checks for missing/implausible date, customer and invoice number; descriptions; numeric/currency parsing; physical row completeness; duplicates; serial/IMEI; discounts; quantity × rate versus line amount; subtotal, tax and printed grand total. Distinguish source-read, not-present, unreadable, ambiguous, inconsistent and user-corrected states. Provide field-level actionable warnings with affected fields/rows. Treat provider disagreements as evidence for review, never truth. Preserve all source values and operator edits; do not auto-correct or infer missing values.

Keep the existing editable draft/review and normal sale-confirmation/posting flow. Maintain mobile-first accessible UI and do not redesign unrelated screens. Preserve tenant isolation, API contracts, GST/tax, stock, WAC, discounts, payment, invoice numbering, journals and accounting semantics. Explicitly defer source-crop display beside flagged fields and selective reread of flagged regions.

Do not change the image pipeline, prompt/schema, inference effort or provider order in this phase. Do not merge/deploy or change production configuration. Do not run CI unless the user explicitly asks. No unapproved provider calls or customer-data sharing.

Update the handover with the validation matrix, warning semantics, source provenance rules, tests run, affected files/commit, risks and complete Phase 5 kickoff instructions. Prove that the normal sale-confirmation/posting boundary remains authoritative.

## Phase 5 kickoff — integrated accuracy and performance acceptance

You are continuing RBOS work in repository `Vaibhav1507/retail-business-erp`. Execute **Phase 5 only** of the user-approved five-phase handwritten sales-invoice accuracy programme in `docs/quality/handwritten-sales-invoice-accuracy-programme.md`.

Read current `main` RBOS workflow, V2 extraction design, parallel vision handover, benchmark V2, handwritten import accuracy contract, UX refinement, Billing & Sales handoff, programme and accuracy handover. Inspect live code, tests, PRs, benchmark assets/labels, production status if authorised evidence is available, and all Phase 1–4 handover results. Do not rely on stale conversation memory.

Evaluate the complete final pipeline against the original baseline using the full benchmark and untouched 20% holdout. Report critical-field exact accuracy, numeric accuracy, product-row precision/recall, row completeness/omissions, silent unflagged critical errors, validation detection rate, fallback frequency, success rate, end-to-end p95/p99 latency and cost. Include image preparation, region extraction, parallel coordination, retries, fallback, validation and result assembly in end-to-end measurements. Where independent region calls are used, verify correct merging, row order, field ownership, duplicate/omitted rows and consistency.

Acceptance gates are fixed:
- Critical-field exact accuracy >=98%.
- Silent, unflagged critical-field errors <=0.5%.
- End-to-end p95 <=12 seconds.
- End-to-end p99 <=25 seconds.

Do not relax thresholds or tune against the holdout. If a gate fails, explain the measured gap, label confidence/limitations, root causes and evidence-based remediation. Provide failure analysis and release-readiness recommendation. Do not expand into crop-source UI or selective reread.

Do not run CI unless explicitly requested. No merge, deployment, production configuration changes, production migrations or unapproved provider spend/data sharing. Update the handover with the final metric report, holdout protocol/results, latency/cost breakdown, gate-by-gate status, known limitations and release recommendation.

---

## 5. Programme-wide acceptance and completion record

Each phase is complete only when its stated evidence exists, tests actually run are recorded, unresolved limitations are explicit and the handover contains a self-contained next-phase prompt. A phase's completion does not imply CI passed, visual acceptance, user acceptance, merge or deployment. Phase 5 completion does not itself authorise release.

The handover document is the execution ledger. This programme document is the locked plan and prompt source. If either changes, preserve the five-phase order and record why, who authorised the change and which prior decision it supersedes.
