"""Broad-phase bounds then triangle intersections between independent fixtures and stored objects."""
from pathlib import Path
import bpy,sys
import numpy as np
from itertools import combinations
from mathutils.bvhtree import BVHTree
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from game.data import BASE,ZONES,L,grid
from view.geometry import readprop
from export import save_json

assert bpy.app.background and Path(bpy.data.filepath).stem=='Библиотека'
O=bpy.context.scene.objects
assert all(k in O for k in ZONES)
dg=bpy.context.evaluated_depsgraph_get()

def mesh(o):
    m=o.data
    m.calc_loop_triangles()
    return readprop(m.vertices,'co').astype('d'),readprop(m.loop_triangles,'vertices',3,'i')

def fixture(key):
    verts=[];indices=[];count=0
    for ob in O[key].children_recursive:
        if ob.type!='MESH':continue
        obj=ob.evaluated_get(dg)
        v,idx=mesh(obj)
        M=np.array(obj.matrix_world)
        verts.append(v@M[:3,:3].T+M[:3,3])
        indices.append(idx+count)
        count+=len(v)
    pts=np.concatenate(verts)
    return pts.min(0),pts.max(0),tree(pts,np.concatenate(indices))

def tree(pts,faces):
    return BVHTree.FromPolygons(pts.tolist(),faces.tolist(),all_triangles=True)

def fixtures():
    nodes={k:fixture(k) for k in ZONES}
    pairs=0;hits={}
    for a,b in combinations(nodes,2):
        pairs+=1
        lo,hi,bvh=nodes[a]
        lo2,hi2,other=nodes[b]
        region=np.minimum(hi,hi2)-np.maximum(lo,lo2)
        if min(region)<0:continue
        crossing=bvh.overlap(other)
        if crossing:
            hits[a+' / '+b]=dict(triangle_contacts=len(crossing),shared_box_m=region.round(5).tolist())
    return dict(modules=len(nodes),pairs=pairs,contacts=hits)

def shelf(key,items,board,divider):
    n,m,dx,dz,b,y=L['slots'][key]
    pts,idx=mesh(O[key+'.Geo'])
    fixture_tree=tree(pts,idx)
    checks=0;obstructions=[];margins=[]
    for a in items:
        v,f=mesh(O[a+'.Geo'])
        radius=max(abs(v[:,0]))
        assert abs(v[:,2].min())<1.e-6
        margins.append([dx-2*radius,dx*.5-radius-.5*divider,dz-board-v[:,2].max()])
        for i in range(n*m):
            socket=grid(key,i)
            assert np.allclose(O[key+'.Socket'+str(i)].location,socket)
            # Ignore intentional seating on the 0.6 mm pad. Any other contact must be examined.
            pos=v+socket
            hit=fixture_tree.overlap(tree(pos,f))
            if hit:
                obstructing=[j for j,t in hit if pts[idx[j],2].max()>socket[2]+.001]
                if obstructing:obstructions.append([a,i,len(obstructing)])
            checks+=1
    beside,edge,above=np.min(margins,axis=0)
    return dict(items=items,positions=n*m,checks=checks,item_gap_x_m=beside,
                side_margin_m=edge,headroom_m=above,obstructions=obstructions)

report=dict(fixtures=fixtures(),
    Stores=shelf('Stores',['soup'+str(i) for i in range(3)]+['potion'+str(i) for i in range(5)],.084,0),
    Relics=shelf('Relics',['relic'+str(i) for i in range(3)],.062,.035))
save_json(BASE/'Review'/'interfaces.json',report)
print(report)
expected={'Carpet / Sofa','Carpet / ChairL','Carpet / ChairR','Carpet / Table',
          'Bench / Small','Bench / Large'}
assert set(report['fixtures']['contacts'])==expected,report['fixtures']
for key in ('Stores','Relics'):
    assert min(report[key][k] for k in ('item_gap_x_m','side_margin_m','headroom_m'))>.01
    assert not report[key]['obstructions']
