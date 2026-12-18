"""One pose solver for live service, offline inspection and animation export."""
from math import *
from mathutils import Quaternion, Vector, Euler
from game.actions import chef_service,bowl_grip
from game.data import L, cap, phase, mix
X,Y,Z=[Vector(v) for v in [(1,0,0),(0,1,0),(0,0,1)]]
def rx(q):return Quaternion(X,q)
def ry(q):return Quaternion(Y,q)
def rz(q):return Quaternion(Z,q)
def turn(q):return Euler(q,'XYZ').to_quaternion()
def solve(shoulder,goal,pole,u,v):
    delta=goal-shoulder
    direction=delta.normalized()
    d=cap(delta.length,abs(u-v)+.002,u+v-.002)
    perp=(pole-direction*pole.dot(direction)).normalized()
    length=(u*u+d*d-v*v)/(2*d)
    elbow=shoulder+direction*length+perp*sqrt(max(.0001,u*u-length*length))
    return elbow,shoulder+direction*d

class CookPose:
    def __init__(self,rig):
        self.rig=rig
        self.pose=rig.pose.bones
        self.rest={b.name:b.bone.matrix_local.to_quaternion() for b in self.pose}
        self.inv={k:q.inverted() for k,q in self.rest.items()}
    def set(self,k,rot,delta=(0,0,0)):
        b=self.pose[k]
        b.rotation_quaternion=self.inv[k]@rot@self.rest[k]
        b.location=self.inv[k]@Vector(delta)
    def apply(self,t,service=None,focus=0,look=0,reply=0,refuse=0,travel=0,cloth=None):
        target=None
        attack=lean=pace=0.
        wave=sin(t*2.636)
        x=travel
        y=-.084
        if service:
            sec,index,stock,ready=service
            body,bowl,attack,lean=chef_service(sec,index,stock,ready)
            x,y,_=body
            x+=travel*(1-phase(sec,0,.628)+phase(sec,3.31,3.72))
            target=Vector(bowl)-Vector(body)
            if sec>3.:
                # Hands only follow the initial impulse, then clear the stacks on return.
                target.y=max(target.y,-1.016-y)
                target.z=max(target.z,1.412)
            pace=abs(cos(8*sec))*(phase(sec,0,.137)*(1-phase(sec,3.55,3.718)))
        elif abs(travel)>.035:
            pace=abs(sin(t*3.48))*.76
        self.rig.location=(x,y,.005+.026*pace)
        if target is not None:target.z-=self.rig.location[2]
        sw=sin(t*10.4)
        sway=.014*sin(t*1.436)+pace*.037*sw
        hip=turn((.03*pace,.026*pace*sw,.061*pace*sw))
        self.set('Hip',hip,(sway,0,.007*wave-.015*pace))
        thorax=turn((.042+lean+.028*wave+.077*focus-.136*reply,.027*sin(t*1.593),.034*sin(t*1.34)+.079*pace*sw))
        self.set('Chest',thorax)
        chest=hip@thorax
        self.set('Head',turn((-.028-.55*lean+.078*reply*sin(11*t)+.07*refuse,.093*sin(.92*t)-.139*reply+.108*focus,cap(look,-.72,.72)+.22*sin(t*.718)*(1-focus)+refuse*.31*sin(t*22))))
        self.set('Jaw',rx(.037+.022*(1+sin(t*3.5))+.101*focus*(1+sin(t*9.12))+.148*reply+.02*refuse))
        swing=(.194*pace*sin(10.4*t-.76)+lean*.226) if cloth is None else cloth
        self.set('Apron',rx(-.042-.112*lean+.061*swing)@ry(.144*swing))
        self.set('Kerchief',rx(-.162*lean+.039*wave)@ry(.412*swing))
        blink=exp(-((t%3.37-2.83)/.075)**2)
        for s,k in [(1,'L'),(-1,'R')]:
            self.set('Belt.'+k,rx(.252*swing*s)@ry(s*.112*pace))
            self.set('Brow.'+k,ry(s*(.19*refuse-.147*reply)+.111*focus),(.0,0,.011*reply+.004*sin(2*t+s)))
            self.set('Look.'+k,Quaternion(),(cap(look,-1,1)*.008+.004*sin(t*1.6),0,-lean*.012))
            self.pose['Look.'+k].scale=(1.,1.,max(.036,1-.966*blink))
            leg=rx(.013+s*pace*.075)@ry(-s*pace*sw*.238)
            self.set('Thigh.'+k,leg)
            bend=rx(.068+.326*max(0,s*sw)*pace)
            self.set('Shin.'+k,bend)
            self.set('Boot.'+k,(hip@leg@bend).inverted()@rz(.094*s))
            base=Vector((s*.313,0,1.365))
            anchor=Vector((sway,0,.794+.007*wave-.015*pace))+hip@Vector((0,0,.17))+chest@(base-Vector((0,0,.964)))
            # The right hand rests at the belt. The left greets the approaching player.
            hand=Vector((s*(.436+.113*focus),-.238-.047*focus,.966+.034*wave))
            if s==1:
                hand+=Vector((.298,-.02,.224+.204*focus+.144*reply+.047*sin(t*3.19)))
            else:hand+=Vector((-.058*refuse,-.029,.203*reply))
            if target:
                h=target+Vector(bowl_grip(index,s))
                hand=hand.lerp(h,attack)
                hand.z+=.209*sin(pi*attack)
            v=(hand-anchor).normalized()
            elbow,wrist=solve(anchor,hand-v*.128,Vector((s*(.654+.43*attack),.583,-.904+.894*attack)),.354,.345)
            basis=X*s
            upper=basis.rotation_difference(elbow-anchor)
            fore=basis.rotation_difference(wrist-elbow)
            self.set('Arm.'+k,chest.inverted()@upper)
            self.set('Forearm.'+k,upper.inverted()@fore)
            palm=basis.rotation_difference((hand-wrist).normalized())@rx(-.33-.79*attack)
            self.set('Hand.'+k,fore.inverted()@palm)
            for idx,title in enumerate(['Thumb','Index','Middle','Ring','Little']):
                for j in range(2 if idx==0 else 3):
                    flex=.17+.043*idx+.064*j+.225*attack+.051*wave-.163*reply
                    if idx==0:flex=-.15-.094*attack
                    self.set(title+'.'+k+str(j),rz(-s*flex)@ry(.03*s*(idx-2)))
        self.rig.update_tag()
