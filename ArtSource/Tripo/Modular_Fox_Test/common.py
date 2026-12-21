import bpy, bmesh, glob, math, os
import numpy as np
from mathutils import Matrix, Vector
T = os.path.dirname(os.path.abspath(__file__))
PARTS = ('body', 'outfit', 'ears', 'button')
log = {}


def load(model, part):
    """GLB 하나를 하나의 메시로 읽어 앞면이 -Y 를 보게 한다"""
    old = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=sorted(glob.glob(f'{T}/out/{model}-{part}/tripo-out/*/model.glb'))[-1])
    new = [o for o in bpy.data.objects if o not in old]; ms = [o for o in new if o.type == 'MESH']
    for o in ms:
        o.data = o.data.copy(); o.data.transform(Matrix.Rotation(-math.pi / 2, 4, 'Z') @ o.matrix_world); o.parent = None; o.matrix_world.identity()
    bpy.ops.object.select_all(action='DESELECT')
    for o in ms: o.select_set(True)
    bpy.context.view_layer.objects.active = ms[0]
    if len(ms) > 1: bpy.ops.object.join()
    for o in new:
        if o != ms[0] and o.name in bpy.data.objects: bpy.data.objects.remove(o)
    ms[0].name = f'{model}_{part}'
    return ms[0]


def pts(o): return np.array([v.co for v in o.data.vertices])


def cull(o):
    """유니티처럼 뒷면은 그리지 않는다"""
    for s in o.material_slots:
        m = s.material; m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links
        out = next(k for k in n if k.type == 'OUTPUT_MATERIAL' and k.is_active_output)
        src = out.inputs['Surface'].links[0].from_socket
        if src.node.name == 'cull': continue
        mix, tr, g = n.new('ShaderNodeMixShader'), n.new('ShaderNodeBsdfTransparent'), n.new('ShaderNodeNewGeometry'); mix.name = 'cull'
        l.new(g.outputs['Backfacing'], mix.inputs[0]); l.new(src, mix.inputs[1]); l.new(tr.outputs[0], mix.inputs[2]); l.new(mix.outputs[0], out.inputs['Surface'])


def stage(w, h, scale, t, yaw=0, up=0, samples=40):
    sc = bpy.context.scene
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = scale; aim(cam, t, yaw, up)
    for loc, e, sz in (((-5, -6, 7), 700, 5), ((6, -5, 3), 260, 6), ((0, 6, 6), 400, 5)):
        l = bpy.data.lights.new('L', 'AREA'); l.energy, l.size = e, sz; o = bpy.data.objects.new('L', l); sc.collection.objects.link(o)
        o.location = loc; o.rotation_euler = (-Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    w0 = bpy.data.worlds.new('w'); sc.world = w0; w0.use_nodes = True; b = w0.node_tree.nodes['Background'].inputs
    b[0].default_value, b[1].default_value = (.8, .74, .66, 1), .9
    sc.render.engine = 'CYCLES'; sc.cycles.samples = samples; sc.cycles.use_denoising = True
    p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
    for d in p.devices: d.use = True
    sc.cycles.device = 'GPU'; sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = -.6
    sc.render.resolution_x, sc.render.resolution_y = w, h
    return cam


def aim(cam, t, yaw, up=0):
    t = Vector(t); y = math.radians(yaw); u = math.radians(up)
    cam.location = t + Vector((math.sin(y) * math.cos(u), -math.cos(y) * math.cos(u), math.sin(u))) * 10
    cam.rotation_euler = (t - cam.location).to_track_quat('-Z', 'Y').to_euler()


def shot(path):
    bpy.context.scene.render.filepath = path; bpy.ops.render.render(write_still=True)


def split(o, side):
    """떨어진 조각들을 side(조각 중심) 값에 따라 두 오브젝트로 나눈다"""
    bm = bmesh.new(); bm.from_mesh(o.data); w = bm.copy(); seen, group = set(), {}
    key = {}
    for v in bm.verts: key.setdefault(tuple(round(c, 5) for c in v.co), []).append(v)
    for v in bm.verts:
        if v in seen: continue
        st, comp = [v], []; seen.add(v)
        while st:
            a = st.pop(); comp.append(a)
            for b in [e.other_vert(a) for e in a.link_edges] + key[tuple(round(c, 5) for c in a.co)]:
                if b not in seen: seen.add(b); st.append(b)
        c = sum((p.co for p in comp), Vector()) / len(comp)
        for p in comp: group[p.index] = side(c)
    bm.free(); w.free(); r = []
    for g in (True, False):
        n = o.copy(); n.data = o.data.copy(); bpy.context.scene.collection.objects.link(n)
        b = bmesh.new(); b.from_mesh(n.data); b.verts.ensure_lookup_table()
        bmesh.ops.delete(b, geom=[v for v in b.verts if group[v.index] != g], context='VERTS'); b.to_mesh(n.data); b.free(); r.append(n)
    bpy.data.objects.remove(o); return r


def grey(o, is_cloth, name, box=None):
    """물들일 뜨개 면은 회색 텍스처를 쓰는 머티리얼로, 천 조각과 실밥은 원래 색 머티리얼로 나눈다"""
    me = o.data; mat = o.material_slots[0].material; nt = mat.node_tree
    bn = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); im = None
    q = [bn.inputs['Base Color'].links[0].from_node]
    while q:
        n = q.pop()
        if n.type == 'TEX_IMAGE': im = n; break
        q += [l.from_node for i in n.inputs for l in i.links]
    W, H = im.image.size; px = np.empty(W * H * 4, np.float32); im.image.pixels.foreach_get(px); px = px.reshape(H, W, 4)
    uv = np.array([l.uv for l in me.uv_layers.active.data]); g = lambda u: px[(u[:, 1] % 1 * H).astype(int) % H, (u[:, 0] % 1 * W).astype(int) % W, :3]
    rng = np.random.default_rng(0); wt = rng.dirichlet((1, 1, 1), 40)
    cloth = np.array([is_cloth(g(wt @ uv[list(p.loop_indices)[:3]])).mean() > .4 and not (box and box(p.center)) for p in me.polygons])  # 면 안의 점 40개로 정한다
    lum = px[..., :3] @ np.array([.3, .59, .11], np.float32); us = uv[[l for p in me.polygons if cloth[p.index] for l in p.loop_indices]]
    ref = np.percentile(lum[(us[:, 1] % 1 * H).astype(int) % H, (us[:, 0] % 1 * W).astype(int) % W], 75); G = np.clip(lum / ref * .8, 0, 1)
    out = px.copy(); out[..., :3] = G[..., None]; im2 = bpy.data.images.new(f'T_{name}_Grey', W, H); im2.pixels.foreach_set(out.ravel()); im2.pack()
    m2 = mat.copy(); m2.name = f'M_{name}_Tint'; mat.name = f'M_{name}_Detail'
    nn, L = m2.node_tree.nodes, m2.node_tree.links; t2 = nn[im.name]; t2.image = im2; b2 = next(n for n in nn if n.type == 'BSDF_PRINCIPLED')
    mx = nn.new('ShaderNodeMix'); mx.name = 'Tint'; mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1; mx.inputs[7].default_value = (1, 1, 1, 1)
    L.new(t2.outputs['Color'], mx.inputs[6]); L.new(mx.outputs[2], b2.inputs['Base Color'])
    me.materials.clear(); me.materials.append(m2); me.materials.append(mat)
    for p in me.polygons: p.material_index = 0 if cloth[p.index] else 1
    log[name + '_tint_faces_pct'] = round(float(cloth.mean() * 100), 1)
