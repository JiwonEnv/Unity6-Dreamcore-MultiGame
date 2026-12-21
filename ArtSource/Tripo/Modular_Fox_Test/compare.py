"""P1 과 P2 를 나란히: 면 수, 열린 가장자리, UV 를 재고 텍스처·클레이·와이어를 렌더한다"""
import sys, os, json; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *
bpy.ops.wm.read_factory_settings(use_empty=True)
info, objs = {}, []
for r, m in enumerate(('p1', 'p2')):
    for c, p in enumerate(PARTS):
        o = load(m, p); me = o.data; me.calc_loop_triangles()
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        uv = np.array([l.uv for l in me.uv_layers.active.data]); tr = np.array([t.loops for t in me.loop_triangles]); q = uv[tr]
        N = 1024; g = np.zeros((N, N), np.int16)
        area = abs((q[:, 1, 0] - q[:, 0, 0]) * (q[:, 2, 1] - q[:, 0, 1]) - (q[:, 1, 1] - q[:, 0, 1]) * (q[:, 2, 0] - q[:, 0, 0])).sum() / 2
        for t in q * N:
            a, b = np.floor(t.min(0)).astype(int).clip(0, N - 1), np.ceil(t.max(0)).astype(int).clip(1, N)
            X, Y = np.meshgrid(np.arange(a[0], b[0]) + .5, np.arange(a[1], b[1]) + .5)
            s = [(t[(i + 1) % 3, 0] - t[i, 0]) * (Y - t[i, 1]) - (t[(i + 1) % 3, 1] - t[i, 1]) * (X - t[i, 0]) for i in range(3)]
            g[a[1]:b[1], a[0]:b[0]] += ((s[0] > 0) & (s[1] > 0) & (s[2] > 0)) | ((s[0] < 0) & (s[1] < 0) & (s[2] < 0))
        P = pts(o); im = next(n.image for n in o.material_slots[0].material.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image)
        info[o.name] = dict(tris=len(tr), open_edges=sum(e.is_boundary for e in bm.edges), size=(np.ptp(P, 0)).round(3).tolist(), uv_used=round(float((g > 0).mean()), 3), uv_overlap=round(float((g > 1).sum() / max((g > 0).sum(), 1)), 3), tex=im.size[:], mats=len(o.material_slots))
        bm.free()
        lo, hi = P.min(0), P.max(0); k = 1 / max(hi - lo)
        me.transform(Matrix.Translation(((c - 1.5) * 1.12, 0, (.5 - r) * 1.12)) @ Matrix.Scale(k, 4) @ Matrix.Translation(-(lo + hi) / 2))
        cull(o); objs.append(o)
json.dump(info, open(T + '/renders/stats.json', 'w'), indent=1)
for k, v in info.items(): print('STAT', k, v)
cam = stage(2400, 1200, 4.6, (0, 0, 0), 18, 6)
shot(T + '/renders/01_p1_vs_p2_textured.png')
aim(cam, (0, 0, 0), 198, 6)
for o in objs: o.location.x = 0
shot(T + '/renders/02_p1_vs_p2_back.png'); aim(cam, (0, 0, 0), 18, 6)
m = bpy.data.materials.new('clay'); m.use_nodes = True; n = m.node_tree.nodes; b = n['Principled BSDF']; b.inputs['Roughness'].default_value = .8
w = n.new('ShaderNodeWireframe'); w.use_pixel_size = True; w.inputs[0].default_value = 1.2; x = n.new('ShaderNodeMix'); x.data_type = 'RGBA'
x.inputs[6].default_value, x.inputs[7].default_value = (.6, .57, .53, 1), (.05, .05, .06, 1); L = m.node_tree.links; L.new(w.outputs[0], x.inputs[0]); L.new(x.outputs[2], b.inputs['Base Color'])
for o in objs:
    for s in o.material_slots: s.material = m
cull(objs[0]); shot(T + '/renders/03_p1_vs_p2_wire.png')
