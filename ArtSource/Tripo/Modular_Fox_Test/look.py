"""입힌 결과를 자세 몇 개로 렌더. blender -b fox_modular_X.blend -P look.py -- <출력 png 앞이름> [색 R,G,B]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *
A = sys.argv[sys.argv.index('--') + 1:]; C = [float(v) for v in (A[1] if len(A) > 1 else '.72,.16,.05').split(',')]
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
for m in bpy.data.materials:
    if m.node_tree and 'Tint' in m.node_tree.nodes: m.node_tree.nodes['Tint'].inputs[7].default_value = (*C, 1)
for o in bpy.data.objects:
    if o.type == 'MESH': cull(o)
if arm.animation_data: arm.animation_data.action = None; [setattr(t, 'mute', True) for t in arm.animation_data.nla_tracks]
for b in arm.pose.bones: b.matrix_basis.identity()
cam = stage(700, 900, 1.12, (0, 0, .5), 0, 0, 32)
for y in (0, 35, 90, 180): aim(cam, (0, 0, .5), y, 0 if y != 35 else 8); shot(f'{A[0]}_{y:03d}.png')
