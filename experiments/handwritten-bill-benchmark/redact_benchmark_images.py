#!/usr/bin/env python3
"""Create deterministic PII-redacted PNGs for the Phase 2 image-input benchmark.

Original source files are read-only and never modified. Only the redacted copies are
eligible for provider transmission. Masks are versioned, sample-specific rectangles
reviewed against the S01-S11 source photos. No source pixels are emitted to stdout.
"""
from __future__ import annotations

import argparse
import json
from pathlib import Path
from PIL import Image, ImageDraw

EXPECTED = {
    **{f"S{i:02d}": (864, 1536) for i in range(1, 10)},
    "S10": (1152, 1536),
    "S11": (1152, 1536),
}
REDACTION_VERSION = "rbos-sales-bills-redaction-v2"

# Coordinates are x1,y1,x2,y2 in original pixel space.
# Masks remove customer identity/contact/tax fields, phone numbers and signatures.
# S10/S11 received additional header strips after source inspection found handwriting above
# the original top masks. Financial columns and printed TOTAL values remain visible; S10's
# separate signatory-area amount annotation is intentionally retained with adjacent ink.
MASKS = {
    "S01": [(40,460,820,505),(40,545,820,665),(40,1240,520,1325),(500,1240,740,1325)],
    "S02": [(40,475,820,520),(280,535,820,680),(220,585,820,680),(40,1300,520,1380),(520,1300,780,1380)],
    "S03": [(60,540,800,590),(60,635,800,755),(40,1370,520,1490),(610,1370,800,1450)],
    "S04": [(45,425,820,475),(45,520,820,660),(40,1300,520,1380),(550,1300,790,1380)],
    "S05": [(45,465,820,520),(45,565,820,695),(40,1390,520,1470),(590,1390,800,1470)],
    "S06": [(45,485,820,525),(45,555,820,675),(40,1260,520,1345),(560,1260,800,1345)],
    "S07": [(45,505,820,550),(45,585,820,715),(40,1320,520,1400),(590,1320,800,1400)],
    "S08": [(45,495,820,540),(45,580,820,710),(40,1300,520,1385),(560,1300,800,1385)],
    "S09": [(45,500,820,545),(45,575,820,700),(40,1250,520,1340),(600,1250,790,1340)],
    "S10": [(0,290,1152,385),(180,250,750,295),(0,1260,740,1536),(760,1400,1152,1536)],
    "S11": [(0,280,1152,365),(180,250,650,285),(0,1210,1152,1536)],
}

def redact_dataset(input_dir: Path, output_dir: Path) -> list[dict]:
    input_dir = input_dir.resolve()
    output_dir.mkdir(parents=True, exist_ok=True)
    found = {}
    for path in input_dir.iterdir():
        if path.is_file() and path.suffix.lower() in {".jpg", ".jpeg", ".png", ".webp"}:
            sample_id = path.stem.upper()
            if sample_id not in EXPECTED or sample_id in found:
                raise ValueError(f"Unexpected or duplicate source image: {path.name}")
            found[sample_id] = path
    if set(found) != set(EXPECTED):
        missing = sorted(set(EXPECTED) - set(found))
        extra = sorted(set(found) - set(EXPECTED))
        raise ValueError(f"Expected exactly S01-S11; missing={missing}, extra={extra}")

    manifest = []
    for sample_id in sorted(EXPECTED):
        source = found[sample_id]
        with Image.open(source) as opened:
            opened.load()
            if opened.size != EXPECTED[sample_id]:
                raise ValueError(f"{sample_id}: unexpected dimensions {opened.size}")
            image = opened.convert("RGB")
        draw = ImageDraw.Draw(image)
        for box in MASKS[sample_id]:
            x1, y1, x2, y2 = box
            if x1 < 0 or y1 < 0 or x2 > image.width or y2 > image.height or x2 <= x1 or y2 <= y1:
                raise ValueError(f"{sample_id}: invalid redaction mask {box}")
            draw.rectangle(box, fill=(0, 0, 0))
        destination = output_dir / f"{sample_id}.png"
        image.save(destination, format="PNG", compress_level=1)
        manifest.append({
            "sample_id": sample_id,
            "width": image.width,
            "height": image.height,
            "source_bytes": source.stat().st_size,
            "redacted_bytes": destination.stat().st_size,
            "redaction_version": REDACTION_VERSION,
            "masked_regions": len(MASKS[sample_id]),
        })

    (output_dir / "redaction-manifest.json").write_text(
        json.dumps({"version": REDACTION_VERSION, "samples": manifest}, indent=2),
        encoding="utf-8",
    )
    return manifest

def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--input", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    rows = redact_dataset(args.input, args.output)
    print(f"Created {len(rows)} redacted PNGs using {REDACTION_VERSION}.")
    for row in rows:
        print(f"{row['sample_id']}: {row['width']}x{row['height']}, {row['redacted_bytes']} redacted bytes")

if __name__ == "__main__":
    main()
