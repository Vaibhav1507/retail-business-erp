# Generate Invoice — shared header and density alignment

**Status:** CSS implementation present on `main`; full visual acceptance pending  
**Route:** `#/sell/bill`  
**Scope:** Visual consistency only for the existing New Sale / Generate Invoice screen.

## Problem evidence

The user's Android screenshots compare the current New Sale screen with the polished Home and Stock screens. New Sale omits the authenticated app header and uses a larger, separate visual scale. The current `invoice.css` explicitly hides `.invoice-focus .topbar`; the New Sale page then supplies its own large white header. Its mobile rules set 66px inputs, 17px input text, 23px section headings, 22px card padding and 15px labels.

Prior discussions confirm that Generate Invoice is the existing synchronous `#/sell/bill` workflow. Keep customer prefill/required fields, manual and handwritten import paths, editable review, optional identifiers, GST, stock, payment, offline, print/WhatsApp, Chat and final posting behaviour unchanged. The compact pre-V2 handwritten review remains the accepted interaction baseline.

## Design decision

1. Restore the existing authenticated green app header (shop identity and profile control) on this route.
2. Retain the compact New Sale page header underneath it, including its Back action and Draft state.
3. Align mobile typography and controls with existing app patterns: page title around 20px, labels 14px, body/input text 14–16px, 52px fields, 16px card padding and 16px card radius.
4. Reduce the vertical size of the stepper, customer card, product card and sticky Review bill footer while preserving their order and semantics.
5. Keep the focused bill-entry shell and sticky footer; do not restore unrelated bottom navigation or change route semantics.

## Acceptance criteria

- Shared authenticated topbar is visible on `#/sell/bill` and retains its existing shop name/profile behaviour.
- New Sale title, Back and Draft remain visible below the app header.
- At 360px, 390px and 412px widths, no horizontal overflow, clipped labels, overlapping header elements or sticky-footer content obstruction.
- Heading, labels, fields, cards and spacing are consistent with Home/Stock visual scale.
- Existing customer, product, import, review, GST, payment and final sale behaviour is unchanged.
- Existing accessibility names, keyboard focus and minimum 44px interactive targets remain intact.
- Run the focused Generate Invoice Playwright journeys, responsive screenshot review and Axe WCAG 2 A/AA; inspect actual screenshots before claiming visual acceptance.

## Non-goals

No API, provider, extraction prompt/schema, database, accounting, inventory, GST calculation, customer validation, tenant/security, payment or posting changes. No redesign of Home, Stock or global navigation.

## Implementation record

- Branch: `ux/generate-invoice-app-shell-density`
- Implementation: the scoped CSS correction is already present on `main`; no component or business-logic changes were needed. The authenticated topbar is explicitly restored by the final `.invoice-focus .topbar { display: flex; }` rule, and the final density overrides set 52px fields, 14px labels, 20px page heading, 16px cards and a compact sticky footer.
- The earlier `ux/generate-invoice-app-shell-density` branch is stale/diverged from current `main` (11 commits behind). Its remaining CSS delta is the fixed 76px manual-description rule, now superseded by PR #134; do not revive or merge that branch.
- Prototype: not required for this evidence-led consistency correction; the repository specification is authoritative.
- Automated/visual validation: a dedicated Playwright/Axe audit is being unblocked by aligning the stale invoice-import E2E spec with the compact pre-V2 review contract. The audit must still run on the exact current head and screenshots/Axe results must be inspected.
- Merge/deployment: no new production deployment is authorised.
