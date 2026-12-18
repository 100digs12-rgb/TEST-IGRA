"""Sample the posed cook, both hands and apron along every stock trajectory."""
from pathlib import Path
import bpy,sys,numpy as np
from mathutils import Matrix,Vector
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from game.data import L,BASE,T,phase
from game.actions import chef_service,bowl_grip
from view.cook import CookPose
from view.actors import Skeleton
from view.geometry import readprop
from export import save_json

assert bpy.app.background
O=bpy.context.scene.objects
rig=O['Cook']
live=Skeleton(rig)
solver=CookPose(rig)
solver.rig=live
solver.pose=live.bones
model=O['Chef.Geo']
xyz=readprop(model.data.vertices,'co')
names=[group.name for group in model.vertex_groups]
weights=np.zeros((len(xyz),2))
bones=np.zeros((len(xyz),2),dtype='i')
for v in model.data.vertices:
    for j,w in enumerate(v.groups):
        bones[v.index,j]=w.group;weights[v.index,j]=w.weight
def skin(pose):
    mm=np.array([pose[k] for k in names])[:,:3]
    M=mm[bones[:,0]]*weights[:,0,None,None]+mm[bones[:,1]]*weights[:,1,None,None]
    return np.einsum('ijk,ik->ij',M[:,:,:3],xyz)+M[:,:,3]
def run(name,seconds,opts,frequency):
    max_grip=(0.,0.,'')
    length=round(seconds*frequency)+1
    worst={};depth=0.;under=0.;contact=0
    for t in np.linspace(0,seconds,length):
        kw=opts(t)
        solver.apply(t,**kw)
        pose=live.transforms(Matrix.Translation(live.location))
        v=skin(pose)
        s=kw.get('service')
        if s:
            _,i,stock,ready=s
            _,b,att,_=chef_service(*s)
            if att>.998:
                for side,k in [(1,'L'),(-1,'R')]:
                    hand=pose['Hand.'+k]@Vector((side*1.14,0,1.365))
                    expected=Vector(b)+Vector(bowl_grip(i,side))
                    max_grip=max(max_grip,((hand-expected).length,t,k))
            assert b[2]>=1.019
        # The conservative back edge of either counter or cauldron.
        mask=(v[:,2]<1.019)&(v[:,1]<-.570)&(v[:,0]>-2.31)
        under=min(under,v[:,2].min())
        if not mask.any():continue
        depth=max(depth,-.57-v[mask,1].min())
        contact+=1
        for bi in np.unique(bones[mask,0]):
            ids=mask&(bones[:,0]==bi)
            val=-.57-v[ids,1].min()
            k=names[bi].split('.')[0]
            if k in ('Index','Little','Thumb','Middle','Ring'):k='Finger'
            if k not in worst or worst[k][0]<val:worst[k]=[round(float(val),4),round(float(t),4)]
    print(name,length,round(max_grip[0],4),round(max_grip[1],3),round(under,4),worst,flush=True)
    return dict(frames=length,grip=max_grip,below_floor_m=under,behind_lip_m=depth,violations=contact,parts=worst)

quick='fast' in sys.argv
frequency=15 if quick else 60
report={}
report['idle']=run('idle',3.37,lambda t:dict(),frequency)
report['greet']=run('greet',3.57,lambda t:dict(focus=phase(t,0,.68),travel=3.87*phase(t,0,3.57)),frequency)
for i in range(3):
    for j in range(3):
        key='serve%d_to_row%d'%(i,j)
        report[key]=run(key,T['serve'],lambda t:dict(service=(t,i,2-j,i+3*j),focus=1),frequency)
if not quick:
    save_json(BASE/'Review'/'service.json',report)
    for k,row in report.items():
        assert row['grip'][0]<.025 and row['below_floor_m']>-.001 and not row['violations'],(k,row)
