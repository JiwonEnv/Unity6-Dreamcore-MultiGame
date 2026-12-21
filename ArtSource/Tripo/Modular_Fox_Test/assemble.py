"""파츠를 여우 뼈대에 맞춰 입힌다. 원본 .blend 는 저장하지 않음.
blender -b --factory-startup "Fluff Busters_Cha_rigfix.blend" -P assemble.py -- <이름> <몸> <옷> <귀> <단추>   (각각 p1 또는 p2)
자리는 시안 그림의 픽셀 위치에서 계산한다 (06_base, 07_body, 01_fox 는 발과 크기가 같은 틀)."""
import sys, os, json; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *
from mathutils.bvhtree import BVHTree
from mathutils.interpolate import poly_3d_calc
A = sys.argv[sys.argv.index('--') + 1:]; SET = A[0]; SRC = dict(zip(PARTS, A[1:5]))
S = .504 / 453                         # 시안 1픽셀의 크기(m). 손 높이가 여우와 같아지는 값
X = lambda px: (px - 512) * S
Z = lambda px: (979 - px) * S
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); fox = next(o for o in bpy.data.objects if o.type == 'MESH')
log.update(set=SET, src=SRC)


def fit(o, x=None, z=None, y=None, uniform=True):
    P = pts(o); lo, hi = P.min(0), P.max(0); k = [1, 1, 1]
    kz = (z[1] - z[0]) / (hi[2] - lo[2]) if z else None; kx = (x[1] - x[0]) / (hi[0] - lo[0]) if x else kz
    kz = kz or kx; ky = (kx + kz) / 2
    if y: ky = (y[1] - y[0]) / (hi[1] - lo[1])
    c = (lo + hi) / 2; t = [sum(x) / 2 if x else 0, sum(y) / 2 if y else 0, sum(z) / 2]
    o.data.transform(Matrix.Translation(t) @ Matrix.Diagonal((kx, ky, kz, 1)) @ Matrix.Translation(-Vector(c)))
    return [round(float(v), 3) for v in (kx, ky, kz)]


def tree(o):
    me = o.data; me.calc_loop_triangles(); t = [tuple(t.vertices) for t in me.loop_triangles]
    return BVHTree.FromPolygons([v.co for v in me.vertices], t), t


def signed(T, p):
    q, n, _, d = T.find_nearest(p); return (d if (p - q).dot(n) >= 0 else -d), n


def samples(o):
    """면 위의 점: 꼭짓점, 변 가운데, 면 가운데"""
    me = o.data; P = pts(o); me.calc_loop_triangles(); t = np.array([t.vertices for t in me.loop_triangles])
    return np.vstack([P, P[t].mean(1), (P[t[:, 0]] + P[t[:, 1]]) / 2, (P[t[:, 1]] + P[t[:, 2]]) / 2])


def loosen(o, T, reach, margin):
    """몸 표면에서 reach 안쪽에 있는 옷감을 순서를 지킨 채 바깥으로 민다 (안감과 겉감이 뒤집히지 않는다)"""
    P = pts(o); d = [signed(T, Vector(p)) for p in P]; s = np.array([x[0] for x in d]); n = np.array([x[1] for x in d])
    lo = min(np.percentile(s, 1), margin); a = np.clip((reach - s) / (reach - lo), 0, 1); mv = (a * (margin - lo))[:, None] * n
    ed = np.array([e.vertices[:] for e in o.data.edges]); key = {}; idx = np.array([key.setdefault(tuple(np.round(p, 5)), len(key)) for p in P])
    m = np.zeros((len(key), 3)); c = np.zeros(len(key)); np.add.at(m, idx, mv); np.add.at(c, idx, 1); m /= c[:, None]; e = idx[ed]
    for _ in range(6):
        q = np.zeros_like(m); k = np.zeros(len(m))
        for i, j in ((0, 1), (1, 0)): np.add.at(q, e[:, i], m[e[:, j]]); np.add.at(k, e[:, i], 1)
        m = .5 * m + .5 * q / np.maximum(k, 1)[:, None]
    P = P + m[idx]; o.data.vertices.foreach_set('co', P.ravel()); o.data.update()


def clip(o, T):
    s = np.array([signed(T, Vector(p))[0] for p in samples(o)]); return dict(inside_pct=round(float((s < -.0005).mean() * 100), 2), deepest_mm=round(float(-min(s.min(), 0) * 1000), 1))


# 몸
body = load(SRC['body'], 'body')
# 등 실밥 옆처럼 벌어진 틈을 붙인다
bm = bmesh.new(); bm.from_mesh(body.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); e0 = sum(e.is_boundary for e in bm.edges)
bmesh.ops.remove_doubles(bm, verts=[v for v in bm.verts if v.is_boundary], dist=.006); log['body_open_edges'] = [e0, sum(e.is_boundary for e in bm.edges)]
bm.to_mesh(body.data); bm.free()
log['body_scale'] = fit(body, x=(X(230), X(794)), z=(0, Z(205)))
hd = lambda o: (lambda p: (p[:, 1].min() + p[:, 1].max()) / 2)(pts(o)[pts(o)[:, 2] > .62])
body.data.transform(Matrix.Translation((0, hd(fox) - hd(body), 0))); BT, _ = tree(body)
# 옷: 후드와 재킷을 나눠 옷 입은 시안의 자리에 놓는다
o = load(SRC['outfit'], 'outfit'); P = pts(o); mid = P[:, 2].min() + np.ptp(P[:, 2]) * .4
hood, jacket = split(o, lambda c: c.z > mid)
hy = hd(body)
hp = pts(body); hp = hp[hp[:, 2] > .62][:, 1]
log['hood_scale'] = fit(hood, x=(X(314), X(696)), z=(Z(476), Z(132)), y=(hp.min() + .012, hp.max() + .028))
tb = pts(body); tb = tb[(tb[:, 2] > Z(681)) & (tb[:, 2] < Z(520)) & (abs(tb[:, 0]) < .1)]; y0, y1 = tb[:, 1].min(), tb[:, 1].max()
log['jacket_scale'] = fit(jacket, x=(X(333), X(677)), z=(Z(681), Z(478)), y=(y0 - .012, y1 + .018))
# 소매 가운데를 팔 가운데에 맞춘다
P = pts(jacket); B = pts(body)
for sx in (1, -1):
    a, b = P[P[:, 0] * sx > .15], B[(B[:, 0] * sx > .15) & (B[:, 0] * sx < .2) & (B[:, 2] > .4) & (B[:, 2] < .6)]
    d = [(b[:, k].min() + b[:, k].max() - a[:, k].min() - a[:, k].max()) / 2 for k in (1, 2)]; log['sleeve_shift_mm'] = [round(float(v) * 1000, 1) for v in d]
    w = np.clip((P[:, 0] * sx - .07) / .08, 0, 1); w = w * w * (3 - 2 * w); P[:, 1] += w * d[0]; P[:, 2] += w * d[1]
jacket.data.vertices.foreach_set('co', P.ravel()); jacket.data.update()
for n, p, r in (('hood', hood, .05), ('jacket', jacket, .045)):
    log[n + '_clip_before'] = clip(p, BT); loosen(p, BT, r, .004); log[n + '_clip_after'] = clip(p, BT)
# 귀: 좌우로 나눠 후드 위에 얹는다
ears = split(load(SRC['ears'], 'ears'), lambda c: c.x > 0)
HT, _ = tree(hood)
for e, sx in zip(ears, (1, -1)):
    P = pts(e); lo, hi = P.min(0), P.max(0); k = 215 * S / (hi[2] - lo[2]); c = (lo + hi) / 2
    e.data.transform(Matrix.Translation((sx * 137 * S, hy + .012, Z(65) - 107 * S)) @ Matrix.Scale(k, 4) @ Matrix.Translation(-Vector(c)))
# 단추 눈과 코
btn = load(SRC['button'], 'button'); P = pts(btn); lo, hi = P.min(0), P.max(0); k = 112 * S / (hi[2] - lo[2])
btn.data.transform(Matrix.Scale(k, 4) @ Matrix.Diagonal((1, .8, 1, 1)) @ Matrix.Translation(-Vector(((lo[0] + hi[0]) / 2, hi[1], (lo[2] + hi[2]) / 2))))
grey(btn, lambda c: (c[:, 0] < .72) | (c[:, 0] - c[:, 2] < .2), 'Buttons')
face = []
def on_face(px, pz, sink):
    p, n, _, _ = BT.ray_cast(Vector((X(px), -1, Z(pz))), Vector((0, 1, 0))); return p + n * -sink, n
for px in (417, 601):
    b = btn.copy(); b.data = btn.data.copy(); bpy.context.scene.collection.objects.link(b); p, n = on_face(px, 347, .007)
    n = (n + Vector((0, -1, 0)) * .4).normalized(); b.data.transform(Matrix.Translation(p) @ n.to_track_quat('-Y', 'Z').to_matrix().to_4x4()); face.append(b)
bpy.data.objects.remove(btn)
bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, radius=1); nose = bpy.context.object; p, n = on_face(509, 345, 0)
for v in nose.data.vertices:
    x, y, z = v.co; v.co = Vector((x * (.62 + .38 * (z + .3)), y, z))
nose.data.transform(Matrix.Translation(p) @ n.to_track_quat('-Y', 'Z').to_matrix().to_4x4() @ Matrix.Diagonal((.017, .009, .011, 1))); nose.name = 'nose'
for q in nose.data.polygons: q.use_smooth = True
m = bpy.data.materials.new('M_Nose'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.08, .055, .055, 1); m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .7; nose.data.materials.append(m)


def join(name, os_):
    bpy.ops.object.select_all(action='DESELECT')
    for q in os_: q.select_set(True)
    bpy.context.view_layer.objects.active = os_[0]
    if len(os_) > 1: bpy.ops.object.join()
    os_[0].name = os_[0].data.name = name; return os_[0]


nh = len(hood.data.vertices); outfit = join('Outfit', [hood, jacket]); ear = join('Ears_Fox', ears); eyes = join('Buttons', face + [nose]); body.name = body.data.name = 'Body'


grey(outfit, lambda c: (c[:, 2] > c[:, 0] - .02) & ~((c[:, 0] > c[:, 1] * 1.05) & (c.mean(1) > .4)), 'Outfit',
     lambda c: c.y < 0 and -.125 < c.x < -.066 and .402 < c.z < .455)   # 파란 천 조각은 뜨개와 색이 비슷해 자리로 고른다
grey(ear, lambda c: c[:, 0] > c[:, 1] * 1.7, 'Ears')
# 웨이트: 여우 -> 몸 -> 옷, 귀와 단추는 머리뼈만
GN = [g.name for g in fox.vertex_groups]


def weights(o, n): 
    W = np.zeros((len(o.data.vertices), n))
    for v in o.data.vertices:
        for g in v.groups: W[v.index, g.group] = g.weight
    return W


def transfer(src, dst, SW, head=None, reach=.06):
    BV, tri = tree(src); P = [v.co.copy() for v in src.data.vertices]; D = np.zeros((len(dst.data.vertices), len(GN)))
    for v in dst.data.vertices:
        h = [k for k in BV.find_nearest_range(v.co, reach) if k[1].dot(v.normal) > .3]
        p, _, i, _ = min(h, key=lambda k: k[3]) if h else BV.find_nearest(v.co)
        D[v.index] = sum(w * SW[k] for w, k in zip(poly_3d_calc([P[k] for k in tri[i]], p), tri[i]))
    key = {}; idx = np.array([key.setdefault(tuple(np.round(v.co, 5)), len(key)) for v in dst.data.vertices]); M = np.zeros((len(key), len(GN))); c = np.zeros(len(key))
    np.add.at(M, idx, D); np.add.at(c, idx, 1); M /= c[:, None]; e = idx[np.array([e.vertices[:] for e in dst.data.edges])]
    for _ in range(3):
        q = np.zeros_like(M); k = np.zeros(len(M))
        for a, b in ((0, 1), (1, 0)): np.add.at(q, e[:, a], M[e[:, b]]); np.add.at(k, e[:, a], 1)
        M = .5 * M + .5 * q / np.maximum(k, 1)[:, None]
    D = M[idx]
    if head is not None: D[head] = 0; D[head, GN.index('Head')] = 1
    np.put_along_axis(D, np.argsort(D, 1)[:, :-4], 0, 1); return D / D.sum(1, keepdims=True)


def assign(o, D):
    o.vertex_groups.clear()
    for j, g in enumerate(GN):
        vg = o.vertex_groups.new(name=g)
        for i in np.nonzero(D[:, j] > 1e-4)[0]: vg.add([int(i)], float(D[i, j]), 'REPLACE')
    o.parent = arm; o.modifiers.new('Armature', 'ARMATURE').object = arm


H1 = np.eye(len(GN))[GN.index('Head')]
BW = transfer(fox, body, weights(fox, len(GN)), pts(body)[:, 2] > .585); assign(body, BW)
OW = transfer(body, outfit, BW); OW[:nh] = H1; assign(outfit, OW)
for q in (ear, eyes): assign(q, np.tile(H1, (len(q.data.vertices), 1)))
bpy.data.objects.remove(fox)
log['tris'] = {q.name: sum(len(p.vertices) - 2 for p in q.data.polygons) for q in (body, outfit, ear, eyes)}
out = f'{T}/assembled/{SET}'; os.makedirs(out, exist_ok=True)
json.dump(log, open(out + '/info.json', 'w'), indent=1); print('LOG', json.dumps(log))
bpy.context.preferences.filepaths.save_version = 0; bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=f'{out}/fox_modular_{SET}.blend', copy=True)
