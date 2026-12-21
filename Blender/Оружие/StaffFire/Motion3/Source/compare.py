"""One self-contained file with a four-up view and the four editable source scenes."""
from pathlib import Path
import bpy,json,sys
from mathutils import Vector, Matrix, Euler
base=Path(__file__).resolve().parents[1]
cfg=json.loads((base/'Config/motion.json').read_text(encoding='utf8'))
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
s.name='00   /   Четыре посоха'
s.world=bpy.data.worlds.new('Зал')
s.world.color=(.006,.012,.026)
s.render.engine='BLENDER_WORKBENCH'
s.view_settings.view_transform='Standard'
s.render.resolution_x,s.render.resolution_y=1600,970
s.render.resolution_percentage=100
s.render.fps=cfg['fps']
s.frame_end=round(cfg['duration_s']*s.render.fps)
s.sync_mode='FRAME_DROP'
cam=bpy.data.objects.new('Сравнение',bpy.data.cameras.new('Сравнение'))
s.collection.objects.link(cam)
s.camera=cam
cam.location=(0,0,42)
cam.data.type='ORTHO'
cam.data.ortho_scale=22
def ink(name,rgb):
    m=bpy.data.materials.new(name)
    m.diffuse_color=(*rgb,1)
    return m
def card(x,y,w,h,material):
    m=bpy.data.meshes.new('Плашка')
    m.from_pydata([(x+i*w/2,y+j*h/2,24) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]],[],[(0,1,2,3)])
    m.materials.append(material)
    s.collection.objects.link(bpy.data.objects.new(m.name,m))
def vectors(block,key,t):
    bags=block.animation_data.action.layers[0].strips[0].channelbags
    bag=next(b for b in bags if b.slot_handle==block.animation_data.action_slot_handle)
    return [c.evaluate(t) for c in bag.fcurves if c.data_path==key]
names=['ОБЫЧНЫЙ','РЕДКИЙ','ЭПИЧЕСКИЙ','ЛЕГЕНДАРНЫЙ']
font=bpy.data.fonts.load('C:/Windows/Fonts/segoeuib.ttf')
panel=ink('Чернила',(.003,.006,.014))
paper=ink('Текст',(.84,.9,1))
card(0,0,.045,14,panel)
for i,tier in enumerate(cfg['tiers']):
    with bpy.data.libraries.load(str(base/(tier+'.blend')),link=False) as (src,dst):
        dst.scenes=src.scenes
    sc=dst.scenes[0]
    sc.name=f'0{i+1}   /   '+names[i]
    group=bpy.data.collections.new(tier)
    for col in sc.collection.children: group.children.link(col)
    inst=bpy.data.objects.new(tier,None)
    inst.instance_type='COLLECTION'
    inst.instance_collection=group
    inst.rotation_mode='QUATERNION'
    s.collection.objects.link(inst)
    x=5.5 if i%2 else -5.5
    y=3.334 if i<2 else -3.334
    strip=y+2.99
    color=ink(tier,[(.12,.62,1),(.2,1,.31),(.76,.24,1),(1,.51,.056)][i])
    card(x,strip,11,.70,panel)
    card(x-5.13,strip,.064,.30,color)
    for label,dx,mat,align in [(names[i],-4.9,color,'LEFT'),(cfg['ultimates'][i]['title'],5,paper,'RIGHT')]:
        text=bpy.data.curves.new(label,'FONT')
        text.body=label
        text.font=font
        text.size=.41
        text.align_x=align
        text.align_y='CENTER'
        text.materials.append(mat)
        ob=bpy.data.objects.new(label,text)
        s.collection.objects.link(ob)
        ob.location=(x+dx,strip,24.1)
    # Recreate the projection of each animated camera without touching its action.
    c=sc.camera
    for f in range(1,s.frame_end+1):
        rotation=Euler(vectors(c,'rotation_euler',f)).to_quaternion().inverted()
        factor=9.65/vectors(c.data,'ortho_scale',f)[0]
        offset=rotation@Vector(vectors(c,'location',f))
        inst.location=(x-factor*offset.x,y-.32-factor*offset.y,0)
        inst.rotation_quaternion=rotation
        inst.scale=(factor,)*3
        for key in ('location','rotation_quaternion','scale'): inst.keyframe_insert(key,frame=f)
    if i==0:
        for mark in sc.timeline_markers:s.timeline_markers.new(mark.name.split(' • ')[0],frame=mark.frame)
for area in bpy.context.screen.areas:
    if area.type!='VIEW_3D':continue
    space=area.spaces.active
    space.overlay.show_overlays=False
    space.region_3d.view_perspective='CAMERA'
    space.region_3d.view_camera_zoom=16
    space.shading.background_type='WORLD'
    for sh in (space.shading,s.display.shading):
        sh.light='STUDIO'
        sh.studio_light='paint.sl'
        sh.type='SOLID'
        sh.color_type='TEXTURE'
        sh.show_specular_highlight=False
s.frame_set(784)
s.use_preview_range=True
s.frame_preview_start=531
s.frame_preview_end=s.frame_end
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(base/'Showcase.blend'),compress=True)
for f,label in [(784,'Ultimates'),(610,'Attack'),(737,'Windup')]:
    s.frame_set(f)
    s.render.filepath=str(base/'Review'/(label+'.png'))
    bpy.ops.render.render(write_still=True)
