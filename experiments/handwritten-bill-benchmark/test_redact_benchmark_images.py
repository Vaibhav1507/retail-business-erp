import tempfile
import unittest
from pathlib import Path
from PIL import Image
from redact_benchmark_images import EXPECTED, MASKS, redact_dataset

class RedactionTests(unittest.TestCase):
    def make_dataset(self, root: Path) -> Path:
        source = root / "source"
        source.mkdir()
        for sample_id, dimensions in EXPECTED.items():
            Image.new("RGB", dimensions, (240, 240, 240)).save(source / f"{sample_id}.png")
        return source

    def test_redacts_exact_eleven_samples_and_preserves_source_files(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            source = self.make_dataset(root)
            before = {p.name: p.read_bytes() for p in source.iterdir()}
            output = root / "redacted"
            rows = redact_dataset(source, output)
            self.assertEqual(11, len(rows))
            self.assertEqual(11, len(list(output.glob("S*.png"))))
            self.assertEqual(before, {p.name: p.read_bytes() for p in source.iterdir()})
            for sample_id, boxes in MASKS.items():
                with Image.open(output / f"{sample_id}.png") as image:
                    self.assertEqual(EXPECTED[sample_id], image.size)
                    for x1, y1, x2, y2 in boxes:
                        self.assertEqual((0, 0, 0), image.getpixel(((x1+x2)//2, (y1+y2)//2)))

    def test_rejects_missing_sample(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            source = self.make_dataset(root)
            (source / "S11.png").unlink()
            with self.assertRaises(ValueError):
                redact_dataset(source, root / "redacted")

    def test_rejects_wrong_dimensions(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            source = self.make_dataset(root)
            Image.new("RGB", (10, 10)).save(source / "S01.png")
            with self.assertRaises(ValueError):
                redact_dataset(source, root / "redacted")

if __name__ == "__main__":
    unittest.main()
