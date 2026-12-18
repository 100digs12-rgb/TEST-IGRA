from math import sin, cos, hypot, sqrt, pi

# metres, seconds, stamina points
SIZE=30
HEIGHT=1.86
LOW=1.42
RADIUS=.36
WALK,RUN,SNEAK=3.,6.,1.5
GRAVITY,JUMP=16.,1.
MAX,COST,DRAIN,DELAY,REST,MOVING=100.,10.,10.,2.,5.,3.
STEP=1/120
# centre x,y, width, depth, bottom, top
BLOCKS=[(-4,-2,3,2,0,.4),(-4,-5,3,2,0,.8),(-4,-8,3,2,0,1.2),
        (4,-3,3,4,1.43,2.1),(2.65,-3,.3,4,0,1.43),(5.35,-3,.3,4,0,1.43),
        (0,-7,2.6,.65,0,.7),(-8,4,2,2,0,1.6),(8,4,2,2,0,1.6)]
def near(x,y,r=RADIUS):
    for a,b,w,d,l,h in BLOCKS:
        if abs(x-a)<w/2+r and abs(y-b)<d/2+r:
            yield l,h

class Player:
    def __init__(self):
        self.x,self.y,self.z=0.,5.,0.
        self.yaw=self.vz=self.time=self.cool=self.acc=0.
        self.pitch=-.12
        self.energy=MAX
        self.tired=self.first=self.pending=False
        self.ground=True
        self.low=self.phase=self.speed=self.run=self.move=self.air=0.
        self.direction=1
        self.prep=self.land=0.

    def advance(self,dt,keys,jump=False):
        self.pending |= jump
        self.acc+=dt
        while self.acc+1e-10>=STEP:
            self.tick(keys,self.pending)
            if hasattr(self,"follow"): self.follow.tick(self)
            self.pending=False
            self.acc-=STEP

    def tick(self,k,jump):
        t=STEP
        self.time+=t
        def blend(value,target,rate=8):
            return value+max(-rate*t,min(rate*t,target-value))
        def blocked(x,y,height):
            return any(l<self.z+height-1e-6 and h>self.z+1e-6 for l,h in near(x,y))
        duck='CTRL' in k or blocked(self.x,self.y,HEIGHT)
        self.low=blend(self.low,float(duck),5)
        height=HEIGHT-(HEIGHT-LOW)*self.low
        f=('W' in k)-('S' in k)
        s=('A' in k)-('D' in k)
        n=hypot(f,s)
        if jump and self.ground and not self.prep and self.energy>=COST and not blocked(self.x,self.y,height+.05):
            self.prep=.1
            self.energy-=COST
            self.cool=DELAY
        if self.prep:
            self.prep=max(0,self.prep-t)
            if self.prep<1e-8:
                self.prep=0
                self.vz=sqrt(2*GRAVITY*JUMP)
                self.ground=False
        fast=bool(n and 'SHIFT' in k and not duck and not self.tired and self.energy>1e-7)
        self.cool=max(0,self.cool-t)
        if fast:
            self.energy=max(0,self.energy-DRAIN*t)
            self.cool=DELAY
        elif self.cool<1e-8 and self.ground and not self.prep:
            self.energy=min(MAX,self.energy+t*(MOVING if n else REST))
        if self.energy<1e-7:
            self.energy=0
            self.tired=True
        elif self.energy>=COST-1e-7:
            self.tired=False
        step=(SNEAK if duck else RUN if fast else WALK)*t/max(1,n)
        c,b=cos(self.yaw),sin(self.yaw)
        limit=SIZE/2-RADIUS
        def bound(v): return max(-limit,min(limit,v))
        x,y=self.x,self.y
        nx,ny=bound(x+(s*c+f*b)*step),bound(y+(s*b-f*c)*step)
        if not blocked(nx,y,height): self.x=nx
        if not blocked(self.x,ny,height): self.y=ny
        self.speed=hypot(self.x-x,self.y-y)/t
        if f or s: self.direction=-1 if f<0 else 1
        self.phase+=self.direction*self.speed*t/(.96 if duck else 2.45 if fast else 1.4)
        self.run=blend(self.run,float(fast))
        self.move=blend(self.move,min(1,self.speed/SNEAK))
        self.land=max(0,self.land-t)
        floor=0
        ceiling=100
        for l,h in near(self.x,self.y):
            if h<=self.z+1e-6: floor=max(floor,h)
            if l>=self.z+height-1e-6: ceiling=min(ceiling,l-height)
        self.z+=self.vz*t-GRAVITY*t*t/2
        self.vz-=GRAVITY*t
        if self.z>ceiling: self.z,self.vz=ceiling,0
        if self.z<=floor:
            if not self.ground: self.land=.19
            self.z,self.vz,self.ground=floor,0,True
        else: self.ground=False
        self.air=blend(self.air,float(not self.ground),14)
