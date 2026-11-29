# Handwritten sales-bill pilot dataset — privacy and benchmark protocol

**Status:** encrypted 11-image pilot prepared for controlled CI integrity checks; labels provisional; no live model baseline yet.  
**Repository visibility:** public. Only authenticated AES-256-GCM ciphertext is intended to be committed.  
**Dataset:** S01-S11 (9 Monika Electronics, 2 Anil Sports & Stationery).

## Data minimisation

- Original photos contain customer personal information. They are encrypted before Git storage; no plaintext source image, EXIF dump, customer field, extracted customer value or provider payload is committed.
- The encrypted archive contains stable opaque IDs, original image bytes and a non-PII manifest with SHA-256, dimensions and byte length.
- The AES-256 key is stored only as repository Actions secret HANDWRITTEN_BILLS_AES256_KEY, never in source control or CI output.
- The integrity workflow decrypts only into ephemeral runner storage, verifies hashes/dimensions, prints metadata only, deletes plaintext, makes no model requests and creates no artifacts.
- Repository visibility is public. Ciphertext confidentiality depends on keeping the random 256-bit key secret. Deleting the ciphertext from the tip does not erase Git history; key destruction is required for cryptographic erasure.

## Retention and deletion

- Owner requested temporary GitHub availability until the five-phase programme is complete.
- Keep ciphertext only until the programme dataset-retirement step; review necessity at Phase 5 closure.
- Destroy the Actions secret and all local key copies when the dataset is retired or if key exposure is suspected.
- No raw provider-response persistence or GitHub artifact retention is enabled. A separate retention decision and secure replay-store design are required before storing raw model outputs.

## Benchmark interpretation

- Eleven images are the current pilot development batch only. They are not a representative 50-100 invoice corpus and cannot provide a valid 20% holdout.
- All labels remain provisional until independent human review and adjudication. Current visual notes are not gold truth.
- Preserve the seven historic app comparisons as a separate regression cohort. S06-S09 are included in the pilot image dataset but have no historic app output.
- Never score uncertain/unreadable fields as model misses or promote peer agreement to accuracy.


## Image encoding verification — 2026-11-29

The encrypted pilot bundle contains 11 WebP-encoded image payloads stored under historical .jpg ZIP member names. Validation uses image signatures and manifest metadata rather than trusting those extensions. The CI decryptor writes verified bytes using their detected .webp extension and does not recompress them.
