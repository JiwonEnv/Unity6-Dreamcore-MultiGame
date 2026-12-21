# 등 장식 6개를 3x2로 놓고 텍스처/클레이 렌더.
# blender -b --factory-startup -P render_ornaments.py -- <tripo-out> <출력폴더> <저장할 blend 또는 -> <카메라 각도> <출력 앞이름> <이름,이름,...>
import bpy,sys,os,glob,json,math
from mathutils import Vector
a=sys.argv[sys.argv.index('--')+1:];src,out=a[0],a[1]
tag=a[4];N=a[5].split(',')
bpy.ops.wm.read_factory_settings(use_empty=True)
info={}
objs=[]
for i,n in enumerate(N):
    n,yaw=(n.split('@')+['0'])[:2]  # 이름@각도: 앞면이 옆에 있는 모델은 돌림
    ds=sorted(glob.glob(f'{src}/{n}-*/model.glb'),key=os.path.getmtime)
    if not ds: print('없음',n);continue
    old=set(bpy.data.objects);bpy.ops.import_scene.gltf(filepath=ds[-1])
    new=[o for o in bpy.data.objects if o not in old];ms=[o for o in new if o.type=='MESH']
    # Tripo 모델은 +X가 앞이라 카메라 쪽(-Y)으로 돌림
    piv=bpy.data.objects.new('orn_'+n,None);bpy.context.scene.collection.objects.link(piv)
    for o in new:
        if o.parent is None:o.parent=piv
    piv.rotation_euler.z=math.radians(-90+float(yaw)+(float(a[6]) if len(a)>6 else 20))
    bpy.context.view_layer.update()
    vs=[o.matrix_world@v.co for o in ms for v in o.data.vertices]
    lo=Vector(map(min,zip(*vs)));hi=Vector(map(max,zip(*vs)));s=1/max(hi-lo)
    e=piv
    c=(lo+hi)/2;e.scale=(s,)*3
    x=(i%3-1)*1.3;z=1.2 if i<3 else 0
    e.location=Vector((x,0,z))-Vector((c.x,c.y,c.z))*s
    info[n]={'tris':sum(len(p.vertices)-2 for o in ms for p in o.data.polygons),'size':[round(v,3) for v in (hi-lo)],'parts':len(ms)}
    objs+=ms
json.dump(info,open(out+'/'+tag+'_info.json','w'),indent=1)
sc=bpy.context.scene
cam=bpy.data.objects.new('cam',bpy.data.cameras.new('cam'));sc.collection.objects.link(cam)
cam.data.type='ORTHO';cam.data.ortho_scale=4.6;yaw=math.radians(float(a[3]))
t=Vector((0,0,.6 if len(N)>5 else 0));cam.location=t+Vector((math.sin(yaw)*10,-math.cos(yaw)*10,2.2));cam.rotation_euler=(t-cam.location).to_track_quat('-Z','Y').to_euler();sc.camera=cam
for loc,e,sz in (((-5,-6,7),700,5),((6,-5,3),260,6),((0,6,6),400,5)):
    l=bpy.data.lights.new('L','AREA');l.energy=e;l.size=sz;o=bpy.data.objects.new('L',l);sc.collection.objects.link(o);o.location=loc;o.rotation_euler=(t-o.location).to_track_quat('-Z','Y').to_euler()
w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.8,.74,.66,1);w.node_tree.nodes['Background'].inputs[1].default_value=.9
sc.render.engine='CYCLES';sc.cycles.samples=48;sc.cycles.use_denoising=True
try:
    p=bpy.context.preferences.addons['cycles'].preferences;p.compute_device_type='OPTIX';p.get_devices();[setattr(d,'use',True) for d in p.devices];sc.cycles.device='GPU'
except Exception as ex:print(ex)
sc.view_settings.view_transform='AgX';sc.render.resolution_x=2560;sc.render.resolution_y=1520
if a[2]!='-':bpy.ops.wm.save_as_mainfile(filepath=a[2])
sc.render.filepath=out+'/'+tag+'_textured.png';bpy.ops.render.render(write_still=True)
m=bpy.data.materials.new('clay');m.use_nodes=True;m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.55,.52,.48,1);m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value=.8
for o in objs:
    for s in o.material_slots:s.material=m
sc.render.filepath=out+'/'+tag+'_clay.png';bpy.ops.render.render(write_still=True)
