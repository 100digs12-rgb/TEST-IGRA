"""Frame-sampled contact checks on evaluated play geometry. Metres, seconds."""
from pathlib import Path
import bpy,sys
import numpy as np
from mathutils import Vector,Matrix
from math import dist
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from view.actors import Cast
from view.animation import chest_pose,hammer_pose,press_pose,arcade_pose,closet_pose
from game.actions import lever_position
from game.session import Game
from game.data import L,STEP,T,EVENTS,ZONES,local,seat,world,BASE
from view.geometry import readprop
from export import save_json
scene=bpy.context.scene
assert bpy.app.background and scene.get('base_build')
O=scene.objects
report={}
def xyz(k):
    return readprop(O[k+'.Geo'].data.vertices,'co').astype('d')
def apply(v,m):
    return v@np.array(m.to_3x3()).T+np.array(m.translation)
def times(seconds):
    yield from np.linspace(0,seconds,round(seconds/STEP)+1)
def machines():
    for key in ('Small','Large'):
        plunger=xyz(key+'.Piston')
        x,z,l,plate,_=L['press'][key]
        track=[];gap=[];minimum=[]
        for t in times(T[key]+T['return_press']):
            parts=press_pose(key,t,.95+t)
            top=parts[key+'.Lever']@Vector((0,0,l))
            if t<=T[key]:track.append(dist(top,lever_position(key,t)[0]))
            pts=apply(plunger,parts[key+'.Piston'])
            gap.append(pts[:,2].max()-plate-.519)
            minimum.append(pts[:,2].min()-plate-.056)
        assert max(track)<.00001 and min(gap)>0 and 0<min(minimum)<.01
        report[key]=dict(samples=len(gap),grip_error_m=max(track),guide_overlap_min_m=min(gap),plate_clearance_m=min(minimum))
    drawer=xyz('Arcade.Drawer');shaft=xyz('Arcade.Needle')
    track=[];overlap=[]
    for u in times(1):
        m=arcade_pose(u,u)
        track.append(apply(drawer,m['Arcade.Drawer'])[:,1].max()+.809)
        overlap.append(1.141-apply(shaft,m['Arcade.Needle'])[:,2].min())
    assert min(track)>0 and min(overlap)>0
    report['Arcade']=dict(samples=len(track),drawer_rail_min_m=min(track),needle_capture_min_m=min(overlap))
def smith():
    head=xyz('Forge.Hammer');blank=xyz('blank0')
    surface=1.515+blank[np.abs(blank[:,0])<.095,2].max()
    forge=xyz('Forge')
    top=forge[(np.abs(forge[:,0]-.852)<.44)&(np.abs(forge[:,1])<.2),2].max()
    bottom=1.515+blank[:,2].min()
    gaps=[apply(head,hammer_pose(t))[:,2].min()-surface for t in EVENTS['hit']]
    assert max(map(abs,gaps+[bottom-top]))<.00002,(gaps,bottom,top)
    report['Forge']=dict(seconds=EVENTS['hit'],head_gap_m=gaps,anvil_gap_m=bottom-top)
def openings():
    lid=xyz('Chest.Lid')
    clasps=[(k,xyz(k)) for k in ('Chest.Lid.Clasp-1','Chest.Lid.Clasp1')]
    rear=[]
    for u in times(1):
        pose=chest_pose(u)
        m=pose['Chest.Lid']
        end=max([apply(lid,m)[:,1].max()]+[apply(v,m@pose[k])[:,1].max() for k,v in clasps])
        rear.append(L['half'][1]-ZONES['Chest'][1]-end)
    assert min(rear)>.08,min(rear)
    report['Chest']=dict(samples=len(rear),rear_clearance_m=min(rear))
    root='Closet.Carcass'
    poses=[closet_pose(t,t,(0,-2.,.84)) for t in times(T['closet'])]
    for k in poses[0]:
        assert np.isfinite(np.array([d[k] for d in poses])).all()
        assert all(m[k].determinant()>0 for m in poses)
        assert k.endswith('Funnel') or np.allclose(poses[0][k],poses[-1][k],atol=.0001),k
    report['Closet']=dict(samples=len(poses),moving_parts=len(poses[0]),duration_s=T['closet'])
def seats():
    rig=O['Seeker']
    joints={}
    for k in ('ShinL','ShinR','BootL','BootR'):
        joints[k]=np.concatenate([readprop(o.data.vertices,'co')+np.array(o.location) for o in O
            if o.type=='MESH' and o.parent==rig and (o.parent_bone==k or o.get('joint')==k)])
    result=[]
    for i in range(5):
        zone,x=seat(i)
        front=xyz(zone+'.Seat'+str(i))[:,1].min()
        c=Cast(scene)
        g=Game(37);g.p.warp([*world(zone,x,-1.03),0,-20]);g.p.first=False
        assert g.seat_start(i)
        g.advance(.7,follow=c.follow)
        samples=[]
        for _ in range(150):
            g.advance(1/60,follow=c.follow);c.pose_actor(g)
            pose=c.player.transforms(Matrix.Identity(4))
            offset=local(zone,g.p.x,g.p.y,g.p.z)[1]
            samples.append(front-offset-max(apply(a,pose[k])[:,1].max() for k,a in joints.items()))
        assert min(samples)>-.001,(i,min(samples))
        result.append(dict(id=i,frames=len(samples),clearance_min_m=min(samples)))
    report['Seats']=result
machines();smith();openings();seats()
print(report)
save_json(BASE/'Review'/'contacts.json',report)
