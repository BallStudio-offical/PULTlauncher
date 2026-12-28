#!/usr/bin/env python3
"""Build a compact UI texture atlas from the committed reference image."""
from pathlib import Path
from PIL import Image
import json

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "assets" / "ui-atlas-source.png"
OUT = ROOT / "assets" / "ui-atlas.png"
MANIFEST = ROOT / "assets" / "ui-atlas.json"

# Pixel bounds measured against the 1586x992 source. The large center character
# and the purple background are deliberately excluded.
REGIONS = [
    ("store_card", (15, 69, 202, 207)),
    ("skin_card", (15, 234, 202, 361)),
    ("friends_card", (15, 374, 202, 519)),
    ("online_friends", (723, 66, 895, 139)),
    ("account_profile", (902, 66, 1133, 139)),
    ("sound_button", (1138, 66, 1205, 139)),
    ("mute_button", (1214, 66, 1283, 139)),
    ("chat_button", (1292, 66, 1360, 139)),
    ("currency_button", (1367, 61, 1438, 139)),
    ("settings_button", (1446, 66, 1518, 139)),
    ("promo_card", (1148, 418, 1520, 559)),
    ("bottom_game_info", (298, 802, 914, 947)),
    ("play_button", (913, 802, 1237, 947)),
]

def main():
    if not SOURCE.is_file():
        raise SystemExit(f"Missing source image: {SOURCE}")
    src = Image.open(SOURCE).convert("RGBA")
    w, h = src.size
    crops = []
    for name, box in REGIONS:
        x1, y1, x2, y2 = box
        if not (0 <= x1 < x2 <= w and 0 <= y1 < y2 <= h):
            raise ValueError(f"Invalid crop for {name}: {box} against {w}x{h}")
        crops.append((name, src.crop(box)))

    # Tight shelf packing: no oversized fixed-width columns.
    pad, gap, max_width = 16, 12, 1800
    ordered = sorted(crops, key=lambda item: (-item[1].height, -item[1].width))
    placements = []
    x = y = pad
    row_h = 0
    used_w = 0
    for name, im in ordered:
        if x > pad and x + im.width + pad > max_width:
            y += row_h + gap
            x = pad
            row_h = 0
        placements.append((name, im, x, y))
        x += im.width + gap
        row_h = max(row_h, im.height)
        used_w = max(used_w, x - gap + pad)
    atlas_w = max(1, used_w)
    atlas_h = y + row_h + pad
    atlas = Image.new("RGBA", (atlas_w, atlas_h), (0, 0, 0, 0))
    manifest = {
        "source": "ui-atlas-source.png",
        "atlas": "ui-atlas.png",
        "source_size": {"width": w, "height": h},
        "atlas_size": {"width": atlas_w, "height": atlas_h},
        "character_excluded": True,
        "packing": "tight-shelf",
        "regions": {}
    }
    for name, im, px, py in placements:
        atlas.alpha_composite(im, (px, py))
        manifest["regions"][name] = {
            "x": px, "y": py, "width": im.width, "height": im.height
        }
    atlas.save(OUT, optimize=True)
    MANIFEST.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"Created {OUT} ({atlas_w}x{atlas_h}); {len(crops)} UI regions; character excluded.")

if __name__ == "__main__":
    main()
