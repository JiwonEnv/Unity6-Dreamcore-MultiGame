"""귀 확인용 렌더. blender -b --factory-startup -P look_ears.py -- <동물> <out 폴더 이름> <그림 경로>"""
import sys, os; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Modular_Fox_Test'))
from common import *
import common
n, d, p = sys.argv[sys.argv.index('--') + 1:]
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
bpy.ops.import_scene.gltf(filepath=sorted(glob.glob(os.path.dirname(os.path.abspath(__file__)) + f'/out/{d}/tripo-out/*/model.glb'))[-1])
o = next(o for o in bpy.data.objects if o.type == 'MESH'); o.data.transform(Matrix.Rotation(-math.pi / 2, 4, 'Z') @ o.matrix_world); o.parent = None; o.matrix_world.identity()
P = pts(o); lo, hi = P.min(0), P.max(0); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
print('EAR', n, 'tris', sum(len(q.vertices) - 2 for q in o.data.polygons), 'size', (hi - lo).round(3), 'open edges', sum(e.is_boundary for e in bm.edges)); cull(o)
cam = stage(1000, 800, 1.35, (lo + hi) / 2, samples=16)
for i, (y, u) in enumerate(((0, 0), (180, 0), (35, 15), (145, 15))): aim(cam, (lo + hi) / 2, y, u); shot(f'{p}_{i}.png')
