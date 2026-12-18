"""Solid volumes, smooth stair treads, item support and line of sight. No bpy."""
from math import hypot, sin, cos, radians, floor
from game.data import L, H, SIZES, ZONES, R, cap, world

HW, HD = L['half']
RW, END, ARCH, SPRING, ARCH_H = L['range']
ST = L['stairs']
TOP, SY = ST['top']
RUN, SHORT = ST['run']
SW = ST['width']
LX, TURN = TOP+RUN, SY+SW/2
RX, FOOT = LX+SW, TURN+SHORT
LAND = -ST['steps'][0]*ST['rise']
LIFT = ZONES['Lift'][0]
ENTRY, CAB, DEPTH, CAB_H = L['lift']
RADIUS = R['body_m'][2]

class Box:
    __slots__=('name','x','y','w','d','bottom','top','u','v','reach','angle','surface')
    def __init__(self,name,x,y,w,d,b,t,angle=0,surface='wood'):
        self.name,self.x,self.y,self.w,self.d=name,x,y,w/2,d/2
        self.bottom,self.top,self.angle,self.surface=b,t,angle,surface
        self.u,self.v=cos(radians(angle)),sin(radians(angle))
        self.reach=hypot(w/2,d/2)
    def xy(self,x,y):
        a,b=x-self.x,y-self.y
        return a*self.u+b*self.v,b*self.u-a*self.v
    def overlap(self,x,y,r):
        a,b=self.xy(x,y)
        dx,dy=abs(a)-self.w,abs(b)-self.d
        return dx<r and dy<r and (r==0 or dx<=0 or dy<=0 or dx*dx+dy*dy<r*r-1e-10)
    def ray(self,o,f,limit=1e4):
        # Ray vs oriented box in local space, with explicit handling for parallel rays.
        x,y=self.xy(o[0],o[1])
        u,v=self.u,self.v
        lo,hi=0.,limit
        for d,k,a,b in ((x,f[0]*u+f[1]*v,-self.w,self.w),(y,f[1]*u-f[0]*v,-self.d,self.d),(o[2],f[2],self.bottom,self.top)):
            if abs(k)<1e-8:
                if d<a or d>b:return None
            else:
                p,q=(a-d)/k,(b-d)/k
                if k<0:p,q=q,p
                if p>lo:lo=p
                if q<hi:hi=q
                if lo>hi:return None
        return lo
    def record(self):
        return dict(name=self.name,center=[self.x,self.y,(self.bottom+self.top)/2],size=[2*self.w,2*self.d,self.top-self.bottom],degrees=self.angle,surface=self.surface)

def zone_box(zone,at,size,name=None):
    x,y,z=world(zone,*at)
    w,d,h=size
    return Box(name or zone,x,y,w,d,z-h/2,z+h/2,ZONES[zone][3])

def volumes():
    out=[]
    def add(*a):out.append(Box(*a))
    def wall(name,x1,x2,y1,y2,b,t,material='stone'):
        if x1<x2 and y1<y2:add(name,(x1+x2)/2,(y1+y2)/2,x2-x1,y2-y1,b,t,0,material)
    for i in [-1,1]:
        add('Wall',i*(HW+.18),0,.36,2*HD,H,L['height'])
        add('Gallery',i*(RW+.19),(HD+END)/2,.38,END-HD+.12,H,-.2,0,'stone')
        wall('Arch',-HW if i<0 else ARCH,-ARCH if i<0 else HW,HD-.26,HD+.26,H,-.18)
    add('Wall',0,-HD-.18,2*HW+.4,.36,H,L['height'])
    add('Gallery',0,END+.14,2*RW+.3,.28,H,-.18,0,'stone')
    wall('Lintel',-ARCH,ARCH,HD-.26,HD+.26,H+SPRING+ARCH_H,-.15)
    for i in [-1,1]:
        for j in range(6):
            r=(j+.5)/6
            add('Arch curve',i*ARCH*r,HD,ARCH/6,.5,H+SPRING+ARCH_H*(1-r*r)**.5,-.15)
    wall('Wall',-HW,LIFT-ENTRY,HD-.14,HD+.32,0,L['height'])
    wall('Wall',LIFT+ENTRY,HW,HD-.14,HD+.32,0,L['height'])
    for i in [-1,1]:
        add('Lift',LIFT+i*(CAB+.06),HD+DEPTH/2,.32,DEPTH+.3,0,L['height'])
        add('Lift',LIFT+i*(ENTRY+.32),HD-.25,.76,.83,0,4)
        for y in [HD+.43,HD+DEPTH-.42]:
            add('Lift',LIFT+i*(CAB-.26),y,.59,.65,0,3.2)
    add('Lift',LIFT,HD+DEPTH+.06,2*CAB+.4,.32,0,L['height'])
    add('Lift roof',LIFT,HD+DEPTH/2,2*CAB,DEPTH,CAB_H,CAB_H+.23)
    wall('Ceiling',-HW,HW,-HD,HD,L['height']-.3,L['height'])
    wall('Range roof',-RW,RW,HD,END,-.425,-.055)
    # Continuous slabs leave just the long flight and landing open to the upper storey.
    wall('Slab',-HW,HW,TURN,HD,-.30,0)
    wall('Slab',-HW,TOP,-HD,TURN,-.30,0)
    wall('Slab',RX,HW,-HD,TURN,-.30,0)
    wall('Guardrail',TOP+.02,RX+.07,TURN-.069,TURN+.069,0,1.12)
    wall('Guardrail',RX-.069,RX+.069,-HD,TURN,0,1.12)
    wall('Stringer',TOP,LX-.07,TURN-.13,TURN+.03,H,-.02)
    wall('Stringer',RX-.13,RX+.025,-HD,FOOT,H,-.02)
    wall('Stringer',LX-.086,LX+.086,TURN,FOOT,H,LAND+.98)
    wall('Stringer',TOP-.21,TOP,-HD,TURN,H,-.28)
    for pos in L['hall_posts']:
        add('Column',pos,HD-.13,.34,.36,0,L['height'])
    for i in [-1,1]:
        for y in [-6.25,-3.15,.62,4.6,6.23]:
            add('Column',i*(HW-.125),y,.31,.34,H,L['height'])
        for y in [8.6,12.6,16.9]:add('Column',i*(RW-.1),y,.30,.34,H,-.15)
    for name in ('Hearth','Sofa','ChairL','ChairR','Table','Closet','Arcade','Pot','Soup','Vials','Bench','Small','Large','Forge','Relics','Chest','Stores','Target0','Target1'):
        w,d,h=SIZES[name]
        if name in ('Sofa','ChairL','ChairR'):
            out.append(zone_box(name,(0,0,.255),(w,d,.51)))
            out.append(zone_box(name,(0,.372,.84),(w,.34,.68)))
            for i in (-1,1):out.append(zone_box(name,(i*(w/2-.14),0,.72),(.28,d,.42)))
        elif name.startswith('Target'):
            out.append(zone_box(name,(0,0,h/2),(.72,.72,h)))
        else:
            out.append(zone_box(name,(0,0,h/2),(w,d,h)))
    out.append(zone_box('Hearth',(-2.31,-.02,.34),(.7,1.13,.68)))
    # Service aisle stays behind the counter.
    for y in (4.65,-5.1):
        add('Service',8.35,y,2.52,.38,0,1.22)
    return out

BOXES=volumes()
CELLS={}
for b in BOXES:
    w,d=abs(b.u)*b.w+abs(b.v)*b.d,abs(b.v)*b.w+abs(b.u)*b.d
    for ix in range(floor(b.x-w-.42),floor(b.x+w+.42)+1):
        for iy in range(floor(b.y-d-.42),floor(b.y+d+.42)+1):
            CELLS.setdefault((ix,iy),[]).append(b)

def near(x,y):
    return CELLS.get((floor(x),floor(y)),())

def stair_height(x,y):
    if -HD<=y<=TURN and TOP<=x<=RX:
        return LAND*min(1,(x-TOP)/RUN)
    if LX<=x<=RX and TURN<y<=FOOT:
        return LAND+(H-LAND)*(y-TURN)/SHORT
    return None

def terrain(x,y,z):
    slope=stair_height(x,y)
    if slope is not None and (y<=TURN or z<-.35):return slope
    return 0 if z>=-.18 else H

def barrier(x,y,z,height,r=RADIUS):
    for b in near(x,y):
        if b.name=='Slab' and z>=-.29:continue
        if b.bottom<z+height-1e-6 and b.top>z+1e-6 and b.overlap(x,y,r):
            return b
    return None

def support(x,y,z,r=0):
    best=terrain(x,y,z)
    for b in near(x,y):
        if b.name!='Slab' and best<b.top<=z+.0001 and b.overlap(x,y,r):best=b.top
    return best

def ceiling(x,y,z,height):
    return min((b.bottom-height for b in near(x,y) if b.bottom>=z+height-1e-6 and b.overlap(x,y,RADIUS)), default=10)

def wall_range(origin,direction,maxdist,ignore=()):
    best=maxdist
    for b in BOXES:
        if b.name in ignore:continue
        if abs(b.x-origin[0])>b.reach+best or abs(b.y-origin[1])>b.reach+best:continue
        d=b.ray(origin,direction,best)
        if d is not None:best=min(d,best)
    return best

def in_range(x,y,z):return HD+.23<y<END and abs(x)<RW and z<-.3

def move_axis(p,x,y,height):
    # Snap to the stair ramp only from support, never during a jump.
    new=terrain(x,y,p.z)
    z=p.z
    if p.ground and abs(new-p.z)<.09:z=new
    if new>z+.001 or barrier(x,y,z,height):return False
    p.x,p.y,p.z=x,y,z
    return True
