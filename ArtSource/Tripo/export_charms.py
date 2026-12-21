"""Tripo GLB를 유니티에 넣을 FBX와 텍스처로 정리.
blender -b --factory-startup -P export_charms.py -- <출력폴더> <종류:이름=크기m,...> ...
종류: pin(옷에 납작하게 붙임, 원점은 뒷면 가운데) / hang(매달림, 원점은 꼭대기) / hangv(기울어진 것을 세워서 매닮) / back(가방, 등에 조금 파묻음) / flat(망토처럼 얇게) / sled(썰매를 세워서) / wings(날개, 좌우로 나눔) / key(태엽, 축이 등에 꽂힘) / ring / clasp / cord(연결 부품)
앞면은 유니티 +Z. 텍스처는 1024로 줄이고, 금속·거칠기는 URP용(R 금속, A 매끈함)으로 바꿈."""
import bpy, sys, os, glob, json, struct
import numpy as np
from mathutils import Matrix

here = os.path.dirname(os.path.abspath(__file__))
args = sys.argv[sys.argv.index('--') + 1:]
out = args[0]
SIZE = 1024

def image(name, data, tag, colorspace):
    path = os.path.join(bpy.app.tempdir, f'{name}_{tag}.bin')
    open(path, 'wb').write(data)
    img = bpy.data.images.load(path)
    img.colorspace_settings.name = colorspace
    img.scale(SIZE, SIZE)
    px = np.empty(SIZE * SIZE * 4, 'f4')
    img.pixels.foreach_get(px)
    return px.reshape(-1, 4)

def save(px, path, colorspace):
    img = bpy.data.images.new('out', SIZE, SIZE, alpha=True)
    img.colorspace_settings.name = colorspace
    img.alpha_mode = 'CHANNEL_PACKED'
    img.pixels.foreach_set(px.astype('f4').ravel())
    img.file_format = 'PNG'
    img.filepath_raw = path
    img.save()

def textures(glb, folder, name):
    b = open(glb, 'rb').read()
    n = struct.unpack('<I', b[12:16])[0]
    j = json.loads(b[20:20 + n])
    body = b[20 + n + 8:]
    def raw(slot):
        view = j['bufferViews'][j['images'][j['textures'][slot['index']]['source']]['bufferView']]
        o = view.get('byteOffset', 0)
        return body[o:o + view['byteLength']]
    m = j['materials'][0]
    pbr = m['pbrMetallicRoughness']
    save(image(name, raw(pbr['baseColorTexture']), 'c', 'sRGB'), f'{folder}/T_{name}_BC.png', 'sRGB')
    save(image(name, raw(m['normalTexture']), 'n', 'Non-Color'), f'{folder}/T_{name}_N.png', 'Non-Color')
    mr = image(name, raw(pbr['metallicRoughnessTexture']), 'm', 'Non-Color')
    ms = np.zeros_like(mr)
    ms[:, 0] = ms[:, 1] = ms[:, 2] = mr[:, 2] * .45  # 반사할 환경이 적은 씬에서 금속이 검게 보이지 않게
    ms[:, 3] = 1 - mr[:, 1]
    save(ms, f'{folder}/T_{name}_MS.png', 'Non-Color')

def principal(v):
    """긴 축이 X, 그다음이 Z가 되게 돌린 점들."""
    c = v - v.mean(0)
    axes = np.linalg.svd(c, full_matrices=False)[2]
    r = np.array([axes[0], -axes[2], axes[1]])
    if np.linalg.det(r) < 0:
        r[1] *= -1
    return c @ r.T

for group in args[1:]:
    kind, items = group.split(':', 1)
    for item in items.split(','):
        tripo, size = item.split('=')
        size, yaw = (size.split('@') + ['0'])[:2]  # 앞면이 옆에 있는 모델은 @각도로 돌림
        glbs = sorted(glob.glob(f'{here}/*/tripo-out/{tripo}-*/model.glb'), key=os.path.getmtime)
        name = 'Charm_' + ''.join(p.rstrip('0123456789').capitalize() for p in tripo.split('-'))
        folder = f'{out}/{name}'
        os.makedirs(folder, exist_ok=True)
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=glbs[-1])
        o = [x for x in bpy.data.objects if x.type == 'MESH'][0]
        o.data.transform(Matrix.Rotation(np.radians(-90 + float(yaw)), 4, 'Z') @ o.matrix_world)
        for x in list(bpy.data.objects):
            if x is not o:
                bpy.data.objects.remove(x)
        o.parent = None
        o.matrix_world = Matrix()
        v = np.empty(len(o.data.vertices) * 3, 'f4')
        o.data.vertices.foreach_get('co', v)
        v = v.reshape(-1, 3)
        if kind in ('clasp', 'cord'):
            v = principal(v)
        if kind == 'cord':  # 매듭이 아래로
            v = np.stack([v[:, 2], v[:, 1], -v[:, 0]], 1)
            mid = (v[:, 2].max() + v[:, 2].min()) / 2
            if (v[:, 2] > mid).mean() > .5:
                v *= [-1, 1, -1]
        if kind == 'hangv':  # 앞에서 본 긴 축을 세움
            c = v[:, [0, 2]] - v[:, [0, 2]].mean(0)
            d = np.linalg.svd(c, full_matrices=False)[2][0]
            d *= np.sign(d[1])
            v = np.stack([c @ [d[1], -d[0]], v[:, 1], c @ d], 1)
        if kind == 'pin':  # 너무 두꺼운 것은 옷에 붙도록 눌러 줌
            v[:, 1] *= min(1, .42 * np.ptp(v, axis=0).max() / np.ptp(v[:, 1]))
        if kind == 'sled':  # 앞코를 위로 세우고 바닥이 등에 닿게
            v = np.stack([-v[:, 1], -v[:, 2], v[:, 0]], 1)
            kind = 'back'
        if kind in ('back', 'flat'):  # 등에서 너무 튀어나오지 않게
            v[:, 1] *= min(1, (.55 if kind == 'back' else .3) * np.ptp(v, axis=0).max() / np.ptp(v[:, 1]))
        if kind == 'key':  # 태엽: 축이 등에 꽂히고 고리는 세로로
            v = np.stack([v[:, 1], -v[:, 2], -v[:, 0]], 1)
        v *= float(size) / np.ptp(v, axis=0).max()
        lo, hi = v.min(0), v.max(0)
        c = (lo + hi) / 2
        if kind in ('hang', 'hangv'):
            top = v[v[:, 2] > hi[2] - .04 * (hi[2] - lo[2])]
            c = np.array([top[:, 0].mean(), top[:, 1].mean(), hi[2]])
        elif kind in ('ring', 'cord'):
            c[2] = hi[2]
        elif kind == 'key':
            c[1] = hi[1] - .38 * (hi[1] - lo[1])
        elif kind in ('back', 'flat'):  # 등이 둥글어서 조금 파묻음
            c[1] = hi[1] - .02
        else:
            c[1] = hi[1]
        v = v - c
        o.data.vertices.foreach_set('co', v.astype('f4').ravel())
        o.data.update()
        o.name = o.data.name = 'SM_' + name
        textures(glbs[-1], folder, name)
        o.data.materials.clear()
        o.data.materials.append(bpy.data.materials.new('M_' + name))
        bpy.ops.object.select_all(action='DESELECT')
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        if kind == 'wings':  # 양쪽을 따로 움직이게 나누고, 안쪽 뿌리를 회전 중심으로
            import bmesh
            for side in (-1, 1):
                w = o.copy()
                w.data = o.data.copy()
                w.name = w.data.name = f'SM_{name}_{"L" if side < 0 else "R"}'
                bpy.context.collection.objects.link(w)
                bm = bmesh.new()
                bm.from_mesh(w.data)
                bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, 0),
                                       plane_no=(side, 0, 0), clear_inner=True)
                bm.to_mesh(w.data)
                bm.free()
                p = np.array([q.co for q in w.data.vertices])
                near = p[np.abs(p[:, 0]) < np.abs(p[:, 0]).min() + .12 * np.ptp(p[:, 0])]
                gap = np.abs(p[:, 0]).min()
                root = np.array([side * gap, near[:, 1].mean(), near[:, 2].mean()])
                w.data.transform(Matrix.Translation(-root))
                # 이어진 날개는 가운데 선에서, 떨어진 날개는 등뼈 바로 옆에서 움직임
                w.location = (side * .035 if gap > .005 else 0, 0, root[2])
                w.select_set(True)
            o.select_set(False)
        bpy.ops.export_scene.fbx(filepath=f'{folder}/SM_{name}.fbx', use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, mesh_smooth_type='OFF', use_tspace=False)
        print('OK', kind, name, len(o.data.polygons), np.ptp(v, axis=0).round(4).tolist())
