from PIL import Image, ImageDraw, ImageFont
import sys, os

OUT = sys.argv[1]
F = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 22)
FS = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 18)
FB = ImageFont.truetype("C:/Windows/Fonts/malgunbd.ttf", 34)
FH = ImageFont.truetype("C:/Windows/Fonts/malgunbd.ttf", 24)
BG = (246, 242, 236); INK = (60, 45, 40); WOOD = (196, 150, 110); WOOD2 = (160, 112, 78)
MAT = (110, 140, 110); BRASS = (190, 150, 60); DIM = (150, 40, 80); GRID = (225, 218, 208)
S = 4  # px per cm


class Sheet:
    def __init__(s, w, h, title):
        s.im = Image.new("RGB", (w, h), BG); s.d = ImageDraw.Draw(s.im)
        for x in range(0, w, 40): s.d.line([(x, 0), (x, h)], fill=GRID)
        for y in range(0, h, 40): s.d.line([(0, y), (w, y)], fill=GRID)
        s.d.text((40, 24), title, font=FB, fill=INK)

    def view(s, ox, oy, label):  # ox,oy = floor-left origin in px; y up in cm
        s.d.text((ox, oy + 70), label, font=FH, fill=INK)
        return lambda x, y: (ox + x * S, oy - y * S)

    def rect(s, P, x0, y0, x1, y1, fill=WOOD, w=2):
        a, b = P(x0, y1), P(x1, y0)
        s.d.rectangle([a, b], fill=fill, outline=INK, width=w)

    def hdim(s, P, x0, x1, y, txt, off=0):
        a, b = P(x0, y), P(x1, y); yy = a[1] + off
        s.d.line([(a[0], yy), (b[0], yy)], fill=DIM, width=2)
        for x in (a[0], b[0]):
            s.d.line([(x, yy - 8), (x, yy + 8)], fill=DIM, width=2)
        tw = s.d.textlength(txt, font=F)
        s.d.rectangle([((a[0] + b[0]) / 2 - tw / 2 - 4, yy - 15), ((a[0] + b[0]) / 2 + tw / 2 + 4, yy + 15)], fill=BG)
        s.d.text(((a[0] + b[0]) / 2 - tw / 2, yy - 15), txt, font=F, fill=DIM)

    def vdim(s, P, x, y0, y1, txt, off=0):
        a, b = P(x, y0), P(x, y1); xx = a[0] + off
        s.d.line([(xx, a[1]), (xx, b[1])], fill=DIM, width=2)
        for y in (a[1], b[1]):
            s.d.line([(xx - 8, y), (xx + 8, y)], fill=DIM, width=2)
        tw = s.d.textlength(txt, font=F); my = (a[1] + b[1]) / 2
        s.d.rectangle([(xx - tw / 2 - 4, my - 15), (xx + tw / 2 + 4, my + 15)], fill=BG)
        s.d.text((xx - tw / 2, my - 15), txt, font=F, fill=DIM)

    def note(s, x, y, lines):
        for i, t in enumerate(lines):
            s.d.text((x, y + i * 30), t, font=F, fill=INK)

    def floor(s, P, x0, x1):
        a, b = P(x0, 0), P(x1, 0); s.d.line([a, b], fill=INK, width=3)


# ---------------- 작업 테이블 ----------------
def table_front(sh, P, hutch=False):
    # legs inset 4 from top edge, 7 wide
    for lx in (4, 150 - 11):
        sh.rect(P, lx, 0, lx + 7, 68, WOOD2)
    sh.rect(P, 11, 12, 139, 16, WOOD2)          # stretcher (front view of side rail line)
    sh.rect(P, 4, 58, 146, 68, WOOD)            # apron
    sh.rect(P, 84, 59.5, 134, 66.5, (210, 170, 128))  # drawer 50x7
    sh.d.ellipse([P(107, 64), P(111, 62)], fill=BRASS, outline=INK)
    sh.rect(P, 0, 68, 150, 72, WOOD)            # top
    sh.rect(P, 30, 72, 120, 72.6, MAT, 1)       # mat


def table_side(sh, P):
    for lx in (4, 75 - 11):
        sh.rect(P, lx, 0, lx + 7, 68, WOOD2)
    sh.rect(P, 11, 12, 64, 16, WOOD2)
    sh.rect(P, 4, 58, 71, 68, WOOD)
    sh.rect(P, 0, 68, 75, 72, WOOD)
    sh.rect(P, 3, 72, 63, 72.6, MAT, 1)


def table_top(sh, P):  # y = depth (front at 0)
    sh.rect(P, 0, 0, 150, 75, WOOD)
    sh.rect(P, 30, 3, 120, 63, MAT, 1)
    for gx in range(35, 120, 10):
        sh.d.line([P(gx, 3), P(gx, 63)], fill=(140, 170, 140))
    for gy in range(8, 63, 10):
        sh.d.line([P(30, gy), P(120, gy)], fill=(140, 170, 140))
    sh.rect(P, 0, 45, 150, 75, None, 1)  # hutch footprint
    sh.d.text(P(4, 73), "선반장 자리 (깊이 30)", font=FS, fill=INK)


def make_table():
    sh = Sheet(1700, 1100, "작업 테이블 — 치수 도면 (단위 cm, 주인 키 160 기준)")
    P = sh.view(80, 450, "정면도")
    sh.floor(P, -10, 160); table_front(sh, P)
    sh.hdim(P, 0, 150, 72, "폭 150", -60)
    sh.vdim(P, 150, 0, 72, "높이 72", 70)
    sh.vdim(P, 0, 68, 72, "4", -40)
    sh.vdim(P, 0, 58, 68, "10", -40)
    sh.vdim(P, 0, 12, 16, "", -40); sh.vdim(P, 0, 0, 12, "12", -40)
    sh.hdim(P, 84, 134, 58, "서랍 50×7", 40)
    sh.hdim(P, 30, 120, 72.6, "재단 매트 90", -25)
    Q = sh.view(920, 450, "측면도")
    sh.floor(Q, -10, 85); table_side(sh, Q)
    sh.hdim(Q, 0, 75, 72, "깊이 75", -60)
    sh.hdim(Q, 4, 11, 0, "다리 7", 30)
    sh.hdim(Q, 0, 4, 72, "4", -25)
    R = sh.view(80, 1000, "평면도 (아래가 앞쪽)")
    table_top(sh, R)
    sh.hdim(R, 0, 150, 0, "150", 30)
    sh.vdim(R, 150, 0, 75, "75", 50)
    sh.vdim(R, 120, 3, 63, "매트 60", 40)
    for i, t in enumerate([
        "근거",
        "· 앉아서 쓰는 작업대 높이 72 (키 160 → 앉은 팔꿈치에 맞춤)",
        "· 의자 좌판 42~45 와 함께 쓰는 기준",
        "· 인형(약 20) 4명이 30 간격으로 서도 매트 90 안에 들어옴",
        "· 깊이 75 중 뒤쪽 30 에 선반장 → 앞 작업면 45",
        "· 다리 7×7 은 실제보다 약간 굵게 (게임 실루엣용)",
        "· 서랍은 앞쪽 오른쪽 (오른손잡이 기준)",
    ]):
        sh.d.text((920, 640 + i * 32), t, font=FH if i == 0 else F, fill=INK)
    sh.im.save(os.path.join(OUT, "dims_table.png"))


# ---------------- 선반장 ----------------
def hutch_front(sh, P, y0=0):
    def r(a, b, c, d, f=WOOD, w=2): sh.rect(P, a, b + y0, c, d + y0, f, w)
    r(0, 0, 150, 95, (150, 104, 72))           # back
    r(0, 0, 4, 100); r(146, 0, 150, 100)        # posts
    r(4, 0, 146, 4)                             # plinth
    # drawers 3x3, 18 x 13 each, bank 54 wide from x=4
    for cx in range(3):
        for cy in range(3):
            x = 4 + cx * 18; y = 4 + cy * 13.67
            r(x + 0.5, y + 0.5, x + 17.5, y + 13.2, (210, 170, 128))
            c = P(x + 9, y + 7 + y0); sh.d.ellipse([c[0] - 5, c[1] - 5, c[0] + 5, c[1] + 5], fill=BRASS, outline=INK)
    r(58, 4, 60, 45)                            # divider
    r(60, 22, 146, 24)                          # bay shelf (top at 24 ~ 22 clear)
    r(4, 45, 146, 47)                           # full shelf
    # rail at 80
    a, b = P(10, 80 + y0), P(140, 80 + y0); sh.d.line([a, b], fill=BRASS, width=5)
    for i in range(6):
        hx = 20 + i * 22; p = P(hx, 80 + y0)
        sh.d.arc([p[0] - 6, p[1], p[0] + 6, p[1] + 22], 0, 180, fill=BRASS, width=3)
    # crown 95-110 arched
    r(0, 95, 150, 100)
    pts = [P(4, 100 + y0), P(40, 100 + y0), P(60, 106 + y0), P(75, 110 + y0), P(90, 106 + y0), P(110, 100 + y0), P(146, 100 + y0)]
    sh.d.polygon(pts, fill=WOOD, outline=INK)


def hutch_side(sh, P, y0=0, x0=0):
    def r(a, b, c, d, f=WOOD, w=2): sh.rect(P, a + x0, b + y0, c + x0, d + y0, f, w)
    r(0, 0, 30, 100); r(28, 0, 30, 100, (150, 104, 72))
    r(0, 95, 32, 100); r(0, 0, 30, 4)
    r(2, 4, 30, 45, None, 1)   # drawer depth hint
    sh.d.line([P(x0 + 0, 45 + y0), P(x0 + 30, 45 + y0)], fill=INK, width=2)
    p = P(x0 + 6, 80 + y0); sh.d.ellipse([p[0] - 5, p[1] - 5, p[0] + 5, p[1] + 5], fill=BRASS, outline=INK)
    pts = [P(x0 + 0, 100 + y0), P(x0 + 30, 100 + y0), P(x0 + 30, 110 + y0), P(x0 + 26, 110 + y0), P(x0 + 26, 100 + y0)]
    sh.d.polygon(pts, fill=WOOD, outline=INK)


def make_hutch():
    sh = Sheet(1700, 1100, "빈 작업대 선반장 — 치수 도면 (단위 cm, 테이블 위에 올림)")
    P = sh.view(100, 620, "정면도")
    sh.floor(P, -10, 160); hutch_front(sh, P)
    sh.hdim(P, 0, 150, 110, "폭 150", -40)
    sh.vdim(P, 150, 0, 110, "높이 110", 80)
    sh.vdim(P, 0, 0, 4, "4", -35)
    sh.vdim(P, 0, 4, 45, "서랍 41", -60)
    sh.vdim(P, 0, 45, 80, "35", -35)
    sh.vdim(P, 0, 80, 95, "15", -35)
    sh.vdim(P, 0, 95, 110, "15", -60)
    sh.hdim(P, 4, 58, 0, "서랍장 54 (18×3)", 30)
    sh.hdim(P, 60, 146, 0, "열린 칸 86", 30)
    sh.vdim(P, 146, 4, 22, "선반 22", -60)
    Q = sh.view(940, 620, "측면도")
    sh.floor(Q, -10, 45); hutch_side(sh, Q)
    sh.hdim(Q, 0, 30, 110, "깊이 30", -40)
    for i, t in enumerate([
        "근거",
        "· 테이블(72) 위에 올리면 맨 위가 바닥에서 182",
        "  → 키 160 이 서서 손 뻗으면 닿는 높이 (약 195)",
        "· 서랍 칸 아랫면 76~117 → 앉아서 손이 닿는 범위",
        "· 걸이 봉 높이 바닥에서 152 → 서서 눈높이(약 150)",
        "· 깊이 30 → 테이블 앞쪽 작업면 45 를 남김",
        "· 서랍 한 칸 18×13 (실패·단추 상자 크기)",
        "· 맨 위 가운데 아치 장식 최고점 110",
    ]):
        sh.d.text((940, 780 + i * 32), t, font=FH if i == 0 else F, fill=INK)
    sh.im.save(os.path.join(OUT, "dims_hutch.png"))


# ---------------- 키 비교 ----------------
def person(sh, P, x, h=160):
    head = h * 0.13
    c = P(x, h - head / 2); r = head / 2 * S
    sh.d.ellipse([c[0] - r, c[1] - r, c[0] + r, c[1] + r], fill=(200, 190, 200), outline=INK, width=2)
    sh.rect(P, x - 11, h * 0.47, x + 11, h - head, (200, 190, 200))
    sh.rect(P, x - 9, 0, x - 1, h * 0.47, (200, 190, 200)); sh.rect(P, x + 1, 0, x + 9, h * 0.47, (200, 190, 200))
    sh.rect(P, x - 15, h * 0.5, x - 11, h * 0.82, (200, 190, 200)); sh.rect(P, x + 11, h * 0.5, x + 15, h * 0.82, (200, 190, 200))


def make_scale():
    sh = Sheet(1700, 1000, "크기 비교 — 주인(160) · 작업 테이블 · 선반장 · 인형(20)")
    P = sh.view(120, 880, "정면 (같은 비율)")
    sh.floor(P, -20, 360)
    person(sh, P, 20)
    table_front(sh, lambda x, y: P(x + 60, y))
    hutch_front(sh, lambda x, y: P(x + 60, y), y0=72)
    # dolls 20 tall on mat
    for i, col in enumerate([(240, 200, 215), (170, 120, 90), (150, 190, 120)]):
        x = 60 + 50 + i * 30
        sh.rect(P, x - 4, 72.6, x + 4, 72.6 + 13, col, 1)
        c = P(x, 72.6 + 16.5); r = 3.5 * S
        sh.d.ellipse([c[0] - r, c[1] - r, c[0] + r, c[1] + r], fill=col, outline=INK)
    sh.vdim(P, 20, 0, 160, "주인 160", -70)
    sh.vdim(P, 210, 0, 72, "72", 60)
    sh.vdim(P, 210, 72, 182, "182", 110)
    for i, t in enumerate([
        "· 작은 인형 3개 = 인형(약 20) 크기",
        "· 주인 눈높이 약 150 → 걸이 봉(152)과 비슷",
        "· 인형 눈높이 약 90 → 카메라를 여기 두면",
        "  선반장이 위로 솟아 보임",
        "· 인형 기준: 테이블 폭 150 = 키의 7.5배,",
        "  선반장 높이 110 = 5.5배",
    ]):
        sh.d.text((1130, 300 + i * 34), t, font=F, fill=INK)
    sh.im.save(os.path.join(OUT, "dims_scale.png"))


make_table(); make_hutch(); make_scale()
print("ok")
