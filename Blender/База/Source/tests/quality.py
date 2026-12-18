"""Non-destructive checks on the actual saved geometry, animation and skin."""
import bpy,bmesh,sys,math,json
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from game.data import L,BASE
from view.geometry import readprop
from models.surface import SIZE,DENSITY
from export import save_json
def mesh_stats(m):
    bm=bmesh.new()
    bm.from_mesh(m)
    holes=sum(not e.is_manifold for e in bm.edges)
    crossed=sum(e.is_manifold and not e.is_contiguous for e in bm.edges)
    bm.free()
    pts=readprop(m.vertices,'co').astype('d')
    edge=readprop(m.edges,'vertices',2,'i')
    loops=readprop(m.loops,'vertex_index',1,'i')
    uv=readprop(m.uv_layers.active.uv,'vector',2).astype('d')
    assert np.isfinite(pts).all() and np.isfinite(uv).all()
    m.calc_loop_triangles()
    faces=readprop(m.loop_triangles,'loops',3,'i')
    triangles=loops[faces]
    # Label connected shells and calculate signed volume around a local origin.
    label=np.arange(len(pts))
    for _ in range(50):
        prev=label.copy()
        p,q=label[edge].T
        np.minimum.at(label,p,q)
        np.minimum.at(label,q,p)
        label=label[label]
        if np.array_equal(prev,label):break
    else:raise AssertionError(m.name)
    shells,idx=np.unique(label[triangles[:,0]],return_inverse=True)
    corners=pts[triangles]-pts[shells[idx],None]
    p,q,r=corners.transpose(1,0,2)
    cross=np.cross(q-p,r-p)
    vols=np.bincount(idx,weights=np.einsum('ij,ij->i',p,cross)/6.)
    signed=np.nonzero(vols < -1e-14)[0]
    areas=np.linalg.norm(cross,axis=1)
    a,b,c=uv[faces].transpose(1,0,2)
    u,v=b-a,c-a
    flat=np.abs(u[:,0]*v[:,1]-u[:,1]*v[:,0])
    density=np.sqrt(flat/np.maximum(areas,1e-12))*SIZE
    good=areas>1.e-10
    large=areas>1.e-7
    bad=large & (np.abs(density-DENSITY)>DENSITY*.12)
    return dict(vertices=len(pts),triangles=len(faces),shells=len(vols),
        holes=holes,flipped_edges=crossed,inverted=len(signed),
        inverted_sample=[int(x) for x in shells[signed][:8]],degenerate=int((~good).sum()),
        density_px_per_m=round(float(np.median(density[good])),3),uv_distorted=int(bad.sum()),
        uv_empty=int((good & (flat<1e-14)).sum()),zero_volume=int((np.abs(vols)<1e-14).sum()))

def scene_stats(s):
    missing=[]
    for im in bpy.data.images:
        if im.source=='FILE' and im.filepath and not im.packed_file and not Path(bpy.path.abspath(im.filepath)).is_file():missing.append(im.name)
    modules=[o for o in s.objects if o.name==o.get('module')]
    assert len(modules)==62 and not missing,(len(modules),missing)
    return dict(objects=len(s.objects),modules=len(modules),lights=sum(o.type=='LIGHT' for o in s.objects),
            packed=sum(im.packed_file is not None for im in bpy.data.images),
            missing=missing,metres=s.unit_settings.scale_length,scene=s.name,engine=s.render.engine)

def chef(s):
    from view.actors import Cast
    from view.cook import CookPose
    from game.actions import chef_service,bowl_grip
    rig=s.objects['Cook'];o=s.objects['Chef.Geo']
    assert o.parent==rig and o.modifiers[0].object==rig and rig.parent.name=='Chef'
    vs=o.data.vertices
    weights=[sum(w.weight for w in v.groups) for v in vs]
    assert np.allclose(weights,1.,atol=1.e-5)
    assert all(v.name in rig.pose.bones for v in o.vertex_groups)
    # Compare one rigid vertex of every bone to the independent evaluated deformation.
    points={}
    for v in vs:
        if len(v.groups)==1:
            name=o.vertex_groups[v.groups[0].group].name
            points.setdefault(name,(v.index,v.co.copy()))
    live=Cast(s)
    solver=CookPose(rig)
    max_error=0.;miss=[];grips=[]
    dg=bpy.context.evaluated_depsgraph_get()
    for i in range(3):
        at=[]
        for j in range(225):
            t=min(3.72,j/60)
            opts=(t,i,2,i)
            live.chef.apply(t,service=opts,focus=1)
            root=rig.parent.matrix_world@Matrix.Translation(live.cook.location)
            transforms=live.cook.transforms(root)
            if j in (0,47,63,101,120,136,157,183,195,224):
                solver.apply(t,service=opts,focus=1)
                bpy.context.view_layer.update()
                obj=o.evaluated_get(dg)
                for b,(idx,v) in points.items():
                    err=((obj.matrix_world@obj.data.vertices[idx].co)-(transforms[b]@v)).length
                    if err>.0004:miss.append((b,j,round(err,5)))
                    max_error=max(max_error,err)
            body,bowl,blend,lean=chef_service(t,i,2,i)
            if blend>.998:
                for side,k in [(1,'L'),(-1,'R')]:
                    hand=transforms['Hand.'+k]@Vector((side*1.14,0,1.365))
                    expected=rig.parent.matrix_world@(Vector(bowl)+Vector(bowl_grip(i,side)))
                    at.append(((hand-expected).length,t,k))
        grips.append(dict(size=i,mean_m=round(float(np.mean([m for m,t,k in at])),4),worst=max(at)))
    return dict(bones=len(rig.data.bones),weighted=len(weights),rigid_groups=len(points),
        max_deviation_m=max_error,failed=miss[:4],grip=grips)
def animation(s):
    data=json.loads((BASE/'Animations/clips.json').read_text(encoding='utf8'))
    stats={}
    for it in data['clips']:
        a=bpy.data.actions[it['action']]
        assert len(a.slots)==len(it['parts'])
        curves=0
        for slot in a.slots:
            obj=s.objects[slot.name_display]
            assert obj.animation_data.nla_tracks['База'].strips.get(a.name)
            for curve in a.layers[0].strips[0].channelbag(slot).fcurves:
                pts=readprop(curve.keyframe_points,'co',2)
                assert np.isfinite(pts).all() and len(pts) in (2,it['samples'])
                assert np.all(np.diff(pts[:,0])>0)
                curves+=1
        stats[a.name]=dict(curves=curves,frames=it['samples'])
    return stats
def main():
    s=bpy.context.scene
    report=scene_stats(s)
    print(report,flush=True)
    arg=sys.argv[sys.argv.index('--')+1:][0]
    if arg=='clips':
        report['actions']=animation(s)
        print('Clip curves verified',len(report['actions']))
    if arg=='game':
        report['chef']=chef(s)
        print('Chef',report['chef'],flush=True)
        assert report['chef']['max_deviation_m']<.0004
        assert max(g['worst'][0] for g in report['chef']['grip'])<.025
    if arg=='library':
        rows=report['meshes']={}
        for o in s.objects:
            if o.type=='MESH' and o.data.name not in rows:
                rows[o.data.name]=mesh_stats(o.data)
        fields='triangles shells inverted holes flipped_edges degenerate uv_distorted uv_empty zero_volume'.split()
        totals=report['total']={n:sum(k[n] for k in rows.values()) for n in fields}
        print('Meshes',len(rows),totals)
        for k,r in rows.items():
            issues={n:r[n] for n in fields[2:] if r[n] and n!='uv_distorted'}
            if issues:print(k,issues,r['inverted_sample'][:2])
        assert not any(totals[k] for k in fields[2:]),totals
    save_json(BASE/'Review'/('check-'+arg+'.json'),report)
if __name__=='__main__':main()
