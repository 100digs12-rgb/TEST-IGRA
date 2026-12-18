import bpy
from math import sin,cos,pi,atan2,acos
ACTIONS=('01 Idle','02 Walk','03 Sprint','04 Crouch','05 Jump')
L=.35
# Rotation XYZ in radians. All rest bone axes match world axes.
def pose(mode,u):
    p=2*pi*u
    run,low,jump=mode==2,mode==3,mode==4
    moving=mode in (1,2,3) and u<=1
    stride=(.35,.49,.24)[mode-1] if moving else 0
    lift=(.24 if run else .125 if not low else .075)
    air=sin(pi*u) if jump else 0
    depth=.41 if low else 0
    lean=.58 if low else .3 if run else .11 if moving else .035
    lean+=air*.19
    bob=-(.045 if run else .022)*cos(2*p) if moving else .009*sin(p)
    z=.80-depth+bob
    if moving: z-=.115 if run else .071 if not low else 0
    twist=sin(p)*(.15 if run else .085) if moving else .018*sin(p)
    out={'Hip':(0,0,0),'Chest':(lean,0,twist),'Head':(-lean*.84,.017*cos(p),-twist*.8)}
    for side,i in [('L',1),('R',-1)]:
        phase=(u+(0 if i==1 else .5))%1
        contact=.40 if run else .5
        flight=min(1,phase/(1-contact))
        a=(cos(pi*flight) if flight<1 else -1+2*(phase-1+contact)/contact) if moving else 0
        swing=sin(pi*flight) if moving else 0
        dy=stride*a+depth*.46-air*i*.23
        foot=.105+lift*swing+air*(.21+.09*i)
        dz=z-foot
        bend=acos(min(1,max(0,(dy*dy+dz*dz)**.5/(2*L))))
        thigh=atan2(dy,dz)-bend
        out['Thigh'+side]=(thigh,0,0)
        out['Shin'+side]=(2*bend,0,0)
        out['Boot'+side]=(-thigh-2*bend+.32*swing+.29*air,0,0)
        out['Arm'+side]=(.13-lean*.55-a*(.85 if run else .51)+air*i*.94,-i*(.18+air*.45),0)
        out['Sleeve'+side]=(-(.42+(.84 if low else .76 if run else .22 if moving else 0)+air*.4),0,0)
        out['Hand'+side]=(.14,0,0)
    return out,(0,depth*.46,z-.8)

def bake(rig):
    for b in rig.pose.bones: b.rotation_mode='XYZ'
    rig.animation_data_create()
    for mode,name in enumerate(ACTIONS):
        act=bpy.data.actions.get(name) or bpy.data.actions.new(name)
        act.use_fake_user=True
        rig.animation_data.action=act
        for frame in range(0,51 if mode==3 else 49,2):
            rots,loc=pose(mode,frame/48)
            for key,angles in rots.items():
                bone=rig.pose.bones[key]
                bone.rotation_euler=angles
                bone.keyframe_insert('rotation_euler',frame=frame+1,group=key)
            hip=rig.pose.bones['Hip']
            hip.location=loc
            hip.keyframe_insert('location',frame=frame+1,group='Hip')
    rig.animation_data.action=None
    for b in rig.pose.bones:
        b.location=(0,0,0)
        b.rotation_euler=(0,0,0)
