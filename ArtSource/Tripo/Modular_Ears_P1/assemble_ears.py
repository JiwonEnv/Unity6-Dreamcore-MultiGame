"""공통 몸·옷·단추 하나와 동물 귀 다섯 쌍. 귀는 머리뼈에 붙이는 단단한 부품이라 뼈대 없이 따로 내보낸다.
blender -b <fox_modular_mix.blend> -P assemble_ears.py -- <유니티용 출력 폴더>"""
import sys, os, json; H = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(H, '..', 'Modular_Fox_Test'))
from common import *
OUT = sys.argv[sys.argv.index('--') + 1]; S = .504 / 453; POS = json.load(open(H + '/placement.json'))
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); bpy.data.objects.remove(bpy.data.objects['Ears_Fox'])
hp = pts(bpy.data.objects['Outfit']); hp = hp[hp[:, 2] > .62][:, 1]; hy = (hp.min() + hp.max()) / 2; made = []; RAW = H + '/raw'; os.makedirs(RAW, exist_ok=True)
for n, p in POS.items():
    bpy.ops.object.select_all(action='DESELECT'); old = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=sorted(glob.glob(f'{H}/out/{n}_*/tripo-out/*/model.glb'))[-1])
    new = [o for o in bpy.data.objects if o not in old]; o = next(o for o in new if o.type == 'MESH')
    o.data.transform(Matrix.Rotation(-math.pi / 2, 4, 'Z') @ o.matrix_world); o.parent = None; o.matrix_world.identity()
    for q in new:
        if q != o: bpy.data.objects.remove(q)
    two = split(o, lambda c: c.x > 0)
    for e, sx in zip(two, (1, -1)):
        P = pts(e); lo, hi = P.min(0), P.max(0); k = p['height'] * S / (hi[2] - lo[2])
        e.data.transform(Matrix.Translation((sx * p['dx'] * S, hy + .012, (979 - p['cy']) * S)) @ Matrix.Rotation(math.radians(-sx * p['angle']), 4, 'Y') @ Matrix.Scale(k, 4) @ Matrix.Translation(-Vector((lo + hi) / 2)))
    bpy.ops.object.select_all(action='DESELECT')
    for e in two: e.select_set(True)
    bpy.context.view_layer.objects.active = two[0]; bpy.ops.object.join(); e = two[0]; T = n.capitalize(); e.name = e.data.name = 'Ears_' + T
    e.material_slots[0].material.name = 'M_Ears_' + T; made.append(e)
    log[n + '_tris'] = sum(len(q.vertices) - 2 for q in e.data.polygons)
body = [o for o in bpy.data.objects if o.type == 'MESH' and o not in made]
for o in body:  # 여우 테스트에서 면 단위로 나눴던 머티리얼을 하나로 되돌린다 (색 자리는 tint_mask.py가 픽셀 단위로 정한다)
    names = [m.name for m in o.data.materials]
    if f'M_{o.name}_Tint' not in names: continue
    d = names.index(f'M_{o.name}_Detail'); t = names.index(f'M_{o.name}_Tint')
    for q in o.data.polygons:
        if q.material_index == t: q.material_index = d
    keep = [m for i, m in enumerate(o.data.materials) if i != t]; idx = [keep.index(o.data.materials[q.material_index]) for q in o.data.polygons]
    o.data.materials.clear(); [o.data.materials.append(m) for m in keep]; o.data.polygons.foreach_set('material_index', idx); keep[0].name = f'M_{o.name}'
log['base_tris'] = {o.name: sum(len(q.vertices) - 2 for q in o.data.polygons) for o in body}; print('LOG', json.dumps(log))
json.dump(log, open(H + '/info.json', 'w'), indent=1)


def export(name, objs):
    d = f'{OUT}/{name}'; os.makedirs(d, exist_ok=True)
    for o in objs:
        if o.type != 'MESH': continue
        bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.sort(key=lambda f: f.material_index); bm.to_mesh(o.data); bm.free()
        if o.name == 'Body': o.material_slots[0].material.name = 'M_Body'
        me = o.data; me.calc_loop_triangles(); uv = np.array([l.uv for l in me.uv_layers.active.data])
        np.savez(f'{RAW}/{o.name}.npz', uv=np.array([uv[list(t.loops)] for t in me.loop_triangles]), n=np.array([t.normal for t in me.loop_triangles]),
                 c=np.array([t.center for t in me.loop_triangles]), m=np.array([t.material_index for t in me.loop_triangles]))
        for s in o.material_slots:
            for t in s.material.node_tree.nodes:
                if t.type != 'TEX_IMAGE' or not t.image: continue
                to = [l.to_node for q in t.outputs for l in q.links]
                nrm = any(q.type == 'NORMAL_MAP' for q in to); col = any(q.type in ('BSDF_PRINCIPLED', 'MIX') and q.name != 'cull' for q in to)
                if not (nrm or col): continue
                im = t.image.copy(); im.filepath_raw = f'{d if nrm or o.name == "Body" else RAW}/T_{s.material.name[2:]}_{"N" if nrm else "BC"}.png'; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f'{d}/SK_{name}.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', add_leaf_bones=False, bake_anim=False, mesh_smooth_type='OFF', path_mode='STRIP')


arm.name = 'PC_PartsBase'; arm.animation_data_clear()
for b in arm.pose.bones: b.matrix_basis.identity()
export('PC_PartsBase', [arm] + body)
for e in made: export('PC_' + e.name, [e])
bpy.context.preferences.filepaths.save_version = 0; bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=H + '/doll_parts_all.blend', copy=True)
