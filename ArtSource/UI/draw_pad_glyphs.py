"""게임패드 버튼 그림 한 장을 그린다: UI_PadGlyphs.png (8 x 4칸, 한 칸 256px).
흰 곳이 칠해지는 곳이고 검은 곳은 뚫린다. 색은 게임에서 글자색을 따라간다.
쓰기: python draw_pad_glyphs.py <글꼴.ttf> <저장할 png>
칸의 순서는 DMPadGlyphs.Names와 같다. 그림을 직접 그려 바꿀 때도 칸의 자리만 지키면 된다."""
import sys
from PIL import Image, ImageDraw, ImageFont

CELL, COLS, ROWS, SCALE = 256, 8, 4, 2
FILL, CUT = 255, 0
N = CELL * SCALE
sheet = Image.new("L", (N * COLS, N * ROWS), CUT)
draw = ImageDraw.Draw(sheet)
place = 0


def cell():
    global place
    x, y = place % COLS * N, place // COLS * N
    place += 1
    return x, y


def box(x, y, l, t, r, b):
    return [x + l * N, y + t * N, x + r * N, y + b * N]


def text(x, y, words, size, dy=0.0, color=CUT):
    font = ImageFont.truetype(sys.argv[1], int(size * N))
    draw.text((x + N / 2, y + N * (0.5 + dy)), words, font=font, fill=color, anchor="mm", stroke_width=int(N * 0.012), stroke_fill=color)


def disc(x, y):
    draw.ellipse(box(x, y, .06, .06, .94, .94), fill=FILL)


def letter(words):
    x, y = cell()
    disc(x, y)
    text(x, y, words, .6)


def shape(kind):
    x, y = cell()
    disc(x, y)
    w = int(N * .075)
    if kind == "cross":
        for a, b in (((.31, .31), (.69, .69)), ((.31, .69), (.69, .31))):
            draw.line([x + a[0] * N, y + a[1] * N, x + b[0] * N, y + b[1] * N], fill=CUT, width=w)
    elif kind == "circle":
        draw.ellipse(box(x, y, .27, .27, .73, .73), outline=CUT, width=w)
    elif kind == "square":
        draw.rectangle(box(x, y, .3, .3, .7, .7), outline=CUT, width=w)
    else:
        p = [(x + a * N, y + b * N) for a, b in ((.5, .24), (.77, .68), (.23, .68))]
        draw.line(p + [p[0], p[1]], fill=CUT, width=w, joint="curve")


def shoulder(words, trigger):
    x, y = cell()
    if trigger:
        # 방아쇠: 위가 둥글다
        draw.rounded_rectangle(box(x, y, .06, .1, .94, .9), radius=N * .3, fill=FILL)
        draw.rounded_rectangle(box(x, y, .06, .5, .94, .9), radius=N * .12, fill=FILL)
    else:
        draw.rounded_rectangle(box(x, y, .02, .2, .98, .8), radius=N * .16, fill=FILL)
    text(x, y, words, .46, .01)


def stick(words, press=False, side=False):
    x, y = cell()
    draw.ellipse(box(x, y, .06, .06, .94, .94), outline=FILL, width=int(N * .07))
    draw.ellipse(box(x, y, .2, .2, .8, .8), fill=FILL)
    if press:
        text(x, y, words, .36, -.09)
        draw.polygon([(x + a * N, y + b * N) for a, b in ((.36, .58), (.64, .58), (.5, .73))], fill=CUT)
    else:
        text(x, y, words, .46)


def pad(on=None):
    x, y = cell()

    def cross(thin, color):
        r = max(N * .06 - thin * N, 1)
        draw.rounded_rectangle(box(x, y, .35 + thin, .05 + thin, .65 - thin, .95 - thin), radius=r, fill=color)
        draw.rounded_rectangle(box(x, y, .05 + thin, .35 + thin, .95 - thin, .65 - thin), radius=r, fill=color)

    cross(0, FILL)
    if on:
        # 테두리만 남기고 누르는 쪽만 채운다
        cross(.06, CUT)
        arms = {"up": (.35, .05, .65, .4), "down": (.35, .6, .65, .95), "left": (.05, .35, .4, .65), "right": (.6, .35, .95, .65)}
        draw.rounded_rectangle(box(x, y, *arms[on]), radius=N * .06, fill=FILL)


def lines(back):
    x, y = cell()
    back(x, y)
    for t in (.36, .5, .64):
        draw.line([x + .31 * N, y + t * N, x + .69 * N, y + t * N], fill=CUT, width=int(N * .065))


def pill(x, y):
    draw.rounded_rectangle(box(x, y, .1, .16, .9, .84), radius=N * .3, fill=FILL)


def view():
    x, y = cell()
    disc(x, y)
    w = int(N * .055)
    draw.rectangle(box(x, y, .26, .28, .58, .56), outline=CUT, width=w)
    draw.rectangle(box(x, y, .42, .44, .74, .72), fill=FILL, outline=CUT, width=w)


def create():
    x, y = cell()
    pill(x, y)
    for a, b in (((.5, .3), (.5, .52)), ((.3, .36), (.4, .55)), ((.7, .36), (.6, .55))):
        draw.line([x + a[0] * N, y + a[1] * N, x + b[0] * N, y + b[1] * N], fill=CUT, width=int(N * .06))
    draw.line([x + .34 * N, y + .68 * N, x + .66 * N, y + .68 * N], fill=CUT, width=int(N * .06))


for w in "ABXY":
    letter(w)
shoulder("LB", False), shoulder("RB", False), shoulder("LT", True), shoulder("RT", True)
for s in ("cross", "circle", "square", "triangle"):
    shape(s)
shoulder("L1", False), shoulder("R1", False), shoulder("L2", True), shoulder("R2", True)
stick("L"), stick("R"), stick("L", True), stick("R", True)
pad(), pad("up"), pad("down"), pad("left"), pad("right")
lines(disc), view(), lines(pill), create()
sheet.resize((CELL * COLS, CELL * ROWS), Image.LANCZOS).save(sys.argv[2])
