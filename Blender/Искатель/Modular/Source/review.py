"""Camera tests, four orthographic views and disassembly from evaluated 3D geometry."""
import bpy,sys,math
from mathutils import Vector,Matrix
from pathlib import Path
assert bpy.app.background
D=Path(bpy.data.filepath).parent
OUT=D/'Review'
OUT.mkdir(exist_ok=True)
S=bpy.context.scene
rig=S.objects['Seeker']
c=S.camera
R=S.render
R.resolution_percentage=100
R.image_settings.file_format='PNG'
R.film_transparent=False
def view(angle,aim,size,tilt=0):
    target=Vector((0,0,aim))
    c.location=target+Vector((6*math.sin(angle),-6*math.cos(angle),tilt))
    c.rotation_euler=(target-c.location).to_track_quat('-Z','Y').to_euler()
    c.data.ortho_scale=size
def still(label,width,height):
    R.resolution_x=width;R.resolution_y=height
    R.filepath=str(OUT/(label+'.png'))
    bpy.ops.render.render(write_still=True)
def movie(label,n,w,h):
    R.resolution_x=w;R.resolution_y=h
    R.image_settings.media_type='VIDEO'
    R.image_settings.file_format='FFMPEG'
    R.ffmpeg.format='MPEG4'
    R.ffmpeg.codec='H264'
    R.ffmpeg.constant_rate_factor='HIGH'
    R.ffmpeg.ffmpeg_preset='GOOD'
    R.filepath=str(OUT/(label+'.mp4'))
    S.frame_start=1;S.frame_end=n;R.fps=24
    S.display.render_aa='16'
    bpy.ops.render.render(animation=True)
if 'motion' in sys.argv:
    # Contact shadow in the same flat lighting setup as the programmable character materials.
    discs=[]
    for layer in range(10):
        data=bpy.data.meshes.new('Footfall')
        data.from_pydata([(.605*math.cos(k*math.pi/32),.318*math.sin(k*math.pi/32),0) for k in range(64)],[],[tuple(range(64))])
        obj=bpy.data.objects.new('Footfall',data);S.collection.objects.link(obj)
        obj.location.z=-.004+.00025*layer
        mat=bpy.data.materials.new('Shadow')
        t=.96-.043*layer
        mat.diffuse_color=(.655*t,.632*t,.644*t,1)
        data.materials.append(mat)
        for frame,h in [(1,1),(232,1),(242,.36),(247,.36),(252,1),(289,1)]:
            obj.scale=((1-.076*layer)*h,)*3
            obj.keyframe_insert('scale',frame=frame)
    # Constant distance during the gait. Pull back for the full one-metre arc.
    for j,a,z,size,tilt in [(1,.04,.94,2.25,.25),(37,.45,.93,2.25,.26),(98,1.08,.88,2.19,.3),
      (130,1.35,.86,2.22,.3),(163,.92,.79,2.13,.34),(205,.62,.75,2.13,.35),
      (230,.43,1.39,3.33,.27),(251,.5,1.39,3.33,.27),(279,.31,.94,2.2,.25),(289,.27,.94,2.2,.25)]:
        view(a,z,size,tilt)
        c.keyframe_insert('location',frame=j);c.keyframe_insert('rotation_euler',frame=j);c.data.keyframe_insert('ortho_scale',frame=j)
    movie('Motion',289,848,848)
if 'expressions' in sys.argv:
    view(.1,1.547,.858,.05)
    movie('Expressions',247,848,758)
if 'sample' in sys.argv:
    for frame in [1,49,61,103,112,118,182,193,241,252]:
        S.frame_set(frame)
        view(.6 if frame!=112 else 1.49,.94 if frame!=241 else 1.35,2.2 if frame!=241 else 3.2,.21)
        still('pose%03d'%frame,470,510)
if 'sheets' in sys.argv:
    S.frame_set(1)
    view(0,.925,2.06)
    R.film_transparent=True
    still('isolated',510,800)
    view(math.pi,.925,2.06)
    still('isolated_back',510,800)
    view(-math.pi/2,.925,2.06)
    still('isolated_side',510,800)
    exec(Path(__file__).with_name('compare.py').read_text(encoding='utf8'))
    R.film_transparent=False
    S.world.color=(.676,.653,.644)
    graph=bpy.context.evaluated_depsgraph_get()
    parts=[]
    for o in list(S.objects):
        if o.parent==rig and o.type=='MESH':
            ev=o.evaluated_get(graph)
            data=bpy.data.meshes.new_from_object(ev,preserve_all_data_layers=True,depsgraph=graph)
            parts.append((data,ev.matrix_world.copy(),o.users_collection[0].name[3:],o['joint'],o.name))
    group=bpy.data.collections.new('Planche')
    S.collection.children.link(group)
    bpy.data.collections['Искатель • Modular'].hide_render=True
    def add(data,m):
        o=bpy.data.objects.new('Review • '+data.name,data)
        group.objects.link(o);o.matrix_world=m
        return o
    rotations=[Matrix.Rotation(a,4,'Z') for a in (0,-.7,-math.pi/2,math.pi)]
    for i,rot in enumerate(rotations):
        offset=Matrix.Translation(Vector(([-1.88,-.54,.59,1.79][i],0,0)))
        for data,m,part,bone,name in parts:add(data,offset@rot@m)
    view(0,.925,5.25)
    still('Turnaround',2160,886)
    for o in group.objects:o.hide_render=True
    # Offsets are in camera coordinates. Place pieces around the exposed garments.
    shift={'Очки':(-1.16,.57),'Капюшон':(1.13,.41),'Волосы':(-.03,.53),'Разгрузка':(-1.16,.18),
           'Пояс':(1.16,.23),'Перчатки':(0,-.13),'Ботинки':(0,-.02),'Карманы':(1.01,0)}
    for data,m,part,bone,name in parts:
        x,z=shift.get(part,(0,0))
        left=bone.endswith('L') or '.L' in bone
        if part=='Перчатки':x=.52 if left else -.55
        if part=='Ботинки':x=.42 if left else -.42
        if part=='Карманы':
            if 'Bag' in bone or name.startswith('Sling mount'):x=1.2;z=-.14
            elif 'Pocket' in bone:x=1.18 if left else -1.02;z=-.16
            elif 'Breast' in bone:x=1.45;z=.3
            else:x=-1.24;z=-.17
        if part=='Разгрузка' and name.startswith('Ghost'):x=-1.52
        ang=-.46 if part!='Капюшон' else .67
        add(data,Matrix.Translation(Vector((x,0,z)))@Matrix.Rotation(ang,4,'Z')@m)
    view(0,1.17,3.95,.49)
    still('Assembly',1670,1150)
