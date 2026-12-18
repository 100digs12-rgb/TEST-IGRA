import bpy,os,math
from pathlib import Path
D=Path(D) if 'D' in globals() else Path(__file__).resolve().parent
if 'Seeker' in bpy.data.objects or any(bpy.data.actions.get(n) for n in ('01 Idle','02 Walk','03 Sprint','04 Crouch','05 Jump')):
    raise RuntimeError('Build in a fresh Blender session')
def source(name): return (D/name).read_text(encoding='utf8')
def load(name): exec(compile(source(name),name,'exec'),globals())
scene=bpy.data.scenes.new('Искатель • Полигон')
bpy.context.window.scene=scene
scene.render.resolution_x=1600
scene.render.resolution_y=900
scene.render.fps=48
scene.frame_end=49
scene.world=bpy.data.worlds.new('Midnight')
scene.world.color=(.014,.02,.055)
def group(name):
    col=bpy.data.collections.new(name)
    scene.collection.children.link(col)
    return col
actor=group('01   /   ИСКАТЕЛЬ')
stage=group('02   /   ПОЛИГОН')
view=group('03   /   КАМЕРЫ')
def obj(name,data,col):
    ob=bpy.data.objects.new(name,data)
    col.objects.link(ob)
    return ob
load('motion.py')
load('model.py')
load('clips.py')
rig=obj('Seeker',bpy.data.armatures.new('Seeker bones'),actor)
bpy.context.view_layer.objects.active=rig
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
for name,(p,parent) in bones.items():
    b=rig.data.edit_bones.new(name)
    b.head=p
    b.tail=Vector(p)+Vector((0,.09,0))
    if parent: b.parent=rig.data.edit_bones[parent]
bpy.ops.object.mode_set(mode='OBJECT')
rig.data.display_type='STICK'
rig.hide_render=True
bake(rig)
part='Grid'
half=int(SIZE/2)
for i in range(-half,half):
    for j in range(-half,half):
        box(i+.5,j+.5,-.063,.993,.993,.12,'floor' if (i+j)%2 else 'tile')
    for s in [-1,1]:
        box(s*1.56,i+.5,.003,.048,.8,.006,'lit' if i%5==0 else 'line')
        box(s*1.7,i,.004,.32 if not i%5 else .65,.042,.008,'lit')
        if i%2==0:
            box(s*.19,i,.005,.48,.085,.01,'line',(0,0,s*.55))
for i in range(4):
    def wall(x,y,z,w,d,h,m):
        a=i*pi/2
        box(x*cos(a)-y*sin(a),x*sin(a)+y*cos(a),z,w,d,h,m,(0,0,a))
    wall(0,15.2,2,30.5,.4,4,'wall')
    for j in range(-14,15,2):
        wall(j,14.995,1.9,1.91,.1,3.54,'floor')
        wall(j,14.92,.21,1.8,.07,.045,'cyan')
        wall(j,14.92,3.45,1.8,.07,.06,'pink')
        if j%4==0: wall(j,14.88,2.25,.25,.14,4.5,'line')
for j,(x,y,w,d,l,h) in enumerate(BLOCKS):
    part='Module %02d'%j
    box(x,y,(l+h)/2,w,d,h-l,'wall',bevel=.055)
    box(x,y,h-.05,w+.01,d+.01,.064,'cyan' if j!=3 else 'pink')
    box(x,y,h-.012,w-.04,d-.04,.024,'line')
    for s in [-1,1]:
        box(x+s*(w/2-.09),y+d/2,(h+l)/2,.06,.02,(h-l)*.74,'lit')
    if j==3: box(x,y,l+.05,w+.01,d+.01,.08,'pink')
def label(txt,p,size,m,angle=pi):
    data=bpy.data.curves.new(txt,'FONT')
    data.body=txt
    data.align_x='CENTER'
    data.align_y='CENTER'
    data.size=size
    data.materials.append(mats[m])
    o=obj(txt,data,stage)
    o.location=p
    o.rotation_euler=(pi/2,0,angle)
label('01   /   M O T I O N     L A B',(0,-14.82,2.1),.76,'cyan')
label('CTRL   /   1.43 M',(4,-.97,1.74),.27,'white')
label('SPACE    + 0.70',(0,-6.65,.34),.22,'lit')
for a in range(3): label('%.2f M'%BLOCKS[a][-1],(-4,-.97-a*3,.2+a*.18),.21,'white')
char=[]
for name,(v,f,c) in parts.items():
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(v,[],f)
    keys=list(dict.fromkeys(c))
    for k in keys: mesh.materials.append(mats[k])
    mesh.polygons.foreach_set('material_index',[keys.index(k) for k in c])
    mesh.update()
    ob=obj(name,mesh,actor if name in bones else stage)
    if name in bones:
        ob.parent=rig
        ob.parent_type='BONE'
        ob.parent_bone=name
        ob.matrix_parent_inverse=Matrix.Translation(-rig.data.bones[name].tail_local)
        char.append(ob)
rig.location=(0,5,0)
for name in ['Orbit','Eyes']:
    cam=obj(name,bpy.data.cameras.new(name),view)
    cam.data.clip_start=.025
scene.camera=bpy.data.objects['Orbit']
for i,s in [(1,'L'),(-1,'R')]:
    anchor=obj('FP'+s,None,view)
    anchor.parent=cam
    for key in ['Sleeve','Hand']:
        o=obj('FP'+key+s,bpy.data.objects[key+s].data,view)
        o.parent=anchor
        o.location=(-.28*i,0,-.879)
        o.hide_render=True
        o.hide_viewport=True
for j,(loc,col,power) in enumerate([((2,1,6),(1,.78,.55),780),((-3,6,3),(.22,.62,1),480),((2,7,3),(1,.09,.38),460)]):
    light=bpy.data.lights.new('Softbox','AREA')
    light.energy=power
    light.color=col
    light.size=4
    o=obj('Softbox',light,stage)
    o.location=loc
    o.rotation_euler=(Vector((0,5,1))-o.location).to_track_quat('-Z','Y').to_euler()
scene.view_settings.view_transform='Standard'
scene.render.engine='BLENDER_WORKBENCH'
area=next(a for a in bpy.context.screen.areas if a.type=='VIEW_3D')
space=area.spaces.active
space.overlay.show_overlays=False
space.show_gizmo=False
for shading in [scene.display.shading,space.shading]:
    shading.light='STUDIO'
    shading.color_type='MATERIAL'
    shading.show_cavity=True
    shading.cavity_type='WORLD'
    shading.show_specular_highlight=False
space.shading.type='SOLID'
space.region_3d.view_perspective='CAMERA'
space.region_3d.view_camera_zoom=16
space.show_region_ui=True
for filename in ('motion.py','control.py'):
    txt=bpy.data.texts.new(filename)
    txt.write(source(filename))
    txt.use_module=False
exec(source('control.py'),{'__name__':'__main__'})
bpy.context.view_layer.update()
if not (D/'Seeker.blend').exists():
    bpy.ops.wm.save_as_mainfile(filepath=str(D/'Seeker.blend'),compress=True)
