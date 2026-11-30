# Handwritten sales invoice review — accessibility and text-growth correction

**Status:** Implementation PR; automated and visual validation pending  
**Date:** 2026-11-29  
**Route:** `#/sell/bill`  
**Authoritative interaction:** [Compact pre-V2 review restoration](./handwritten-sales-invoice-review-simplification.md)

## Problem

Two contained defects remain in the restored compact Generate Invoice flow:

1. The normal manual product-description textarea has a fixed 76px maximum height and inner scrolling, despite using the existing auto-growth component. Long descriptions can therefore be clipped.
2. Extraction review warnings are visually adjacent to fields but are not consistently exposed as the invalid state or associated description for those inputs. Screen-reader users may not know which field needs attention.

Older UX notes also contain superseded review-preview and OCR-region requirements that conflict with the compact review restored in PR #124.

## Scope

- Remove the fixed height/max-height/inner-scroll constraint from the normal product-description textarea while retaining its 76px minimum, no-resize behaviour and existing automatic growth.
- Add a regression test that enters a long manual description and verifies the textarea grows beyond 76px.
- Give each field-level extraction warning a stable ID and associate it with the corresponding input via `aria-describedby`; expose `aria-invalid=true` while the warning exists.
- Apply the association to source bill number/date, extracted line description/serial/quantity/unit price/brand/model/HSN/discount, and extracted customer name/mobile fields.
- Preserve existing field-error descriptions where present, combining IDs rather than replacing existing validation associations.
- Mark the older handwritten-import refinement and V2 review section as superseded where they conflict with the compact review contract; keep historical rationale.

## Non-goals

No visual redesign, new dependency, extraction/provider/prompt/schema change, API/database change, source-document change, accounting/GST/stock/WAC/payment/tenant/posting change, or production configuration/deployment.

## Acceptance criteria

- A long normal product description grows automatically beyond 76px without a fixed maximum or inner scrollbar.
- Existing minimum height, typography, borders, radius and layout remain unchanged.
- Every field-level extraction warning is referenced by the affected input's `aria-describedby` and sets `aria-invalid=true`; clearing/correcting the warning removes the association.
- Existing form validation descriptions continue to work alongside extraction warnings.
- Focused GenerateInvoice tests pass, including long manual description growth and warning-to-field associations.
- Full RBOS invoice-import Playwright visual audit and Axe WCAG 2 A/AA run on the exact PR head; inspect screenshots/artifacts and report any remaining violations.
- Native Android camera/gallery, keyboard and TalkBack remain separate real-device checks.

## Delivery status

Prototype: not applicable; this is a contained bug/accessibility correction.  
Repository design specification: this document and the compact review restoration note.  
Implementation: in progress.  
Automated tests and CI: pending.  
Visual acceptance: pending exact-head screenshots/Axe inspection.  
Real-device acceptance: pending.  
Merge: authorised by the user, but only after validation.  
Production deployment: not authorised or included.
