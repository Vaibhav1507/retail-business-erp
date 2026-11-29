from __future__ import annotations
import hashlib, io, json, zipfile
from pathlib import Path, PurePosixPath
from PIL import Image
from cryptography.hazmat.primitives.ciphers.aead import AESGCM

MAGIC = b"RBOSBILLENC1"
AAD = b"RBOS handwritten sales bills v1"
EXPECTED = {f"S{i:02d}" for i in range(1, 12)}
MAX_CIPHERTEXT = 20 * 1024 * 1024
MAX_IMAGE = 12 * 1024 * 1024
MAX_TOTAL = 100 * 1024 * 1024

def decrypt_bytes(encrypted: bytes, key_hex: str) -> bytes:
    if len(encrypted) > MAX_CIPHERTEXT or not encrypted.startswith(MAGIC):
        raise ValueError("Invalid or oversized encrypted benchmark bundle")
    try:
        key = bytes.fromhex(key_hex)
    except ValueError as exc:
        raise ValueError("Dataset key must be 64 hexadecimal characters") from exc
    if len(key) != 32:
        raise ValueError("Dataset key must decode to exactly 32 bytes")
    nonce_start = len(MAGIC)
    nonce = encrypted[nonce_start:nonce_start + 12]
    ciphertext = encrypted[nonce_start + 12:]
    if len(nonce) != 12 or not ciphertext:
        raise ValueError("Encrypted benchmark bundle is truncated")
    try:
        return AESGCM(key).decrypt(nonce, ciphertext, AAD)
    except Exception as exc:
        raise ValueError("Benchmark bundle authentication failed") from exc

def inspect_zip(payload: bytes) -> tuple[dict, dict[str, bytes]]:
    try:
        archive = zipfile.ZipFile(io.BytesIO(payload))
    except zipfile.BadZipFile as exc:
        raise ValueError("Decrypted benchmark payload is not a ZIP archive") from exc
    with archive:
        infos = [x for x in archive.infolist() if not x.is_dir()]
        names = [x.filename for x in infos]
        if len(names) != 12 or len(set(names)) != 12:
            raise ValueError("Expected exactly 11 images and one manifest")
        if any(PurePosixPath(n).name != n or n.startswith(".") for n in names):
            raise ValueError("Unsafe archive path")
        image_names = {}
        for name in names:
            if name == "manifest.json":
                continue
            member = PurePosixPath(name)
            sample_id = member.stem
            if member.name != name or name.startswith(".") or sample_id not in EXPECTED or member.suffix.lower() not in {".jpg", ".jpeg", ".png", ".webp"}:
                raise ValueError(f"Unexpected or unsafe dataset member: {name}")
            if sample_id in image_names:
                raise ValueError(f"Duplicate image for {sample_id}")
            image_names[sample_id] = name
        if set(image_names) != EXPECTED:
            raise ValueError("Dataset must contain exactly S01-S11 plus manifest.json")
        if sum(x.file_size for x in infos) > MAX_TOTAL:
            raise ValueError("Benchmark bundle expands beyond the permitted size")
        data = {}
        for info in infos:
            if info.file_size > MAX_IMAGE or info.file_size < 1:
                raise ValueError(f"Invalid image/manifest size: {info.filename}")
            data[info.filename] = archive.read(info)
    try:
        manifest = json.loads(data.pop("manifest.json"))
    except (KeyError, json.JSONDecodeError) as exc:
        raise ValueError("Dataset manifest is missing or invalid") from exc
    if manifest.get("dataset_version") != "handwritten-sales-bills-v1" or manifest.get("sample_count") != 11:
        raise ValueError("Unexpected benchmark manifest version or sample count")
    rows = manifest.get("samples")
    if not isinstance(rows, list) or {r.get("sample_id") for r in rows} != EXPECTED or len(rows) != 11:
        raise ValueError("Manifest sample IDs must be exactly S01-S11")
    for row in rows:
        sid = row["sample_id"]
        name = image_names[sid]
        raw = data.get(name)
        if raw is None or hashlib.sha256(raw).hexdigest() != row.get("sha256"):
            raise ValueError(f"Image hash mismatch for {sid}")
        with Image.open(io.BytesIO(raw)) as image:
            image.verify()
        with Image.open(io.BytesIO(raw)) as image:
            image_format = image.format
            width, height = image.size
        if image_format not in {"JPEG", "PNG", "WEBP"}:
            raise ValueError(f"Unsupported image format for {sid}: {image_format}")
        if width != row.get("width") or height != row.get("height") or len(raw) != row.get("bytes"):
            raise ValueError(f"Image metadata mismatch for {sid}")
    return manifest, data

def decrypt_to_directory(encrypted_path: Path, output_dir: Path, key_hex: str) -> list[dict]:
    payload = decrypt_bytes(encrypted_path.read_bytes(), key_hex)
    manifest, images = inspect_zip(payload)
    output_dir.mkdir(parents=True, exist_ok=True)
    rows = []
    extensions = {"JPEG": ".jpg", "PNG": ".png", "WEBP": ".webp"}
    for row in manifest["samples"]:
        sid = row["sample_id"]
        source_name = next(name for name in images if PurePosixPath(name).stem == sid)
        raw = images[source_name]
        with Image.open(io.BytesIO(raw)) as image:
            image_format = image.format
        output_name = f"{sid}{extensions[image_format]}"
        (output_dir / output_name).write_bytes(raw)
        rows.append({"sample_id": sid, "format": image_format, "width": row["width"],
                     "height": row["height"], "bytes": len(raw)})
    return rows

def main() -> None:
    import argparse, os
    parser = argparse.ArgumentParser(description="Decrypt and verify the encrypted RBOS 11-bill pilot dataset.")
    parser.add_argument("--encrypted", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    key = os.environ.get("HANDWRITTEN_BILLS_AES256_KEY", "")
    if not key:
        raise SystemExit("Missing HANDWRITTEN_BILLS_AES256_KEY Actions secret")
    rows = decrypt_to_directory(args.encrypted, args.output, key)
    print("Verified 11 encrypted benchmark images (no image content emitted).")
    for row in rows:
        print(f'{row["sample_id"]}: {row["format"]} {row["width"]}x{row["height"]}, {row["bytes"]} bytes')

if __name__ == "__main__":
    main()
