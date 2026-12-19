"""Before/after sheets of the two filled holes. python make_holefix_sheet.py RENDERS_DIR   (run once)"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
root = Path(sys.argv[1]); out = root / "07_Compare/d_HoleFix"
DATE, BAR, GAP, BG = "2026-12-20", 120, 12, (30, 30, 32)
big = ImageFont.truetype("C:/Windows/Fonts/malgunbd.ttf", 42); small = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 28)
VERS = (("LightOff_조명제거켬", "05_Retopo_Tex_LightOff", "Tex_LightOff"), ("LightOn_조명제거끔", "04_Retopo_Tex_LightOn", "Tex_LightOn"),
        ("Clay", "06_Retopo_Clay", "Clay"))
AREAS = (("1_hem", "재킷 밑단", "12_knit_jacket_front", (750, 750, 1550, 1550)), ("2_patch", "보라 패치", "11_ear_hood_seam", (350, 400, 1150, 1200)),
         ("3_full", "전신 앞", "00_full_front", (0, 0, 1600, 1600)))
for v, before, after in VERS:
    for key, label, shot, box in AREAS:
        f = out / f"{key}_{v.split('_')[0]}.png"
        assert not f.exists(), f
        im = Image.new("RGB", (3212, 1720), BG); dr = ImageDraw.Draw(im)
        for x, t, d in ((0, "수정 전", root / before), (1612, "수정 후", root / "10_Retopo_Fixed" / after)):
            im.paste(Image.open(d / (shot + ".png")).convert("RGB").crop(box).resize((1600, 1600), Image.LANCZOS), (x, BAR))
            dr.text((x + 32, 44), t, font=big, fill=(240, 240, 240), anchor="lm")
            dr.text((x + 32, 92), f"{label} · {v.replace('_', ' · ')}", font=small, fill=(170, 170, 175), anchor="lm")
        dr.text((3180, 44), DATE, font=small, fill=(170, 170, 175), anchor="rm")
        im.save(f)
