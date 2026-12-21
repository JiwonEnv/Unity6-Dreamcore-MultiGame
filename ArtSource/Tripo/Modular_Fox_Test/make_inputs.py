"""입력 그림 만들기: 몸에서 단추 눈과 코를 지우고, 귀와 단추를 잘라 정사각형 흰 배경에 놓는다. 원본은 그대로 둔다.
python make_inputs.py <06_Final 폴더> <출력 폴더>"""
import sys, cv2, numpy as np
F, O = sys.argv[1:3]
rd = lambda p: cv2.imdecode(np.fromfile(p, np.uint8), 1)
def wr(p, a): cv2.imencode('.png', a)[1].tofile(p)
def head(a):
    """머리의 왼쪽 끝, 오른쪽 끝, 위, 목 높이"""
    k = a.min(2) < 235; r = k[:, :].any(1).argmax(); w = [np.ptp(np.nonzero(k[y])[0]) if k[y].any() else 0 for y in range(1024)]
    neck = r + 200 + int(np.argmin(w[r + 200:r + 300])); x = np.nonzero(k[r:neck].any(0))[0]
    return x[0], x[-1], r, neck
def paste(dst, src, y0, y1):
    """목 바로 위에서 부드럽게 이어지게 머리만 바꾼다"""
    w = np.clip((y1 - np.arange(1024)) / 10, 0, 1)[:, None, None]; w[:y0] = 1
    return (dst * (1 - w) + src * w).astype(np.uint8)
B = {v: rd(f'{F}/FourViews/07_body/07_body_{v}.png') for v in ('front', 'right', 'left', 'back')}
# 앞: 뒷머리를 뒤집어 쓰고, 가운데 실밥은 옆의 뜨개로 덮는다
b = B['back'][:, ::-1].copy(); x0, x1, y0, n = head(b); c = (x0 + x1) // 2
s = b.copy(); s[:, c - 40:c + 40] = b[:, c + 45:c + 125]
fill = cv2.inpaint(b, np.repeat((np.abs(np.arange(1024) - c) < 10)[None].astype(np.uint8), 1024, 0), 5, cv2.INPAINT_TELEA)
s = np.where(s.min(2, keepdims=True) > 225, fill, s)
w = np.clip((22 - abs(np.arange(1024) - c)) / 8, 0, 1)[None, :, None]; w = np.repeat(w, 1024, 0); w[:y0 + 14] = 0
q = (b * (1 - w) + s * w).astype(np.uint8)
q[:y0 + 24] = fill[:y0 + 24]
f0, f1, fy, fn = head(B['front']); M = np.float32([[1, 0, (f0 + f1) / 2 - (x0 + x1) / 2], [0, 1, fy - y0]])
q = cv2.warpAffine(q, M, (1024, 1024), borderValue=(255, 255, 255))
wr(f'{O}/body_noeyes_front.png', paste(B['front'], q, fy, fn - 12)); wr(f'{O}/body_noeyes_back.png', B['back'])
# 옆: 뒤통수 반쪽을 얼굴 쪽으로 뒤집는다
for v in ('right', 'left'):
    a = B[v] if v == 'right' else B[v][:, ::-1]; h0 = head(a); r = (h0[3] - h0[2]) / 2
    xs = np.nonzero(a[int(h0[2] + r)].min(1) < 235)[0]; cx = int(xs[0] + r * 1.02)
    m = a.copy(); W = min(cx, 1024 - cx); m[:, cx:cx + W] = a[:, cx - W:cx][:, ::-1]
    low = np.arange(1024) > h0[2] + r; out = a.min(2) > 247; m[low[:, None] & out] = 255  # 턱 아래는 원래 외곽선을 넘지 않게
    empty = (m.min(2) > 247) & (np.arange(1024)[:, None] < h0[3] - 3); m = paste(a, m, h0[2], h0[3] - 12); m[empty] = 255; wr(f'{O}/body_noeyes_{v}.png', m if v == 'right' else m[:, ::-1])
def square(a, z, keep=None, wide=1):
    if keep is not None: a = (a * keep + 255 * (1 - keep)).astype(np.uint8)
    k = z / max(a.shape[:2]); a = cv2.resize(a, None, fx=k * wide, fy=k, interpolation=cv2.INTER_LANCZOS4)
    o = np.full((1024, 1024, 3), 255, np.uint8); y, x = (1024 - a.shape[0]) // 2, (1024 - a.shape[1]) // 2; o[y:y + a.shape[0], x:x + a.shape[1]] = a; return o
e = rd(F + '/09_ear_parts.png')[232:398, 450:684]; k = np.clip((252 - e.min(2).astype(float)) / 25, 0, 1)[..., None]
wr(O + '/ears_fox_front.png', square(e, 820, k))
g = rd(F + '/01_fox_front.png')[430:830, 180:480]; k = np.zeros(g.shape[:2]); cv2.ellipse(k, (134, 153), (77, 99), -6, 0, 360, 1, -1, cv2.LINE_AA)
wr(O + '/button_front.png', square(g[45:262, 45:225], 760, cv2.GaussianBlur(k, (0, 0), .8)[45:262, 45:225, None], 99 / 77))  # 비스듬히 보여 좁아진 단추를 둥글게 편다
