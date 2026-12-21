"""Check the packed scene and produce measured workbench views without saving scene changes."""
import bpy, json, math
from mathutils import Vector, Euler
from mathutils.bvhtree import BVHTree
from pathlib import Path
base=Path(__file__).resolve().parents[1]
folder=base/"Review"
folder.mkdir(exist_ok=True)
cfg=json.loads((base/"Config/staff.json").read_text(encoding="utf-8"))
scene=bpy.context.scene
assert Path(bpy.data.filepath).resolve()==(base/"StaffFire.blend").resolve()
items=[o for o in scene.objects if o.type=='MESH']
assert not bpy.data.libraries
assert all(o.data.uv_layers.active and o.parent.name=="StaffFire" for o in items)
for m in bpy.data.materials:
    tex=m.node_tree.nodes.active
    assert tex.image.packed_file and tex.interpolation=='Closest'
    assert Path(bpy.path.abspath(tex.image.filepath)).is_file()
body=[o for o in items if not o.name.startswith("Искра")]
pts=[o.matrix_world@v.co for o in body for v in o.data.vertices]
bounds=[(min(p[j] for p in pts),max(p[j] for p in pts)) for j in range(3)]
print('Bounds',bounds,'Objects',len(items),'Triangles',sum(len(o.data.loop_triangles) for o in items))
assert abs(bounds[2][0])<1e-5 and abs(bounds[2][1]-cfg["height_m"])<1e-5
print("Pivots",[(o.name,tuple(o.location)) for o in scene.objects if o.type=='EMPTY'])
trees={o.name:BVHTree.FromPolygons([o.matrix_world@v.co for v in o.data.vertices],
        [list(t.vertices) for t in o.data.loop_triangles],all_triangles=True,epsilon=1e-6) for o in body}
connected={"Ясень"}
while True:
    new={a for a in trees if a not in connected and any(trees[a].overlap(trees[b]) for b in connected)}
    if not new:break
    connected.update(new)
print('Unattached',sorted(set(trees)-connected))
# A cut face must remain buried even at the narrowest end of each metal band.
strip=bpy.data.objects["Кожаная лента"]
u=cfg["height_m"]/(cfg["floor_px"]-cfg["top_px"])
for band,(face,(row,h)) in enumerate(zip(strip.data.polygons[-2:],cfg["bands"][1:3]),2):
    for i in face.vertices:
        p=(strip.matrix_world@strip.data.vertices[i].co)/u
        assert abs(cfg["floor_px"]-p.z-row)<h/2-1
        # A positive inward distance to the nearest surface also tests the bevels.
        hit,normal,_,dist=trees[f"Обруч {band}"].find_nearest(p*u)
        assert (hit-p*u).dot(normal)>.0005,(band,p,hit,normal,dist)
# Probe both edges from outside at two-degree intervals. A narrow recessed
# seam is intentional, missing turns expose the liner across a large arc.
for row in [789,792,796,952,956,960]:
    misses=0
    for deg in range(0,360,2):
        direction=Vector((math.cos(math.radians(deg)),math.sin(math.radians(deg)),0))
        origin=Vector((0,0,(cfg["floor_px"]-row)*u))+direction*.07
        hit=trees[strip.name].ray_cast(origin,-direction,.04)[0]
        misses+=int(hit is None)
    print('Leather row',row,'covered',180-misses,'of 180')
    assert misses<=2
cam=bpy.data.cameras.new('Review')
ob=bpy.data.objects.new('Review',cam)
scene.collection.objects.link(ob)
scene.camera=ob
cam.type='ORTHO'
scene.render.engine='BLENDER_WORKBENCH'
scene.view_settings.view_transform='Standard'
sh=scene.display.shading
sh.light='STUDIO'
sh.studio_light='paint.sl'
sh.color_type='TEXTURE'
sh.show_specular_highlight=False
scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
scene.render.image_settings.color_mode='RGB'
scene.world=bpy.data.worlds.new('Backdrop')
scene.world.color=(.006,.013,.036)
scene.display.render_aa='8'
height=cfg["height_m"]
def view(name,angle,tilt=0,mode='TEXTURE',x=360,y=850,scale=height*1.08,z=height/2,cx=0):
    sh.color_type=mode
    ob.rotation_euler=Euler((math.radians(90-tilt),0,math.radians(angle)))
    ob.location=Vector((cx,0,z))+ob.rotation_euler.to_matrix()@Vector((0,0,5))
    scene.render.resolution_x=x
    scene.render.resolution_y=y
    cam.ortho_scale=scale
    scene.render.filepath=str(folder/(name+'.png'))
    bpy.ops.render.render(write_still=True)
view('Front',0,x=620,y=1550)
view('Angle',22,6,x=500,y=1280)
view('Back',180)
view('Profile',90)
view('Clay',-40,13,'SINGLE')
view('Top',0,90,x=350,y=220,scale=.48)
view('Bottom',0,-90,x=350,y=220,scale=.48)
view('Head',0,0,x=600,y=880,scale=.77,z=1.69)
view('Grip',-18,8,x=315,y=530,scale=.41,z=bpy.data.objects['StaffFire.Grip'].location.z)
view('GripRear',156,0,x=315,y=530,scale=.41,z=bpy.data.objects['StaffFire.Grip'].location.z)
view('Small',13,4,x=94,y=208)
for fr in (32,60,95,134,170):
    scene.frame_set(fr)
    view('Flame'+str(fr),5,4,x=368,y=490,scale=.59,z=1.84)
scene.frame_set(1)
assert not (set(trees)-connected)
def append(file,group):
    with bpy.data.libraries.load(str(file),link=False) as (available,chosen):
        assert group in available.collections
        chosen.collections=[group]
    scene.collection.children.link(chosen.collections[0])
    bpy.context.view_layer.update()
    return chosen.collections[0]

staff=bpy.data.objects['StaffFire']
old=append(base.parent/'StaffFire.blend','StaffFire')
previous=next(o for o in old.all_objects if o.parent is None)
previous.location.x=-.58
previous.location.z=-.006
view('Comparison',0,x=630,y=1220,cx=-.29)
old.hide_render=True
first=append(base.parent/'Refit1/StaffFire.blend','StaffFire')
oldroot=next(o for o in first.all_objects if o.parent is None)
oldroot.location.x=-.5
view('FireComparison',0,x=940,y=708,scale=.96,z=1.76,cx=-.25)
oldroot.location.x=-.165
view('WrapComparison',-37,0,x=600,y=654,scale=.39,z=1.006,cx=-.0825)
first.hide_render=True
steps={1:.45,2:.29,3:.14,4:0,5:0,6:0,7:-.10}
for i,g in enumerate(bpy.data.collections["StaffFire"].children,1):
    for o in g.objects:
        o.location.z+=steps[i]
        if i==5:o.location.x+=.21
        if i==6:o.location.x-=.21
view('Parts',17,5,x=455,y=1130,scale=2.8,z=1.19)
for i,g in enumerate(bpy.data.collections["StaffFire"].children,1):
    for o in g.objects:
        o.location.z-=steps[i]
        if i==5:o.location.x-=.21
        if i==6:o.location.x+=.21

# Local try-on in an unsaved review scene only.
character=append(base.parents[2]/"Искатель/Refit3/Искатель.blend","Искатель • Modular")
rig=bpy.data.objects['Seeker']
rig.animation_data_clear()
bpy.context.view_layer.update()
pose=rig.pose.bones
from mathutils import Matrix
def rotate_at_joint(name,rotation):
    bone=pose[name]
    bone.matrix=Matrix.Translation(bone.head)@rotation.to_4x4()@bone.matrix.to_3x3().to_4x4()
    bpy.context.view_layer.update()
def direct(name,goal):
    b=pose[name]
    rotate_at_joint(name,(b.tail-b.head).rotation_difference(Vector(goal)).to_matrix())
direct('ArmR',(-.86,.01,-.51))
direct('SleeveR',(-.66,-.65,-.48))
direct('HandR',(0,-1,0))
rotate_at_joint("HandR",Matrix.Rotation(-1.51,3,'Y'))
for j,digit in enumerate(['Thumb','Index','Middle','Ring','Little']):
    for idx,ang in enumerate(([.02,.18] if not j else [.0,.49,.61])):
        pb=pose[digit+'.R'+str(idx)]
        pb.rotation_mode='XYZ'
        pb.rotation_euler.y=-ang
bpy.context.view_layer.update()
def point_digit(bone,child,goal):
    b=pose[bone]
    rotate_at_joint(bone,(pose[child].head-b.head).rotation_difference(Vector(goal)).to_matrix())
point_digit("Thumb.R0","Thumb.R1",(.049,-.012,.022))
wrist=rig.matrix_world@pose['HandR'].head
print('GRIP',tuple(wrist),[(b.name,tuple(round(q,3) for q in rig.matrix_world@b.head)) for b in pose if 'Index.R' in b.name or 'Thumb.R' in b.name])
target=wrist+Vector((.067,-.131,-.002))
staff.location=target-bpy.data.objects["StaffFire.Grip"].location
view('Scale',23,3,x=840,y=1130,scale=2.25,z=1.02,cx=-.085)
view('Fingers',-16,16,x=512,y=500,scale=.39,z=target.z,cx=target.x)
view('Palm',50,8,x=550,y=480,scale=.5,z=target.z,cx=target.x-.14)
for o in bpy.data.collections['12 Перчатки'].all_objects:
    if o.type!='MESH' or '.R' not in o.name: continue
    evaluated=o.evaluated_get(bpy.context.evaluated_depsgraph_get())
    coords=[evaluated.matrix_world@v.co-target for v in evaluated.data.vertices]
    distance=min(math.hypot(v.x,v.y) for v in coords)
    if distance<.045:
        tree=BVHTree.FromPolygons([evaluated.matrix_world@v.co-staff.location for v in evaluated.data.vertices],
            [list(t.vertices) for t in evaluated.data.loop_triangles],all_triangles=True)
        print(o.name,round(distance*1000,1),"contact",len(trees['Кожаная лента'].overlap(tree)))
