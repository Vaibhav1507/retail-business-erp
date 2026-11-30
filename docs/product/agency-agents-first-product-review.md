# RBOS first product review — Agency Agents pilot

**Date:** 2026-11-30  
**Review mode:** Read-only, document-led product review  
**Perspectives applied:** Agency Agents Product Manager (lead) + Business Strategist (challenger)  
**Execution note:** These are role-guided review perspectives applied by ChatGPT to repository evidence. No independent agent runtime or separate model was launched.  
**Decision status:** Recommendations only; product-owner approval required for scope, roadmap, real-data use or policy changes.

## 1. Executive verdict

RBOS has a coherent and potentially differentiated product thesis, but it is not yet a validated market proposition.

The strongest initial position is **the first practical digital operating system for an owner-operated Indian retailer who currently runs the shop through notebooks, memory and disconnected tools**. The product should win by reducing the effort and anxiety of becoming digitally organised—not by matching the longest feature list or positioning itself as a generic ERP.

The repository already captures this direction. The immediate risk is not a lack of ideas; it is the gap between the breadth of the product ambition, the maturity of the current workflows, and the evidence needed to prove that a first-time retailer can adopt RBOS independently and trust its records.

**Recommendation:** do not broaden the feature roadmap yet. First prove one narrow, trustworthy shop journey—from setup and catalogue/opening stock through purchase and first sale—then observe whether the owner can repeat daily work with declining assistance.

This is a document-led assessment, not customer validation, a fresh competitor study, a source-code audit or a pilot-readiness sign-off.

## 2. Product context used

The review used these current-main repository documents:

- docs/product/vision-nongoals-users-jtbd.md
- docs/product/market-opportunity-and-product-strategy.md (last reviewed 2026-11-17)
- docs/product/roadmap.md (explicitly warns that historical implementation status must be verified against code and tests)
- docs/product/assumptions-register.md
- docs/product/open-questions.md
- docs/decisions/product-owner-decisions.md
- docs/quality/pilot-readiness-remediation-plan.md (last reviewed 2026-11-18)
- docs/current-implementation-status.md (last reviewed 2026-11-22; treat as a stale status index until reconciled)
- Relevant current UX handover documentation.

The vision document defines a small Indian retailer as the core user, with an owner, staff/cashier and read-only accountant/CA roles. Its principles include correctness before breadth, honest incomplete records, visible corrections, plain language over a double-entry ledger, drill-down from every number, and core operation without paid AI or internet services.

The market strategy identifies first-time or low-digital-adoption owner-operated retailers as the primary segment, partially digitised retailers as secondary, and chains, high-volume supermarkets, pharmacy, complex distributors and other workflow-heavy segments as outside the initial target.

The first vertical is electronics/appliance-lite, with explicit exclusions for unsupported serial/IMEI, warranty and other specialist workflows. Product-owner decision PD-03 records electronics-lite as the first vertical. PD-17 says real shop data is not authorised.

## 3. What is strong

### 3.1 A meaningful customer and job

The greenfield-first strategy is more focused than trying to persuade established users of mature billing/accounting products to migrate. The target customer already uses a phone, UPI or WhatsApp but may still keep stock, purchases, customer credit and supplier balances in paper records or memory.

The jobs-to-be-done are concrete: bill at the counter, record goods received and amounts owed, load existing stock without hundreds of forms, collect customer dues, know supplier balances, understand stock and hand reliable records to a CA.

### 3.2 A product principle that can guide trade-offs

"Correct before broad" is a strong differentiator for a product that handles money and stock. Trustworthy movements, explicit unknowns, safe corrections and source drill-down are more valuable than superficial feature breadth.

### 3.3 The proposed differentiation is about effort

Guided onboarding, assisted catalogue/document capture, simple everyday workflows, clear recovery and optional navigation voice form a coherent adoption proposition. These are stronger product bets than adding more dashboards or advanced ERP terminology.

### 3.4 Sensible segment boundaries

The repository does not claim every retail category is ready. Electronics-lite is the initial proving ground; pharmacy, full mobile/IMEI, garments, grocery weighing, wholesale and multi-branch workflows have explicit readiness gaps or are deferred.

## 4. Product risks and gaps

| Priority | Finding | Why it matters | Recommendation |
|---|---|---|---|
| P0 | **Product breadth can outrun proven workflow quality.** The roadmap and strategy describe many modules, but feature presence is not proof of a reliable end-to-end shop day. | A shopkeeper experiences one connected job, not a list of modules. One incorrect stock or money result can destroy trust. | Make one narrow daily operating journey the product proof; defer breadth until it works repeatedly. |
| P0 | **First-use effort is the strategic bottleneck.** The strategy correctly identifies setup, catalogue entry, opening stock, fear of mistakes and support as adoption barriers. | A product can be functionally capable yet lose the user before the first successful sale. | Measure time and assistance from a fresh shop to the first trustworthy sale; observe every point of confusion and manual intervention. |
| P0 | **Pilot readiness evidence is not current enough to support a go decision.** The remediation plan is dated 2026-11-18 and the implementation status index 2026-11-22. The latter itself records unresolved financial end-to-end and test evidence at that time. | We must not rely on old status notes or treat merged code/green partial CI as pilot acceptance. | Reconcile the current main code, exact-head CI, migrations, financial E2E, security and release evidence before a real-shop pilot. |
| P0 | **Real-user validation is still a gate, not an assumption.** The market strategy proposes a 3–5 shop pilot, but product-owner decision PD-17 says real shop data is not authorised. | A family/owner shop alone is not proof of repeatable adoption, and real customer/supplier data requires explicit approval and consent. | Start with synthetic-data usability walkthroughs. Obtain separate explicit authorisation and consent before any real-data pilot. |
| P1 | **The differentiator needs sharper external wording.** "Your shop, managed simply" is accessible but generic; competitors can make a similar claim. | The strategic edge is the combination of first-time digitisation, low-effort setup and trustworthy everyday records. | Lead with the first-time retailer problem and demonstrate the setup-to-daily-use experience, not a generic ERP feature list. |
| P1 | **AI/voice could distract from the core promise.** Navigation-only voice is current; conversational business Q&A is planned, not current. Photo extraction still needs accuracy evidence. | A clever assistant cannot compensate for inaccurate stock, unclear onboarding or unreliable core transactions. | Keep AI assistive and optional. Prioritise field-level extraction quality and core workflow correctness; do not market planned voice Q&A as available. |
| P1 | **Commercial assumptions are unvalidated.** Price points and revenue models in the strategy are hypotheses. Support and assisted onboarding can overwhelm low subscription revenue. | Verbal enthusiasm is not willingness to pay, and service-heavy onboarding may make unit economics poor. | Measure onboarding/support time, repeated use and actual paid commitment before finalising pricing. |
| P1 | **The vertical template promise needs discipline.** Shared engine and vertical-specific defaults are sensible, but every new vertical adds domain-specific data and workflows. | Premature generalisation can make the initial product harder to use and less reliable. | Keep electronics-lite as the proving ground; require category discovery and readiness gates before expansion. |

## 5. Strategic recommendation

### Product position

Use this as the internal positioning statement:

> RBOS helps owner-operated Indian retailers move from notebooks, memory and scattered records to simple, dependable digital shop operations—with less setup effort, less typing and no need to understand complicated software.

This is consistent with the existing market strategy. It is a working positioning statement, not a validated marketing claim.

### What to prioritise

1. **Trustworthy daily operations:** supported purchase, sale, collection, stock and money records must reconcile and be understandable.
2. **First-shop activation:** guided setup, catalogue creation and opening-stock entry should get a first-time owner to a successful first sale without excessive help.
3. **Safe recovery:** users must understand drafts, corrections, reversals, incomplete information and what has or has not been posted.
4. **Assisted data capture:** photo/OCR should reduce effort without silently inventing product, quantity, cost or tax facts.
5. **Repeatability:** a second and third shop should be onboarded without the product creator manually configuring everything.

### What not to prioritise yet

- More dashboard metrics or analytics without a proven owner decision they improve.
- New retail verticals before the first segment is validated.
- Full business Q&A or voice-driven transaction posting before data correctness, permissions and explicit confirmation are proven.
- Broad competitor-migration features as the primary acquisition strategy.
- Pricing commitments before onboarding cost, support load, retention and willingness to pay are measured.

## 6. Proposed first product experiment

**Experiment:** Can a first-time electronics-lite shop owner get from a fresh account to a trustworthy first sale, then repeat core daily tasks with less help?

This is a proposed experiment, not an approved pilot or an authorisation to use real shop data.

### Stage 0 — Safe preparation

- Reconcile current implementation and pilot-readiness evidence on the current main commit.
- Define the exact supported electronics-lite workflow and unsupported cases.
- Use synthetic shop, product, supplier and customer data for walkthroughs.
- Prepare a task script and record baseline time, errors, assistance and recovery.
- Do not access real shop/customer/supplier data unless separately authorised with explicit consent.

### Stage 1 — First-use walkthrough

Ask a participant unfamiliar with RBOS to complete, without step-by-step coaching:

1. Understand what RBOS does and who it is for.
2. Set up the basic shop profile.
3. Add or import a small catalogue and resolve duplicates/unknowns.
4. Enter opening stock with explicit cost handling.
5. Record a supported purchase.
6. Create a first sale and understand the resulting stock/money position.
7. Find customer dues and correct a deliberate safe draft mistake.

Record where the participant hesitates, asks for help, enters incorrect information, abandons a step or cannot explain the resulting state. Do not disguise coaching as independent completion.

### Stage 2 — Repeat-use walkthrough

Use a second synthetic day of transactions to test sale, purchase, collection, supplier payment and stock lookup. Check whether the user can repeat tasks with fewer prompts and understand what changed.

### Measures

Use the strategy document's pilot thresholds as **proposed validation targets, not established benchmarks**:

- Guided setup time: under 90 minutes for a simple shop.
- Independent first-sale completion: 4 of 5 participants.
- Simple sale completion: under 60 seconds.
- Customer dues found independently: 4 of 5 participants.
- Critical stock/financial reconciliation: 100% for transactions in the test.
- Help requests: decline over the first two weeks.
- 30-day active retention: at least 3 of 5 shops in a later real pilot.
- Paid intent: at least 2 of 5 willing to pay a tested price in a later commercial validation stage.

A small sample can reveal usability failures; it cannot establish product-market fit.

## 7. Decisions required from the product owner

No product policy or roadmap decision is made by this review. The following should remain open until evidence is collected:

1. Approve the first-time electronics-lite owner as the participant profile for synthetic-data usability walkthroughs.
2. Confirm the exact supported transaction journey and unsupported cases for that walkthrough.
3. Decide separately whether/when a real-shop pilot may use real data, with explicit consent, safeguards and current technical Go/No-Go evidence.
4. Approve any roadmap reprioritisation only after the current pilot-readiness and implementation evidence is reconciled.

## 8. Current implementation spot check

A limited read-only inspection of the current-main first-shop journey found that RBOS already has a concrete onboarding path:

- `web/src/FirstShopOnboarding.tsx` presents five persisted milestones: business profile, catalogue, opening stock, first purchase and first sale. It derives progress from business-profile, products, stock, purchases and sales APIs; includes loading/error/retry states; and suppresses the panel in offline snapshot mode.
- `web/src/FirstShopOnboarding.test.tsx` checks that progress comes from saved records rather than screen visits, that a posted purchase can represent initial stock, and that offline snapshot mode does not call the business APIs.
- `web/e2e/first-shop-onboarding.spec.ts` exercises a synthetic first-time electronics retailer journey on mobile: sign-up, product creation, explicit opening-stock review/post, supplier creation, purchase review/post, first sale, and progress restoration after reload.

This is meaningful implementation evidence: the first-shop journey is not merely an idea. However, the automated journey proves that one scripted synthetic path works under test—not that an unfamiliar shopkeeper understands it, completes it without coaching, trusts the resulting balances, or repeats it in a real shop. The reviewed E2E spec does not itself establish participant usability, setup-time targets, language comprehension, support burden, 30-day retention, willingness to pay or a complete independent financial reconciliation sign-off.

**Refined next step:** do not redesign or rebuild the existing onboarding from this document review alone. First run a structured, synthetic-data usability walkthrough of the existing journey, observe where the participant needs help, and compare the observed experience against the existing automated path and the product strategy's proposed measures. Fix only evidenced friction. Keep the real-data pilot gate separate.

## 9. Review limitations and follow-up

- This review used repository documents, a limited spot check of the onboarding component/unit test/Playwright spec, and the upstream Product Manager and Business Strategist role definitions. It did not execute independent agents.
- It did not perform new external market sizing, current competitor pricing research, customer interviews or actual usability testing.
- The market strategy is dated 2026-11-17. The pilot-readiness plan is dated 2026-11-18. The current implementation status index is dated 2026-11-22. Refresh these against current main before making release or pilot claims.
- Product-owner decisions remain authoritative. A role definition cannot approve a feature, alter a business rule, authorise real-data use, or override a security/finance decision.

**Outcome:** the product thesis is coherent enough to test, and a synthetic first-shop journey already exists in code and Playwright. The next best move is observed usability validation of that existing journey—not another feature expansion.
