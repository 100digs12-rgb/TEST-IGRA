"""Hand targets measured on the actual item sockets and machine handles."""
from math import *
from mathutils import Vector,Matrix,Euler
from game.data import L,R,T,world,phase,cap,EVENTS,between
from game.actions import lever_position
from view.animation import ROOT,pop,mat
PALM_Z=.773
def body_grip(skeleton,sides,p,it):
    """Solve both arms from the actual bone rest frames. All points are player-local."""
    from view.animation import carry_local
    from view.cook import solve
    root=carry_local(p,it)
    held=it['kind']
    pose=skeleton.transforms(Matrix.Identity(4))
    for sign,side in sides:
        if held=='potion' and sign>0:continue
        dx,y,z={'blank':(.24,-.016,-.026),'soup':(L['radii'][it['i']%3]+.013,.0,.059),
                'soul':(.167,0.,-.037),'relic':(.169,0.,.047),'potion':(-.088,.03,.105)}[held]
        goal=root@Vector((sign*dx,y,z))
        arm,fore,hand=['Arm'+side,'Sleeve'+side,'Hand'+side]
        ba,bf,bh=[skeleton.bones[key].bone for key in (arm,fore,hand)]
        start=pose[arm]@ba.head_local
        length=bh.head_local.z-PALM_Z
        ray=(goal-start).normalized()
        elbow,wrist=solve(start,goal-ray*length,Vector((sign*.557,.41,-.754)),ba.length,bf.length)
        parent=pose[skeleton.parent[arm]].to_quaternion()
        for key,bone,direction in ((arm,ba,elbow-start),(fore,bf,wrist-elbow),(hand,bh,goal-wrist)):
            world=(bone.tail_local-bone.head_local).rotation_difference(direction)
            rest=skeleton.rest[key].to_quaternion()
            local=rest.inverted()@parent.inverted()@world@rest
            joint=skeleton.bones[key]
            joint.rotation_euler=local.to_euler(joint.rotation_mode)
            parent=world
        pose_fingers(skeleton,side,sign,.66 if held=='soup' else .79)

def palm_basis(cam,point,facing,i,elbow=None):
    inv=cam.inverted()
    center=inv@Vector(point)
    if elbow is None:
        back=max(.0,-center.z-.71)
        elbow=Vector((-i*(.333+.45*back),-.477-.478*back,-.184-.391*back))
    z=(Vector(elbow)-center).normalized()
    x=-i*(inv.to_3x3()@Vector(facing)).normalized()
    y=z.cross(x).normalized()
    x=y.cross(z).normalized()
    basis=Matrix((x,y,z)).transposed().to_4x4()
    basis.translation=center
    return cam@basis@Matrix.Translation((-i*.164,0,-PALM_Z))

def target(g,cam,i,poses,objects):
    d=g.action or {}
    name=d.get('name')
    sec=d.get('t',0)
    pull=g.pulling
    loc=None
    def hold(position,local,normal,amount=1.,flex=.78):
        return palm_basis(cam,position@Vector(local),position.to_3x3()@Vector(normal),i),amount,flex
    # Sleeve, glove, palm and phalanges stay individually rigged.
    if pull:
        t=g.machines[pull]['t']
        u=1-phase(t,T[pull],T[pull]+.136)
        if i<0 or pull=='Large':
            lever=poses[pull+'.Lever']
            length=L['press'][pull][2]
            relative=length+(.012 if i<0 else -.134)
            return hold(lever,(-i*(.087 if pull=='Small' else .097),-.031,relative),(i,.397,.0),u,1.19)
        return None
    if name=='revive' and i<0:
        u=pop(sec,.017,.444,.512,.765)
        return hold(poses['Arcade.Needle'],(.031,-.108,.211),(-1,.03,-.39),u,.58)
    if name=='forge':
        if 'Cut' in objects and i<0:
            return hold(objects['Cut'],(.119,-.064,.014),(-1,.42,.0),phase(sec,.11,.375),.81)
        if i<0 and sec>2.279:
            return hold(poses['Forge.Hammer'],(.038,-.007,-.233),(-.98,.02,.1),pop(sec,2.273,2.456,3.994,4.15),1.09)
        if 'OnAnvil' in objects:
            return hold(objects['OnAnvil'],(-i*.361,-.074,.042),(i*.27,.698,.46),1-phase(sec,2.217,2.559),.80)
    if 'Placing' in objects or name=='insert':
        obj=objects['Placing' if 'Placing' in objects else 'Soul']
        it=d['item']
        u=1-phase(sec,d['duration']*.51,d['duration'])
    elif 'Carry' in objects:
        obj=objects['Carry']
        it=d['item'] if name in ('drink','pour') else g.held
        u=1.
    else:return None
    if not it:return None
    k=it['kind']
    if k=='blank':return hold(obj,(-i*.342,-.064,-.039),(i*.08,.394,.91),u,.89)
    if k=='soup':
        if name=='drink':
            if i==1:u*=1-phase(sec,0,.172)
            else:u*=1-phase(sec,.767,.928)
        r=L['radii'][it['i']]
        return hold(obj,(-i*(r+.004),-.019,r*.233),(i*.794,.134,.693),u,.64)
    if k=='relic':return hold(obj,(-i*.166,-.044,.019),(i,.252,.699),u,.858)
    if k=='potion':
        if name=='pour':
            if i==1:
                if 'Cork'in objects:return hold(objects['Cork'],(-.036,-.018,.006),(1,.114,.133),1-phase(sec,.207,.396),.84)
                return hold(obj,(-.043,-.021,.39),(1,.275,.023),phase(sec,0,.146),.83)
            else:u*=1-phase(sec,1.008,1.2)
        return hold(obj,(-i*.164,-.03,.095 if i<0 else .143),(i,.14,.23),u,.694)
    if k=='soul':return hold(obj,(-i*.157,-.025,-.03),(i,.061,.46),u,.747)
    return None

def pose_fingers(skeleton,s,i,grip,needle=False):
    for j,key in enumerate(('Thumb','Index','Middle','Ring','Little')):
        for n in range(2 if j==0 else 3):
            bone=skeleton.bones[key+'.'+s+str(n)]
            amount=.011 if needle and j==1 else grip
            flex=amount*(.68+.12*j+.067*n) if j else amount*(-.013+.31*n)
            bone.rotation_euler=(.054*(j-2.5) if n==0 else 0,i*flex,.034*i*n)
