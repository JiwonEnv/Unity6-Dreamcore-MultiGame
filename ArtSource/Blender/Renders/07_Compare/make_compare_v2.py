"""Labelled side-by-side sheets. python make_compare_v2.py RENDERS_DIR   (refuses to overwrite)"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
root = Path(sys.argv[1])
DATE, BAR, GAP, BG = "2026-12-19", 120, 12, (30, 30, 32)
big = ImageFont.truetype("C:/Windows/Fonts/malgunbd.ttf", 42)
small = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 28)
RETOPO = "Smart Mesh retopo 6,051 faces"
# folder: (left dir, title, subtitle, right dir, title, subtitle)
SETS = {
    "a_LightRemoval": ("04_Retopo_Tex_LightOn", "Tripo 조명 제거 끔", "LightOn · 4K 텍스처 · 고른 조명",
                       "05_Retopo_Tex_LightOff", "Tripo 조명 제거 켬", "LightOff · 4K 텍스처 · 고른 조명"),
    "b_Texture_OnOff": ("04_Retopo_Tex_LightOn", "텍스처 ON", "LightOn · 4K 색 + 노멀맵 · 고른 조명",
                        "06_Retopo_Clay", "텍스처 OFF", "같은 메시 · 클레이 · 스튜디오 조명"),
    "c_HD_vs_Retopo": ("01_H35_Closeups", "H3.5 HD 4,900,202 tris", "클레이 · 스튜디오 조명",
                       "06_Retopo_Clay", RETOPO, "사각형 4,708 + 삼각형 1,343 = 10,759 tris · 클레이 · 스튜디오 조명"),
}
for folder, (ld, lt, ls, rd, rt, rs) in SETS.items():
    out = root / "07_Compare" / folder
    out.mkdir(exist_ok=False)
    shots = sorted(p.name for p in (root / ld).glob("*.png"))
    assert shots and shots == sorted(p.name for p in (root / rd).glob("*.png")), "shot names differ"
    for name in shots:
        a, b = (Image.open(root / d / name).convert("RGB") for d in (ld, rd))
        assert a.size == b.size
        w, h = a.size
        im = Image.new("RGB", (w * 2 + GAP, h + BAR), BG)
        im.paste(a, (0, BAR)); im.paste(b, (w + GAP, BAR))
        dr = ImageDraw.Draw(im)
        for x, t, s in ((0, lt, ls), (w + GAP, rt, rs)):
            dr.text((x + 32, 44), t, font=big, fill=(240, 240, 240), anchor="lm")
            dr.text((x + 32, 92), s, font=small, fill=(170, 170, 175), anchor="lm")
        dr.text((w * 2 + GAP - 32, 44), DATE, font=small, fill=(170, 170, 175), anchor="rm")
        im.save(out / name)
    print(folder, len(shots))
