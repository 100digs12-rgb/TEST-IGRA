"""Evaluate the complete loop on the dependency graph, then render the animated close-up."""
from pathlib import Path
import bpy, json
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import numpy as np
base=Path(__file__).resolve().parents[1]
folder=base/"Review"
folder.mkdir(exist_ok=True)
cfg=json.loads((base/"Config/staff.json").read_text(encoding="utf-8"))
scene=bpy.context.scene
flames=[o for o in scene.objects if o.type=="MESH" and o.data.shape_keys]
sparks=[o for o in scene.objects if o.name.startswith("Искра")]
assert len(flames)==len(cfg['idle']['tongues']) and len(sparks)==cfg["idle"]["embers"]
assert scene.frame_end==cfg['idle']['fps']*cfg['idle']['seconds']
cup=bpy.data.objects["Клёпаная чашка"]
def points(o):
    obj=o.evaluated_get(bpy.context.evaluated_depsgraph_get())
    return [obj.matrix_world@v.co for v in obj.data.vertices]
def tree(o,pts):
    return BVHTree.FromPolygons(pts,[list(t.vertices) for t in o.data.loop_triangles],all_triangles=True)
bowl=tree(cup,points(cup))
samples=[]
heights=[]
bad=[]
for frame in range(1,scene.frame_end+2):
    scene.frame_set(frame)
    pts={o:points(o) for o in flames}
    meshes={o:tree(o,pts[o]) for o in flames}
    assert abs(sum(s.value for s in flames[0].data.shape_keys.key_blocks[1:])-1)<1e-5
    for o,t in meshes.items():
        if not t.overlap(bowl):
            bad.append((frame,o.name))
    assert meshes[bpy.data.objects["Пламя • поток"]].overlap(bowl)
    heights.append(max(v.z for p in pts.values() for v in p))
    samples.append(np.array([tuple(v) for p in pts.values() for v in p]+[tuple(v) for o in sparks for v in points(o)]))
print('LOOP',len(samples)-1,'frames',min(heights),max(heights),'max error',abs(samples[0]-samples[-1]).max(),'unattached',len(bad),bad[:6],flush=True)
assert np.allclose(samples[0],samples[-1],atol=1e-6)
assert max(heights)-min(heights)>.03
assert not bad
if "--test" in __import__("sys").argv: raise SystemExit(0)
scene.frame_set(1)
camera=bpy.data.cameras.new("Fire")
ob=bpy.data.objects.new('Fire',camera)
scene.collection.objects.link(ob)
scene.camera=ob
ob.location=(.55,-3,1.93)
ob.rotation_euler=(Vector((0,0,1.77))-ob.location).to_track_quat('-Z','Y').to_euler()
camera.type='ORTHO'
camera.ortho_scale=.88
r=scene.render
r.engine='BLENDER_WORKBENCH'
r.resolution_percentage=100
r.resolution_x=720
r.resolution_y=920
scene.world=bpy.data.worlds.new("Background")
scene.world.color=(.006,.013,.036)
scene.display.render_aa='5'
s=scene.display.shading
s.light='STUDIO'
s.studio_light='paint.sl'
s.color_type='TEXTURE'
s.show_specular_highlight=False
r.image_settings.media_type="VIDEO"
r.image_settings.file_format='FFMPEG'
r.ffmpeg.format='MPEG4'
r.ffmpeg.codec='H264'
r.ffmpeg.constant_rate_factor='HIGH'
r.filepath=str(folder/'Fire.mp4')
bpy.ops.render.render(animation=True)
