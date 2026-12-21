"""색을 바꿀 자리를 픽셀 단위로 정한다. python tint_mask.py <유니티 CharacterTest 폴더>
raw/ 의 원래 텍스처에서 뜨개(단추는 플라스틱) 자리를 찾아 RGB는 회색으로, 알파는 물들일 정도로 쓴다. 알파 0인 곳(천 조각, 실밥, 귀 안감)은 원래 색 그대로."""
import sys, os, cv2, numpy as np
OUT = sys.argv[1]; H = os.path.dirname(os.path.abspath(__file__)); R, G, B = 0, 1, 2
mx, mn = (lambda c: c.max(2)), (lambda c: c.min(2))
KNIT = {
    'Outfit': lambda c: (c[..., B] > c[..., R] - .02) & ~((c[..., R] > c[..., G] * 1.05) & (c.mean(2) > .4)),
    'Buttons': lambda c: (c[..., R] < .72) | (c[..., R] - c[..., B] < .2),
    'Ears_Fox': lambda c: c[..., R] > c[..., G] * 1.7,
    'Ears_Bear': lambda c: c[..., R] > c[..., G] * 1.45,
    'Ears_Rabbit': lambda c: (cv2.GaussianBlur(c, (0, 0), 9)[..., R] < .9) & (c[..., R] > c[..., G] * 1.5),  # 안감이 같은 분홍이라 넓게 본 밝기로 가른다
    'Ears_Monkey': lambda c: c[..., B] < c[..., R] * .47,
    'Ears_Mouse': lambda c: (mx(c) - mn(c) < .1) & (c[..., R] > c[..., B] - .04)}
for n, knit in KNIT.items():
    bgr = cv2.imread(f'{H}/raw/T_{n}_BC.png'); c = bgr[..., ::-1].astype(np.float32) / 255; h, w = c.shape[:2]; d = np.load(f'{H}/raw/{n}.npz')
    tri = np.round(np.stack([d['uv'][..., 0] * w, (1 - d['uv'][..., 1]) * h], -1)).astype(np.int32)
    keep = d['m'] == 0  # 단추의 둘째 머티리얼은 코라서 뺀다
    def raster(sel): z = np.zeros((h, w), np.uint8); [cv2.fillConvexPoly(z, t, 1) for t in tri[sel]]; return z
    used = raster(keep); m = knit(cv2.GaussianBlur(c, (0, 0), 1.5)).astype(np.uint8)
    m = cv2.medianBlur(cv2.morphologyEx(m, cv2.MORPH_CLOSE, np.ones((5, 5))), 9)
    if n == 'Ears_Rabbit':  # 뜨개 사이에 남은 작은 분홍 조각을 메운다 (크림색 실밥은 그대로)
        k, lab, st, _ = cv2.connectedComponentsWithStats(((m == 0) & (used > 0) & (c[..., G] < c[..., R] * .62)).astype(np.uint8)); m[np.isin(lab, [i for i in range(1, k) if st[i, 4] < 6000])] = 1
    if n.startswith('Ears'):  # 뒤와 옆은 모두 뜨개
        m[(raster(d['n'][:, 1] > -.35) > 0)] = 1
    if n == 'Outfit':  # 파란 천 조각은 뜨개와 색이 비슷해 자리로 고른다
        q = d['c']; box = (q[:, 1] < 0) & (q[:, 0] > -.125) & (q[:, 0] < -.066) & (q[:, 2] > .402) & (q[:, 2] < .455); z = raster(box); m[(z > 0) & (cv2.GaussianBlur(c, (0, 0), 4).mean(2) > .36)] = 0
    lum = c @ np.array([.3, .59, .11], np.float32)
    if n == 'Buttons':  # 가장자리는 모두 플라스틱. 원본에 남은 살색 얼룩은 둘레 밝기에 맞춘다
        q = d['c'][keep]; rim = np.zeros(len(keep), bool)
        for sx in (1, -1):
            e = q[q[:, 0] * sx > 0]; mid = (e.min(0) + e.max(0)) / 2; r = np.ptp(e[:, 2]) / 2; rim |= keep & (d['c'][:, 0] * sx > 0) & (np.hypot(d['c'][:, 0] - mid[0], d['c'][:, 2] - mid[2]) > .56 * r)
        f = (raster(rim) > 0) & (m == 0); m[f] = 1; ok = (m > 0) & (used > 0) & ~f; lum[f] *= np.median(lum[ok]) / np.maximum(cv2.GaussianBlur(lum, (0, 0), 12)[f], .05)
    on = (m > 0) & (used > 0); g = np.clip(lum / np.percentile(lum[on], 75) * .8, 0, 1)
    # UV 조각 바깥으로 마스크를 넓혀 이음새가 새지 않게
    pad = m * used; p2, u2 = pad.copy(), used.copy()
    for _ in range(8):
        k = np.ones((3, 3), np.uint8); nu = cv2.dilate(u2, k); p2 = np.where(u2 > 0, p2, cv2.dilate(p2, k)); u2 = nu
    a = cv2.GaussianBlur(p2.astype(np.float32), (0, 0), 1.2)[..., None]
    rgb = c * (1 - a) + g[..., None] * a
    o = f'{OUT}/' + ('PC_PartsBase' if not n.startswith('Ears') else 'PC_' + n) + f'/T_{n}_BC.png'
    cv2.imwrite(o, (np.dstack([rgb[..., ::-1], a]) * 255 + .5).astype(np.uint8)); print(n, (h, w), 'tinted', round(float(on.sum() / (used > 0).sum() * 100), 1), '%')
    v = np.where(used[..., None] > 0, bgr, 40).copy(); t = v.copy(); t[on] = (t[on] * .25 + np.array([0, 190, 0])).astype(np.uint8)
    if len(sys.argv) > 2: cv2.imwrite(f'{sys.argv[2]}_{n}.png', cv2.resize(np.hstack([v, t]), (1000, 500), interpolation=cv2.INTER_AREA))
