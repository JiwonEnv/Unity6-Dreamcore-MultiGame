"""귀 네 면 그림 만들기. python make_ear_inputs.py <06_Final 폴더> <출력 폴더>
앞과 옆은 09_ear_parts.png 에서 자르고, 뒤는 앞 그림의 외곽선을 뒤집어 같은 동물 뒤통수의 뜨개로 채운다. 원본은 그대로 둔다."""
import sys, cv2, numpy as np
F, O = sys.argv[1:3]
rd = lambda p: cv2.imdecode(np.fromfile(p, np.uint8), 1)
def wr(p, a): cv2.imencode('.png', a)[1].tofile(p)
A = rd(F + '/09_ear_parts.png')
BOX = {  # 앞 (x0, x1, y0, y1), 옆 (x0, x1, y0, y1)
    'fox': ((446, 686, 230, 400), (548, 606, 520, 692)), 'bear': ((686, 880, 264, 392), (758, 812, 560, 692)),
    'rabbit': ((882, 1078, 174, 394), (952, 1010, 464, 692)), 'monkey': ((1080, 1290, 266, 394), (1160, 1212, 560, 692)),
    'mouse': ((1288, 1668, 236, 402), (1454, 1500, 520, 692))}
DIR = dict(fox='01', bear='02', rabbit='03', monkey='04', mouse='05')
def trim(b):
    a = A[b[2]:b[3], b[0]:b[1]]; k = np.clip((250 - a.min(2).astype(np.float32)) / 25, 0, 1)
    n, lab, st, _ = cv2.connectedComponentsWithStats((k > .5).astype(np.uint8)); keep = np.isin(lab, [i for i in range(1, n) if st[i, 4] > 150])
    k = k * cv2.dilate(keep.astype(np.uint8), np.ones((3, 3))); ys, xs = np.nonzero(k > .5)
    s = np.s_[ys.min():ys.max() + 1, xs.min():xs.max() + 1]; return a[s], k[s]
def put(a, k, z):
    a = cv2.resize(a, None, fx=z, fy=z, interpolation=cv2.INTER_LANCZOS4).astype(np.float32); k = np.clip(cv2.resize(k, None, fx=z, fy=z, interpolation=cv2.INTER_CUBIC), 0, 1)[..., None]
    o = np.full((1024, 1024, 3), 255, np.float32); y, x = (1024 - a.shape[0]) // 2, (1024 - a.shape[1]) // 2
    h, w = a.shape[:2]; o[y:y + h, x:x + w] = a * k + 255 * (1 - k); return o.clip(0, 255).astype(np.uint8)
for n, (f, s) in BOX.items():
    a, k = trim(f); b, kb = trim(s); z = 820 / max(a.shape[:2]); zs = z * a.shape[0] / b.shape[0]
    m = np.zeros(k.shape, np.uint8)
    for c in cv2.findContours((k > .5).astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0]: cv2.drawContours(m, [c], -1, 1, -1)
    k = np.maximum(k, m)
    wr(f'{O}/ears_{n}_front.png', put(a, k, z))
    wr(f'{O}/ears_{n}_left.png', put(b, kb, zs)); wr(f'{O}/ears_{n}_right.png', put(b[:, ::-1], kb[:, ::-1], zs))
    h = rd(f'{F}/FourViews/{DIR[n]}_{n}/{DIR[n]}_{n}_back.png'); y0 = {'rabbit': 330, 'mouse': 350}.get(n, 260)
    t = h[y0:y0 + 130, 545:645]; t = np.hstack([t, t[:, ::-1]]); t = np.vstack([t, t[::-1]]); t = np.tile(t, (3, 4, 1))[:a.shape[0], :a.shape[1]].astype(np.float32)
    d = cv2.distanceTransform(m, cv2.DIST_L2, 5); sh = (.62 + .38 * np.sqrt(np.clip(d / 16, 0, 1)))[..., None]  # 가장자리를 어둡게 해서 도톰해 보이게
    wr(f'{O}/ears_{n}_back.png', put((t * sh)[:, ::-1].astype(np.uint8), k[:, ::-1], z))
