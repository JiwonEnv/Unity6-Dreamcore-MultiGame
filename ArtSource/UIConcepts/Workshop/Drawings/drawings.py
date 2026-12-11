# 꿈 의뢰 공방 · B안 떠 있는 섬 치수 도면 (단위 m). 블록아웃(blockout.py)과 같은 좌표:
# x 동(+) 서(-), y 북(+) 남(-, 정문), z 위. 섬 윗면 = 0.
from PIL import Image, ImageDraw, ImageFont
import math, os, sys

OUT = sys.argv[1]
F = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 20)
FS = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 17)
FH = ImageFont.truetype("C:/Windows/Fonts/malgunbd.ttf", 24)
FB = ImageFont.truetype("C:/Windows/Fonts/malgunbd.ttf", 34)
BG = (246, 242, 236); GRID = (228, 221, 212); INK = (60, 45, 40); DIM = (150, 30, 80)
C = dict(grass=(196, 210, 170), rock=(150, 135, 140), stone=(214, 196, 170), wall=(80, 60, 55),
         room=(240, 228, 222), wood=(196, 150, 110), roof=(150, 110, 140), carriage=(200, 180, 215),
         fog=(232, 226, 238), tower=(230, 200, 205), brass=(190, 150, 60), glass=(250, 230, 160))


class Sheet:
    def __init__(s, w, h, title, sub):
        s.im = Image.new("RGB", (w, h), BG); s.d = ImageDraw.Draw(s.im)
        for x in range(0, w, 40): s.d.line([(x, 0), (x, h)], fill=GRID)
        for y in range(0, h, 40): s.d.line([(0, y), (w, y)], fill=GRID)
        s.d.text((40, 22), title, font=FB, fill=INK); s.d.text((40, 70), sub, font=F, fill=INK)

    def view(s, ox, oy, sc, label):
        # ox, oy = 화면에서 좌표 (0,0)의 위치. 위로 +
        s.sc = sc
        s.d.text((ox, oy), "", font=F)
        P = lambda x, y: (ox + x * sc, oy - y * sc)
        return P

    def poly(s, P, pts, fill, w=2, outline=INK):
        s.d.polygon([P(*p) for p in pts], fill=fill, outline=outline, width=w)

    def rect(s, P, x0, y0, x1, y1, fill, w=2, outline=INK):
        a, b = P(x0, y1), P(x1, y0)
        s.d.rectangle([a, b], fill=fill, outline=outline, width=w)

    def ell(s, P, cx, cy, rx, ry, fill, w=2, outline=INK):
        a, b = P(cx - rx, cy + ry), P(cx + rx, cy - ry)
        s.d.ellipse([a, b], fill=fill, outline=outline, width=w)

    def lab(s, x, y, t, c=DIM, f=F, box=True):
        w = s.d.textlength(t, font=f)
        if box: s.d.rectangle([x - w / 2 - 4, y - 14, x + w / 2 + 4, y + 14], fill=BG)
        s.d.text((x - w / 2, y - 13), t, font=f, fill=c)

    def text(s, P, x, y, t, f=F, c=INK):
        p = P(x, y); s.lab(p[0], p[1], t, c=c, f=f, box=False)

    def hd(s, P, x0, x1, y, t, off=0):
        a, b = P(x0, y), P(x1, y); yy = a[1] + off
        s.d.line([(a[0], yy), (b[0], yy)], fill=DIM, width=2)
        for x in (a[0], b[0]): s.d.line([(x, yy - 7), (x, yy + 7)], fill=DIM, width=2)
        s.lab((a[0] + b[0]) / 2, yy, t)

    def vd(s, P, x, y0, y1, t, off=0):
        a, b = P(x, y0), P(x, y1); xx = a[0] + off
        s.d.line([(xx, a[1]), (xx, b[1])], fill=DIM, width=2)
        for y in (a[1], b[1]): s.d.line([(xx - 7, y), (xx + 7, y)], fill=DIM, width=2)
        s.lab(xx, (a[1] + b[1]) / 2, t)

    def title(s, x, y, t): s.d.text((x, y), t, font=FH, fill=INK)

    def notes(s, x, y, lines):
        for i, t in enumerate(lines): s.d.text((x, y + i * 28), t, font=F, fill=INK)

    def scalebar(s, x, y, sc, n=5, step=1):
        for i in range(n):
            s.d.rectangle([x + i * step * sc, y, x + (i + 1) * step * sc, y + 10], fill=INK if i % 2 == 0 else BG, outline=INK)
            s.d.text((x + i * step * sc - 4, y + 14), f"{i * step}", font=FS, fill=INK)
        s.d.text((x + n * step * sc - 4, y + 14), f"{n * step} m", font=FS, fill=INK)

    def north(s, x, y):
        s.d.polygon([(x, y - 28), (x - 12, y + 8), (x + 12, y + 8)], fill=INK)
        s.d.text((x - 8, y + 12), "북", font=F, fill=INK)


def fig(sh, P, x, h, col, name):
    r = h * 0.13
    sh.rect(P, x - r * 0.9, 0, x + r * 0.9, h - 2 * r, col, 1)
    sh.ell(P, x, h - r, r, r, col, 1)
    sh.text(P, x, -0.6, name, f=FS)


# =================== 1. 배치도 ===================
sh = Sheet(1800, 1240, "배치도 — B안 떠 있는 섬", "단위 m · 섬 윗면 = 0 · 블록아웃과 같은 좌표 (x 동서, y 남북, 정문 = 남쪽)")
P = sh.view(1100, 640, 36, "")
sh.ell(P, 0, 0.5, 12, 10, C["grass"])
sh.ell(P, 0, 0.5, 11.2, 9.2, None, 1, outline=(150, 170, 130))
sh.rect(P, -18.5, -0.5, -10.5, 1.5, C["wood"])                      # 선착장
for x in (-18.3, -15.5, -12.7):
    for y in (-0.4, 1.4): sh.rect(P, x - 0.1, y - 0.1, x + 0.1, y + 0.1, INK, 1)
sh.rect(P, -10.5, -0.2, -7.6, 1.2, C["stone"], 1)                    # 디딤돌 길
sh.rect(P, -21.0, -1.6, -18.8, 2.9, C["carriage"])                   # 마차
for x in (-20.5, -19.3): sh.ell(P, x, -5.0, 1.5, 0.35, C["fog"], 1)   # 나방
sh.rect(P, -7.5, -3.5, 1.5, 4.5, None, 1, outline=(120, 100, 100))  # 2층 내밈선
sh.rect(P, -7.2, -3.2, 1.2, 4.2, C["stone"])                         # 기단
sh.rect(P, -7, -3, 1, 4, C["room"], 3)                               # 본채
sh.rect(P, -3, 4, 1, 8, C["wood"], 3)                                # 작업장
sh.poly(P, [(0, 7), (1.6, 7), (1.6, 8.6), (0.2, 8.6)], C["rock"], 1) # 무너진 모서리
sh.ell(P, 1, -3, 2.25, 2.25, C["tower"], 3)                          # 탑
sh.rect(P, -4.0, -4.2, -2.0, -3.2, C["stone"], 1)                    # 계단
sh.rect(P, -3.75, -3.15, -2.25, -2.85, C["wood"], 1)                 # 정문
sh.rect(P, -7.15, -0.5, -6.85, 1.5, C["glass"], 1)                   # 거래 창문
sh.ell(P, 7.5, 3.5, 2.2, 2.2, (220, 190, 200), 1)                    # 나무 자리
sh.ell(P, 7.5, -4.5, 3.0, 2.0, None, 1, outline=(130, 150, 110))     # 앞마당 놀이 공간
for i, (x, y, r) in enumerate([(-16, 6, 1.2), (15, -6, 1.6), (17, 8, 0.8), (-14, -9, 1.0)]):
    sh.ell(P, x, y, r, r, C["rock"], 1)
sh.text(P, -3, 0.5, "본채 (1층 상점 · 2층 주인 · 다락)", f=FS)
sh.text(P, -1, 6, "뒤 작업장", f=FS); sh.text(P, 1, -3, "탑", f=FS)
sh.text(P, -3, -5.0, "정문 · 계단", f=FS); sh.text(P, -8.9, 2.1, "거래 창문", f=FS)
sh.text(P, -14.5, 2.3, "선착장", f=FS); sh.text(P, -19.9, 3.6, "꿈 마차", f=FS); sh.text(P, -19.9, -6.2, "나방 2", f=FS)
sh.text(P, 7.5, 3.5, "나무", f=FS); sh.text(P, 7.5, -4.5, "앞마당", f=FS); sh.text(P, 3.5, 8.5, "섬 가장자리 난간 없음 (❓)", f=FS)
sh.hd(P, -12, 12, -9.5, "섬 24", 40)
sh.vd(P, 12, -9.5, 10.5, "섬 20", 60)
sh.hd(P, -7, 1, 4, "8", -30); sh.vd(P, -7, -3, 4, "7", -40)
sh.hd(P, -3, 1, 8, "4", -20); sh.vd(P, 1, 4, 8, "4", 30)
sh.hd(P, -1.25, 3.25, -5.25, "지름 4.5", 20)
sh.hd(P, -18.5, -10.5, 1.5, "선착장 8", -26); sh.vd(P, -18.5, -0.5, 1.5, "2", -30)
sh.hd(P, -21, -18.8, -1.6, "2.2", 26); sh.vd(P, -21, -1.6, 2.9, "4.5", -30)
sh.hd(P, 1, 12, 0.5, "정원 폭 11", 0)
sh.hd(P, -12, -7, -1.8, "5", 0)
sh.north(1720, 140); sh.scalebar(60, 1170, 36, 5)
sh.notes(60, 130, ["· 1 유닛 = 1 m (유니티 · 블렌더)", "· 본채 중심 (-3, 0.5)", "· 탑 중심 (1, -3) = 본채 앞 오른쪽 모서리",
                   "· 거래 창문은 서쪽 벽 가운데 (y -0.5 ~ 1.5)", "· 선착장 끝이 섬 가장자리에서 6 m 밖"])
sh.im.save(os.path.join(OUT, "plan_00_site.png"))

# =================== 2. 층별 평면도 ===================
sh = Sheet(2000, 1250, "층별 평면도", "단위 m · 벽 0.2 · 문 1.5 × 2.5 (GDD 6.4) · 주인 1.6 / 인형 1.1")
WALL = 0.2


def room(P, x0, y0, x1, y1, name, sub=None):
    sh.rect(P, x0, y0, x1, y1, C["room"], 3)
    sh.text(P, (x0 + x1) / 2, (y0 + y1) / 2 + 0.25, name, f=F)
    sh.text(P, (x0 + x1) / 2, (y0 + y1) / 2 - 0.35, sub or f"{x1 - x0:g} × {y1 - y0:g}", f=FS, c=DIM)


def door(P, x0, y0, x1, y1): sh.rect(P, x0, y0, x1, y1, BG, 0, outline=BG)


def spiral(P, cx, cy, r):
    sh.ell(P, cx, cy, r, r, (235, 220, 210), 1)
    for i in range(12):
        a = i * math.pi / 6
        sh.d.line([P(cx + 0.3 * math.cos(a), cy + 0.3 * math.sin(a)), P(cx + r * math.cos(a), cy + r * math.sin(a))], fill=INK)
    sh.ell(P, cx, cy, 0.3, 0.3, INK, 1)


# --- 1층 ---
sc = 52
P = sh.view(130 + 7.5 * sc, 820, sc, "")
sh.title(90, 150, "1층 (바닥 +0.5, 층고 4.0)")
room(P, -7, -3, -4, 4, "보관실", "3 × 7")
room(P, -4, -3, 1, 1.5, "의뢰 접수 홀", "5 × 4.5")
room(P, -4, 1.5, 1, 4, "뒤 복도 · 창고", "5 × 2.5")
room(P, -3, 4, 1, 8, "작업장 (파손)", "4 × 4")
sh.ell(P, 1, -3, 2.25, 2.25, C["tower"], 3); spiral(P, 1, -3, 1.9)
sh.text(P, 1, -5.6, "탑 나선 계단 (1층 → 2층 → 탑 3층)", f=FS)
door(P, -3.75, -3.15, -2.25, -2.85); sh.text(P, -3, -3.5, "정문 1.5", f=FS, c=DIM)
sh.rect(P, -7.15, -0.5, -6.85, 1.5, C["glass"], 1); sh.text(P, -8.6, 2.0, "거래 창문 2.0", f=FS, c=DIM)
door(P, -4.15, -1.5, -3.85, 0); door(P, -2.75, 1.35, -1.25, 1.65); door(P, -1.75, 3.85, -0.25, 4.15)
door(P, -0.4, -2.0, 0.4, -0.9)
sh.rect(P, -3.6, -2.2, -0.8, -1.4, C["wood"], 1); sh.text(P, -2.2, -1.8, "접수대 2.8 × 0.8", f=FS)
for i in range(3): sh.rect(P, -6.8, -2.6 + i * 1.6, -6.2, -1.4 + i * 1.6, C["wood"], 1)
sh.text(P, -5.5, -2.4, "진열장", f=FS)
sh.hd(P, -7, 1, -3, "8", 60); sh.vd(P, -7, -3, 4, "7", -60)
sh.notes(90, 190, ["· 손님(꿈 의뢰)은 정문 → 접수 홀", "· 거래인은 밖에서 거래 창문으로만"])

# --- 2층 ---
P = sh.view(820 + 8 * sc, 820, sc, "")
sh.title(780, 150, "2층 (바닥 +4.5, 층고 3.5, 사방 0.5 내밈)")
room(P, -7.5, 0.9, -3.0, 4.5, "주인 작업실", "4.5 × 3.6 · 잠긴 문")
room(P, -7.5, -3.5, -3.0, 0.9, "주인 침실", "4.5 × 4.4")
room(P, -3.0, 0.5, 1.5, 4.5, "인형 직원 휴게실", "4.5 × 4 · 사물함 · 옷장")
room(P, -3.0, -3.5, 1.5, 0.5, "", " ")
sh.text(P, -1.6, -0.6, "복도 · 탑 입구", f=F); sh.text(P, -1.6, -1.2, "4.5 × 4", f=FS, c=DIM)
sh.ell(P, 1, -3, 2.25, 2.25, C["tower"], 3); spiral(P, 1, -3, 1.9)
door(P, -3.15, 1.9, -2.85, 3.4); door(P, -3.15, -2.6, -2.85, -1.1); door(P, -2.0, 0.35, -0.5, 0.65)
sh.rect(P, -3.3, 2.3, -2.7, 3.0, C["brass"], 1)
sh.hd(P, -7.5, 1.5, -3.5, "9", 60); sh.vd(P, -7.5, -3.5, 4.5, "8", -40)
sh.notes(780, 190, ["· 주인 작업실 = 캐릭터 선택 배경 방 (4.5 × 3.6)", "· 다락(+8.0 ~ 12.5)은 창고, 들어가지 않음"])

# --- 탑 3층 ---
sc3 = 70
P = sh.view(1560 + 3 * sc3, 640, sc3, "")
sh.title(1520, 150, "탑 3층 (바닥 +8.6, 높이 3.0)")
sh.ell(P, 0, 0, 2.25, 2.25, C["tower"], 3); sh.ell(P, 0, 0, 2.05, 2.05, C["room"], 2)
sh.rect(P, -1.2, -0.5, 1.2, 0.7, C["wood"], 1); sh.text(P, 0, 0.1, "출동 장치", f=FS)
sh.ell(P, 0, 1.55, 0.7, 0.3, C["glass"], 1); sh.text(P, 0, 2.6, "둥근 출동 문 지름 1.4", f=FS, c=DIM)
sh.ell(P, -1.3, -1.3, 0.45, 0.45, (235, 220, 210), 1); sh.text(P, -1.0, -0.9, "계단 끝", f=FS)
sh.hd(P, -2.25, 2.25, -2.25, "바깥 지름 4.5 · 안 4.1", 40)
sh.notes(1520, 190, ["· 단추 창 지름 1.4 (남쪽, +9.6)", "· 바늘 첨탑은 지붕 위 (+15 ~ 19)"])
sh.scalebar(130, 1180, sc, 5)
sh.im.save(os.path.join(OUT, "plan_01_floors.png"))

# =================== 3. 입면 · 단면 ===================
sh = Sheet(2000, 1400, "입면 · 단면도", "단위 m · 섬 윗면 = 0 · 사람 비교: 주인 1.6 · 인형 1.1 · 거래인 2.4")
sc = 26
P = sh.view(80 + 23 * sc, 900, sc, "")
sh.title(80, 130, "정면 (남쪽) + 섬 단면")
sh.poly(P, [(-12, 0), (12, 0), (12, -1), (1.2, -18), (-0.2, -18), (-11.5, -1), (-12, -1)], C["rock"])
sh.rect(P, -12, -0.6, 12, 0, C["grass"], 1)
sh.rect(P, -7.2, 0, 1.2, 0.5, C["stone"])
sh.rect(P, -7, 0.5, 1, 4.5, C["stone"])
sh.rect(P, -7.5, 4.5, 1.5, 8.0, (226, 180, 180))
sh.poly(P, [(-7.9, 8.0), (1.9, 8.0), (-3, 12.5)], C["roof"])
sh.rect(P, -6.2, 10, -5.2, 13.5, C["stone"], 1)
sh.rect(P, -3, 0.5, 1, 4.0, C["wood"], 1)   # 뒤 작업장(뒤에 보임)
sh.rect(P, -1.25, 0.5, 3.25, 12.0, C["tower"])
sh.rect(P, -1.6, 8.0, 3.6, 8.6, C["wood"], 1); sh.rect(P, -1.6, 11.6, 3.6, 12.2, C["wood"], 1)
sh.poly(P, [(-1.8, 12.2), (3.8, 12.2), (1, 15)], C["roof"])
sh.d.line([P(1, 15), P(2.2, 18.8)], fill=C["brass"], width=6)
sh.ell(P, 1, 9.6, 0.7, 0.7, C["glass"], 1)
sh.rect(P, -3.75, 0.5, -2.25, 3.0, C["wood"], 1)
sh.rect(P, -4.0, 0, -2.0, 0.5, C["stone"], 1)
sh.rect(P, -18.5, -0.2, -10.5, 0, C["wood"], 1)
sh.rect(P, -21, 0.4, -18.8, 2.0, C["carriage"]); sh.poly(P, [(-21, 2.0), (-18.8, 2.0), (-19.9, 3.6)], C["carriage"])
for x in (-21.1, -18.7): sh.ell(P, x, 0.4, 0.7, 0.7, None, 2)
sh.d.line([P(-30, -40), P(30, -40)], fill=(170, 150, 180), width=2)
fig(sh, P, -5.5, 1.6, (180, 165, 215), "")
sh.text(P, -5.5, 2.4, "주인", f=FS); fig(sh, P, -11.0, 1.1, (240, 170, 180), "")
sh.text(P, -11.0, 2.0, "인형", f=FS); fig(sh, P, -14.5, 2.4, C["carriage"], "")
sh.text(P, -14.5, 3.4, "거래인", f=FS)
sh.hd(P, -12, 12, -1, "섬 윗면 24", 30)
sh.vd(P, 12.5, -18, 0, "바위 깊이 18", 70)
sh.vd(P, 4.2, 0, 0.5, "0.5", 30); sh.vd(P, 4.2, 0.5, 4.5, "1층 4.0", 30); sh.vd(P, 4.2, 4.5, 8.0, "2층 3.5", 30)
sh.vd(P, -8.6, 8.0, 12.5, "지붕 4.5", -30)
sh.vd(P, 6.8, 0, 12.0, "탑 몸통 12", 50); sh.vd(P, 9.0, 0, 15.0, "탑 지붕 끝 15", 50); sh.vd(P, 11.2, 0, 19.0, "바늘 끝 19", 50)
sh.vd(P, -22.6, 0.4, 3.6, "마차 3.2", -20)
sh.hd(P, -3.75, -2.25, 3.0, "문 1.5", -16); sh.vd(P, -4.4, 0.5, 3.0, "2.5", -10)
sh.hd(P, -18.5, -10.5, -0.2, "선착장 8", 24)
sh.text(P, -16, -40.0, "", f=FS)
sh.notes(80, 170, ["· 섬 아래 끝 -19, 안개 바다 윗면 -40 (그림 아래 밖)", "· 마차 지나가는 높이 +10, 반지름 60 원"])

# --- 서쪽 입면 (거래 창문) ---
sc2 = 52
P = sh.view(1340 + 5 * sc2, 900, sc2, "")
sh.title(1340, 130, "서쪽 벽 (거래 창문) 확대")
sh.rect(P, -3.2, 0, 4.2, 0.5, C["stone"])
sh.rect(P, -3.0, 0.5, 4.0, 4.5, C["stone"])       # y: 남(-3) ~ 북(4) → 화면 왼쪽 = 남
sh.rect(P, -3.5, 4.5, 4.5, 8.0, (226, 180, 180))
sh.rect(P, -0.5, 1.4, 1.5, 2.9, C["glass"])
sh.rect(P, -0.6, 1.3, 1.6, 1.45, C["wood"], 1)
sh.d.line([P(-0.7, 2.95), P(1.7, 2.95)], fill=INK, width=3)
fig(sh, P, 2.6, 2.4, C["carriage"], "거래인 2.4")
fig(sh, P, -2.2, 1.1, (240, 170, 180), "인형 1.1")
sh.rect(P, -1.9, 0.5, -1.3, 0.95, C["wood"], 1); sh.text(P, -1.6, 1.15, "디딤 의자 0.45", f=FS)
sh.hd(P, -0.5, 1.5, 2.9, "창 2.0", -18)
sh.vd(P, -0.5, 1.4, 2.9, "1.5", -40)
sh.vd(P, -0.9, 0.5, 1.4, "창턱 0.9", -50)
sh.vd(P, 4.0, 0, 0.5, "기단 0.5", 70)
sh.notes(1340, 170, ["· 인형(1.1)은 디딤 의자에 올라 창턱(0.9)에 물건을 올림", "· 거래인(2.4)은 허리를 굽혀 들여다봄",
                     "· 접이 선반 깊이 0.5 (밖으로)"])
sh.scalebar(80, 1330, 26, 5, 2)
sh.im.save(os.path.join(OUT, "plan_02_elevation_section.png"))
print("ok")
