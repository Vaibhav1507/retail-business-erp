# Handwritten sales invoice — parallel vision implementation handover

**Status:** Shared Gemini model standardisation merged in PR #126; model-specific inference settings refined in PR #127; synthetic Hydrogen smoke pending  
**Scope:** Existing synchronous handwritten customer sales-bill import in Generate Invoice  
**Branch:** fix/gemini-extraction-low-thinking-policy-20261129  
**Base commit:** 79e2838ac9b8f12ac1e80d170588810a525a7a7e (main after PR #126)  
**PR:** [#126 — shared Gemini model standardisation](https://github.com/Vaibhav1507/retail-business-erp/pull/126) (merged); [#127 — structured extraction inference settings](https://github.com/Vaibhav1507/retail-business-erp/pull/127) (follow-up)  
**Last updated:** 2026-11-29

This is the continuation record for the parallel vision experiment. Update it after each meaningful code, test, documentation, CI, provider-smoke or configuration step. A new chat should read this file first, then the linked design, benchmark and Billing & Sales handoff before continuing.

## 1. User-approved decision

Temporary experiment:
- Claude Haiku 5.5 is the primary extraction and customer-facing draft.
- Gemini 4 Hydrogen and Groq Qwen 3.8 27B are independent shadow readers.
- All enabled readers receive the same original source image/PDF concurrently.
- Each receives one concise shared prompt version: sales-invoice-vision-v2. No staged prompts, no repeated instructions, no chain-of-thought request, and no model receives another model's output.
- Existing provider credentials are reused: Gemini:ApiKey and Groq:ApiKey. No duplicate sales-specific API keys.
- Models are pinned in code: gemini-4-hydrogen and qwen/qwen3.8-27b. Do not inherit configurable paid model IDs or try paid models after quota failures.
- Haiku wins whenever it returns a usable extraction. If Haiku fails, Gemini is the first backup, then Groq. Backup-derived drafts require review.
- Provider agreement is not accuracy. Accuracy is scored only against independently verified gold labels and human corrections.
- OCR is removed from the active sales-invoice decision path for this benchmark. Cloud Vision/Tesseract must not rewrite, downgrade or gate any vision result.
- Existing compact pre-V2 Generate Invoice UI and normal sale confirmation remain unchanged.

## 2. Scope and non-goals

In scope:
- POST /api/sales/invoice-image-extract.
- Three-provider parallel direct image extraction.
- One versioned compact prompt and provider-specific structured output schemas.
- Existing-key feature-flag activation and pinned Free-tier model IDs.
- Bounded timeouts, cancellation, provider status handling and fallback selection.
- Pairwise field comparison with no raw values in logs.
- Unit tests, provider smoke tests on synthetic/redacted data, benchmark and handover documentation.

Out of scope:
- Frontend redesign or Generate Invoice interaction changes.
- Supplier invoices/Add Purchase, item-tag extraction, catalogue import or generic document worker.
- AI Gateway changes.
- Database migrations, evidence-retention changes, sale posting, stock, WAC, GST, discounts, payments, offline, print, WhatsApp, tenant/security or accounting rule changes.
- Automatic correction of Haiku from a shadow reader.
- Paid Gemini/Groq model fallbacks or new paid providers.

## 3. Repository baseline and related work

- Main at implementation start: 7e919305097437911d6e3fc8c3644aaa5272087d (PR #124 restored the compact pre-V2 invoice review).
- PR #120 is merged and contains the V2 extraction implementation being simplified.
- PR #119 is merged and contains the earlier provider architecture, now superseded by the parallel experiment decision.
- Open PR #111 is unrelated Document-to-Books worker work; do not merge or retarget it as part of this scope.
- The current frontend does not consume the OCR evidence fields removed from the response path. No frontend file is changed in this branch.
- The authoritative UX playbook is docs/ux/RBOS-UI-UX-WORKFLOW.md. This is backend work; no MagicPath/Figma/Playwright visual redesign workflow is required.

## 4. Code changes made on this branch

### Step 1 — parallel provider orchestration

- Replaced sequential Haiku → Gemini fallback → Groq fallback with three concurrent tasks.
- Added bounded Gemini/Groq attempt timeouts and preserved the existing bounded Haiku retry.
- Haiku remains primary; Gemini then Groq are selected only if Haiku returns no usable extraction.
- Added provider statuses and latency metadata to the API response.
- Added pairwise comparison summaries and structured log fields for mismatch paths/counts.
- Comparison logs contain no extracted field values or customer PII.

### Step 2 — prompt and credentials

- Added prompt version sales-invoice-vision-v2.
- Replaced the previous long prompt and Haiku-only suffix with one shared concise visual-transcription prompt.
- Added GetSalesInvoiceGeminiShadowApiKey and GetSalesInvoiceGroqShadowApiKey.
- Reuses existing Gemini:ApiKey and Groq:ApiKey only when explicit flags are true.
- Pinned model IDs; no model override from general configuration.
- Added Gemini and Groq usage token logging where returned by the APIs.
- Set Gemini Hydrogen to LOW thinking with an 8,192-token output cap; set Groq Qwen to instruct mode with reasoning disabled and an 8,192-token completion cap. Haiku retains its 8,192-token cap.
- Added a peer-assessment label and field paths where Gemini and Groq agree against Haiku. This is a triage signal, not ground-truth accuracy.

### Step 3 — remove OCR from the active sales path

- Removed Cloud Vision injection from SalesInvoiceCaptureService and removed its unused Program.cs DI registration.
- Removed the active OCR read, Tesseract fallback, OCR row alignment, header reconciliation and targeted Gemini crop verification implementation from this service.
- The API keeps an OCR status property for response compatibility, set to DisabledForParallelVisionBenchmark.
- OCR may be evaluated later as a separate measured intervention, not as a gate in this experiment.

### Step 4 — tests and configuration

- Updated SalesInvoiceCaptureContractTests for existing-key reuse behind explicit flags.
- Added tests for ignoring obsolete dedicated keys and configurable paid model overrides.
- Added tests for provider selection priority (Haiku → Gemini → Groq), comparison output privacy, unavailable comparisons, prompt version, peer-consensus diagnostics and bounded low-reasoning provider request settings.
- Added a service-level concurrency test using a barrier HTTP handler; it asserts Gemini and Groq both start before either provider response is released and receive byte-for-byte identical prompt text.
- Multi-page context is part of the shared prompt; the sales Groq path no longer appends a provider-specific instruction.
- Added explicit handling for provider refusal responses so one reader's refusal cannot fail the complete parallel extraction.
- Removed obsolete OCR-reconciliation-specific tests.
- appsettings.json now has Gemini:SalesInvoiceShadowEnabled=false, Groq:SalesInvoiceShadowEnabled=false and AiPerformance:SalesInvoiceShadowAttemptTimeoutSeconds=10. No secrets are committed.

## 5. Privacy and activation gates

- Both shadow flags are false by default. This is intentional; no production environment configuration has been changed.
- Existing runtime secrets must be confirmed to be the intended Free-tier accounts before enabling the flags.
- Google Gemini Developer API Free Tier content may be used to improve Google products. Do not send real customer invoices/PII to Gemini Free Tier until the business explicitly approves the data-use terms. Use redacted/synthetic test images until then.
- Groq says inference inputs/outputs are not retained by default but may be temporarily logged for reliability/abuse investigations. Enable account-level ZDR in Groq Data Controls before real customer invoices; until then use redacted/synthetic samples.
- Groq currently lists Qwen 3.8 27B as a Preview model. Revalidate model status/quota before treating it as a long-term production fallback.
- Groq Free Plan quota/rate limits are not guaranteed. A quota or billing error is a skipped shadow attempt, never a reason to use a paid model.
- Do not request or paste provider keys into chat, GitHub files or logs.
- The application cannot verify a provider account's billing tier from the inference API. The pinned model and account plan must be checked in provider consoles.
- No GCP environment flags, Secret Manager resources, IAM roles, database migrations or production deployment were changed.

## 6. Current implementation risks to review

Before creating the PR, review these points carefully:
1. Confirm the three calls truly overlap and share the same original bytes without mutation.
2. Confirm cancellation from the HTTP request is propagated, while the internal total budget converts provider timeouts into statuses.
3. Confirm a slow/failed shadow cannot discard a successful Haiku result.
4. Confirm Gemini response schema and Groq JSON mode both produce data accepted by NormalizeForReview and HasUsableLines.
5. Confirm fallback selection always marks backup-derived drafts for review.
6. Confirm pairwise comparison handles missing values, blank Rate provenance, numeric strings/numbers, date normalization, line count and identifiers.
7. Confirm no raw provider values, invoice content, phone numbers or prompts are written to logs.
8. Confirm API response addition is additive and ignored by the unchanged frontend.
9. Confirm the model ID gemini-4-hydrogen is actually available to the configured existing Free-tier API key before enabling it.
10. Confirm the total 20–25 second budget is acceptable; all three are parallel, so expected wait is bounded by the slowest attempt, not the sum of three sequential calls.

## 7. Validation ledger

| Check | Status | Evidence / next action |
|---|---|---|
| Branch created from current main | Done | feat/sales-invoice-parallel-vision-benchmark |
| Parallel provider code | Implemented | Exact-head review still required |
| Single versioned prompt | Implemented | sales-invoice-vision-v2 |
| Existing key reuse and pinned models | Implemented | Unit tests added; CI pending |
| OCR removed from active service | Implemented | Verify exact diff and DI/build |
| Pairwise privacy-safe comparison | Implemented | Unit tests added; CI pending |
| Provider concurrency/cancellation tests | Previous code commit passed; latest run pending | Backend unit tests in run #1532 passed including Gemini/Groq overlap; latest run #1542 includes the low-reasoning and shadow-consensus tests |
| Backend build/unit tests | Previous code commit passed; latest run pending | PR CI #1532 passed on 729f694; latest provider settings/peer diagnostics are being checked in run #1542 on code commit 83ab6d5 |
| Frontend CI | Previous code commit passed; latest run queued | PR CI #1532 passed frontend TypeScript, tests, lint, build and dependency audit; latest run #1550 is queued; no frontend files changed |
| PostgreSQL integration/migrations | Previous code commit passed; latest run queued | PR CI #1532 PostgreSQL integration passed; latest run #1550 queued; no migration files changed |
| Live Haiku smoke | Previously passed only on synthetic request in run 46143498825 | Do not confuse with production runtime credentials |
| Live Gemini smoke | Pending | Synthetic/redacted image only; verify Free Tier model access |
| Live Groq smoke | Pending | Synthetic/redacted image only; verify Free Plan quota |
| Verified gold labels | In progress | See handwritten-sales-bill-benchmark-v2.md |
| Production flags | Not changed | Both shadow flags remain false in repository defaults |
| Merge | Not authorised | Draft PR #125; requires separate user approval |
| Production deployment | Not authorised | Requires separate user approval |

## 8. Next actions for the next chat

1. Fetch the exact current branch head and compare it to base main.
2. Review the full diff, especially SalesInvoiceCaptureService, GroqVisionClient call contract, tests and appsettings.
3. Draft PR #125 is open. Latest PR head is f8a2032ba873002ca05a861affdf549f9b12432a. Exact-head CI run #1562 ran on code commit f8a2032ba873002ca05a861affdf549f9b12432a. Frontend passed; backend build passed but one unit test failed because the test harness read Gemini's prompt from parts[0] instead of parts[1] (the first part is the image). This was corrected in commit 6798aa2881522a79021407b361d68df2e9780959. Candidate-difference response code and its PII-exclusion test were added after run #1562 started. A fresh exact-head CI run #1574 is queued on head 046d2ade02f3ad00003b731e003a553da259069a after closing/reopening the draft PR to trigger validation. Previous CI run #1552 passed backend, frontend and PostgreSQL integration on the earlier code commit f72563e. Latest grouped visual audit run #495 is queued and is expected to reproduce the documented baseline invoice-import image/OCR assertion failure. The visual audit has a known baseline failure: run #463 on the PR #124 base commit 5e7c451 failed the same invoice-import visual test because the current UI did not render the expected accessible image named “Original handwritten customer sales bill, page 1”. The same assertion failed in our branch's run #465; its screenshot was inspected. This predates this branch and is not caused by the extraction backend change. Do not change UI scope to fix it here. Run URLs: https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46174113603 and https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46174113583; baseline visual run: https://github.com/Vaibhav1507/retail-business-erp/actions/runs/46158997046.
4. Fix every exact-head CI failure; do not merge on a stale green run.
5. Review the concurrency test and cancellation paths after CI; add targeted coverage if a specific gap remains.
6. Run Gemini and Groq synthetic/redacted smoke tests only after verifying their existing accounts and Free-tier model availability. Keep real Gemini customer data disabled until explicit data-use approval.
7. Update this file and the Billing & Sales handoff with exact CI run URLs, provider smoke results, and any remaining limitations.
8. Keep PR #125 in draft until CI and provider eligibility are understood. Do not merge or deploy without explicit authorisation.

## 9. Current branch commit trail

- ebd440b17140311b6722598e513b8c1c00f8edc3 — initial parallel provider orchestration and prompt.
- c9822bcb06b60117b17c2ad62ff0e4fdd89dc628 — preserve external request cancellation separately from internal provider budget cancellation.
- 2de83f98f9302c9539354f97d8bfa6937e83912c — initial provider/key/comparison tests.
- c0dc8af759b73c1d2cb7b2ea44477434a6a5b476 — explicit shadow flags and bounded timeout defaults.
- ccc288fb910de36147ef765e68ea008212effa9d — remove OCR and targeted verifier implementation from the active service.
- d4e680cc4e8aefdf8581da9bafea1967aab97fa7 — remove obsolete OCR reconciliation tests.
- b3873a21f487f27daaa3d622e4c85b48af8a31ea — make provider selection priority explicit and testable.
- 7ecb626b160e9f9af0003958386bef0a896048a6 — test provider priority and unavailable comparisons.
- e71cc9107e81e881b6ad661882c474df429eea7d — add an end-to-end service unit test proving Gemini/Groq calls start concurrently.
- 3beaf60fa925af2e7b3c0f941647e7eb68c84062 — use a typed task-completion barrier in the concurrency test.
- 729f694a83d4cb06d7af169ee697d93c75f1cb8b — isolate provider refusal failures so shadow errors cannot fail the whole extraction.
- 5b5f8c4a5dd1dbd22cbbbd41f54b43a672775e1a — record Groq usage tokens without logging response content.
- b0d9957f7601f9c69329e51d88f141d121eb86c5 — use Gemini LOW thinking and bound its output tokens.
- 37644dbd4facb1cec0e0f5d4c9daf300bcd0cf15 — use Groq instruct mode and bound its completion tokens.
- 8c3b7cc88bc53418eb707bedcf3f747ff08ee1e2 — test the bounded low-reasoning request settings.
- acd313a939dce89b0019374b310ccc8b6ea2db89 — add Haiku peer-assessment and shadow-consensus field diagnostics.
- b34a5c599967a7829fd630ce48eca9cc6e044432 — test shadow-consensus diagnostics.
- 83ab6d5908adacbe4e9c532a6126d125e1521ede — make consensus test serialization explicit.
- a55ccefeb64b1b1cad3e2c14d4e0a44ce5d5fb81 — isolate unexpected provider exceptions while preserving external cancellation.
- cd090f4a9455f558e5e480da8ee6dd0f5f3a206a — include prompt version in comparison response and logs.
- f72563e250b4cbb042f3a4c185bbb8b07afee667 — remove the now-unused Cloud Vision sales reader DI registration.
- 266e67ab96e1fc1d508c0ce706b8702c71d7f624 — assert the exact shared prompt is sent to Gemini and Groq.
- 626f991c9ac0c6246f2c76ff9db75e434830d2a3 — include multi-page bill context in the shared prompt.
- 5757b3df68a0edc45f584972e178f33f1e7df8c6 — remove Groq's sales-only prompt suffix so the semantic prompt is identical.
- 738f51e20fe08d5e1da4e0cb695618ce0bc04b1b — make the shared-prompt assertion null-safe.
- Documentation commits after code implementation: a293caa, 792ed03, 0089a65, c13cc8e, de11f0d, 827510b and 1f63a06 (full SHAs are available in Git history).

Latest code commit submitted for exact-head validation: f8a2032ba873002ca05a861affdf549f9b12432a. Subsequent handover/documentation commits do not change application code; fetch the PR head to identify the current documentation tip.


## Owner-approved app-wide Gemini extraction standard — 2026-11-29

This decision supersedes older feature-specific Gemini model defaults recorded above. It does not consolidate extraction prompts or alter provider orchestration.

### Shared model configuration

- Primary model: `Gemini:Model`, default `gemini-4-hydrogen`.
- Same-provider fallback defaults: `Gemini:FallbackModel=gemini-3.8-flash`, then `Gemini:LastResortModel=gemini-3.5-flash-lite`.
- The shared resolver is used by Item Tag, Add Purchase/supplier invoice, handwritten Sales Invoice and Product Catalogue.
- Legacy per-feature Gemini model keys no longer override this shared extraction chain. Voice Intent remains separately configured.
- Existing API keys are reused. No new provider credentials or gateway migration are introduced.

### Four task-specific extraction contracts remain separate

| Workflow | Prompt/schema and business behaviour |
|---|---|
| Handwritten Sales Invoice | Sales-bill prompt/schema; Haiku remains primary, Hydrogen is the concurrent Gemini shadow and first review-required backup; optional Groq remains behind its existing flag |
| Item Tag | Product-label prompt/schema; barcode, serial, IMEI and product-identity handling remain specific to item-tag capture |
| Add Purchase | Supplier-invoice prompt/schema; supplier identity, invoice totals, purchase lines, multi-page handling and draft/review behaviour remain specific to procurement |
| Product Catalogue | Catalogue/table/PDF prompt/schema and ProductFileReader flow remain intact; it continues using the existing AiGateway implementation |

Only Gemini model selection and Hydrogen-specific inference settings are shared. Prompts, schemas, media preparation, validators, timeout budgets, OCR/manual recovery and review/posting rules are not shared or rewritten.

### Structured extraction inference settings

The four extraction flows use model-specific thinking settings for the shared Gemini chain:
- Hydrogen (`gemini-4-hydrogen`): `LOW` rather than its `HIGH` default.
- Flash (`gemini-3.8-flash`): `LOW` rather than its `MEDIUM` default.
- Flash Lite (`gemini-3.5-flash-lite`): `MINIMAL`, matching its latency-optimised default for lightweight extraction.

Requests to these pinned Gemini 3.x/4 model IDs omit sampling overrides such as `temperature`, `top_p` and `top_k`; the provider ignores custom values for these models. The gateway adapter and direct extraction calls use the same model-aware policy. Other explicitly configured model IDs retain the legacy temperature setting. These settings reduce unnecessary reasoning for structured extraction; they do not establish an accuracy improvement. Accuracy remains measured against verified gold labels.

### Validation and rollout

- Unit tests assert a single shared model chain and that legacy feature-specific model keys cannot split it.
- Adapter and direct-request helper tests assert LOW/MINIMAL thinking and no sampling overrides across the three pinned model IDs.
- PR #126 exact-head CI passed before merge; PR #127 exact-head CI is required before its merge.
- A synthetic/redacted live Hydrogen request using the existing key is still required before deployment. Confirm model access, actual account tier, quota and usage in Google AI Studio; a key's existence does not prove Free-tier access.
- PR #126 is merged. This follow-up changes no production runtime setting, secret or deployment.


## Follow-on accuracy programme — 2026-11-29

The user has approved a separate five-phase handwritten sales-invoice accuracy improvement programme. It is documented in [handwritten-sales-invoice-accuracy-programme.md](./handwritten-sales-invoice-accuracy-programme.md), with a continuing execution ledger in [handwritten-sales-invoice-accuracy-handover.md](./handwritten-sales-invoice-accuracy-handover.md). These documents define the follow-on benchmark, image preparation/cropping, prompt/schema and Haiku effort evaluation, deterministic validation, and integrated accuracy/performance acceptance.

This follow-on programme does not silently change the current V2 provider activation, privacy/data-use gates, model pins, synchronous endpoint, editable review, evidence lifecycle or sale-posting boundary. Read the programme alongside this handover before starting a phase. The programme is a later user-approved workstream; it does not authorise provider spend, real-customer-data transmission, production configuration changes, merge or deployment.
