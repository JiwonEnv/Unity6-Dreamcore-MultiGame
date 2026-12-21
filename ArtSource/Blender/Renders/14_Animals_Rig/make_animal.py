"""동물 인형: 구멍 메우기 + 몸 크기 맞추기 + 고친 여우 뼈대와 웨이트 옮기기. 원본 .blend 는 저장하지 않음.
13_Bear_Rig/make_bear.py 를 모든 동물에 쓰도록 넓힌 것.
blender -b --factory-startup "Fluff Busters_Cha_rigfix.blend" --python make_animal.py -- --animal monkey --src "Fluff Busters_Cha.blend" --save NEW.blend [--export 폴더]
1) 원본에서 텍스처를 입힌 동물 하나만 가져오고, 팔 높이가 여우와 같아지도록 크기를 맞춘다
   (Tripo 는 귀까지 넣은 키를 똑같이 맞추므로 귀가 긴 동물은 몸이 작게 나온다)
2) 떨어진 삼각형 조각과 꼬인 사각형을 지우고, 열린 구멍을 넓이가 가장 작은 삼각형들로 메운다 (귀 둘레의 긴 틈 포함).
   새 면의 UV 는 옆면을 이어 붙이고, 원래 면의 음영(노멀)은 그대로 둔다
   밖에서 뒷면이 보이는 면은 뒤집은 면을 겹쳐 유니티에서 구멍처럼 보이지 않게 한다
3) 크기를 맞추면 여우와 자세가 같아서, 가까운 여우 표면 중 방향이 비슷한 곳의 웨이트를 가져온다.
   머리 높이의 점(큰 귀 포함)은 모두 Head 를 따른다
4) 동작은 여우 것을 휴머노이드로 같이 쓰므로 FBX 에는 동작을 넣지 않는다"""
import bpy, bmesh, os, sys
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "10_Retopo_Fixed"))
import fix_holes as F

A = sys.argv[sys.argv.index("--") + 1:]
opt = lambda k: os.path.abspath(A[A.index(k) + 1]) if k in A else None
ANIMAL = A[A.index("--animal") + 1]
NAME, MESH, MAX_INFLUENCE, HEAD_Z = "PC_" + ANIMAL.capitalize(), "Fluff Busters_Tex_LightOff_" + ANIMAL, 4, .68


def walk(c):
    """구멍 둘레의 점을 이웃 면과 반대로 돌며 늘어놓는다 (새 면이 같은 쪽을 보도록)."""
    nxt = {}
    for e in c:
        l = e.link_loops[0]
        nxt[l.link_loop_next.vert] = l.vert
    v = [next(iter(nxt))]
    while nxt.get(v[-1]) not in (v[0], None) and len(v) <= len(c):
        v.append(nxt[v[-1]])
    return v if len(v) == len(c) else None


def min_area(P):
    """둘레 점 P 를 잇는, 전체 넓이가 가장 작은 삼각형들."""
    n = len(P)
    W, K = np.zeros((n, n)), np.zeros((n, n), int)
    for d in range(2, n):
        for i in range(n - d):
            j = i + d
            a = [W[i, k] + W[k, j] + (P[k] - P[i]).cross(P[j] - P[i]).length / 2 for k in range(i + 1, j)]
            m = int(np.argmin(a))
            W[i, j], K[i, j] = a[m], i + 1 + m
    out, st = [], [(0, n - 1)]
    while st:
        i, j = st.pop()
        if j - i < 2:
            continue
        k = K[i, j]
        out.append((i, k, j))
        st += [(i, k), (k, j)]
    return out, W[0, n - 1]


def twisted(p):
    """나비넥타이처럼 꼬인 사각형인지: 네 모서리의 방향이 둘씩 반대."""
    n = [(p[i] - p[i - 1]).cross(p[(i + 1) % 4] - p[i]) for i in range(4)]
    return sum(k.dot(max(n, key=lambda q: q.length)) < 0 for k in n) == 2


def fill(o):
    bm = bmesh.new(); bm.from_mesh(o.data)
    uv, mark = bm.loops.layers.uv.active, bm.faces.layers.int.new("fix_tmp")
    loose = [f for f in bm.faces if all(e.is_boundary for e in f.edges)]
    bow = [f for f in bm.faces if len(f.verts) == 4 and twisted([v.co for v in f.verts])]
    # 지운 자리가 옆 구멍과 점 하나로만 이어지면 둘레가 꼬여 메울 수 없으므로 그런 면은 남긴다
    bow = [f for f in bow if all(any(e.is_boundary for e in v.link_edges) == any(e.is_boundary for e in v.link_edges if e in f.edges)
                                 for v in f.verts)]
    for f in bow: print("twisted", [round(x, 3) for x in f.calc_center_median()])
    loose += bow
    bmesh.ops.delete(bm, geom=loose, context="FACES")
    made = 0
    for c in F.loops_of(bm):
        vs = walk(c) if F.is_simple(c) else None
        if not vs:
            print("SKIP loop", len(c)); continue
        near = {}
        for e in c:
            for v in e.verts:
                near.setdefault(v, []).append(e.link_faces[0])
        tris, area = min_area([v.co for v in vs])
        for t in tris:
            tv = [vs[i] for i in t]
            if bm.faces.get(tv):
                continue
            f = bm.faces.new(tv); f.normal_update()
            # 둘레와 맞닿은 옆면 하나를 골라 그 UV 를 이어 간다
            refs = [g for e in f.edges for g in e.link_faces if g is not f and not g[mark]] or near[tv[0]]
            ref = max(refs, key=lambda g: g.calc_area())
            for l in f.loops:
                same = next((k for k in ref.loops if k.vert == l.vert), None)
                l[uv].uv = same[uv].uv if same else F.affine_uv(ref, uv, l.vert.co)
            for e in f.edges:
                e.smooth = False
            f.smooth, f.material_index, f[mark] = True, ref.material_index, 1
            made += 1
        print("FILL", len(c), "edges", round(area * 1e6, 1), "mm2")
    print("loose", len(loose), "new faces", made, "open edges left", sum(e.is_boundary for e in bm.edges))
    me = o.data
    bm.to_mesh(me); bm.free(); me.update()
    nm = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get("vector", nm); nm = nm.reshape(-1, 3).copy()
    new = np.zeros(len(me.polygons), np.int32); me.attributes["fix_tmp"].data.foreach_get("value", new)
    acc = {}
    for p in me.polygons:
        if not new[p.index]:
            for l in p.loop_indices:
                acc.setdefault(me.loops[l].vertex_index, []).append(nm[l])
    for p in me.polygons:
        if new[p.index]:
            for l in p.loop_indices:
                v = np.sum(acc.get(me.loops[l].vertex_index, [np.array(p.normal)]), 0)
                v = v / max(np.linalg.norm(v), 1e-9)
                # 접힌 자리에서는 이웃 평균이 안쪽을 향해 검게 보이므로 면 자체의 방향을 쓴다
                nm[l] = v if v @ np.array(p.normal) > .5 else np.array(p.normal)
    me.attributes.remove(me.attributes["fix_tmp"])
    me.normals_split_custom_set(nm.tolist())


def two_sided(o):
    """밖에서 뒷면이 보이는 면(접힌 실밥 등)은 엔진에서 구멍처럼 보이므로, 뒤집은 면을 0.1mm 띄워 하나 더 겹친다."""
    me = o.data
    tree = BVHTree.FromPolygons([v.co for v in me.vertices], [p.vertices[:] for p in me.polygons])
    g = np.pi * (3 - 5 ** .5)
    dirs = [Vector((np.cos(g * i) * (1 - z * z) ** .5, np.sin(g * i) * (1 - z * z) ** .5, z))
            for i in range(200) for z in [1 - (2 * i + 1) / 200]]
    seen = [p.index for p in me.polygons
            if sum(d.dot(p.normal) < -.2 and tree.ray_cast(p.center + d * 2e-4, d)[0] is None for d in dirs) >= 3]
    nm = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get("vector", nm); nm = nm.reshape(-1, 3).tolist()
    bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
    uv, twin = bm.loops.layers.uv.active, bm.verts.layers.int.new("twin")
    for f in [bm.faces[i] for i in seen]:
        ls = list(f.loops)[::-1]
        vs = []
        for l in ls:
            v = bm.verts.new(l.vert.co - f.normal * 1e-4); v[twin] = l.vert.index + 1; vs.append(v)
        k = bm.faces.new(vs); k.smooth, k.material_index = True, f.material_index
        for a, b in zip(k.loops, ls):
            a[uv].uv = b[uv].uv
        k.normal_update()
        nm += [k.normal[:]] * len(vs)
    bm.to_mesh(me); bm.free(); me.update()
    me.normals_split_custom_set(nm)
    print("two-sided faces", len(seen))


def arm_height(o):
    """옆으로 뻗은 손의 가운데 높이. 귀가 더 넓은 동물이 있어 머리 아래에서만 잰다."""
    p = np.array([v.co for v in o.data.vertices]); p = p[p[:, 2] < .62]
    z = p[abs(p[:, 0]) > abs(p[:, 0]).max() * .88][:, 2]
    return (z.min() + z.max()) / 2


def transfer(src, dst):
    me, G = src.data, [g.name for g in src.vertex_groups]
    me.calc_loop_triangles()
    tri = [tuple(t.vertices) for t in me.loop_triangles]
    P = [v.co.copy() for v in me.vertices]
    tree = BVHTree.FromPolygons(P, tri)
    W = np.zeros((len(P), len(G)))
    for v in me.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight
    D = np.zeros((len(dst.data.vertices), len(G)))
    from mathutils.interpolate import poly_3d_calc
    for v in dst.data.vertices:
        hits = [h for h in tree.find_nearest_range(v.co, .035) if h[1].dot(v.normal) > .3]
        p, _, i, _ = min(hits, key=lambda h: h[3]) if hits else tree.find_nearest(v.co)
        D[v.index] = sum(w * W[k] for w, k in zip(poly_3d_calc([P[k] for k in tri[i]], p), tri[i]))
    # 옮긴 경계가 계단지지 않게 이웃끼리 두 번 고르게 한다
    E = np.array([e.vertices[:] for e in dst.data.edges])
    for _ in range(2):
        S, n = np.zeros_like(D), np.zeros(len(D))
        for a, b in ((0, 1), (1, 0)):
            np.add.at(S, E[:, a], D[E[:, b]]); np.add.at(n, E[:, a], 1)
        D = .5 * D + .5 * S / np.maximum(n, 1)[:, None]
    twin = np.zeros(len(D), np.int32); dst.data.attributes["twin"].data.foreach_get("value", twin)
    D[twin > 0] = D[twin[twin > 0] - 1]
    dst.data.attributes.remove(dst.data.attributes["twin"])
    head = np.array([v.co.z for v in dst.data.vertices]) > HEAD_Z
    D[head] = 0; D[head, G.index("Head")] = 1
    low = np.argsort(D, 1)[:, :-MAX_INFLUENCE]
    np.put_along_axis(D, low, 0, 1)
    D /= D.sum(1, keepdims=True)
    for j, g in enumerate(G):
        vg = dst.vertex_groups.new(name=g)
        for i in np.nonzero(D[:, j] > 1e-4)[0]:
            vg.add([int(i)], float(D[i, j]), "REPLACE")


save = opt("--save")
assert save and not os.path.exists(save), "이미 있는 파일에는 저장하지 않음"
with bpy.data.libraries.load(opt("--src")) as (a, b):
    b.objects = [MESH]
doll = b.objects[0]
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
fox = next(o for o in bpy.data.objects if o.type == "MESH" and o is not doll)
col = bpy.data.collections.new("Rigged_" + ANIMAL); bpy.context.scene.collection.children.link(col)
col.objects.link(doll)
doll.data.transform(doll.matrix_world); doll.matrix_world.identity()
k = arm_height(fox) / arm_height(doll)
doll.data.transform(Matrix.Scale(k, 4)); print("scale", round(k, 3))
n0 = len(doll.data.polygons)
fill(doll)
two_sided(doll)
print("faces", n0, "->", len(doll.data.polygons), "tris", sum(len(p.vertices) - 2 for p in doll.data.polygons))
transfer(fox, doll)
doll.parent = arm
doll.modifiers.new("Armature", "ARMATURE").object = arm
bpy.data.objects.remove(fox)
for c in list(arm.users_collection):
    c.objects.unlink(arm)
col.objects.link(arm)
for c in list(bpy.data.collections):
    if c != col: bpy.data.collections.remove(c)
bpy.ops.outliner.orphans_purge(do_recursive=True)
bpy.ops.wm.save_as_mainfile(filepath=save, copy=True)
print("SAVED", save)

out = opt("--export")
if out:
    os.makedirs(out, exist_ok=True)
    for nd in doll.data.materials[0].node_tree.nodes:
        if nd.type == "TEX_IMAGE" and nd.image:
            nrm = any(l.to_node.type == "NORMAL_MAP" for s in nd.outputs for l in s.links)
            im = nd.image; im.filepath_raw = os.path.join(out, f"T_{NAME}_N.png" if nrm else f"T_{NAME}_BC.png")
            im.file_format = "PNG"; im.save(); print("TEX", im.filepath_raw, im.size[:])
    arm.name, doll.name = NAME, "SK_" + NAME
    arm.animation_data_clear()
    for b in arm.pose.bones: b.matrix_basis.identity()
    bpy.ops.object.select_all(action="DESELECT"); arm.select_set(True); doll.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, f"SK_{NAME}.fbx"), use_selection=True, object_types={"ARMATURE", "MESH"},
                             apply_scale_options="FBX_SCALE_ALL", add_leaf_bones=False, bake_anim=False, mesh_smooth_type="OFF", path_mode="STRIP")
    print("FBX done")
