# S01-S11 source-photo mapping and first-pass review notes — 2026-11-29

**Purpose:** preserve a stable mapping between the existing encrypted pilot IDs and the original image filenames supplied in this conversation. This is a working label-review note, not a gold-label declaration.

## Source image mapping

The mapping below was reconciled using the exact byte lengths/dimensions reported when the encrypted bundle was decrypted and verified. The uploaded image payloads are WebP despite their camera filenames ending in `.jpg`. The original photos are not copied into Git.

| Sample | Original filename | Bytes | Dimensions | Cohort | First-pass document observations |
|---|---|---:|---:|---|---|
| S01 | `97183.jpg` | 45,276 | 864×1536 | Monika | Invoice 459; date visually reads 6/11/2026; one row; TOTAL ₹17,500 |
| S02 | `97182.jpg` | 43,234 | 864×1536 | Monika | Invoice 450; date visually reads 6/11/2026; one row; TOTAL ₹11,000 |
| S03 | `97178.jpg` | 41,942 | 864×1536 | Monika | Invoice 451; date/year ambiguous; one row; TOTAL appears ₹7,500 |
| S04 | `97177.jpg` | 49,728 | 864×1536 | Monika | Invoice 452; date visually reads 5/11/2026; one row; TOTAL ₹17,400 |
| S05 | `97176.jpg` | 55,208 | 864×1536 | Monika | Invoice 453; date visually reads 5/11/2026; one row; TOTAL ₹15,800 |
| S06 | `97175.jpg` | 48,472 | 864×1536 | Monika | Invoice 454; date visually reads 6/11/2026; one row; TOTAL ₹17,500 |
| S07 | `97171.jpg` | 49,410 | 864×1536 | Monika | Invoice 455; date visually reads 6/11/2026; two rows; TOTAL ₹23,000 |
| S08 | `97170.jpg` | 39,374 | 864×1536 | Monika | Invoice 456; date visually reads 6/11/2026; one row; TOTAL ₹15,800 |
| S09 | `97169.jpg` | 45,074 | 864×1536 | Monika | Invoice 457; date visually reads 6/11/2026; one row; TOTAL ₹12,800 |
| S10 | `96453.jpg` | 95,676 | 1152×1536 | Anil | Invoice 468; date is unclear (looks like 20/1/26); dense table; printed TOTAL ₹10,020; separate handwritten ₹10,000 annotation near the signatory |
| S11 | `96452.jpg` | 89,012 | 1152×1536 | Anil | Invoice number/date unclear; dense table with 10 visible row entries in first pass; printed TOTAL ₹5,000 |

## Review boundaries

- The values above are an AI-assisted, single-review visual transcription draft. Every field that has a value in `handwritten-sales-bill-first-pass-label-review-2026-11-29.csv` has status `pending`, unless it is explicitly `uncertain` or `not_present`.
- No field has been marked `verified`. No second reviewer or adjudicator has signed off the labels.
- Descriptions, models, serial-like identifiers and most row boundaries on S10/S11 remain uncertain. The provisional count of 14 for S10 is explicitly marked uncertain; S11's ten visible row entries still require independent row-boundary confirmation.
- For S01-S09, the Rate cell appears blank in the source forms. For S11, the Rate column also appears blank. These are recorded as `not_present` in the draft, pending human confirmation. S10 contains handwritten Rate values, but they have not been transcribed in this pass.
- S10's printed TOTAL box (₹10,020) must remain distinct from the handwritten ₹10,000 signatory-area annotation. Do not substitute one for the other.
- The draft excludes customer names, mobile numbers, addresses and other personal identifiers. The source photos remain outside Git.
- This draft is for human adjudication. Do not use it to publish an extraction-accuracy percentage until the pending/uncertain fields and row boundaries have been reviewed.

## Companion files

- [First-pass field/row label review CSV](./handwritten-sales-bill-first-pass-label-review-2026-11-29.csv)
- [Haiku-only pilot execution report](./handwritten-sales-bill-haiku-pilot-results-2026-11-29.md)
- [Phase 1 execution handover](./handwritten-sales-invoice-accuracy-handover.md)
