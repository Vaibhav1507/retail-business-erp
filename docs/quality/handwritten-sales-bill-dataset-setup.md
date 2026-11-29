# Phase 1 — dataset setup and reproducible integrity checks

## One-time secret setup

The source images are customer invoices. The public repository contains only AES-256-GCM ciphertext. The key is delivered separately and must never be committed.

The owner has reported that repository secret HANDWRITTEN_BILLS_AES256_KEY is configured. GitHub does not allow reading the secret value back. Never paste the key into chat, issues, PRs or workflow output. Securely delete local key-file copies after confirming the secret was saved.

## Validate the encrypted bundle

1. Merge PR #131 to the repository default branch after reviewing its changes.
2. Open Actions -> Handwritten sales-bill dataset integrity.
3. Choose Run workflow and keep verify_encrypted_dataset enabled.
4. Confirm the run reports all 11 sample IDs, detected formats, dimensions and byte lengths, with no image content.
5. The workflow makes no model calls and uploads no artifacts. It deletes decrypted files from the ephemeral runner.

## Local deterministic tests

```bash
cd experiments/handwritten-bill-benchmark
python -m pip install -r requirements-dataset.txt
python -m unittest -v test_dataset_crypto.py
```

## Explicitly not enabled

No model provider is called by the integrity workflow. A Haiku-primary baseline requires a separate approved run after verifying Anthropic billing/credit and current data-use/retention terms. The current V2 design prohibits sending real invoices to Gemini Free Tier and requires Groq Zero Data Retention before real customer invoices. Do not enable shadow flags or production configuration as part of Phase 1.
