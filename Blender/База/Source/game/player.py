"""Adapted from Refit3/Source/motion.py. Fixed-step motion in metres and seconds."""
from math import hypot, sin, cos, sqrt, radians
from game.data import L, R, STEP, cap
from game.space import barrier, ceiling, support, move_axis, terrain

HEIGHT,LOW,RADIUS,EYES = R['body_m']
G=R['gravity_m_s2']
ST=R['stamina']

class Player:
    def __init__(self):
        self.buffs=[0]*5
        self.hp=R['health']
        self.first=True
        self.team=0
        self.time=self.phase=self.acc=0.
        self.energy=self.maximum
        self.since=1e3
        self.warp(L['start'])

    @property
    def maxhp(self):return R['health']+self.buffs[1]*R['potion']['gain'][1]
    @property
    def maximum(self):return ST['start']+self.buffs[0]*R['potion']['gain'][0]

    def warp(self,at):
        self.x,self.y,self.z=at[:3]
        self.yaw,self.pitch=map(radians,at[3:5])
        self.vz=self.cool=self.land=self.prep=self.speed=self.run=self.low=self.move=self.air=0.
        self.ground=True
        self.apex=self.z
        self.pending=False
        self.tired=self.energy<1e-6
        self.jumps=0
        self.direction=1

    def advance(self,dt,keys,jump=False):
        self.pending |= jump
        self.acc+=dt
        while self.acc+1e-10>=STEP:
            self.tick(keys,self.pending)
            self.pending=False
            self.acc-=STEP

    def tick(self,k,jump=False,locked=False):
        t=STEP
        self.time+=t
        def blend(value,target,rate=8):return value+cap(target-value,-rate*t,rate*t)
        duck=('duck' in k or bool(barrier(self.x,self.y,self.z,HEIGHT))) and not locked
        self.low=blend(self.low,float(duck),5)
        height=HEIGHT-(HEIGHT-LOW)*self.low
        f=('forward' in k)-('back' in k)
        s=('left' in k)-('right' in k)
        n=hypot(f,s)
        can_jump=self.ground or self.jumps<self.buffs[3]
        if jump and can_jump and not self.prep and self.energy>=ST['jump']-1e-7 and not barrier(self.x,self.y,self.z,height+.06):
            self.prep=.1 if self.ground else t
            if not self.ground:self.jumps+=1
            self.energy-=ST['jump']
            self.cool=ST['delay_s']
        if self.prep:
            self.prep=max(0,self.prep-t)
            if self.prep<1e-8:
                self.prep=0
                self.vz=sqrt(2*G*R['jump_m'])
                self.apex=self.z
                self.ground=False
        fast=bool(n and 'sprint' in k and not duck and not self.tired and self.energy>1e-7)
        self.cool=max(0,self.cool-t)
        if fast:
            self.energy=max(0,self.energy-ST['run_s']*t)
            self.cool=ST['delay_s']
        elif self.cool<1e-8 and self.ground and not self.prep:
            boost=1+self.buffs[4]*R['potion']['gain'][4]
            self.energy=min(self.maximum,self.energy+t*boost*(ST['walk_s'] if n else ST['rest_s']))
        if self.energy<1e-7:
            self.energy=0
            self.tired=True
        elif self.energy>=ST['jump']-1e-7:self.tired=False
        speed=R['crouch_m_s'] if duck else (R['sprint_m_s']+self.buffs[2]*R['potion']['gain'][2] if fast else R['walk_m_s'])
        step=speed*t/max(1,n)
        c,b=cos(self.yaw),sin(self.yaw)
        x,y=self.x,self.y
        if n and not locked:
            move_axis(self,x+(s*c+f*b)*step,y,height)
            move_axis(self,self.x,y+(s*b-f*c)*step,height)
        self.speed=hypot(self.x-x,self.y-y)/t
        if f or s:self.direction=-1 if f<0 else 1
        self.phase+=self.direction*self.speed*t/(.96 if duck else 2.45 if fast else 1.4)
        self.run=blend(self.run,float(fast))
        self.move=blend(self.move,min(1,self.speed/R['crouch_m_s']))
        self.land=max(0,self.land-t)
        if locked:return
        floor=support(self.x,self.y,self.z,RADIUS)
        roof=ceiling(self.x,self.y,self.z,height) if self.vz>0 else 10
        self.z+=self.vz*t-G*t*t/2
        self.vz-=G*t
        if self.z>roof:self.z,self.vz=roof,0
        if self.z<=floor+1e-8:
            if not self.ground:
                self.land=.19
                fall=int(self.apex-floor+.001)
                self.hp=max(0,self.hp-max(0,fall-4)*5)
            self.z,self.vz,self.ground=floor,0,True
            self.jumps=0
            self.apex=floor
        else:
            self.apex=max(self.apex,self.z)
            self.ground=False
        self.air=blend(self.air,float(not self.ground),14)
