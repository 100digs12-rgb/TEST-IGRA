"""Lightweight fixed-step bodies. Positions of items denote the bottom of the mesh."""
from game.data import L, R, STEP, cap, world, eye, front
from game.space import near, terrain, support, wall_range, barrier
from math import hypot, dist, copysign, sin, cos, pi
from random import Random
PH=R['physics']

def make_body(item,pos,speed,yaw=0.):
    k=item['kind']
    r={'blank':.124,'soup':L['radii'][item['i']%3]+.007,'potion':.127,'relic':.191,'soul':.143}[k]
    h={'blank':PH['blank_size_m'][2],'soup':r,'potion':.423,'relic':.475,'soul':.286}[k]
    return dict(item=item,radius=r,h=h,pos=list(pos),v=list(speed),wait=.17,rest=False,yaw=yaw)

def pads(d):
    # Sample the entire bar. End caps enclose the chamfered corners.
    if d['item']['kind']!='blank':return ((0.,0.),)
    yaw=d.get('yaw',0.)
    length=PH['blank_size_m'][0]/2-.046
    dx,dy=length*cos(yaw),length*sin(yaw)
    return tuple((dx*t/5,dy*t/5) for t in (0,-5,5,-4,4,-3,3,-2,2,-1,1))

def blocked(d,pos,points):
    x,y,z=pos
    return any(barrier(x+dx,y+dy,z,d['h'],d['radius']) for dx,dy in points)

def base_z(d,p,points):
    x,y,z=p
    return max(support(x+dx,y+dy,z,d['radius']) for dx,dy in points)

def toss(g,item,*,cancel_in_tight_space=False):
    p=g.p
    m=PH[item['kind']][0]
    v=front(p.yaw)
    x,y,z=eye(p)
    z-=.351
    target=.3
    r=.18
    maxdist=wall_range((x,y,z),v,1.3)
    place=max(0,min(target,maxdist-r-.03))
    velocity=min(3.,1.24/m**.48)
    o=(x+place*v[0],y+place*v[1],z)
    body=make_body(item,o,(v[0]*velocity,v[1]*velocity,.47+p.vz*.42))
    for angle in ((p.yaw,0.,pi/2,p.yaw+pi/2) if item['kind']=='blank' else (0.,)):
        body['yaw']=angle
        points=pads(body)
        for loc in (o,(x,y,z),(x,y,p.z+.22),(x-v[0]*.37,y-v[1]*.37,z)):
            if not blocked(body,loc,points):
                body['pos']=list(loc)
                g.drops.append(body)
                return True
    # Preserve ownership if a long object cannot fit into a narrow gap.
    if item['kind']=='blank' and cancel_in_tight_space:
        return g.notify('Слишком тесно, отойдите от стены')
    body['pos']=[x,y,p.z+.12]
    g.drops.append(body)
    return True

def step(g):
    dt=STEP
    for d in g.drops:
        d['wait']=max(0,d['wait']-dt)
        if d['rest']:continue
        pos,v,r,h=d['pos'],d['v'],d['radius'],d['h']
        points=pads(d)
        mass,bounce,friction=PH[d['item']['kind']]
        for i in [0,1]:
            old=pos[i];pos[i]+=v[i]*dt
            if blocked(d,pos,points):
                pos[i]=old
                v[i]*=-bounce
        floor=base_z(d,pos,points)
        v[2]-=PH['g']*dt
        if v[2]>0 and blocked(d,(pos[0],pos[1],pos[2]+dt*v[2]),points):v[2]=-v[2]*bounce
        pos[2]+=dt*v[2]
        if pos[2]<=floor+.0001:
            if v[2]<-1.11:g.signal('land_item',tuple(pos),force=min(1.,mass*abs(v[2])*.34))
            pos[2]=floor
            v[2]=0 if abs(v[2])<.52 else -v[2]*bounce
            factor=max(0,1-friction*PH['g']*dt/max(.001,hypot(*v[:2])))
            v[0]*=factor;v[1]*=factor
            d['rest']=sum(a*a for a in v)<.00001
    # In-plane impulses use inverse masses. Keep resting shelves out of the solver.
    for i,a in enumerate(g.drops):
        for b in g.drops[:i]:
            if a['rest'] and b['rest']:continue
            u,v=a['pos'],b['pos']
            if u[2]>=v[2]+b['h'] or v[2]>=u[2]+a['h']:continue
            if abs(u[0]-v[0])>1.38 or abs(u[1]-v[1])>1.38:continue
            dx,dy=min(((u[0]+ox-v[0]-px,u[1]+oy-v[1]-py) for ox,oy in pads(a)
                    for px,py in pads(b)),key=lambda xy:xy[0]**2+xy[1]**2)
            d=hypot(dx,dy)
            push=a['radius']+b['radius']-d
            if push<=0:continue
            ax,ay=(dx/d,dy/d) if d>1e-5 else (1,0)
            inv=[1/PH[m['item']['kind']][0] for m in (a,b)]
            for m,side in [(a,inv[0]/sum(inv)),(b,-inv[1]/sum(inv))]:
                x,y,z=m['pos']
                x+=ax*push*side;y+=ay*push*side
                if not blocked(m,(x,y,z),pads(m)):
                    m['pos'][:2]=[x,y]
                    m['rest']=False

def coin_tracks(seed):
    """Simulated local tray trajectories, sampled once at the fixed frequency."""
    random=Random(seed)
    tracks=[]
    for j in range(5):
        x=-.166+(j%3)*.157
        y=-.455;z=.18
        vx=random.uniform(-.234,.23);vy=random.uniform(-.77,-.44);vz=random.uniform(.23,.82)
        track=[]
        _,e,mu=PH['coin']
        for k in range(150):
            track.append((x,y,z,vz))
            vz-=PH['g']*STEP
            z+=vz*STEP;x+=vx*STEP;y+=vy*STEP
            if abs(x)>.18:x=copysign(.18,x);vx*=-e
            if y<-.657 or y>-.45:y=cap(y,-.657,-.45);vy*=-e
            if z<.067:
                z=.067
                vz=-vz*e if abs(vz)>.28 else 0
                vx*=1-mu*.21;vy*=1-mu*.21
        tracks.append(track)
    return tracks
