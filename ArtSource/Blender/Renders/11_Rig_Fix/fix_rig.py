"""리깅된 여우 인형 고치기: 팔목 · 구멍 · 팔 벌림 (원본 .blend 는 저장하지 않음)
blender -b --factory-startup "Fluff Busters_Cha.blend" --python fix_rig.py -- --save NEW.blend [--arm 14] [--export 폴더]
1) Right_Hand 와 손가락 뼈의 기본 방향을 왼손의 거울상으로 돌린다 (Z축, 손목 기준)
2) 동작마다 손의 최종 방향이 그대로 유지되도록 Right_Hand 회전 키를 보정한다
3) 벙어리장갑 손이라 손가락 웨이트를 손으로 합치고, 그중 KEEP 만 Hand, 나머지는 LowerArm 에 준다
   -> 손목이 크게 꺾이는 동작에서도 손이 접히지 않음 (뼈는 남김)
4) 10_Retopo_Fixed/fix_holes.py 로 작은 구멍을 메운다 (새 면은 기존 점만 써서 웨이트가 그대로 이어짐)
5) 팔을 내린 동안에만 두 팔을 --arm 도만큼 바깥으로 벌려 손이 재킷에 묻히지 않게 한다"""
import bpy,sys,math,os
KEEP=.3
ARM=float(sys.argv[sys.argv.index("--arm")+1]) if "--arm" in sys.argv else 14.
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),"..","10_Retopo_Fixed"))
import fix_holes
from mathutils import Vector
from mathutils import Matrix,Quaternion
save=os.path.abspath(sys.argv[sys.argv.index("--save")+1]) if "--save" in sys.argv else None
assert not save or not os.path.exists(save), "이미 있는 파일에는 저장하지 않음"
col=bpy.data.collections["Rigged"]
arm=next(o for o in col.all_objects if o.type=="ARMATURE");mesh=next(o for o in col.all_objects if o.type=="MESH")
for o in list(bpy.data.objects):
    if o not in (arm,mesh): bpy.data.objects.remove(o)
for c in list(bpy.data.collections):
    if c!=col: bpy.data.collections.remove(c)
B=arm.data.bones
def rel(): return (B["Right_LowerArm"].matrix_local.inverted()@B["Right_Hand"].matrix_local).to_quaternion()
def ang(s):
    f=B[s+"_LowerArm"];h=B[s+"_Hand"];return math.degrees((f.tail_local-f.head_local).angle(h.tail_local-h.head_local))
print("before",ang("Left"),ang("Right"));old=rel()
l=B["Left_Hand"].tail_local-B["Left_Hand"].head_local;r=B["Right_Hand"].tail_local-B["Right_Hand"].head_local
a=math.atan2(l.y,-l.x)-math.atan2(r.y,r.x);print("yaw",math.degrees(a))
bpy.context.view_layer.objects.active=arm;arm.select_set(True);bpy.ops.object.mode_set(mode="EDIT")
E=arm.data.edit_bones;root=E["Right_Hand"];p=root.head.copy()
M=Matrix.Translation(p)@Matrix.Rotation(a,4,"Z")@Matrix.Translation(-p)
bones=[root]+list(root.children_recursive);new={b.name:M@b.matrix for b in bones};L={b.name:b.length for b in bones}
for b in bones: b.use_connect=False
for b in bones: b.matrix=new[b.name];b.length=L[b.name]
bpy.ops.object.mode_set(mode="OBJECT")
print("after",ang("Left"),ang("Right"));C=rel().inverted()@old
path='pose.bones["Right_Hand"].rotation_quaternion'
for act in bpy.data.actions:
    n=0
    for ly in act.layers:
        for st in ly.strips:
            for cb in st.channelbags:
                fc=sorted([f for f in cb.fcurves if f.data_path==path],key=lambda f:f.array_index)
                if len(fc)!=4: continue
                assert len({len(f.keyframe_points) for f in fc})==1
                prev=None
                for k in zip(*[f.keyframe_points for f in fc]):
                    q=C@Quaternion([x.co.y for x in k])
                    if prev and q.dot(prev)<0: q.negate()
                    prev=q.copy()
                    for x,v in zip(k,q): x.co.y=v
                    n+=1
                for f in fc: f.update()
    print("action",act.name,n);assert n, "오른손 키가 없음"
vg=mesh.vertex_groups
for s in("Left","Right"):
    hand=vg[s+"_Hand"];low=vg[s+"_LowerArm"]
    fi={g.index:g for g in vg if any(g.name.startswith(s+"_"+k) for k in("Thumb","Index","Middle","Ring","Pinky"))}
    for v in mesh.data.vertices:
        W={g.group:g.weight for g in v.groups}
        w=sum(x for i,x in W.items() if i in fi or i==hand.index)
        if not w: continue
        for i in W:
            if i in fi: fi[i].remove([v.index])
        hand.add([v.index],w*KEEP,"REPLACE");low.add([v.index],W.get(low.index,0)+w*(1-KEEP),"REPLACE")
log=[];n0=len(mesh.data.polygons);n=fix_holes.fix(mesh,log);print("holes filled",n,"faces",n0,"->",len(mesh.data.polygons))
for l in log:
    if l[0] in("hem","patch") or "SKIP" in l[0]: print("  ",*l)
def spread(act,s,sign):
    path=f'pose.bones["{s}_UpperArm"].rotation_quaternion';R=B[s+"_UpperArm"].matrix_local.to_quaternion();mx=0
    for cb in [cb for ly in act.layers for st in ly.strips for cb in st.channelbags]:
        fc=sorted([f for f in cb.fcurves if f.data_path==path],key=lambda f:f.array_index)
        if len(fc)!=4: continue
        prev=None
        for k in zip(*[f.keyframe_points for f in fc]):
            q=Quaternion([x.co.y for x in k]).normalized()
            d=(R@q)@Vector((0,1,0))                       # 팔 방향 (어깨 기준, 아래 = -Z)
            t=max(0,min(1,(-d.z-.35)/.45));w=t*t*(3-2*t)   # 팔을 들면 0, 내리면 1
            q=R.inverted()@Quaternion((0,1,0),math.radians(-sign*ARM*w))@R@q
            if prev and q.dot(prev)<0: q.negate()
            prev=q.copy();mx=max(mx,w)
            for x,v in zip(k,q): x.co.y=v
        for f in fc: f.update()
    return round(mx,2)
if ARM:
    for act in bpy.data.actions: print("arm",act.name,spread(act,"Left",1),spread(act,"Right",-1))
if save:
    bpy.ops.outliner.orphans_purge(do_recursive=True);bpy.ops.wm.save_as_mainfile(filepath=save,copy=True);print("SAVED",save)

if "--export" in sys.argv:
    out=os.path.abspath(sys.argv[sys.argv.index("--export")+1]);os.makedirs(out,exist_ok=True)
    mat=mesh.data.materials[0]
    for nd in mat.node_tree.nodes:
        if nd.type=="TEX_IMAGE" and nd.image:
            nrm=any(l.to_node.type=="NORMAL_MAP" for o in nd.outputs for l in o.links)
            im=nd.image;im.filepath_raw=os.path.join(out,"T_PC_Fox_N.png" if nrm else "T_PC_Fox_BC.png");im.file_format="PNG";im.save();print("TEX",im.filepath_raw,im.size[:])
    for act in bpy.data.actions: act.name=act.name.split("|")[-1].removesuffix(".001")
    arm.name="PC_Fox";mesh.name="SK_PC_Fox"
    arm.animation_data.action=None
    for b in arm.pose.bones: b.matrix_basis.identity()
    bpy.ops.object.select_all(action="DESELECT");arm.select_set(True);mesh.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(out,"SK_PC_Fox.fbx"),use_selection=True,object_types={"ARMATURE","MESH"},apply_scale_options="FBX_SCALE_ALL",
        add_leaf_bones=False,bake_anim=True,bake_anim_use_all_bones=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=True,bake_anim_simplify_factor=0,mesh_smooth_type="OFF",path_mode="STRIP")
    print("FBX done")
