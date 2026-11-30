# RBOS Agency Agents — use-case and adoption matrix

**Status:** Proposed adoption policy; no agents installed or enabled  
**Prepared:** 2026-11-30  
**RBOS baseline:** main at 55a3f549586162ab9708dab5738a89a3630de80f  
**Upstream source:** [msitarzewski/agency-agents](https://github.com/msitarzewski/agency-agents)  
**Upstream tree inspected:** 8ae6164602c95ca78828b148b9052460ee426885

## 1. Executive decision

Adopt Agency Agents selectively as **specialist review perspectives**, not as an autonomous engineering team or a new runtime.

The RBOS operating model remains:

1. ChatGPT is the primary product, architecture, and engineering coordinator.
2. GitHub remains the source of truth for code, documentation, PRs, and CI.
3. For a task, select **one lead specialist and at most one challenger** from the matrix below.
4. Specialists review the evidence and return findings; they do not independently change files, run paid model calls, alter cloud settings, merge PRs, or deploy.
5. ChatGPT verifies every material finding against current RBOS code, tests, project decisions, or runtime evidence before proposing a change.

This gives RBOS access to useful domain-specific checklists without adding a second execution platform, global installation, paid-provider dependency, or orchestration framework.

**Initial recommendation:** first pilot a product-level review of RBOS with the Product Manager as lead and Business Strategist as challenger. Then pilot PR review, handwritten invoice extraction quality, and tenant-isolation/security review. Expand only when measured results show that the specialist perspective catches something the normal RBOS workflow missed.

## 2. What was inspected

### Upstream inventory

The Agency Agents repository's canonical divisions.json and the current main Git tree contain **283 agent-definition Markdown files across 18 divisions**:

| Division | Definitions | RBOS fit |
|---|---:|---|
| Academic | 6 | Selective: research-method and statistical perspectives |
| Design | 10 | High: UX research, implementation critique, finish gate |
| Engineering | 66 | Very high: architecture, backend, AI, database, identity, reliability |
| Finance | 5 | Conditional: reconciliation/control review, not Indian tax authority |
| Game Development | 21 | Not a current RBOS need |
| GIS | 13 | Not a current RBOS need |
| Healthcare | 3 | Not a current RBOS need |
| Marketing | 37 | Later: acquisition/content work, not engineering delivery |
| Paid Media | 7 | Not a current RBOS need |
| Product | 6 | High: product framing, feedback, prioritisation |
| Project Management | 7 | Low/conditional: RBOS already has a documented delivery workflow |
| Research | 1 | Selective: research synthesis |
| Sales | 9 | Later: commercial/customer acquisition work |
| Security | 12 | Very high: application security, threat modelling, AI-generated-code review |
| Spatial Computing | 6 | Not a current RBOS need |
| Specialized | 59 | Selective: Model QA, retail returns, workflow-specific roles |
| Support | 6 | Conditional: operational reporting and support |
| Testing | 9 | Very high: Playwright, evidence, accessibility, release checks |
| **Total** | **283** | |

The upstream README's summary still says **120 agents across 12 divisions**. That conflicts with the canonical division list and current tree; this matrix uses the tree and divisions.json as the inventory basis. The top-level integrations/ and strategy/ folders are not divisions and are not counted as agent definitions.

### What Agency Agents actually supplies

Each selected agent is a Markdown instruction definition containing a role, mission, critical rules, process, and deliverable examples. Upstream scripts/convert.sh converts those definitions into formats for supported agent hosts; scripts/install.sh copies the converted artifacts into those hosts' configuration directories.

That is useful when a compatible agent host is being used, but it does **not** itself provide an independent execution service, separate model, live access to RBOS, task scheduler, trustworthy memory, or permission system. The Codex conversion, for example, serializes the role body as developer instructions. It does not preserve RBOS-specific business rules or prove that the resulting agent will obey RBOS permissions.

RBOS has explicitly chosen **ChatGPT + GitHub**, not a separate Codex/local-agent installation. Therefore this adoption is by reference: ChatGPT applies the chosen role's review lens to current repository evidence. It is not a claim that several independent models are running in parallel.

### Candidate instructions inspected in depth

The candidate definitions inspected include:

- Engineering: Backend Architect, Software Architect, AI Engineer, Prompt Engineer, Code Reviewer, Minimal Change Engineer, Database Optimizer, Identity & Access Engineer, Privacy Engineer, SRE, DevOps Automator, Payments & Billing Engineer, FinOps Engineer, Voice AI Integration Engineer, PDF Engine Architect, Autonomous Optimization Architect, and Codebase Onboarding Engineer.
- Design/product: UX Researcher, UX Architect, UI Finish-Gate Reviewer, Persona Walkthrough Specialist, Product Manager, Feedback Synthesizer, and DX Engineer.
- Security/testing: Security Architect, Application Security Engineer, AI-Generated Code Security Auditor, Test Automation Engineer, Evidence Collector, Reality Checker, Accessibility Auditor, API Tester, Performance Benchmarker, and Test Results Analyzer.
- Domain/specialized: Bookkeeper & Controller, Tax Strategist, Model QA Specialist, Retail Customer Returns, and Supply Chain Strategist.

The matrix is a focused RBOS fit assessment, not a claim that every one of the 283 definition files was individually audited.

## 3. RBOS use-case matrix

The agent names below link to the exact upstream Markdown definition reviewed. “Use” means apply the role as a bounded review perspective; it does not grant write or execution permission.

| RBOS use case | Recommended specialist(s) | Invoke when | Required inputs | Expected output |
|---|---|---|---|---|
| Product discovery and feature scope | [Product Manager](https://github.com/msitarzewski/agency-agents/blob/main/product/product-manager.md) (lead); add [Business Strategist](https://github.com/msitarzewski/agency-agents/blob/main/specialized/business-strategist.md) for strategic choices or [UX Researcher](https://github.com/msitarzewski/agency-agents/blob/main/design/design-ux-researcher.md) for usability questions | A new capability, major workflow, roadmap priority, target segment, or recurring customer-feedback theme is being considered | Current journey, user feedback, support issues, product context pack, constraints and relevant RBOS docs | Problem statement, target user/task, evidence vs assumptions, requirements gaps, non-goals, success measures, build/explore/defer recommendation |
| Shopkeeper UX review | [UX Researcher](https://github.com/msitarzewski/agency-agents/blob/main/design/design-ux-researcher.md) + [UI Finish-Gate Reviewer](https://github.com/msitarzewski/agency-agents/blob/main/design/design-ui-finish-gate-reviewer.md) | A screen or connected journey is being designed or reviewed | Screenshots, route and component map, repository UX contract, translations, known user feedback | Prioritised friction findings, product-specific design critique, observable acceptance criteria and missing states |
| PR correctness and scope review | [Code Reviewer](https://github.com/msitarzewski/agency-agents/blob/main/engineering/engineering-code-reviewer.md) + [Minimal Change Engineer](https://github.com/msitarzewski/agency-agents/blob/main/engineering/engineering-minimal-change-engineer.md) | Before merging a meaningful code change or when a regression is suspected | PR diff, base/head SHAs, issue/acceptance criteria, relevant tests and linked docs | Blockers/suggestions/nits, concrete evidence, regression risks, unnecessary scope, minimum safe correction |
| Backend/API/system design | [Software Architect](https://github.com/msitarzewski/agency-agents/blob/main/engineering/engineering-software-architect.md) **or** [Backend Architect](https://github.com/msitarzewski/agency-agents/blob/main/engineering/engineering-backend-architect.md) | A domain boundary, API contract, event flow, persistence strategy, or major technical decision is changing | Current architecture, affected code paths, ADRs, API contracts, operational constraints | Options and trade-offs, boundary analysis, failure modes, migration/rollback implications, ADR-ready recommendation |
| Tenant isolation and identity/security | [Identity & Access Engineer](https://github.com/msitarzewski/agency-agents/blob/main/engineering/engineering-identity-access-engineer.md) + [AI-Generated Code Security Auditor](https://github.com/msitarzewski/agency-agents/blob/main/security/security-ai-generated-code-auditor.md) | Authentication, membership, role, RLS, document access, imports/exports, or LLM trust boundaries change | RBOS threat model, authorisation matrix, RLS design, migrations, route access matrix, relevant API/tests | Trust-boundary map, attacker scenarios, missing server/database enforcement, adversarial test cases, severity and evidence |
| Broader application-security design | [Application Security Engineer](https://github.com/msitarzewski/agency-agents/blob/main/security/security-appsec-engineer.md) **or** [Security Architect](https://github.com/msitarzewski/agency-agents/blob/main/security/security-architect.md) | A new high-risk feature, external integration, file-processing boundary, or security architecture change is proposed | Data flows, threat actors, APIs, storage, IAM/secrets model, feature spec | Threat model, testable security requirements, exploitability-based findings and remediation options |
| PostgreSQL schema/query/migration review | [Database Optimizer](https://github.com/msitarzewski/agency-agents/blob/main/engineering/engineering-database-optimizer.md) + one relevant security reviewer when tenant data is involved | A migration, query, index, constraint, trigger, or transaction path changes | Migration diff, schema, EXPLAIN output, tenant/RLS policy, integration tests, data volume assumptions | Query-plan concerns, index/constraint review, locking and migration risks, tenant-policy test cases |
| AI extraction and prompt changes | [AI Engineer](https://github.com/msitarzewski/agency-agents/blob/main/engineering/engineering-ai-engineer.md) + [Prompt Engineer](https://github.com/msitarzewski/agency-agents/blob/main/engineering/engineering-prompt-engineer.md) | Invoice, item-tag, purchase-document, catalogue, or voice extraction prompts/pipelines change | Versioned prompt/schema, synthetic or approved redacted samples, model/timeout settings, failure taxonomy, gold labels where available | Input/output contract review, prompt edge cases, model/pipeline risks, regression test cases, latency/privacy/cost trade-offs |
| AI model-quality benchmark | [AI Engineer](https://github.com/msitarzewski/agency-agents/blob/main/engineering/engineering-ai-engineer.md) + [Model QA Specialist](https://github.com/msitarzewski/agency-agents/blob/main/specialized/specialized-model-qa.md) | Comparing models, versions, image-preparation strategies, or extraction releases | Same-sample outputs, independently verified field-level gold labels, dataset version, model IDs, latency and cost measurements | Reproducible evaluation plan, field-level exactness/completeness, silent-error and hallucination analysis, confidence/latency/cost breakdown |
| AI provider routing and cost guardrails | [FinOps Engineer](https://github.com/msitarzewski/agency-agents/blob/main/engineering/engineering-finops-engineer.md) + [Autonomous Optimization Architect](https://github.com/msitarzewski/agency-agents/blob/main/engineering/engineering-autonomous-optimization-architect.md) | A provider, model fallback, timeout, usage budget, or AI Gateway policy is being assessed | Current flags/config, actual billing tier, model entitlements, cost per request, failure/latency data, privacy terms | Manual routing/cost recommendation, budget and circuit-breaker checks, fallback risk analysis; **no automatic promotion or live traffic experiment** |
| End-to-end and Playwright test quality | [Test Automation Engineer](https://github.com/msitarzewski/agency-agents/blob/main/testing/testing-test-automation-engineer.md) + [Evidence Collector](https://github.com/msitarzewski/agency-agents/blob/main/testing/testing-evidence-collector.md) | A user journey is added, a flaky test is diagnosed, or a visual audit is prepared | Existing Playwright config/specs, fixtures, CI workflow, user journeys, screenshots/artifacts | Test coverage gaps, stable user-facing assertions, fixture/data-isolation concerns, evidence checklist and failure diagnosis |
| Accessibility review | [Accessibility Auditor](https://github.com/msitarzewski/agency-agents/blob/main/testing/testing-accessibility-auditor.md) + [UI Finish-Gate Reviewer](https://github.com/msitarzewski/agency-agents/blob/main/design/design-ui-finish-gate-reviewer.md) | A screen, form, modal, navigation pattern, or dynamic state changes | DOM/semantics, axe output, screenshots, keyboard results, supported device/AT matrix | WCAG-linked findings, keyboard/focus/error-announcement issues, fixes and manual device checks still required |
| Performance and production reliability | [Performance Benchmarker](https://github.com/msitarzewski/agency-agents/blob/main/testing/testing-performance-benchmarker.md) + [SRE](https://github.com/msitarzewski/agency-agents/blob/main/engineering/engineering-sre.md) | A slow API, upload, query, Cloud Run service, worker, or reliability incident is investigated | Baseline/after measurements, traces/logs/metrics, request volumes, dependency timings, resource/cost data | Reproducible benchmark plan, bottleneck evidence, user-impact/SLO view, capacity and reliability recommendations |
| Release/merge evidence review | [Reality Checker](https://github.com/msitarzewski/agency-agents/blob/main/testing/testing-reality-checker.md) + [Evidence Collector](https://github.com/msitarzewski/agency-agents/blob/main/testing/testing-evidence-collector.md) | Before claiming a feature is complete, visually accepted, release-ready, or production-ready | Exact commit, CI results, Playwright artifacts, screenshots, axe output, manual acceptance record, deployment evidence | Evidence gaps, unsupported claims, unresolved risks, accurate Done/Not-done/Deferred status |
| Retail return/purchase workflow discovery | [Product Manager](https://github.com/msitarzewski/agency-agents/blob/main/product/product-manager.md) + [Retail Customer Returns](https://github.com/msitarzewski/agency-agents/blob/main/specialized/retail-customer-returns.md) | A new shopkeeper-facing return/refund/vendor-return workflow is explored | Existing sale-to-cash and returns-adjustments docs, product policy, roles, ledger/stock invariants, user feedback | Workflow scenarios, exception cases, UX copy and questions for policy owners; **does not change posting, WAC, tax, refund, or role policy** |
| Accounting/reconciliation control review | [Bookkeeper & Controller](https://github.com/msitarzewski/agency-agents/blob/main/finance/finance-bookkeeper-controller.md) | A ledger, settlement, supplier/customer reconciliation, or close/report workflow is reviewed | RBOS posting catalogue, finance/valuation decisions, source documents, journal examples, reconciliation tests | Control checklist, reconciliation gaps, evidence requirements and test scenarios; not accounting or tax approval |
| Voice pipeline review | [Voice AI Integration Engineer](https://github.com/msitarzewski/agency-agents/blob/main/engineering/engineering-voice-ai-integration-engineer.md) | The local speech pipeline, audio preprocessing, transcription boundary, or structured intent extraction changes | Current Shruti pipeline, device constraints, synthetic audio, supported formats, privacy/cost constraints | Local/cloud/hybrid trade-offs, audio validation and transcript integrity tests; preserve the currently approved local/no-cost provider |
| Codebase exploration and handover | [Codebase Onboarding Engineer](https://github.com/msitarzewski/agency-agents/blob/main/engineering/engineering-codebase-onboarding-engineer.md) | A new area is unfamiliar or a handover needs a verified execution map | Exact branch/commit, routes, entry points, relevant source and tests | Factual call/data-flow map with file and symbol references; assumptions and uninspected areas explicitly called out |

## 4. Recommended adoption tiers

### Tier 1 — routine, high-value

Use these when their matching trigger is present:

- Code Reviewer
- Minimal Change Engineer
- AI Engineer
- Prompt Engineer
- Identity & Access Engineer
- AI-Generated Code Security Auditor
- UX Researcher
- UI Finish-Gate Reviewer
- Test Automation Engineer
- Accessibility Auditor
- Performance Benchmarker
- SRE
- Reality Checker

This is a **catalogue**, not a standing team. Do not invoke all of them for one task. Choose no more than two.

### Tier 2 — use only for matching specialist work

- Software Architect / Backend Architect
- Database Optimizer
- Application Security Engineer / Security Architect
- Model QA Specialist
- FinOps Engineer
- Autonomous Optimization Architect (read-only guardrail review only)
- Product Manager / Feedback Synthesizer
- Evidence Collector
- Bookkeeper & Controller
- Retail Customer Returns
- Voice AI Integration Engineer
- Codebase Onboarding Engineer
- PDF Engine Architect (only for a real PDF compilation problem)

### Do not adopt as default RBOS workflow

- **Agents Orchestrator / NEXUS-style multi-agent plans:** unnecessary overhead for ChatGPT + GitHub; do not use 7-phase/15-agent orchestration.
- **Autonomous provider promotion or live shadow traffic:** never let an agent change provider flags, promote a model, activate paid providers, or route real customer data.
- **Global desktop app / install scripts / separate local runtimes:** not part of the approved RBOS toolchain.
- **Generic marketing, paid-media, sales, XR, game, GIS, and healthcare roles:** no current engineering/product use case. Revisit only if that business function becomes in scope.
- **Tax Strategist as a GST authority:** it is a general multi-jurisdiction tax persona, not an Indian GST rule source or CA sign-off.
- **Supply Chain Strategist as the procurement authority:** the inspected definition is grounded heavily in China's manufacturing ecosystem; use RBOS's own purchase-to-pay and supplier workflow contracts instead.
- **DX Engineer for shopkeeper onboarding:** its definition is about developer experience/SDKs, not retailer onboarding.

## 5. RBOS guardrails that override upstream agent instructions

The upstream definitions are generic. The following RBOS decisions and repository contracts always take precedence.

| Topic | RBOS rule |
|---|---|
| Execution and permissions | Specialist perspectives are read-only by default. ChatGPT verifies findings and owns any proposed edits. No independent file writes, CI changes, cloud changes, merges, or deploys. |
| Agent count | Maximum two specialist perspectives per task. One lead and one challenger; no broad parallel orchestration. |
| Repository workflow | Current RBOS workflow docs, ADRs, threat model, implementation notes, CI and PR state take precedence over agent examples and generic advice. |
| Architecture | Preserve the current modular/domain boundaries and choose the simplest approach that fits actual load and team capacity. No generic microservices, Kubernetes, distributed cache, or multi-region prescription. |
| Tenant security | RLS and server-side authorization are security boundaries. UI hiding, UUID secrecy, and client-supplied tenant IDs are not security controls. Never weaken RLS, FORCE ROW LEVEL SECURITY, tenant context, membership checks, or cross-tenant tests to make a feature pass. |
| Authorization policy | The current RBOS role/route matrices contain proposed/unresolved items. An agent cannot turn proposed permissions into approved policy. Escalate material policy gaps instead of silently changing them. |
| Money and stock | Preserve RBOS money precision (numeric(18,2)), unit-cost/WAC precision (numeric(18,6)), quantity precision, explicit rounding, append-only posting/reversal behaviour, original-cost returns and current-WAC adjustment rules. Never import agent sample float/minor-unit assumptions over the RBOS domain contract. |
| GST/tax | Record only verified tax information and preserve source evidence/review states. No agent may invent GST rates, eligibility, ITC, HSN treatment, or Indian legal advice. Changes to tax logic require verified current authority and the approved RBOS process/CA review where required. |
| AI and privacy | No new paid provider calls, provider activation, secrets, live shadow traffic, or customer-data transfer. Use synthetic/redacted data unless data use is separately approved. Model agreement is not ground-truth accuracy. |
| Invoice extraction | Evaluate against independently verified gold labels; report field-level exactness, row completeness, critical-field errors, silent hallucinations, latency and cost. Do not claim accuracy from a demo, pairwise agreement, or provisional labels. |
| Voice | Preserve the approved local Shruti pipeline and no-cost behaviour. Do not silently introduce cloud speech calls, credentials, or usage costs. |
| Playwright/CI | Follow the repository's Playwright and Visual Audit workflows. Do not copy upstream assumptions about retries, sharding, worker counts, or custom capture scripts. Current deterministic settings and group-level verification gates win. |
| Accessibility | Axe is necessary but not sufficient. Keep keyboard/focus, screen-reader, touch-target, responsive and actual Android TalkBack/camera/gallery/printer/share-sheet checks separate. |
| Visual acceptance | Real screenshots and the approved repository design contract are the acceptance evidence. Agent opinion, generated mockups, green CI, or Axe alone do not prove visual acceptance. |
| Release | Keep implementation, automated tests, visual acceptance, real-device checks, user acceptance, merge and deployment as separate statuses. No agent can authorize merge or deployment. |

### Specific upstream instruction conflicts to ignore or adapt

- **Test Automation Engineer:** useful guidance on semantic selectors, API-owned test data, no hard sleeps, debuggable traces and test-pyramid discipline. Its suggestions for --repeat-each=10, sharding, retry instrumentation, and quarantining tests do not override RBOS's configured single-worker/retries-zero policy or the RBOS visual-audit cadence.
- **Evidence Collector / Reality Checker:** use the evidence-first mindset only. Their sample commands assume a generic Laravel/simple-site project and a qa-playwright-capture.sh script that is not RBOS's authoritative workflow. Use RBOS Visual Audit artifacts instead.
- **Prompt Engineer:** use explicit schemas, versioning, edge cases, test fixtures, changelogs and regression tests. Do not adopt prompt templates that request hidden chain-of-thought or special reasoning tags.
- **AI Engineer / API Tester / Backend Architect:** their example accuracy thresholds, response-time targets, 10x traffic assumptions and broad technology lists are illustrative, not RBOS acceptance criteria. Derive thresholds from the real task and a measured baseline.
- **Identity & Access Engineer:** apply its OIDC, server-side authorization, tenant-context and adversarial-testing guidance where relevant. Do not introduce SAML, SCIM, passkeys, ABAC, or new identity vendors without a product requirement and architecture decision.
- **AI-Generated Code Security Auditor:** its Postgres/RLS and prompt-injection checks are useful. Supabase-specific assumptions (such as user_metadata, Supabase storage buckets, or Supabase service-role keys) must not be copied as if RBOS used Supabase.
- **UI Finish-Gate Reviewer:** use its product-specificity, screenshots, design-contract and state-coverage principles. The optional UIZZE reference service is not a RBOS dependency.
- **Bookkeeper & Controller / Tax Strategist:** use as challenge checklists only. Their GAAP/general multi-jurisdiction assumptions do not override RBOS's India-first, source-evidence and CA-review requirements.
- **Retail Customer Returns:** use only to generate user scenarios and policy questions. RBOS's returns-adjustments workflow, roles, original-cost/WAC logic and accounting rules remain authoritative.

## 6. Specialist operating protocol

Each invocation should be framed with:

1. **Task and decision:** what must be reviewed, and what decision the review supports.
2. **Scope/non-goals:** exact routes/files/domain rules in scope and what must not change.
3. **Evidence pack:** exact branch/commit, diff, current relevant docs, tests, screenshots, logs or approved synthetic samples.
4. **RBOS invariants:** relevant tenant, accounting, GST, WAC, AI provider, privacy, UI, CI and deployment constraints.
5. **Required output:** findings ranked by severity; each material finding must identify evidence, impact, confidence, reproduction/test, proposed correction, and whether it is verified or only a hypothesis.
6. **Permission:** explicitly state "read-only review; do not modify files, call external providers, change configuration, merge, or deploy".

Reject unsupported recommendations. Findings without a source location, reproduction path, or evidence should be labelled as hypotheses, not defects.

## 7. Pilot plan and value measurement

Run three read-only pilots before making the matrix routine:

| Pilot | Specialist pair | Evidence pack | Success signal |
|---|---|---|---|
| PR review | Code Reviewer + Minimal Change Engineer | One representative, non-trivial RBOS PR diff, acceptance criteria, relevant tests | At least one independently verified, non-duplicate material finding or meaningful reduction in unnecessary scope |
| Invoice extraction | AI Engineer + Prompt Engineer (or Model QA Specialist for a gold-label benchmark) | Versioned prompt/schema, synthetic or approved redacted samples, failure taxonomy, verified labels if available | Finds a reproducible failure mode or test gap that improves field-level evaluation; no unsupported accuracy claim or provider/config change |
| Tenant security | Identity & Access Engineer + AI-Generated Code Security Auditor | Threat model, RLS and database-strategy docs, auth/route matrix, relevant migrations and adversarial tests | Produces at least one concrete, testable security question or finding that RBOS's existing review missed, or confirms coverage with evidence |

### Score each pilot

Record:

- **Unique verified findings:** confirmed issues not already known or duplicated.
- **Severity and materiality:** whether the finding changes a real product/security/release decision.
- **False-positive rate:** suggestions that do not survive code/doc/test verification.
- **Coverage gain:** acceptance criteria, edge cases, or attacker paths added to review.
- **Time overhead:** additional review effort versus value delivered.
- **Policy conflicts:** any suggestion that violates RBOS contracts or asks for unsafe execution.

**Keep/stop rule (proposed):** continue using a specialist only when it repeatedly adds a verified, non-duplicate finding or measurable coverage gain without an unacceptable false-positive rate or extra setup burden. Otherwise remove it from the default matrix. Do not count volume of comments as value.

## 8. Trigger-based activation: how we decide whether to use an agent

**Default:** ChatGPT performs a short task triage first. No specialist is invoked for routine work. If a specialist is useful, choose one lead; add at most one challenger only when the decision spans a second discipline or carries material risk.

### Triage questions

1. Is this a product/business decision, a user-workflow decision, an engineering decision, a security/privacy decision, an AI-quality decision, or a release/evidence decision?
2. Is the task consequential, ambiguous, cross-functional, repeated, or high-risk enough that a specialist perspective could change the decision?
3. What exact decision or risk should the specialist evaluate? If there is no clear question, do not invoke one.
4. Is the relevant evidence available? If not, gather it first or label the review as discovery/hypothesis generation rather than a verdict.
5. Can one specialist cover the question? Add a challenger only for a distinct concern, not for a second opinion by habit.

### Activation rules

| Trigger / work type | Lead perspective | Add a challenger when | Do not invoke for |
|---|---|---|---|
| New feature idea, new workflow, major scope/roadmap decision, recurring customer feedback, onboarding proposition, product trade-off | **Product Manager** | Business Strategist if positioning, segment, differentiation, monetisation or business viability is at stake; UX Researcher if the key uncertainty is shopkeeper behaviour/usability | Routine bug fixes, implementation details, isolated copy corrections or already-approved scope with clear acceptance criteria |
| Market positioning, target segment, competitor differentiation, business model, expansion or strategic prioritisation | **Business Strategist** | Product Manager to translate strategy into a coherent product/roadmap decision | Ordinary feature refinement or a question answerable from existing RBOS product decisions |
| Shopkeeper journey, confusing UI, task completion, accessibility/usability friction, field feedback or observed user behaviour | **UX Researcher** | UI Finish-Gate Reviewer for an implemented screen/state review; Product Manager if findings imply a product-scope change | Backend-only changes with no user-facing workflow impact |
| Multi-step business process, unclear business rules, roles, exceptions, source documents, reconciliation, stock or accounting workflow requirements | **Product Manager using the Business Analysis checklist below** | Relevant domain/security/engineering reviewer only when policy or technical risk requires it | Simple implementation tasks where requirements and invariants are already explicit |
| API, domain boundary, persistence, eventing or major technical design | Relevant **Software/Backend Architect** | Security or Database specialist when the change crosses those risk boundaries | Small, local code changes within established patterns |
| Authentication, authorization, tenant context, RLS, file access, secrets or trust boundaries | **Identity & Access Engineer** or **Application Security Engineer** | AI-Generated Code Security Auditor / Security Architect for adversarial challenge | Pure presentation changes with no auth/data boundary impact |
| Prompt, model, OCR, extraction pipeline, voice intent or AI provider behaviour | **AI Engineer** | Prompt Engineer for prompt/schema changes; Model QA Specialist for benchmark/quality claims; Privacy/Security for data boundary changes | UI-only work that does not change AI behaviour or data handling |
| Query, schema, migration, index, transaction or locking change | **Database Optimizer** | Identity & Access/Security reviewer when tenant data or RLS is touched | Frontend-only work or query changes with no meaningful data/performance risk |
| Playwright strategy, flaky end-to-end journey, accessibility or visual acceptance | **Test Automation Engineer**, **Accessibility Auditor**, or **UI Finish-Gate Reviewer** according to the specific question | Evidence Collector / Reality Checker when release claims or evidence completeness are disputed | Routine code changes whose existing tests and acceptance path are clear |
| Production latency, outage, reliability, resource use or operational alert | **SRE** or **Performance Benchmarker** | Relevant backend/database/AI specialist when evidence points to that subsystem | Feature ideation without an operational/performance concern |
| Before claiming a high-risk change is ready, visually accepted or release-ready | **Reality Checker** | Evidence Collector if artifact/evidence collection itself is the gap | Every ordinary PR by default; normal CI and review remain mandatory |

### Business-analysis checklist (used by the Product Manager)

For complex shopkeeper/business workflows, the Product Manager should explicitly examine:

- As-is workflow and the proposed to-be workflow, including actors and hand-offs.
- Business objective, user jobs, triggers, preconditions and completion outcome.
- Functional requirements, business rules, validation and exception paths.
- Roles, approvals, reversals, auditability and source-document requirements.
- Data ownership, state transitions, integrations and downstream effects.
- Accounting, inventory/WAC, GST and tenant-isolation invariants that must not change.
- Non-functional requirements: reliability, latency, offline/poor-network behaviour, accessibility, privacy and supportability.
- Acceptance criteria, unresolved questions, assumptions and evidence needed to validate them.

There is **no separate Business Analyst agent** in the inspected upstream product division. Do not invent or install one. This checklist supplies the BA discipline without duplicating the Product Manager role. If a future business-analysis role is found in upstream or another source, evaluate it against this responsibility before adding it.

### No-agent fast path

Do not invoke Agency Agents when the work is a typo, straightforward copy update, isolated low-risk bug with a known cause, routine refactor within established patterns, mechanical documentation correction, or a task whose scope and acceptance criteria are already settled. ChatGPT still performs normal repository inspection, tests and RBOS workflow checks.

### Product context required for product reviews

Before the first Product Manager review, load the current repository context—not generic memory alone:

1. `docs/product/vision-nongoals-users-jtbd.md` — vision, principles, non-goals, target users and jobs.
2. `docs/product/market-opportunity-and-product-strategy.md` — target market, positioning, competitor context and strategic hypotheses; distinguish proposed direction from validated evidence.
3. `docs/product/roadmap.md` — dependency and sequencing intent; verify current implementation separately because the roadmap explicitly warns that historical status can be stale.
4. `docs/product/assumptions-register.md` and `docs/product/open-questions.md` — unresolved assumptions and questions.
5. `docs/decisions/product-owner-decisions.md` — authoritative product-owner decisions and their status; never turn an open/deferred item into an approved decision.
6. Relevant module handover, implementation status, source code, tests, user feedback and pilot evidence for the feature being reviewed.

The Product Manager must separate **verified current behaviour**, **approved product direction**, **proposed ideas**, **open assumptions** and **unvalidated market hypotheses**. It must not infer that a roadmap item is implemented or that a strategic hypothesis is proven. The product owner remains the decision-maker.

## 9. Adoption decision

- **Adopt now:** the selective, read-only, maximum-two-specialist review model.
- **Pilot first:** PR review, handwritten invoice extraction, and tenant security.
- **Do not adopt:** autonomous agent orchestration, global installation, automatic AI-provider routing, or a new agent runtime.
- **Do not claim yet:** measured quality improvement. The use cases and candidate instructions have been mapped; the three value pilots still need to be run and scored.
- **Revisit later:** finance/reconciliation, retailer returns, purchase workflows, voice, Cloud Run FinOps, and PDF-specific roles only when those work items are actively in scope.

## 10. References

### Agency Agents upstream
- [Repository and README](https://github.com/msitarzewski/agency-agents)
- [Canonical division list](https://github.com/msitarzewski/agency-agents/blob/main/divisions.json)
- [Conversion script](https://github.com/msitarzewski/agency-agents/blob/main/scripts/convert.sh)
- [Installer script](https://github.com/msitarzewski/agency-agents/blob/main/scripts/install.sh)

### RBOS design and security/business contracts
- [RBOS UI/UX workflow](../ux/RBOS-UI-UX-WORKFLOW.md)
- [Security threat model](../security/threat-model.md)
- [Authorization matrix](../security/authorization-matrix.md)
- [Tenant isolation and PostgreSQL RLS](../architecture/tenant-isolation-rls.md)
- [Database strategy and precision](../architecture/database-strategy.md)
- [AI Gateway operations and provider gates](../architecture/ai-gateway-operations.md)
- [Purchase-to-pay workflow](../workflows/purchase-to-pay.md)
- [Returns, adjustments and reversals](../workflows/returns-adjustments.md)
