# Handwritten sales-invoice accuracy — execution handover

**Programme:** [Handwritten sales-invoice accuracy improvement programme](./handwritten-sales-invoice-accuracy-programme.md)  
**Status:** Not started — Phase 1 is next  
**Last updated:** 2026-11-29  
**Repository:** `Vaibhav1507/retail-business-erp`  
**Main baseline at creation:** `a1a655f24d93bd350cc10cb0e6541334bb59027e`  
**Branch:** Documentation committed directly to `main` by user instruction; no feature implementation branch has been created for Phase 1.

## 1. Locked plan

The five phases and standalone kickoff prompts in the programme document are the user-approved source of truth:
1. Baseline, instrumentation and reliability.
2. Image preparation and intelligent cropping.
3. Prompt/schema and effort optimisation.
4. Stronger validation and review intelligence.
5. Integrated accuracy and performance acceptance.

Do not reorder, merge, expand or renegotiate phases. Each phase is executed in a separate chat. Read the programme and current repository source-of-truth documents before every phase.

## 2. Current repository baseline

- Current `main` at handover creation: `a1a655f24d93bd350cc10cb0e6541334bb59027e` (2026-11-29).
- PR #126 and PR #127 are merged. PR #129 is merged and is a Generate Invoice header/mobile-density UX correction.
- Current V2 design and parallel-vision handover must be reread before Phase 1; their architecture, privacy and provider flags remain the current implementation contract.
- The current main docs describe Haiku 5.5, Gemini Hydrogen and Groq Qwen parallel readers for the temporary experiment, with Haiku primary; exact current runtime behaviour and effective flags must be verified in code/config before measuring.
- Existing benchmark docs describe 11 source bills and a seven-case comparison cohort, with provisional labels and no verified accuracy score. Phase 1 must preserve this cohort and its evidence status. Any expansion toward 50–100 samples must use safely available, appropriately labelled sources; no samples may be fabricated.
- The current V2 documentation contains explicit provider account-tier, customer-data and activation gates. They remain in force; this handover does not authorise enabling flags, paid provider calls, production secrets/configuration or deployment.

## 3. Phase execution ledger

| Phase | Status | Branch / commit | Evidence |
|---|---|---|---|
| 1. Baseline, instrumentation and reliability | Not started | — | — |
| 2. Image preparation and intelligent cropping | Not started | — | — |
| 3. Prompt/schema and effort optimisation | Not started | — | — |
| 4. Stronger validation and review intelligence | Not started | — | — |
| 5. Integrated accuracy and performance acceptance | Not started | — | — |

## 4. Benchmark and data handling

- Benchmark protocol: see `docs/quality/handwritten-sales-bill-benchmark-v2.md`.
- Existing comparison/corpus: preserve the current seven-case app-output cohort and all verified/uncertain/provisional distinctions.
- Target: 50–100 representative bills where sources are available and safe to use; maintain an untouched 20% holdout.
- Do not commit original bills, unredacted images, customer PII, API keys, raw model responses or sensitive prompt payloads to Git.
- Before collecting or transmitting any source, document lawful access, redaction, approved provider data-use terms, storage access, retention and deletion.
- Accuracy is scored only on independently verified gold labels. Peer agreement, model confidence, valid JSON or a non-empty extraction is not accuracy.

## 5. Files and implementation scope

No extraction application code has been changed as part of creating this handover. Phase 1 must inspect current files and record the exact current implementation rather than assuming paths or behaviour from historical notes. Known historical/current references include:
- `src/Rbos.Api/Application/SalesInvoiceCaptureService.cs`
- `src/Rbos.Api/SalesInvoiceCaptureEndpoints.cs`
- `src/Rbos.Api/Application/AnthropicHaikuClient.cs`
- `web/src/SalesInvoiceCapture.tsx`
- `web/src/GenerateInvoice.tsx`
- `tests/Rbos.UnitTests/SalesInvoiceCaptureContractTests.cs`
- `tests/Rbos.UnitTests/AnthropicHaikuClientTests.cs`

## 6. Test, CI and release policy

- Do not run CI unless the user explicitly asks. Record local test commands and actual results.
- No merge, deployment, production migration, Secret Manager/IAM/configuration change, provider activation or unapproved provider spend without explicit authorisation.
- Keep implementation, local tests, CI, visual acceptance, real-device acceptance, user acceptance, merge and deployment as separate statuses.
- The existing review/edit and normal sale-confirmation/posting boundary remains authoritative. AI extraction never posts a sale.

## 7. Phase 1 result template

Fill this section during Phase 1; do not mark it complete until evidence is recorded.

- **Status:**
- **Date:**
- **Branch / base / commit:**
- **Files inspected:**
- **Files changed:**
- **Current provider/model/flags (verified):**
- **Benchmark sample count and IDs:**
- **Gold-label status and holdout handling:**
- **Secure storage/redaction/retention:**
- **Instrumentation added:**
- **Timeout/retry findings:**
- **Large-image/API payload findings:**
- **Haiku baseline:**
- **Fallback baseline:**
- **Silent-error/validation baseline:**
- **Tests run and results:**
- **Known risks/limitations:**
- **Next phase readiness:**

## 8. Next action

Start a new ChatGPT conversation and paste the **Phase 1 kickoff prompt** from `docs/quality/handwritten-sales-invoice-accuracy-programme.md`. The new chat must reread the current repository and this handover before acting.
