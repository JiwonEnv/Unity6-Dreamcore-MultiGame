"""비교용 A안: 여우 몸에 곰 귀를 달고 빨간 뜨개만 갈색으로 바꾼다 (원본은 저장하지 않음).
blender -b --factory-startup "Fluff Busters_Cha_rigfix.blend" --python make_ears_on_fox.py -- --bear BEAR_RIG.blend --save NEW.blend"""
import bpy, bmesh, os, sys
import numpy as np
from mathutils import Vector
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "10_Retopo_Fixed"))
import fix_holes as F

A = sys.argv[sys.argv.index("--") + 1:]
opt = lambda k: os.path.abspath(A[A.index(k) + 1])
save = opt("--save"); assert not os.path.exists(save)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
fox = next(o for o in bpy.data.objects if o.type == "MESH")
with bpy.data.libraries.load(opt("--bear")) as (a, b):
    b.objects = [n for n in a.objects if n.startswith("Fluff Busters_Tex")]
bear = b.objects[0]; bpy.context.scene.collection.objects.link(bear)
arm2 = bear.parent; bear.parent = arm; bear.modifiers[0].object = arm
if arm2: bpy.data.objects.remove(arm2)


def co(o):
    v = np.empty(len(o.data.vertices) * 3); o.data.vertices.foreach_get("co", v); return v.reshape(-1, 3)


def hood(o):
    """머리 모자에 맞춘 타원체. 1 보다 크면 바깥."""
    p = co(o); q = p[(p[:, 2] > .68) & (abs(p[:, 0]) < .07) & (p[:, 1] > -.02) | (p[:, 2] > .65) & (p[:, 2] < .75) & (p[:, 1] > .03)]
    M = np.c_[q ** 2, q[:, 1:]]                # x 는 좌우 대칭
    s = np.linalg.lstsq(M, np.ones(len(q)), rcond=None)[0]
    c = np.array([0, -s[3] / 2 / s[1], -s[4] / 2 / s[2]]); k = 1 + s[1] * c[1] ** 2 + s[2] * c[2] ** 2
    r = np.sqrt(k / s[:3]); print(o.name, "hood", c.round(3), r.round(3)); return c, r


def split(o, keep_ears, margin):
    c, r = hood(o); p = co(o); d = np.linalg.norm((p - c) / r, axis=1)
    ear = (p[:, 2] > .77) & (abs(p[:, 0]) > .075) & (d > 1 + margin)
    bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table()
    # 모자 패치처럼 낮게 떠 있는 것은 빼고, 귀 끝과 이어진 덩어리만 고른다
    seed = {v for v in bm.verts if ear[v.index] and d[v.index] > 1.2}; st = list(seed)
    while st:
        for e in st.pop().link_edges:
            for w in e.verts:
                if w not in seed and ear[w.index]: seed.add(w); st.append(w)
    print(o.name, "ear verts", len(seed))
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if (v in seed) != keep_ears], context="VERTS")
    if not keep_ears:
        from itertools import chain
        for l in F.loops_of(bm):
            if len(l) < 20: continue
            vs = list({v for e in l for v in e.verts}); m = sum((v.co for v in vs), Vector()) / len(vs)
            if m.z < .75: continue
            q = (np.array(m) - c) / r; m = Vector(c + q / np.linalg.norm(q) * r * .99)
            uv = bm.loops.layers.uv.active; dl = bm.verts.layers.deform.active
            cv = bm.verts.new(m); cv[dl][o.vertex_groups["Head"].index] = 1
            for e in l:
                k = e.link_loops[0]; g = k.face; f = bm.faces.new((k.link_loop_next.vert, k.vert, cv)); f.smooth = True
                for x in f.loops:
                    s = next((y for y in g.loops if y.vert == x.vert), None); x[uv].uv = s[uv].uv if s else F.affine_uv(g, uv, x.vert.co)
    bm.to_mesh(o.data); bm.free(); o.data.update(); return c, r


cb, rb = split(bear, True, .0)
cf, rf = split(fox, False, .05)
for v in bear.data.vertices:                  # 곰 모자 표면에서 여우 모자 표면으로, 살짝 안쪽으로
    v.co = Vector((np.array(v.co) - cb) / rb * rf * .985 + cf)
head = bear.vertex_groups["Head"]
for g in bear.vertex_groups:
    if g != head: g.remove(range(len(bear.data.vertices)))
head.add(range(len(bear.data.vertices)), 1, "REPLACE")


def image(o):
    for n in o.data.materials[0].node_tree.nodes:
        if n.type == "TEX_IMAGE" and not any(l.to_node.type == "NORMAL_MAP" for s in n.outputs for l in s.links): return n.image
im, ib = image(fox), image(bear)
def px(i):
    a = np.empty(i.size[0] * i.size[1] * 4, np.float32); i.pixels.foreach_get(a); return a.reshape(-1, 4)
a = px(im); B = px(ib)
def knit(c, lo, hi):
    mx, mn = c[:, :3].max(1), c[:, :3].min(1); s = (mx - mn) / np.maximum(mx, 1e-4)
    h = (c[:, 1] - mn) / np.maximum(mx - mn, 1e-4)       # 빨강 0, 주황 .5, 노랑 1
    red = (c[:, 0] >= mx) & (c[:, 2] <= c[:, 1] + .12)
    return np.clip((s - .5) / .15, 0, 1) * np.clip((hi - h) / .08, 0, 1) * red
w = knit(a, 0, .42); wb = knit(B, 0, .42)
mf = np.median(a[w > .9, :3], 0); mb = np.median(B[wb > .9, :3], 0); print("knit colour", mf, "->", mb, "share", (w > .9).mean())
t = a[:, :3] / mf; lum = t @ np.array([.4, .4, .2])
a[:, :3] = a[:, :3] * (1 - w[:, None]) + np.clip(lum[:, None] * mb, 0, 1) * w[:, None]
new = bpy.data.images.new("A_knit_brown", *im.size); new.pixels.foreach_set(a.ravel()); new.update(); new.pack()
for n in fox.data.materials[0].node_tree.nodes:
    if n.type == "TEX_IMAGE" and n.image == im: n.image = new
bpy.ops.object.select_all(action="DESELECT"); fox.select_set(True); bear.select_set(True); bpy.context.view_layer.objects.active = fox
bpy.ops.object.join(); fox.name = "A_bear_ears_on_fox"
print("faces", len(fox.data.polygons))
bpy.ops.wm.save_as_mainfile(filepath=save, copy=True); print("SAVED")
