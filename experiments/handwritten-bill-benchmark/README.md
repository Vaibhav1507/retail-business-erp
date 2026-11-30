# Encrypted handwritten sales-bill pilot dataset

This is an 11-image pilot dataset, not a statistically representative or gold-labelled benchmark. The original JPEGs contain customer data, so only AES-256-GCM ciphertext belongs in this public repository.

## Storage and key handling

- The committed private-dataset-v1.enc file contains authenticated AES-256-GCM ciphertext for S01-S11 and a non-PII manifest. ZIP members are historically named with a .jpg suffix, but actual image payloads are WebP. The validator checks signatures, hashes, byte lengths and dimensions, then writes verified bytes with the detected .webp extension without recompression.
- The 256-bit key is not in Git. Store it as repository Actions secret HANDWRITTEN_BILLS_AES256_KEY (64 hex characters).
- Never paste the key into issues, PRs, chat, workflow logs or artifacts.
- Keep the key file outside the repository and delete it after saving the secret. Rotate the key if exposed.
- The ciphertext is public because this repository is public. Deleting it later does not remove ciphertext from Git history; destroy the key for cryptographic erasure.

## GitHub Actions

- Pull requests run crypto/dataset unit tests and a plaintext-image guard. This job does not need the decryption key and makes no provider calls.
- After PR #131 is merged to the default branch and the repository secret is configured, manually run Actions -> Handwritten sales-bill dataset integrity -> Run workflow. GitHub only offers workflow_dispatch for workflows present on the default branch. It decrypts into ephemeral runner storage, verifies exactly S01-S11, hashes and dimensions, prints metadata only, and deletes plaintext.
- The integrity workflow makes zero Anthropic, Gemini, Groq or other model requests. It creates no artifacts and publishes no invoice content.
- The legacy model-comparison workflow remains manual and paid-call gated. Do not run it without separate data-use and spend authorization.

## Sample mapping

S01-S09 are Monika Electronics; S10 is Anil Sports & Stationery bill 468; S11 is the separate Anil Rs 5,000 bill. The encrypted manifest records only sample ID, image dimensions, byte length and SHA-256.

## Temporary use and removal

At Phase 5 closure, remove the ciphertext from active branches, delete the Actions secret and local key copies. Git history may retain ciphertext bytes; destroying the key is the cryptographic-erasure step.


## Phase 2 image-input benchmark

The old Haiku-vs-Gemini workflow has been replaced for this experiment by the Haiku-only six-variant benchmark. See [the Phase 2 protocol](../../docs/quality/handwritten-sales-bill-phase2-image-input-benchmark.md).

- The manual workflow defaults paid-call authorization to **false** and only runs from `feature/phase2-sales-invoice-image-preparation`.
- It decrypts the existing bundle in ephemeral storage, redacts customer identity/contact/tax fields and signatures, and sends only redacted PNGs to Haiku.
- It compares OriginalOnly, FullPageOnly, FullPageAndHeader, FullPageAndProductTable, FullPageAndFooterTotals and FullPageAndAllRegions.
- It requires two-reviewer verified labels for every sample before making the first provider request.
- It writes metrics only. No source images, redacted images or raw extracted values are uploaded as artifacts.
