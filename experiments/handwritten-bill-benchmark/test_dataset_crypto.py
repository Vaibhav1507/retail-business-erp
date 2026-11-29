import io, json, unittest, zipfile, hashlib, tempfile
from pathlib import Path
from PIL import Image
from cryptography.hazmat.primitives.ciphers.aead import AESGCM
from dataset_crypto import AAD, MAGIC, decrypt_bytes, decrypt_to_directory, inspect_zip

KEY = bytes(range(32))
KEY_HEX = KEY.hex()

def fixture():
    content = io.BytesIO()
    rows = []
    with zipfile.ZipFile(content, "w", compression=zipfile.ZIP_DEFLATED) as z:
        for i in range(1, 12):
            sid = f"S{i:02d}"
            img = Image.new("RGB", (32 + i, 48), "white")
            raw_io = io.BytesIO()
            img.save(raw_io, format="WEBP" if i % 2 else "JPEG")
            raw = raw_io.getvalue()
            z.writestr(sid + ".jpg", raw)
            rows.append({"sample_id":sid,"file":sid+".jpg","sha256":hashlib.sha256(raw).hexdigest(),
                         "width":32+i,"height":48,"bytes":len(raw)})
        z.writestr("manifest.json", json.dumps({"dataset_version":"handwritten-sales-bills-v1",
                 "sample_count":11,"samples":rows}))
    nonce = bytes(range(12))
    return MAGIC + nonce + AESGCM(KEY).encrypt(nonce, content.getvalue(), AAD)

class DatasetCryptoTests(unittest.TestCase):
    def test_decrypts_and_validates_exact_eleven_sample_fixture(self):
        manifest, images = inspect_zip(decrypt_bytes(fixture(), KEY_HEX))
        self.assertEqual(11, manifest["sample_count"])
        self.assertEqual(11, len(images))
        self.assertIn("S11.jpg", images)

    def test_extracts_with_actual_image_extension_without_recompressing(self):
        with tempfile.TemporaryDirectory() as temp:
            encrypted_path = Path(temp) / "dataset.enc"
            output = Path(temp) / "images"
            encrypted_path.write_bytes(fixture())
            rows = decrypt_to_directory(encrypted_path, output, KEY_HEX)
            self.assertEqual(11, len(rows))
            self.assertTrue((output / "S01.webp").is_file())
            self.assertTrue((output / "S02.jpg").is_file())
            self.assertEqual("WEBP", rows[0]["format"])

    def test_rejects_wrong_key_and_tampering(self):
        encrypted = bytearray(fixture())
        with self.assertRaisesRegex(ValueError, "authentication failed"):
            decrypt_bytes(bytes(encrypted), bytes(reversed(KEY)).hex())
        encrypted[-1] ^= 1
        with self.assertRaisesRegex(ValueError, "authentication failed"):
            decrypt_bytes(bytes(encrypted), KEY_HEX)

    def test_rejects_missing_sample(self):
        payload = io.BytesIO()
        with zipfile.ZipFile(payload, "w") as z:
            for i in range(1, 11):
                z.writestr(f"S{i:02d}.jpg", b"x")
            z.writestr("manifest.json", "{}")
        nonce = bytes(range(12))
        encrypted = MAGIC + nonce + AESGCM(KEY).encrypt(nonce, payload.getvalue(), AAD)
        with self.assertRaisesRegex(ValueError, "Expected exactly 11 images and one manifest"):
            inspect_zip(decrypt_bytes(encrypted, KEY_HEX))

if __name__ == "__main__":
    unittest.main()
