# Blender 5.1 블록아웃: 꿈 의뢰 공방 · B안 떠 있는 섬 (단위 m, Z 위, 앞 = -Y)
import bpy, bmesh, math, sys, os

OUT = sys.argv[sys.argv.index("--") + 1]
bpy.ops.wm.read_factory_settings(use_empty=True)
scn = bpy.context.scene

def mat(name, rgb):
    m = bpy.data.materials.new(name); m.diffuse_color = (*rgb, 1); return m
M = {k: mat(k, v) for k, v in {
    "rock": (0.42, 0.36, 0.40), "grass": (0.55, 0.62, 0.45), "stone": (0.72, 0.62, 0.50),
    "plaster": (0.85, 0.62, 0.64), "roof": (0.42, 0.26, 0.38), "wood": (0.50, 0.33, 0.22),
    "brass": (0.80, 0.62, 0.25), "glass": (0.95, 0.80, 0.45), "fog": (0.90, 0.85, 0.93),
    "fig_owner": (0.55, 0.45, 0.75), "fig_doll": (0.95, 0.55, 0.60), "carriage": (0.70, 0.55, 0.75)}.items()}

cols = {}
def col(name):
    if name not in cols:
        c = bpy.data.collections.new(name); scn.collection.children.link(c); cols[name] = c
    return cols[name]

def put(obj, name, m, c):
    obj.name = name; obj.data.materials.append(M[m])
    for uc in obj.users_collection: uc.objects.unlink(obj)
    col(c).objects.link(obj); return obj

def box(name, x0, y0, z0, x1, y1, z1, m, c):
    bpy.ops.mesh.primitive_cube_add(size=1, location=((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2))
    o = bpy.context.object; o.scale = (x1 - x0, y1 - y0, z1 - z0)
    bpy.ops.object.transform_apply(scale=True); return put(o, name, m, c)

def cyl(name, x, y, z0, z1, r, m, c, r2=None, v=24):
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=v, radius=r, depth=z1 - z0, location=(x, y, (z0 + z1) / 2))
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=v, radius1=r, radius2=r2, depth=z1 - z0, location=(x, y, (z0 + z1) / 2))
    return put(bpy.context.object, name, m, c)

def gable(name, x0, y0, x1, y1, z0, z1, m, c, along="x", over=0.4):
    # 박공 지붕: 용마루가 along 방향
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    x0 -= over; x1 += over; y0 -= over; y1 += over
    if along == "x":
        ym = (y0 + y1) / 2
        vs = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0), (x0, ym, z1), (x1, ym, z1)]
        fs = [(0, 1, 5, 4), (2, 3, 4, 5), (0, 4, 3), (1, 2, 5), (0, 3, 2, 1)]
    else:
        xm = (x0 + x1) / 2
        vs = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0), (xm, y0, z1), (xm, y1, z1)]
        fs = [(0, 4, 5, 3), (1, 2, 5, 4), (0, 1, 4), (2, 3, 5), (0, 3, 2, 1)]
    bv = [bm.verts.new(p) for p in vs]
    for f in fs: bm.faces.new([bv[i] for i in f])
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); scn.collection.objects.link(o); return put(o, name, m, c)

def figure(name, x, y, z, h, m):
    r = h * 0.14
    cyl(name + "_body", x, y, z, z + h - 2 * r, r, m, "Scale_Figures", v=12)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, location=(x, y, z + h - r), segments=12, ring_count=8)
    put(bpy.context.object, name + "_head", m, "Scale_Figures")

# ---------- 섬 (윗면 z = 0) ----------
bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=1, depth=1.0, location=(0, 0.5, -0.5))
o = bpy.context.object; o.scale = (12, 10, 1); bpy.ops.object.transform_apply(scale=True)
put(o, "Island_Top_24x20", "grass", "Island")
bpy.ops.mesh.primitive_cone_add(vertices=40, radius1=1, radius2=0.08, depth=17, location=(0.5, 0.8, -1 - 8.5))
o = bpy.context.object; o.rotation_euler = (math.pi, 0, 0); o.scale = (11.5, 9.5, 1)
bpy.ops.object.transform_apply(scale=True, rotation=True); put(o, "Island_Underside_depth18", "rock", "Island")
for i, (x, y, z, r) in enumerate([(-16, 6, -3, 1.2), (15, -6, -5, 1.6), (17, 8, 1, 0.8), (-14, -9, -7, 1.0)]):
    bpy.ops.mesh.primitive_ico_sphere_add(radius=r, location=(x, y, z), subdivisions=1)
    put(bpy.context.object, f"FloatRock_{i}", "rock", "Island")

# ---------- 건물 (본채 x -7..1, y -3..4 = 8 x 7) ----------
B = "Building"
box("Plinth_h0.5", -7.2, -3.2, 0, 1.2, 4.2, 0.5, "stone", B)
box("F1_Stone_h4.0", -7, -3, 0.5, 1, 4, 4.5, "stone", B)          # 1층 층고 4.0
box("F2_Timber_h3.5", -7.5, -3.5, 4.5, 1.5, 4.5, 8.0, "plaster", B)  # 2층 사방 0.5 내밈, 층고 3.5
gable("Roof_ridge12.5", -7.5, -3.5, 1.5, 4.5, 8.0, 12.5, "roof", B, along="y", over=0.4)
box("Chimney", -6.2, 2.4, 10, -5.2, 3.4, 13.5, "stone", B)
# 탑 (실패 모양, 앞 오른쪽 모서리)
cyl("Tower_Spool_d4.5_h12", 1.0, -3.0, 0.5, 12.0, 2.25, "plaster", B)
cyl("Tower_SpoolRim_low", 1.0, -3.0, 8.0, 8.6, 2.6, "wood", B)
cyl("Tower_SpoolRim_top", 1.0, -3.0, 11.6, 12.2, 2.6, "wood", B)
cyl("Tower_Roof_to15", 1.0, -3.0, 12.2, 15.0, 2.8, "roof", B, r2=0.15)
bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.12, depth=4.0, location=(1.62, -3.0, 16.9))
o = bpy.context.object; o.rotation_euler = (0, math.radians(18), 0); put(o, "Needle_Spire_bent_to19", "brass", B)
cyl("Tower_ButtonWindow_d1.4", 1.0, -5.28, 9.6, 9.7, 0.7, "glass", B)
bpy.data.objects["Tower_ButtonWindow_d1.4"].rotation_euler = (math.pi / 2, 0, 0)
# 뒤 작업장 (단층, 무너진 모서리)
box("Annex_Workshop_4x4_h3.5", -3, 4, 0.5, 1, 8, 4.0, "wood", B)
gable("Annex_Roof", -3, 4, 1, 8, 4.0, 5.8, "roof", B, along="y", over=0.3)
box("Annex_CollapsedCorner_marker", 0, 7, 0.5, 1.6, 8.6, 1.4, "rock", B)
# 개구부 (표시용)
box("FrontDoor_1.5x2.5", -3.75, -3.12, 0.5, -2.25, -3.0, 3.0, "wood", B)
box("FrontSteps", -4.0, -4.2, 0, -2.0, -3.2, 0.5, "stone", B)
box("TradeWindow_2.0x1.5_sill0.9", -7.12, -0.5, 1.4, -7.0, 1.5, 2.9, "glass", B)   # 바닥(0.5)+0.9
box("TradeWindow_Shelf_d0.5", -7.6, -0.5, 1.35, -7.0, 1.5, 1.45, "wood", B)
box("ShopSign_Arm", -7.0, -3.8, 3.4, -5.8, -3.7, 3.5, "brass", B)

# ---------- 선착장 · 꿈 마차 ----------
D = "Dock_Carriage"
box("Dock_Deck_2x8", -18.5, -0.5, -0.2, -10.5, 1.5, 0, "wood", D)
for x in (-18.3, -15.5, -12.7):
    for y in (-0.4, 1.4):
        box(f"Dock_Post_{x}_{y}", x - 0.08, y - 0.08, 0, x + 0.08, y + 0.08, 1.0, "wood", D)
box("Dock_Path_island", -10.5, -0.2, -0.05, -7.6, 1.2, 0.02, "stone", D)
# 꿈 마차 (선착장 끝 옆, 떠 있음): 폭 2.2 · 길이 4.5 · 높이 3.2
cz = 0.4
box("Carriage_Body_2.2x4.5", -21.0, -1.6, cz, -18.8, 2.9, cz + 1.6, "carriage", D)
gable("Carriage_Canopy_to3.2", -21.0, -1.6, -18.8, 2.9, cz + 1.6, cz + 3.2, "carriage", D, along="y", over=0.1)
for y in (-1.0, 2.3):
    for x in (-21.1, -18.7):
        bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=0.7, depth=0.12, location=(x, y, cz))
        o = bpy.context.object; o.rotation_euler = (0, math.pi / 2, 0); put(o, f"Carriage_Wheel_{x}_{y}", "wood", D)
for i, x in enumerate((-20.5, -19.3)):
    box(f"Moth_{i}_body", x - 0.2, -5.6, cz + 0.6, x + 0.2, -4.4, cz + 1.0, "fog", D)
    box(f"Moth_{i}_wings_span3", x - 1.5, -5.3, cz + 0.95, x + 1.5, -4.7, cz + 1.0, "fog", D)

# ---------- 크기 기준 ----------
figure("Owner_1.6m", -2.0, -6.0, 0, 1.6, "fig_owner")
for i in range(4):
    figure(f"Doll_1.1m_{i}", -5.5 + i * 0.9, -6.5, 0, 1.1, "fig_doll")
figure("Merchant_2.4m", -8.6, 0.5, 0, 2.4, "carriage")

# ---------- 안개 바다 · 마차 경로 ----------
bpy.ops.mesh.primitive_plane_add(size=400, location=(0, 0, -40)); put(bpy.context.object, "FogSea_top_-40", "fog", "Environment")
bpy.ops.curve.primitive_bezier_circle_add(radius=60, location=(0, 0, 10))
o = bpy.context.object; o.name = "CarriageFlightPath_r60_h10"
for uc in o.users_collection: uc.objects.unlink(o)
col("Environment").objects.link(o)

# ---------- 저장 · 내보내기 ----------
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "Workshop_Island_Blockout.blend"))
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "Workshop_Island_Blockout.fbx"), apply_unit_scale=True,
                         axis_forward='-Z', axis_up='Y', object_types={'MESH'})

# ---------- 렌더 ----------
scn.render.engine = 'BLENDER_WORKBENCH'
sh = scn.display.shading
sh.light = 'STUDIO'; sh.color_type = 'MATERIAL'; sh.show_shadows = True; sh.show_cavity = True
sh.show_object_outline = True
scn.world = bpy.data.worlds.new("W"); scn.world.color = (0.93, 0.90, 0.94)
scn.render.resolution_x, scn.render.resolution_y = 1920, 1080
scn.render.film_transparent = False
bpy.data.objects["FogSea_top_-40"].hide_render = True

def shot(fname, loc, rot, ortho=None, lens=35):
    cam_d = bpy.data.cameras.new(fname); cam = bpy.data.objects.new(fname, cam_d)
    scn.collection.objects.link(cam); cam.location = loc; cam.rotation_euler = [math.radians(a) for a in rot]
    if ortho: cam_d.type = 'ORTHO'; cam_d.ortho_scale = ortho
    else: cam_d.lens = lens
    cam_d.clip_end = 1000
    scn.camera = cam; scn.render.filepath = os.path.join(OUT, fname + ".png")
    bpy.ops.render.render(write_still=True)

shot("render_persp", (34, -46, 16), (74, 0, 37), lens=28)
shot("render_front", (-4, -60, 3), (90, 0, 0), ortho=60)
shot("render_side_west", (-70, 0.5, 3), (90, 0, -90), ortho=60)
shot("render_top", (-4, 0.5, 80), (0, 0, 0), ortho=50)
print("DONE")
