"""Clay close-up renders of one collection. All framing is relative to the collection's bounding box,
so the same shots can be repeated on another model.

blender -b --factory-startup FILE.blend --python render_closeups.py -- --collection NAME --out DIR
        [--shots 10_eyes_buttons,15_legs_feet] [--samples 128] [--res 1600] [--overwrite]

The .blend is never saved. An existing non-empty --out is refused unless --overwrite is given.
"""
import argparse, json, math, os, sys, time
import bpy
from mathutils import Vector

# name: (target x,y,z in bbox fractions, azimuth deg, elevation deg, frame size / model height, lens mm)
# azimuth 0 = front (camera on -Y), 90 = camera on +X, 180 = back. x 0..1 = -X..+X, y 0 = front, z 0 = feet.
SHOTS = {
    "00_full_front":         ((.50, .50, .50),   0,  0, 1.12,  85),
    "01_full_side":          ((.50, .50, .50),  90,  0, 1.12,  85),
    "02_full_back":          ((.50, .50, .50), 180,  0, 1.12,  85),
    "03_full_34":            ((.50, .50, .50),  35, 10, 1.15,  85),
    "10_eyes_buttons":       ((.50, .15, .69),   0,  0, 0.36, 100),
    "11_ear_hood_seam":      ((.72, .35, .86),  30, 20, 0.35, 100),
    "12_knit_jacket_front":  ((.50, .25, .45),   0,  0, 0.34, 100),
    "13_mitten_hand":        ((.90, .45, .505), 25,  5, 0.20, 100),
    "14_jacket_back_seam":   ((.50, .80, .45), 180,  0, 0.36, 100),
    "15_legs_feet":          ((.50, .35, .15),  20,  8, 0.38, 100),
}

def parse():
    p = argparse.ArgumentParser()
    p.add_argument("--collection", required=True)
    p.add_argument("--out", required=True)
    p.add_argument("--shots", default="")
    p.add_argument("--samples", type=int, default=128)
    p.add_argument("--res", type=int, default=1600)
    p.add_argument("--overwrite", action="store_true")
    return p.parse_args(sys.argv[sys.argv.index("--") + 1:])

def find_collection(name):
    norm = lambda s: s.lower().replace(".", "").replace(" ", "")
    hits = [c for c in bpy.data.collections if norm(c.name) == norm(name)]
    if len(hits) != 1:
        sys.exit(f"ERROR: collection '{name}' matched {len(hits)}; available: {[c.name for c in bpy.data.collections]}")
    return hits[0]

def isolate(col):
    """Render only the meshes of col."""
    meshes = [o for o in col.all_objects if o.type == "MESH"]
    if not meshes:
        sys.exit("ERROR: no meshes in collection")
    def show(lc):
        lc.exclude = False
        lc.collection.hide_render = False
        for k in lc.children:
            show(k)
    for lc in bpy.context.view_layer.layer_collection.children:
        show(lc)
    for o in bpy.data.objects:
        o.hide_render = o not in meshes
    bpy.context.view_layer.update()
    return meshes

def bounds(meshes):
    pts = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
    return (Vector([min(p[i] for p in pts) for i in range(3)]),
            Vector([max(p[i] for p in pts) for i in range(3)]))

def clay():
    m = bpy.data.materials.new("Clay")
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (.70, .685, .665, 1)
    b.inputs["Roughness"].default_value = .6
    return m

def world(scene):
    """Dim gray ambient; a mid gray backdrop that only the camera sees."""
    w = bpy.data.worlds.new("ClayWorld")
    scene.world = w
    w.use_nodes = True
    n, l = w.node_tree.nodes, w.node_tree.links
    n.clear()
    out, mix = n.new("ShaderNodeOutputWorld"), n.new("ShaderNodeMixShader")
    amb, back, lp = n.new("ShaderNodeBackground"), n.new("ShaderNodeBackground"), n.new("ShaderNodeLightPath")
    amb.inputs["Color"].default_value = (.05, .05, .05, 1)
    back.inputs["Color"].default_value = (.12, .12, .125, 1)
    l.new(lp.outputs["Is Camera Ray"], mix.inputs[0])
    l.new(amb.outputs[0], mix.inputs[1])
    l.new(back.outputs[0], mix.inputs[2])
    l.new(mix.outputs[0], out.inputs[0])

def aim(obj, target):
    obj.rotation_euler = (target - obj.location).to_track_quat("-Z", "Y").to_euler()

def direction(az, el):
    a, e = math.radians(az), math.radians(el)
    return Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))

# az offset from camera, elevation, distance and size in model heights, power at height 1
LIGHTS = {"Key": (-62, 38, 2.0, .7, 34), "Fill": (50, 10, 2.2, 1.6, 6), "Rim": (150, 45, 2.0, .8, 28)}

def gpu():
    prefs = bpy.context.preferences.addons["cycles"].preferences
    for kind in ("OPTIX", "CUDA"):
        try:
            prefs.compute_device_type = kind
            prefs.get_devices()
        except Exception:
            continue
        devs = [d for d in prefs.devices if d.type == kind]
        if devs:
            for d in prefs.devices:
                d.use = d.type == kind
            return f"{kind} {devs[0].name}"
    return None

def main():
    a = parse()
    names = [s for s in a.shots.split(",") if s] or list(SHOTS)
    bad = [n for n in names if n not in SHOTS]
    if bad:
        sys.exit(f"ERROR: unknown shots {bad}")
    if os.path.isdir(a.out) and os.listdir(a.out) and not a.overwrite:
        sys.exit(f"ERROR: {a.out} is not empty (use --overwrite to replace shots)")
    col = find_collection(a.collection)
    os.makedirs(a.out, exist_ok=True)

    sc = bpy.context.scene
    meshes = isolate(col)
    lo, hi = bounds(meshes)
    size = hi - lo
    H = size.z
    tris = 0
    for o in meshes:
        o.data.calc_loop_triangles()
        tris += len(o.data.loop_triangles)

    bpy.context.view_layer.material_override = clay()
    world(sc)
    lights = {}
    for n, (_, _, _, s, p) in LIGHTS.items():
        d = bpy.data.lights.new(n, "AREA")
        d.shape, d.size, d.energy = "DISK", s * H, p * H * H
        lights[n] = bpy.data.objects.new(n, d)
        sc.collection.objects.link(lights[n])
    cam = bpy.data.objects.new("CloseupCam", bpy.data.cameras.new("CloseupCam"))
    sc.collection.objects.link(cam)
    sc.camera = cam
    cam.data.sensor_width = 36
    cam.data.clip_start, cam.data.clip_end = H * .01, H * 100

    sc.render.engine = "CYCLES"
    device = gpu()
    sc.cycles.device = "GPU" if device else "CPU"
    sc.cycles.samples = a.samples
    sc.cycles.use_denoising = True
    sc.cycles.denoiser = "OPENIMAGEDENOISE"
    sc.render.use_persistent_data = True
    sc.render.use_compositing = sc.render.use_sequencer = False
    sc.render.resolution_x = sc.render.resolution_y = a.res
    sc.render.resolution_percentage = 100
    sc.render.film_transparent = False
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGB"
    sc.view_settings.view_transform = "Standard"
    sc.view_settings.look = "None"
    sc.view_settings.exposure, sc.view_settings.gamma = 0, 1

    times = {}
    for n in names:
        f, az, el, frame, lens = SHOTS[n]
        target = Vector([lo[i] + f[i] * size[i] for i in range(3)])
        cam.data.lens = lens
        cam.location = target + direction(az, el) * (frame * H * lens / 36)
        aim(cam, target)
        for k, (daz, lel, dist, _, _) in LIGHTS.items():
            lights[k].location = target + direction(az + daz, lel) * dist * H
            aim(lights[k], target)
        sc.render.filepath = os.path.join(os.path.abspath(a.out), n + ".png")
        t = time.time()
        bpy.ops.render.render(write_still=True)
        times[n] = round(time.time() - t, 1)
        print("SHOT", n, times[n], "s", flush=True)
    print("INFO", json.dumps({"collection": col.name, "meshes": [o.name for o in meshes], "tris": tris,
          "device": device or "CPU", "samples": a.samples, "res": a.res, "times": times}), flush=True)

main()


