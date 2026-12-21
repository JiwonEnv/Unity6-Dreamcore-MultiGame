"""입력 그림(왼쪽)과 H3.5 클레이(오른쪽)를 같은 부위로 붙인다. 저장소 폴더에서: python ArtSource/Blender/Renders/12_Ref_vs_H35/make_compare.py"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
HERE = Path(__file__).parent
front = Image.open("ArtSource/CharacterConcepts/Player/06_Final/FourViews/01_fox/01_fox_front.png").convert("RGB")
X0, Y0, W, H = 238, 91, 547, 888          # 그림 속 인형의 자리 (픽셀)
AT = {"eye": (.345, .685, .17), "ear": (.262, .895, .27), "patch_purple": (.675, .839, .16),
      "patch_blue": (.372, .416, .13), "patch_orange": (.652, .410, .13), "hand": (.905, .507, .21)}  # 가운데 x, 높이, 크기(키 비율)
F, T, BAR, GAP = ImageFont.truetype("C:/Windows/Fonts/malgunbd.ttf", 30), 760, 56, 8
def ref(n):
    x, z, f = AT[n]; cx, cy, h = X0 + x * W, Y0 + (1 - z) * H, f * H / 2
    return front.resize((T, T), Image.LANCZOS, box=(cx - h, cy - h, cx + h, cy + h))
def sheet(out, rows, size=T):
    s = Image.new("RGB", (size * 2 + GAP, BAR + len(rows) * (size + GAP) - GAP), (30, 30, 32)); d = ImageDraw.Draw(s)
    d.text((16, 8), "입력 이미지", font=F, fill="white"); d.text((size + GAP + 16, 8), "H3.5 (텍스처 끔)", font=F, fill="white")
    for i, n in enumerate(rows):
        y = BAR + i * (size + GAP)
        s.paste(ref(n).resize((size, size), Image.LANCZOS), (0, y))
        s.paste(Image.open(HERE / "clay" / f"{n}.png").convert("RGB").resize((size, size), Image.LANCZOS), (size + GAP, y))
    s.save(HERE / out)
sheet("01_eye_button.png", ["eye"]); sheet("02_ear.png", ["ear"])
sheet("03_patches.png", ["patch_purple", "patch_blue", "patch_orange"], 560); sheet("04_mitten_hand.png", ["hand"])
