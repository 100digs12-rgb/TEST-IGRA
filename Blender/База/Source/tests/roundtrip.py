"""Read the emitted binary FBX files into a clean temporary Blender database."""
from pathlib import Path
import bpy,sys,json,math,traceback
import numpy as np
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
sys.dont_write_bytecode=True
from export import OUT,BASE,save_json
def read(name):return json.loads((OUT/name).read_text(encoding='utf8'))
def main():
    assert bpy.app.background and not bpy.data.filepath
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s=bpy.context.scene
    report={'version':bpy.app.version_string,'models':{},'clips':{},'failed':[]}
    def inspect(path,expected=None,frames=None):
        s.render.fps=60;s.frame_set(1)
        assert path.read_bytes()[:18]==b'Kaydara FBX Binary'
        result=bpy.ops.wm.fbx_import(filepath=str(path),use_anim=True,anim_offset=0.)
        assert 'FINISHED' in result
        bpy.context.view_layer.update()
        meshes=[o for o in s.objects if o.type=='MESH']
        bones=sum(len(o.data.bones) for o in s.objects if o.type=='ARMATURE')
        stats=dict(objects=len(s.objects),meshes=len(meshes),bones=bones)
        if meshes:
            points=np.array([o.matrix_world@Vector(v) for o in meshes for v in o.bound_box])
            extent=points.max(axis=0)-points.min(axis=0)
            assert np.all(np.isfinite(points)) and .003<max(extent)<60,extent
            stats['dimensions_m']=np.round(extent,4).tolist()
        if expected:
            assert len(meshes)==len(expected['meshes']),(len(meshes),len(expected['meshes']))
            assert bones>=expected['bones'],(bones,expected['bones'])
        if frames:
            assert bpy.data.actions[:],'No animation data'
            curves=[f for a in bpy.data.actions for l in a.layers for t in l.strips for slot in a.slots if t.channelbag(slot) for f in t.channelbag(slot).fcurves]
            stats['samples']=max([len(f.keyframe_points) for f in curves],default=0)
            stats['length']=round(max(a.frame_range[1]-a.frame_range[0] for a in bpy.data.actions),3)
            assert abs(stats['length']+1-frames)<1.02,(stats,frames)
            stats['curves']=len(curves)
            varying=0
            for f in curves:
                pts=f.keyframe_points
                xy=np.empty(2*len(pts),'f')
                pts.foreach_get('co',xy)
                assert np.isfinite(xy).all()
                if len(xy) and np.ptp(xy[1::2])>.0001:varying+=1
            assert varying>0
            stats['varying']=varying
            assert path.read_bytes()==(BASE/'Animations'/path.name).read_bytes()
        return stats
    def handle(path,expected=None,frames=None):
        try:
            row=inspect(path,expected,frames)
            report['clips' if frames else 'models'][path.stem]=row
        except Exception as e:
            report['failed'].append([path.stem,traceback.format_exc()[-380:]])
            print('CHECK',path.stem,str(e),flush=True)
        finally:
            # Remove only the in-memory data just imported into this empty background process.
            assert bpy.app.background and not bpy.data.filepath
            bpy.data.batch_remove(ids=list(s.objects)+list(bpy.data.actions))
            bpy.context.view_layer.update()
    for item in read('Config/modules.json'):handle(OUT/item['file'],item)
    handle(OUT/'Physics'/'Colliders.fbx',dict(meshes=read('Config/physics_boxes.json'),bones=0))
    for item in read('Animations/clips.json')['clips']:handle(OUT/'Animations'/item['file'],frames=item['samples'])
    save_json(BASE/'Review'/'roundtrip.json',report)
    for k in ('Seeker','Chef','Small','Hall'):print(k,report['models'].get(k))
    print('IMPORTED',len(report['models']),len(report['clips']),'ERRORS',len(report['failed']))
    assert not report['failed'],report['failed'][:2]
if __name__=='__main__':main()
