"""유니티용 FBX와 텍스처 내보내기. blender -b fox_modular_X.blend -P export.py -- <이름> <출력 폴더>"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *
NAME, OUT = sys.argv[sys.argv.index('--') + 1:]; os.makedirs(OUT, exist_ok=True)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); ms = [o for o in bpy.data.objects if o.type == 'MESH']
for o in ms:
    # 유니티는 먼저 나온 면의 머티리얼을 첫 칸으로 삼으므로 머티리얼 순서대로 면을 늘어놓는다
    bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.sort(key=lambda f: f.material_index); bm.to_mesh(o.data); bm.free()
    if o.name == 'Body': o.material_slots[0].material.name = 'M_Body'
    for s in o.material_slots:
        for n in s.material.node_tree.nodes:
            if n.type != 'TEX_IMAGE' or not n.image: continue
            to = [l.to_node for q in n.outputs for l in q.links]
            nrm = any(t.type == 'NORMAL_MAP' for t in to); col = any(t.type in ('BSDF_PRINCIPLED', 'MIX') and t.name != 'cull' for t in to)
            if not (nrm or col): continue
            im = n.image.copy(); im.filepath_raw = f'{OUT}/T_{s.material.name[2:]}_{"N" if nrm else "BC"}.png'; im.file_format = 'PNG'; im.save(); print('TEX', im.filepath_raw)
arm.name = NAME; arm.animation_data_clear()
for b in arm.pose.bones: b.matrix_basis.identity()
bpy.ops.object.select_all(action='DESELECT')
for o in [arm] + ms: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=f'{OUT}/SK_{NAME}.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', add_leaf_bones=False, bake_anim=False, mesh_smooth_type='OFF', path_mode='STRIP')
