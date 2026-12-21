"""시안에서 귀 자리 재기. python fit_ears.py <FourViews 폴더> -> placement.json
동물 그림을 여우 틀에 맞게 줄이거나 늘린 뒤, 귀 없는 베이스의 외곽선에 귀 외곽선을 얹어 동물 외곽선과 가장 잘 겹치는 크기·각도·자리를 찾는다."""
import sys, json, cv2, numpy as np
F = sys.argv[1]; N = ['fox', 'bear', 'rabbit', 'monkey', 'mouse']
rd = lambda p: cv2.imdecode(np.fromfile(p, np.uint8), 1)
sil = lambda a: cv2.morphologyEx((a.min(2) < 238).astype(np.uint8), cv2.MORPH_OPEN, np.ones((3, 3)))
def arm(m):  # 팔 가운데 높이와 발 높이
    ys = np.nonzero(m.any(1))[0]; xs = np.nonzero(m[600 if False else 0:].any(0))[0]; w = np.array([np.ptp(np.nonzero(r)[0]) if r.any() else 0 for r in m[450:760]])
    return 450 + float(np.mean(np.nonzero(w > .97 * w.max())[0])), ys[-1], (xs[0] + xs[-1]) / 2
base = sil(rd(F + '/06_base/06_base_front.png')); ba, bf, _ = arm(base); print('base arm, feet', ba, bf); out = {}; tiles = []
for i, n in enumerate(N):
    im = rd(f'{F}/{i + 1:02d}_{n}/{i + 1:02d}_{n}_front.png'); m = sil(im); a, f, _ = arm(m); k = (bf - ba) / (f - a)
    M = np.float32([[k, 0, 512 * (1 - k)], [0, k, bf - k * f + 200]]); T = cv2.warpAffine(m, M, (1024, 700)); B = cv2.warpAffine(base, np.float32([[1, 0, 0], [0, 1, 200]]), (1024, 700))
    e = sil(rd(f'inputs/ears_{n}_front.png')); E = e.copy(); E[:, :512] = 0; ys, xs = np.nonzero(E); x0, x1, y0, y1 = xs.min(), xs.max(), ys.min(), ys.max(); c = ((x0 + x1) / 2, (y0 + y1) / 2)
    half = np.s_[:, 512:]; t = T[half]; b = B[half]; diff = (t > 0) & (cv2.dilate(b, np.ones((9, 9))) == 0); dy, dx = np.nonzero(cv2.morphologyEx(diff.astype(np.uint8), cv2.MORPH_OPEN, np.ones((9, 9))))
    def draw(p):
        h, r, x, y = p; s = h / (y1 - y0); q = cv2.getRotationMatrix2D(c, r, s); q[0, 2] += x - c[0]; q[1, 2] += y - c[1]; return cv2.warpAffine(E, q, (1024, 700))[half]
    def score(p): u = (draw(p) | b); return ((u > 0) & (t > 0)).sum() / ((u > 0) | (t > 0)).sum()
    h0 = np.ptp(dy) * 1.25; best = max(([h, r, 512 + (dx.min() + dx.max()) / 2 + ox, dy.min() + h / 2 + oy] for h in h0 * np.array([.8, 1, 1.2]) for r in (-15, 0, 15) for ox in (-20, 0) for oy in (0, 10)), key=score); st = np.array([12, 6, 10, 10.])
    while st.max() > .4:
        p = max((list(np.array(best) + d * st) for d in np.vstack([np.eye(4), -np.eye(4)])), key=score)
        if score(p) > score(best): best = p
        else: st /= 2
    h, r, x, y = best; out[n] = dict(height=round(h, 1), angle=round(r, 1), dx=round(x - 512, 1), cy=round(y - 200, 1), scale=round(k, 3), iou=round(float(score(best)), 4)); print(n, out[n])
    v = np.dstack([t * 255, draw(best) * 255, b * 255]); tiles.append(v[60:620])
json.dump(out, open('placement.json', 'w'), indent=1); cv2.imwrite(sys.argv[2], np.hstack(tiles))
