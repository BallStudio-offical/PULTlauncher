#!/usr/bin/env python3
"""Extract UI-only regions from the supplied PULTlauncher reference and pack them."""
from pathlib import Path
from PIL import Image
import json  # atlas manifest serialization

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "assets" / "ui-atlas-source.png"
OUT = ROOT / "assets" / "ui-atlas.png"
MANIFEST = ROOT / "assets" / "ui-atlas.json"

# Normalized rectangles (source-reference crop map) (left, top, right, bottom). The center character is excluded.
REGIONS = [
    ("store_card", .009, .060, .131, .190),
    ("skin_card", .009, .202, .131, .333),
    ("friends_card", .009, .337, .132, .474),
    ("online_friends", .455, .058, .566, .129),
    ("account_profile", .568, .058, .714, .129),
    ("sound_button", .716, .058, .760, .129),
    ("mute_button", .763, .058, .808, .129),
    ("chat_button", .811, .058, .857, .129),
    ("currency_button", .859, .058, .906, .129),
    ("settings_button", .909, .058, .958, .129),
    ("promo_card", .720, .378, .963, .511),
    ("bottom_game_panel", .187, .728, .781, .868),
    ("game_icon", .200, .744, .295, .849),
    ("play_button", .576, .732, .777, .864),
]

def main():
    if not SOURCE.is_file():
        raise SystemExit(f"Missing source image: {SOURCE}")
    src = Image.open(SOURCE).convert("RGBA")
    w, h = src.size
    crops = []
    for name, x1, y1, x2, y2 in REGIONS:
        box = (round(x1*w), round(y1*h), round(x2*w), round(y2*h))
        crops.append((name, src.crop(box)))

    columns, pad, gap = 4, 12, 12
    cell_w = max(im.width for _, im in crops)
    row_heights = [
        max(crops[i+j][1].height for j in range(min(columns, len(crops)-i)))
        for i in range(0, len(crops), columns)
    ]
    atlas_w = pad*2 + columns*cell_w + (columns-1)*gap
    atlas_h = pad*2 + sum(row_heights) + (len(row_heights)-1)*gap
    atlas = Image.new("RGBA", (atlas_w, atlas_h), (0, 0, 0, 0))
    manifest = {
        "source": "ui-atlas-source.png",
        "atlas": "ui-atlas.png",
        "source_size": {"width": w, "height": h},
        "atlas_size": {"width": atlas_w, "height": atlas_h},
        "character_excluded": True,
        "regions": {}
    }
    y = pad
    for row, row_h in enumerate(row_heights):
        for col in range(columns):
            idx = row*columns + col
            if idx >= len(crops):
                break
            name, im = crops[idx]
            x = pad + col*(cell_w+gap)
            atlas.alpha_composite(im, (x, y))
            manifest["regions"][name] = {
                "x": x, "y": y, "width": im.width, "height": im.height
            }
        y += row_h + gap
    atlas.save(OUT, optimize=True)
    MANIFEST.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"Created {OUT} ({atlas_w}x{atlas_h}); {len(crops)} UI regions; character excluded.")

if __name__ == "__main__":
    main()
