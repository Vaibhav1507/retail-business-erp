# Phase 1 — dataset setup and reproducible integrity checks

## One-time secret setup

The source images are customer invoices. The public repository contains only AES-256-GCM ciphertext. The key is delivered separately and must never be committed.

1. Open Vaibhav1507/retail-business-erp -> Settings -> Secrets and variables -> Actions.
2. Choose New repository secret.
3. Name it HANDWRITTEN_BILLS_AES256_KEY.
4. Paste the 64-character hex key from the separately supplied key file.
5. Save, then securely delete the downloaded key file. Do not paste it into chat or a GitHub issue.

## Validate the encrypted bundle

1. Open Actions -> Handwritten sales-bill dataset integrity.
2. Choose Run workflow on the Phase 1 branch.
3. Keep verify_encrypted_dataset enabled.
4. Confirm the run reports 11 sample IDs and dimensions/byte lengths, with no image content.
5. The workflow makes no model calls and uploads no artifacts.

## Local deterministic tests

```bash
cd experiments/handwritten-bill-benchmark
python -m pip install -r requirements-dataset.txt
python -m unittest -v test_dataset_crypto.py
```

## Explicitly not enabled

No model provider is called by the integrity workflow. A Haiku-primary baseline requires a separate approved run after verifying Anthropic billing/credit and current data-use/retention terms. The current V2 design prohibits sending real invoices to Gemini Free Tier and requires Groq Zero Data Retention before real customer invoices. Do not enable shadow flags or production configuration as part of Phase 1.
