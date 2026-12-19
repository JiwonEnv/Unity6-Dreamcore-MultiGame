"""Side-by-side: left H3.5, right H3.1, same shot. python make_compare.py RENDERS_DIR"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
root = Path(sys.argv[1])
left, right, out = root / "01_H35_Closeups", root / "02_H31_Closeups", root / "03_Compare_H35_H31"
DATE, BAR, GAP, BG = "2026-12-19", 90, 12, (30, 30, 32)
font = ImageFont.truetype("C:/Windows/Fonts/segoeui.ttf", 44)
small = ImageFont.truetype("C:/Windows/Fonts/segoeui.ttf", 32)
shots = sorted(p.name for p in left.glob("*.png"))
assert shots == sorted(p.name for p in right.glob("*.png")), "shot names differ"
out.mkdir(exist_ok=False)
for name in shots:
    a, b = (Image.open(d / name).convert("RGB") for d in (left, right))
    assert a.size == b.size
    w, h = a.size
    im = Image.new("RGB", (w * 2 + GAP, h + BAR), BG)
    im.paste(a, (0, BAR)); im.paste(b, (w + GAP, BAR))
    dr = ImageDraw.Draw(im)
    for x, t in ((0, "Tripo H3.5"), (w + GAP, "Tripo H3.1")):
        dr.text((x + 32, BAR / 2), t, font=font, fill=(240, 240, 240), anchor="lm")
    dr.text((w * 2 + GAP - 32, BAR / 2), "Tested " + DATE, font=small, fill=(170, 170, 175), anchor="rm")
    im.save(out / name)
print(len(shots), "images")
