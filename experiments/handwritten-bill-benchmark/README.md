# Encrypted handwritten sales-bill pilot dataset

This is an 11-image pilot dataset, not a statistically representative or gold-labelled benchmark. The original JPEGs contain customer data, so only AES-256-GCM ciphertext belongs in this public repository.

## Storage and key handling

- The expected private-dataset-v1.enc path will contain authenticated AES-256-GCM ciphertext for S01-S11 and a non-PII manifest. The encrypted bundle is generated separately and still needs the owner to upload it; it is not yet committed to this branch.
- The 256-bit key is not in Git. Store it as repository Actions secret HANDWRITTEN_BILLS_AES256_KEY (64 hex characters).
- Never paste the key into issues, PRs, chat, workflow logs or artifacts.
- Keep the key file outside the repository and delete it after saving the secret. Rotate the key if exposed.
- The ciphertext is public because this repository is public. Deleting it later does not remove ciphertext from Git history; destroy the key for cryptographic erasure.

## GitHub Actions

- Pull requests run crypto/dataset unit tests and a plaintext-image guard. This job does not need the decryption key and makes no provider calls.
- Manually run Actions -> Handwritten sales-bill dataset integrity -> Run workflow after adding the secret. It decrypts into ephemeral runner storage, verifies exactly S01-S11, hashes and dimensions, prints metadata only, and deletes plaintext.
- The integrity workflow makes zero Anthropic, Gemini, Groq or other model requests. It creates no artifacts and publishes no invoice content.
- The legacy model-comparison workflow remains manual and paid-call gated. Do not run it without separate data-use and spend authorization.

## Sample mapping

S01-S09 are Monika Electronics; S10 is Anil Sports & Stationery bill 468; S11 is the separate Anil Rs 5,000 bill. The encrypted manifest records only sample ID, image dimensions, byte length and SHA-256.

## Temporary use and removal

At Phase 5 closure, remove the ciphertext from active branches, delete the Actions secret and local key copies. Git history may retain ciphertext bytes; destroying the key is the cryptographic-erasure step.
