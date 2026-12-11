from PIL import Image, ImageDraw, ImageFont
import sys, os
D = sys.argv[1]
F = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 22)
FB = ImageFont.truetype("C:/Windows/Fonts/malgunbd.ttf", 30)
DIM = (150, 30, 80); INK = (50, 40, 45); BG = (245, 240, 245)


def label(d, x, y, t, c=DIM):
    w = d.textlength(t, font=F)
    d.rectangle([x - w / 2 - 4, y - 15, x + w / 2 + 4, y + 15], fill=BG)
    d.text((x - w / 2, y - 15), t, font=F, fill=c)


def hd(d, P, x0, x1, y, t, off=0):
    a, b = P(x0, y), P(x1, y); yy = a[1] + off
    d.line([(a[0], yy), (b[0], yy)], fill=DIM, width=2)
    for x in (a[0], b[0]): d.line([(x, yy - 8), (x, yy + 8)], fill=DIM, width=2)
    label(d, (a[0] + b[0]) / 2, yy, t)


def vd(d, P, x, y0, y1, t, off=0):
    a, b = P(x, y0), P(x, y1); xx = a[0] + off
    d.line([(xx, a[1]), (xx, b[1])], fill=DIM, width=2)
    for y in (a[1], b[1]): d.line([(xx - 8, y), (xx + 8, y)], fill=DIM, width=2)
    label(d, xx, (a[1] + b[1]) / 2, t)


def notes(d, x, y, title, lines):
    d.text((x, y), title, font=FB, fill=INK)
    for i, t in enumerate(lines): d.text((x, y + 44 + i * 30), t, font=F, fill=INK)


# ---- 정면 (x 가로, z 세로) cam x=-4 z=3 ortho 60 ----
im = Image.open(os.path.join(D, "render_front.png")).convert("RGB"); d = ImageDraw.Draw(im)
s = 1920 / 60
P = lambda x, z: (960 + (x + 4) * s, 540 - (z - 3) * s)
hd(d, P, -12, 12, 0, "섬 윗면 폭 24", 60)
hd(d, P, -7, 1, 4.5, "본채 8", -12)
hd(d, P, -1.25, 3.25, 12.2, "탑 지름 4.5", -14)
hd(d, P, -18.5, -10.5, 0, "선착장 8", 34)
vd(d, P, 1, 0, 0.5, "0.5", 70)
vd(d, P, 3.6, 0.5, 4.5, "1층 4.0", 50)
vd(d, P, 3.6, 4.5, 8.0, "2층 3.5", 50)
vd(d, P, -7.9, 8.0, 12.5, "지붕 4.5", -30)
vd(d, P, 6.0, 0, 15.0, "탑 지붕 끝 15", 40)
vd(d, P, 8.2, 0, 19.0, "바늘 끝 19", 40)
vd(d, P, 12.5, -18, 0, "섬 아래 18", 60)
vd(d, P, -22.2, 0.4, 3.6, "마차 3.2", -30)
notes(d, 30, 20, "정면 (남쪽) · 단위 m · 섬 윗면 = 0", [
    "주인 1.6 · 인형 1.1 · 거래인 2.4 (보라 · 분홍 · 연보라 기둥)",
    "문 1.5 × 2.5 · 거래 창문 2.0 × 1.5 (창턱 바닥에서 0.9)",
    "안개 바다 윗면 -40 (그림 밖)"])
im.save(os.path.join(D, "dims_front.png"))

# ---- 평면 (x 가로, y 세로 위가 북쪽) cam x=-4 y=0.5 ortho 50 ----
im = Image.open(os.path.join(D, "render_top.png")).convert("RGB"); d = ImageDraw.Draw(im)
s = 1920 / 50
P = lambda x, y: (960 + (x + 4) * s, 540 - (y - 0.5) * s)
hd(d, P, -12, 12, -9.5, "섬 24", 40)
vd(d, P, 12, -9.5, 10.5, "섬 20", 50)
hd(d, P, -7, 1, 4, "본채 8", -24)
vd(d, P, -7, -3, 4, "본채 7", -40)
hd(d, P, -3, 1, 8, "작업장 4 × 4", -22)
hd(d, P, -18.5, -10.5, 1.5, "선착장 2 × 8", -22)
hd(d, P, -21, -18.8, -1.6, "마차 2.2 × 4.5", 30)
hd(d, P, -7, 12, -6.8, "앞마당 (탑 동쪽 정원 11 m)", 0) if False else None
label(d, *P(-3, -4.6), "정문")
label(d, *P(-8.8, 2.2), "거래 창문")
label(d, *P(1, -6.2), "탑 (출동 장치실)")
label(d, *P(7, 3), "정원 · 나무 자리")
notes(d, 30, 20, "평면 · 단위 m · 위 = 북쪽", [
    "본채 8 × 7, 탑 지름 4.5 (앞 오른쪽 모서리)",
    "뒤 작업장 4 × 4 (무너진 모서리)",
    "선착장은 거래 창문 정면 서쪽으로"])
im.save(os.path.join(D, "dims_top.png"))
print("ok")
