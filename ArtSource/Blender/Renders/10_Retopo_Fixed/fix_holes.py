"""Fill the open slits of the 1st retopo mesh and give the new faces UVs that continue a neighbouring face.

blender -b --factory-startup FILE.blend --python fix_holes.py -- --save NEW.blend

The source .blend is never written. Both Tex_Light objects get exactly the same fix. Open ends of the
stitch threads (loops of 6+ edges) are left as they are.
"""
import argparse, os, sys
import bpy, bmesh
import numpy as np
from mathutils import Matrix, Vector

NAMES = ("Fluff Busters_fox_Tex_LightOff", "Fluff Busters_fox_Tex_LightOn")
# the two holes that can be seen from a distance (world position of their centre)
MAIN = {"hem": Vector((.060, -.119, .369)), "patch": Vector((.143, -.044, .805))}

def loops_of(bm):
    seen, out = set(), []
    for e in bm.edges:
        if not e.is_boundary or e in seen:
            continue
        st, c = [e], []
        while st:
            x = st.pop()
            if x in seen:
                continue
            seen.add(x); c.append(x)
            for v in x.verts:
                st += [y for y in v.link_edges if y.is_boundary and y not in seen]
        out.append(c)
    return out

def is_simple(c):
    n = {}
    for e in c:
        for v in e.verts:
            n[v] = n.get(v, 0) + 1
    return len(c) >= 3 and all(k == 2 for k in n.values())

def affine_uv(face, uv, p):
    """UV of point p, continuing the mapping of face in its plane."""
    ls = max(((face.loops[0], face.loops[i], face.loops[i + 1]) for i in range(1, len(face.loops) - 1)),
             key=lambda t: (t[1].vert.co - t[0].vert.co).cross(t[2].vert.co - t[0].vert.co).length)
    a, b, c = (l.vert.co for l in ls)
    e1, e2 = b - a, c - a
    n = e1.cross(e2).normalized()
    q = p - a - n * (p - a).dot(n)
    s, t, _ = Matrix((e1, e2, n)).transposed().inverted() @ q
    ua, ub, uc = (l[uv].uv for l in ls)
    return ua + (ub - ua) * s + (uc - ua) * t

def fix(o, log):
    bm = bmesh.new(); bm.from_mesh(o.data)
    uv = bm.loops.layers.uv.active
    mark = bm.faces.layers.int.new("fix_tmp")
    M = o.matrix_world
    todo = []
    for c in loops_of(bm):
        ctr = sum((M @ v.co for e in c for v in e.verts), Vector()) / (2 * len(c))
        name = next((k for k, p in MAIN.items() if (p - ctr).length < .006), None)
        if is_simple(c) and len(c) <= 5:
            todo.append((name or "slit", ctr, c))
    for name, ctr, c in todo:
        # a triangle that owns two edges of the loop is a folded flap lying over the hole: remove it first
        flap = next((f for f in {e.link_faces[0] for e in c}
                     if len(f.verts) == 3 and sum(e in c for e in f.edges) == 2 and len(c) == 4), None)
        if flap:
            third = next(e for e in flap.edges if e not in c)
            c = [e for e in c if e not in flap.edges]
            bmesh.ops.delete(bm, geom=[flap], context="FACES_KEEP_BOUNDARY")
            if not third.is_valid or not third.is_boundary:
                log.append(("SKIP flap", name, [round(x, 3) for x in ctr])); continue
            c.append(third)
        # walk the loop against the neighbours' winding so the new face points the same way
        nxt = {}
        for e in c:
            l = e.link_loops[0]
            nxt[l.link_loop_next.vert] = l.vert
        v0 = next(iter(nxt)); vs = [v0]
        while nxt.get(vs[-1]) not in (v0, None) and len(vs) <= len(c):
            vs.append(nxt[vs[-1]])
        if len(vs) != len(c):
            log.append(("SKIP winding", name, [round(x, 3) for x in ctr])); continue
        if bm.faces.get(vs):
            log.append(("SKIP loose face", name, [round(x, 3) for x in ctr])); continue
        nb = [(e.calc_length(), e, e.link_faces[0]) for e in c]
        f = bm.faces.new(vs)
        f.normal_update()
        avg = sum((b.normal for _, _, b in nb), Vector())
        # neighbour whose mapping is continued: long shared edge and similar direction
        ref = max(nb, key=lambda t: t[0] * max(.05, t[2].normal.dot(f.normal)))[2]
        for l in f.loops:
            same = next((k for k in ref.loops if k.vert == l.vert), None)
            l[uv].uv = same[uv].uv if same else affine_uv(ref, uv, l.vert.co)
        # sharp borders keep the shading normals of the old faces exactly as they were
        for e in f.edges:
            e.smooth = False
        f.smooth, f.material_index, f[mark] = True, ref.material_index, 2 if name in MAIN else 1
        log.append((name, [round(x, 3) for x in M @ f.calc_center_median()], "edges", len(vs), "area mm2",
                    round(f.calc_area() * 1e6, 1), "dot", round(f.normal.dot(avg.normalized()), 2), "flap" if flap else ""))
    me = o.data
    bm.to_mesh(me); bm.free(); me.update()
    # new corners take the average shading normal of the old corners at the same vertex
    nm = np.empty(len(me.loops) * 3, np.float32)
    me.corner_normals.foreach_get("vector", nm); nm = nm.reshape(-1, 3).copy()
    new = np.zeros(len(me.polygons), np.int32); me.attributes["fix_tmp"].data.foreach_get("value", new)
    acc = {}
    for p in me.polygons:
        if not new[p.index]:
            for l in p.loop_indices:
                acc.setdefault(me.loops[l].vertex_index, []).append(l)
    for p in me.polygons:
        if new[p.index]:
            for l in p.loop_indices:
                old = [nm[k] for k in acc[me.loops[l].vertex_index]]
                # a thin slit may be folded, so its own normal means little: use all old corners there
                good = [k for k in old if k @ np.array(p.normal) > .2] if new[p.index] == 2 else old
                v = np.sum(good, 0) if good else np.array(p.normal)
                nm[l] = v / np.linalg.norm(v)
    me.attributes.remove(me.attributes["fix_tmp"])
    me.normals_split_custom_set(nm.tolist())
    return int((new > 0).sum())

def main():
    p = argparse.ArgumentParser()
    p.add_argument("--save", required=True)
    a = p.parse_args(sys.argv[sys.argv.index("--") + 1:])
    if os.path.exists(a.save):
        sys.exit(f"ERROR: {a.save} exists")
    objs = [bpy.data.objects[n] for n in NAMES]
    for o in objs:
        log = []; n = fix(o, log)
        if o is objs[0]:
            for l in log: print("FIX", *l)
        print("FIXED", o.name, "new faces", n, "faces", len(o.data.polygons), "tris", sum(len(f.vertices) - 2 for f in o.data.polygons))
    for o in list(bpy.data.objects):
        if o not in objs: bpy.data.objects.remove(o)
    for c in list(bpy.data.collections):
        if not c.all_objects: bpy.data.collections.remove(c)
    bpy.data.orphans_purge(do_recursive=True)
    for o in objs: o.name += "_Fixed"
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(a.save), compress=True)

if __name__ == "__main__":
    main()
