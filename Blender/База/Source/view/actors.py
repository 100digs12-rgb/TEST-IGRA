"""Forward kinematics driven by the original Refit3 controller.
Pose mirrors allow concurrent preview and play without writing into user actions.
"""
from math import *
from mathutils import Matrix, Vector,Euler,Quaternion
from types import SimpleNamespace
import bpy
from game.data import L,R,cap,wrap,radians,front,phase,eye,seat,world,local,between,mix,ZONES
from game.space import wall_range
from view.cook import CookPose
from view.gpu_tools import mat,camera

I=Matrix.Identity(4)
class Bone(dict):
    def __init__(self,b):
        self.bone=b.bone
        self.name=b.name
        self.location=Vector()
        self.rotation_mode=b.rotation_mode
        self.rotation_quaternion=Quaternion()
        self.rotation_euler=(0,0,0)
        self.scale=(1,1,1)
    @property
    def rotation_euler(self):
        return self._angle
    @rotation_euler.setter
    def rotation_euler(self,value):
        self._angle=Euler(value,'XYZ' if self.rotation_mode=='QUATERNION' else self.rotation_mode)
    @property
    def matrix_basis(self):
        rotation=self.rotation_quaternion if self.rotation_mode=='QUATERNION' else Euler(self.rotation_euler,self.rotation_mode)
        return Matrix.LocRotScale(Vector(self.location),rotation,Vector(self.scale))
class Skeleton:
    def __init__(self,rig):
        self.location=(0,0,0)
        self.parent={b.name:b.parent.name if b.parent else None for b in rig.data.bones}
        self.rest={b.name:b.matrix_local.copy() for b in rig.data.bones}
        self.inv={k:v.inverted() for k,v in self.rest.items()}
        self.bones={b.name:Bone(b) for b in rig.pose.bones}
        self.pose=SimpleNamespace(bones=self.bones.values())
    def update_tag(self):pass
    def transforms(self,root,subset=None):
        pose={}
        for name,parent in self.parent.items():
            if subset is not None and name not in subset:continue
            base=pose.get(parent,root)
            pose[name]=base@self.rest[name]@self.bones[name].matrix_basis@self.inv[name]
        return pose

class Cast:
    def __init__(self,scene):
        self.player=Skeleton(scene.objects['Seeker'])
        self.player.pose.bones=self.player.bones
        self.cook=Skeleton(scene.objects['Cook'])
        self.chef=CookPose(scene.objects['Cook'])
        self.chef.rig=self.cook
        self.chef.pose=self.cook.bones
        self.fp={s:{o['joint'] for o in scene.objects if o.name.startswith('FP.') and o.parent.name=='FP'+s} for s in 'LR'}
        self.anchors={s:next(o.matrix_parent_inverse.copy() for o in scene.objects if o.name.startswith('FP.') and o.parent.name=='FP'+s) for s in 'LR'}
        ns={'Matrix':Matrix,'bpy':bpy,'Vector':Vector}
        for part in ('settings','animate'):
            text=bpy.data.texts['Refit3.'+part+'.py']
            exec(compile(text.as_string(),text.name,'exec'),ns)
        self.pose=ns['pose_state']
        self.follow=ns['Follow']()
        self.sides=ns['SIDES']
        self.blink=0.
        self.chest=None
        self.seat=0.
        self.cloth=self.cloth_speed=0.
        self.last=0.
    def chef_pose(self,g):
        t=g.now
        p=g.p
        x,y,z=local('Chef',*eye(p))
        service=g.service
        # The service aisle is kept clear of both end panels.
        travel=3.87*phase(t%20,4.78,8.35)*(1-phase(t%20,12.875,16.27))
        near=phase(4.64-abs(y),0,1.56)*phase(3.2-abs(z-1.6),0,2.)
        if near:travel=mix(travel,cap(x,-1.24,5.86),near*.832)
        if service:
            s=service
            service=(s['t'],s['i'],s['stock'],s['slot'])
        dt=cap(t-self.last,0,.108)
        self.last=t
        for _ in range(5):
            self.cloth_speed+=((.29*sin(5.3*t)+sin(8.82*t)*bool(service)-self.cloth)*81-10*self.cloth_speed)*dt*.2
            self.cloth+=self.cloth_speed*dt*.2
        look=atan2(x-travel,max(.2,-y))*near
        self.chef.apply(t,service,near,look,max(0,g.chef_react),max(0,-g.chef_react),travel,self.cloth)
        return self.cook.transforms(mat(ZONES['Chef'][:3],(0,0,radians(ZONES['Chef'][3])))@mat(self.cook.location))

    def pose_actor(self,g,preview=False):
        p=g.p
        d=g.action or {}
        k=d.get('name')
        self.seat=0.
        if g.seated is not None:
            self.seat=1.
            if k in ('sit','stand'):
                a=phase(d['t'],0,d['duration'])
                self.seat=(a if k=='sit' else 1-a)
        if preview:self.seat=0.
        flex=sin(pi*p.land/.19)+(.75*(1-p.prep/.1) if p.prep else 0)
        args=(p.phase%1,p.move,p.run,p.low,p.air,p.vz/6,flex)
        if preview:args=(0,)*7
        self.pose(self.player,self.follow,p.time,*args)
        bones=self.player.bones
        self.blink=bones['Face']['BlinkL']
        if self.seat:
            q=self.seat
            def change(bone,xyz):
                b=bones[bone]
                b.rotation_euler=between(b.rotation_euler,xyz,q)
            bones['Hip'].location=Vector(between(bones['Hip'].location,(.008*sin(g.now*1.304),.024,-.142+.006*sin(g.now*1.96)),q))
            change('Chest',(-.114+.024*sin(g.now*1.96),.024,.0))
            change('Head',(.13-p.pitch*.23,.056*sin(g.now*1.41),wrap(p.yaw-g.sit_yaw)*.51))
            for i,s in self.sides:
                change('Thigh'+s,(-1.503,0,-.087*i))
                swing=.044*sin(g.now*2.7+i*.79)
                change('Shin'+s,(1.53+swing,0,0))
                change('Boot'+s,(-.051-.45*swing,0,.046*i))
                change('Arm'+s,(-.256,0,-.231*i))
                change('Sleeve'+s,(-1.067,i*.48,0))
                change('Hand'+s,(.072,i*.236,i*.163))
        elif not preview and k=='closet':
            t=d['t']
            q=phase(t,.308,.707)*(1.-phase(t,2.38,2.892))
            bones['Chest'].rotation_euler=(.182*q,.02,.0)
            for i,s in self.sides:
                bones['Arm'+s].rotation_euler=(-.8*q,.0,-i*(.18+q*(.88+.264*sin(t*16.5+i))))
                bones['Sleeve'+s].rotation_euler=(-.227-.53*q,.0,.0)
                bones['Thigh'+s].rotation_euler=(-.58*q+i*q*.3*sin(t*18.),0,-i*.223*q)
                bones['Shin'+s].rotation_euler=(.72*q,0,0)
        elif not preview and g.held and not g.concealed and not p.first and not d:
            from view.grip import body_grip
            body_grip(self.player,self.sides,p,g.held)
        elif not preview and ((g.held and not g.concealed) or k in ('drink','pour','place','insert')):
            for i,s in self.sides:
                bones['Arm'+s].rotation_euler=(-.74,0,-.132*i)
                bones['Sleeve'+s].rotation_euler=(-.982,.167*i,0)
                bones['Hand'+s].rotation_euler=(.334,.15*i,.176*i)
        return self.player

    def body(self,g,preview=False):
        p=g.p
        yaw=p.yaw
        if g.seated is not None:yaw-=wrap(yaw-g.sit_yaw)*self.seat
        root=mat((p.x,p.y,p.z),(0,0,yaw))
        return self.player.transforms(I if preview else root)

    def hands(self,g,cam,poses,objects):
        from view.grip import target,pose_fingers
        p=g.p
        d=g.action or {}
        act=d.get('name');t=d.get('t',0)
        held=(d['item'] if act in ('drink','pour','insert','place') else None if g.concealed else g.held)
        two=held and held['kind'] in ('soup','blank')
        b=phase(t,.036,.529)*(1-phase(t,.66,.97)) if act=='drink' else 0.
        drink=phase(t,.05,.472)*(1-phase(t,.996,1.395)) if act=='pour' else 0.
        angles={}
        for i,s in self.sides:
            # The first-person forearm has a separate camera anchor in Refit3.
            self.player.bones['Sleeve'+s].rotation_euler=(0,0,0)
            shift=i*p.move*cos(2*pi*p.phase)
            a=sin(g.now*2.)*.007
            hit=sin(pi*cap(g.attack_delay/.183)) if i<0 else 0.
            grip=float(bool(held and (two or i<0)))
            if act in ('place','insert'):
                grip*=1-phase(t,.0,d['duration'])
            loc=(-i*(.359-.069*grip-.068*hit),-.391+.024*shift+.041*p.air+.037*grip+a+hit*.154,-.352-.024*shift+.026*grip-.176*hit)
            rot=(.431+.086*shift+.12*p.air+.084*grip+.029*hit+.177*b+.216*drink*grip,-i*(.478+.269*grip),-i*(.092+.048*grip))
            if self.seat:
                loc=between(loc,(-i*.251,-.496,-.209),self.seat)
                rot=between(rot,(.043,-i*.18,0),self.seat)
            basis=cam@mat(loc,rot)@mat(rot=(0,0,i*(.923-.811*grip)))@self.anchors[s]
            approach=target(g,cam,i,poses,objects)
            if approach:
                contact,u,flex=approach
                self.player.bones['Hand'+s].rotation_euler=(0,0,0)
                pose_fingers(self.player,s,i,flex,act=='revive')
                pivot=Matrix.Translation((i*.164,0,.773))
                basis=(basis@pivot).lerp(contact@pivot,u)@pivot.inverted()
            else:
                pose_fingers(self.player,s,i,.433+.13*hit+.04*sin(p.time*1.666))
            bones=self.player.transforms(basis,self.fp[s])
            root=bones['Sleeve'+s]
            elbow=(cam.inverted()@root)@Vector((.164*i,0,1.008))
            offscreen=max(0.,elbow.y-.648*elbow.z+.172)
            delta=Vector((-i*.369,-.82,.451))*offscreen
            joint=root.copy()
            joint.translation+=cam.to_3x3()@delta
            bones['Elbow'+s]=joint
            angles.update(bones)
        return angles

def action_camera(g,settings,sit):
    p=g.p
    loc=Vector(eye(p))
    loc.z-=.304*sit
    cam=mat(loc,(pi/2+p.pitch,0,p.yaw+pi))
    d=g.action or {}
    name=d.get('name')
    if not p.first and name=='closet':
        # Keep watching the doors even when the actor has entered the wardrobe.
        return camera(world('Closet',1.31,-4.27,1.964),world('Closet',0,-.389,1.494)),False
    if not p.first and g.seated is not None:
        zone,x=seat(g.seated)
        drift=.418*sin(wrap(p.yaw-g.sit_yaw))
        offset=(.85 if x<=0 else -.85)+drift
        return camera(world(zone,x+offset,-2.41,1.221),world(zone,x,-.33,.911)),False
    close_up=g.pulling or name in ('forge','insert','revive','auto','pour','drink','place')
    if not p.first and not close_up:
        back=-Vector(front(p.yaw,p.pitch))
        barrier=wall_range(loc,back,settings['third_m'])
        distance=max(.015,barrier-.171)
        if back.z<-.01:distance=min(distance,max(.191,(loc.z-p.z-.127)/-back.z))
        if distance>.74:
            cam.translation=loc+back*distance
            return cam,False
    if g.pulling:
        key=g.pulling
        x,z,l,plate,_=L['press'][key]
        t=g.machines[key]['t']
        from game.data import T
        ratio=phase(t,0,T[key])
        pos=world(key,x-.324,-1.351,1.516-.271*ratio)
        aim=world(key,x-.302,-.159,z+l*.57-.292*ratio)
        cam=cam.lerp(camera(pos,aim),phase(t,0,.185)*(1-phase(t,T[key],T[key]+.14)))
    if name=='closet':
        t=d['t']
        amount=phase(t,.062,.36)*(1-phase(t,2.528,2.997))
        # Look down to catch the tongue, then up into the swirl.
        q=phase(t,.077,.467)*(1-phase(t,.61,.985))
        cam=cam@mat((0,0,0),(-.346*q-.53*phase(t,.6,1.07)*(1-phase(t,2.23,2.683)),0,.146*sin(t*12.4)*amount))
    if name in ('forge','revive','auto'):
        t=d['t']
        focus=phase(t,0,.427)*(1-phase(t,d['duration']-.184,d['duration']))
        if name=='forge':
            x=mix(-.83,.721,phase(t,1.68,2.38))
            step=phase(t,1.789,2.443)
            target=world('Forge',x,0,1.172+.558*step)
            pos=world('Forge',x*.862,-1.377,1.92+.176*step)
        else:
            target=world('Arcade',0,-.52,1.432)
            pos=world('Arcade',0,-1.546,1.555)
        cam=cam.lerp(camera(pos,target),focus)
    return cam,True
