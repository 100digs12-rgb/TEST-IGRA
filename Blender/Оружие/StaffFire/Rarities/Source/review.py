"""Reopen the packed lineup. Review geometry and render without modifying any asset."""
import bpy, math, sys, json
from pathlib import Path
from mathutils import Vector, Euler
from mathutils.bvhtree import BVHTree
base=Path(__file__).resolve().parents[1]
folder=base/'Review'
folder.mkdir(exist_ok=True)
cfg=json.loads((base/'Config/rarities.json').read_text(encoding='utf8'))
bpy.ops.wm.open_mainfile(filepath=str(base/'Lineup.blend'))
scene=bpy.context.scene
scene.frame_set(1)
cols=list(scene.collection.children)
assert len(cols)==4 and not bpy.data.libraries
names=['Common',*cfg['styles']]
loose=[]
for tier,col in zip(names,cols):
    items=[o for o in col.all_objects if o.type=='MESH']
    assert all(o.data.uv_layers.active and o.parent.name=='StaffFire.'+tier for o in items)
    for m in {slot.material for o in items for slot in o.material_slots}:
        tex=m.node_tree.nodes.active
        assert tex.image.packed_file and tex.interpolation=='Closest',m.name
    body=[o for o in items if not o.name.startswith('Искра')]
    points={o:[o.matrix_world@v.co for v in o.data.vertices] for o in body}
    pts=sum(points.values(),[])
    bounds=[(min(p[j] for p in pts),max(p[j] for p in pts)) for j in range(3)]
    print(tier,[round(b-a,4) for a,b in bounds],len(items),sum(len(o.data.loop_triangles) for o in items),flush=True)
    assert abs(bounds[2][0])<1e-5 and abs(bounds[2][1]-2.04)<1e-5
    trees={o.name:BVHTree.FromPolygons(points[o],[list(t.vertices) for t in o.data.loop_triangles],all_triangles=True,epsilon=1e-6) for o in body}
    connected={next(o.name for o in items if o.name.startswith('Клёпаная'))}
    while True:
        new={a for a in trees if a not in connected and any(trees[a].overlap(trees[b]) for b in connected)}
        if not new:break
        connected.update(new)
    loose+=sorted(set(trees)-connected)
    print('Unattached',sorted(set(trees)-connected),flush=True)
    strip=next(o for o in items if o.name.startswith('Кожаная лента'))
    for i,face in enumerate(strip.data.polygons[-2:],2):
        band=next(o for o in items if o.name.split('.')[0]==f'Обруч {i}')
        for k in face.vertices:
            p=points[strip][k]
            hit,normal,_,_=trees[band.name].find_nearest(p)
            assert (hit-p).dot(normal)>.0005
    grip=next(o for o in col.all_objects if o.name.startswith('StaffFire.Grip'))
    if tier=='Common': ref=grip.location.copy()
    assert (grip.location-ref).length<1e-6

cam=bpy.data.cameras.new('Review')
ob=bpy.data.objects.new('Review',cam)
scene.collection.objects.link(ob)
scene.camera=ob
cam.type='ORTHO'
r=scene.render
r.engine='BLENDER_WORKBENCH'
r.resolution_percentage=100
r.image_settings.file_format='PNG'
r.image_settings.color_mode='RGB'
scene.world=bpy.data.worlds.new('Backdrop')
scene.world.color=(.006,.013,.036)
scene.display.render_aa='8'
sh=scene.display.shading
sh.light='STUDIO'
sh.studio_light='paint.sl'
sh.show_specular_highlight=False
def view(name,x,y,scale,z,cx=0,angle=0,tilt=0,mode='TEXTURE'):
    sh.color_type=mode
    ob.rotation_euler=Euler((math.radians(90-tilt),0,math.radians(angle)))
    ob.location=Vector((cx,0,z))+ob.rotation_euler.to_matrix()@Vector((0,0,5))
    r.resolution_x=x
    r.resolution_y=y
    cam.ortho_scale=scale
    r.filepath=str(folder/(name+'.png'))
    if name:bpy.ops.render.render(write_still=True)

if '--movie' in sys.argv:
    cols[0].hide_render=True
    view('',1500,600,2.52,1.675,.405,7,3)
    r.image_settings.media_type="VIDEO"
    r.image_settings.file_format='FFMPEG'
    r.ffmpeg.format='MPEG4'
    r.ffmpeg.codec='H264'
    r.ffmpeg.constant_rate_factor='HIGH'
    r.filepath=str(folder/'Fire.mp4')
    scene.display.render_aa='5'
    bpy.ops.render.render(animation=True)
else:
    view('Lineup',1680,1170,3.28,1.02)
    cols[0].hide_render=True
    view('Heads',1860,746,2.5,1.66,.405)
    view('Heels',1320,310,2.18,.18,.405)
    if '--quick' not in sys.argv:
        view('Wrap',500,730,.40,ref.z,1.215,-27,4)
        view('Back',1290,1140,2.50,1.02,.405,180)
        view('Clay',1300,1230,2.46,1.02,.405,-31,9,'SINGLE')
        for i,col in enumerate(cols[1:],1):
            for other in cols:other.hide_render=other!=col
            x=(i-1.5)*cfg['spacing_m']
            view(names[i],690,1660,2.20,1.02,x)
            view(names[i]+'Profile',340,1250,2.23,1.02,x,90)
            view(names[i]+'Detail',820,960,1.07,1.6,x,25,9)
assert not loose,loose
