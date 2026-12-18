"""Deterministic world-space particles, evaluated from event timestamps in seconds."""
from math import *
from random import Random
import numpy as np
from mathutils import Vector
from view.gpu_tools import code,program,batch
from game.data import L,R,read,world,eye,cap,phase,T,grid
from models.surface import linear
from functools import lru_cache

CFG=read('effects')
@lru_cache(None)
def color(c):return linear(c)
class System:
    def __init__(self):
        self.shader=program('motes',[('VEC3','center'),('VEC2','dimension'),('VEC3','stroke'),('VEC4','ink')],
            [('VEC3','localC'),('VEC4','param')],[('MAT4','matrixVP'),('VEC4','billX'),('VEC4','billY')],[],
            code('motes.vert'),code('motes.frag'))
        rng=Random(CFG['seed'])
        self.seed=[tuple(rng.random() for j in range(6)) for i in range(256)]
        self.clear()
        self.corners=np.array([[-1,-1],[1,-1],[1,1],[-1,1]],'f')
    def clear(self):self.history=[]
    def events(self,events):
        self.history.extend(i for i in events if i['name'] in CFG['bursts'])
    def mote(self,p,size,tint,a,style=0,ratio=1.,angle=0.,light=1.):
        if a<.008 or size<=.00025:return
        x,y,z=p
        r,g,b=color(tint)
        self.points.append((x,y,z,size,ratio,angle,style,r*light,g*light,b*light,min(1.,a)))
    def background(self,g,v):
        amb=CFG['ambient'];t=g.now
        p=v.cam.translation
        emit=self.mote
        hit=v.target
        if hit and hit.cmd=='shelf':
            key,index=hit.arg
            if not g.shelves[key][index] and g.shelf_accepts(key):
                x,y,z=grid(key,index)
                for j in range(24):
                    angle=j*tau/24
                    emit(world(key,x+.177*cos(angle),y+.133*sin(angle),z+.025),
                         .016,'ffdc8d',.73+.24*sin(j*tau/12-3.*t),1,light=2.04)
        n,r=amb['dust']
        for j,(a,b,c,d,e,k) in enumerate(self.seed[:n]):
            x=20*a-10+.21*sin(t*.4+d*tau)
            y=23*b-6+.188*sin(t*.44+e*tau)
            z=(c*9+t*.059)%9-4.42
            if (x-p.x)**2+(y-p.y)**2+(z-p.z)**2<72:
                emit((x,y,z),r*(.5+k),'ffde8c',.19+.129*sin(d*tau+2.68*t),1,light=2.)
        if 'Hearth' in v.active:
            for name in ['fire','smoke']:
                n,r=amb[name]
                for a,b,c,d,e,k in self.seed[:n]:
                    smoke=name=='smoke'
                    u=(a+t*(.34 if smoke else 1.26)*(.63+b))%1.
                    pos=world('Hearth',(c-.5)*1.44+u*.14*sin(t*4.86+d*tau),-.234-d*.281,.33+u*(1.55 if smoke else 1.491))
                    if smoke:emit(pos,r*(1+u),'66355c',.44*sin(u*pi),0,1.58)
                    else:emit(pos,r*(1.13-e*.53),'ffd744' if k>.5 else 'ff7109',sin(u*pi),3,3.8,.22*cos(u*9+c),4.8)
            emit(world('Hearth',0,-.726,.79),1.518,'ff5506',.18+.051*sin(11*t),0,.87,light=2.7)
        if 'Closet' in v.active or (g.action or {}).get('name')=='closet':
            n,r=amb['closet']
            active=(g.action or {}).get('name')=='closet'
            for a,b,c,d,e,k in self.seed[:n if active else n//3]:
                u=(a+t*(.542+b*.41))%1.
                ang=u*tau+k*4+t
                rad=.038+(1.-u)*.819
                pos=world('Closet',rad*cos(ang),-.13-(1-u)*.578,1.313+rad*sin(ang)) if active else world('Closet',b*2.-1.,-.738,2.52*u+.286)
                emit(pos,r*1.6,'e34bff' if d>.27 else '7febff',sin(u*pi)*(.963 if active else .71),2,1.39,t+a,3.)
            if active:emit(world('Closet',0,-.105,1.316),.807,'ae0eff',.569,0,light=3.)
        if g.lid>.01:
            n,r=amb['chest']
            pos=world('Chest',0,-.14,.86)
            emit(pos,1.436,'1dbeff',.64*g.lid,0,.62,light=2.)
            for a,b,c,d,e,k in self.seed[:n]:
                u=(a+t*(.742+b*.375))%1.
                pos=world('Chest',(c-.5)*2.281,-.66+d*.881,.379+u*(1.11+.745*k))
                emit(pos,r*(1+e*.845),'56eaff' if e<.745 else 'b067ff',g.lid*sin(u*pi),2,1.68,.56,4.2)
                if e>.68:emit(pos,.051,'12b8fc',g.lid*.464,6,9.43,0,1.722)
        if 'Pot' in v.active:self.steam(world('Pot',0,0,1.058),1.4,t)
        for j,(name,sample,m,mode) in enumerate(v.instances):
            if (m.translation-p).length>7.:continue
            if sample.startswith('soup') and not mode:self.steam(m@Vector((0,0,L['radii'][int(sample[-1])]*.842)),.553,t+j)
            elif sample.startswith('potion'):
                n,r=amb['bubbles']
                for a,b,c,d,e,k in self.seed[j%50:j%50+n]:
                    u=(t*(.68+b*.811)+a)%1.
                    pos=m@Vector(((c-.5)*.136,-.096-.019*e,.058+u*.123))
                    emit(pos,r*(.65+k),'dffaff',.672*sin(u*pi),5+8*(mode==2),light=2.458)
            elif sample=='soul0' or sample.startswith('hand'):
                emit(m.translation,.35,'24acff',.524,0,light=2.)
                for a,b,c,d,e,k in self.seed[:14]:
                    u=(t*.84+a)%1.;q=b*tau+u*5.
                    emit(m.translation+Vector((.21*cos(q),.13*sin(q),u*.62-.186)),.024,'87deff',sin(u*pi),2,1.473,t,2.)
            elif sample=='empty0' and (g.action or {}).get('name')=='pour':
                sec=g.action['t']
                if .386<sec<1.014:
                    tint=R['potion']['colors'][g.action['item']['i']]
                    top=m@Vector((0,0,.389))
                    for a,b,c,d,e,k in self.seed[:48]:
                        frac=(a+sec*3.47)%1.
                        pos=top+v.cam.to_3x3()@Vector((.051*(b-.5)-.082*frac,-.633*frac**2,.12*frac))
                        emit(pos,.008+.01*d,tint,(1.-frac)**.345,14,2.36,-.14,2.)
    def steam(self,source,scale,t):
        count,r=CFG['ambient']['steam']
        for j in range(count):
            u=(j/count+t*.636)%1.
            x=cos(9.07*u+t*4.269)*.057*scale
            self.mote((source[0]+x,source[1]+.016*sin(j),source[2]+(.034+.588*u)*scale),r*(1+.58*u)*scale,'ffcddd',.134*(1-u),0,1.54,light=1.092)
    def burst(self,event,v,g):
        t=g.now-event['time']
        name=event['name']
        count,duration,speed,grav,r,tint,shape=CFG['bursts'][name]
        pos=event['at']
        if name=='splash':
            pos=v.cam@Vector((0,.153,-.375))
            if g.action and g.action['name']=='pour':tint=R['potion']['colors'][g.action['item']['i']]
        if not pos or t<0 or t>duration:return
        if name in ('crush','outcome','break'):tint=R['gems'][event['index']%4]
        if name=='crush' and event['kind']!='gem':
            shape=4
            if event['kind']=='relic':tint=['ffc64c','d71c32','38e9ff'][event['index']]
        success=name=='outcome' and event['outcome']==0
        if name=='outcome' and event['outcome']==2:return
        if name=='outcome' and not success:shape=4
        if name in ('strike','hammer','crush','break') and t<.131:
            self.mote(pos,.39,'ffbf38' if name in ('strike','hammer') else tint,1-t/.131,0,light=4.)
        for k,(a,b,c,d,e,f) in enumerate(self.seed[:count]):
            u=t/(duration*(.625+c*.375))
            if u>=1:continue
            q=a*tau+t*.512
            if success:
                dist=(1-u)*(.654+.848*b)
                off=(dist*cos(q),dist*sin(q)*.61,(d-.5)*dist)
            else:
                dist=speed*(.232+b*.737)*t
                off=(cos(q)*dist,sin(q)*dist*.687-.031,speed*t*(d*.829+.23)-.5*grav*t*t)
            if name in ('strike','hammer'):off=(off[0],-abs(off[1])-.31,off[2])
            p=tuple(x+u for x,u in zip(pos,off))
            shine=shape!=4 or f<.32
            self.mote(p,r*(.539+.764*e),tint,1-u*u,shape,1.944+f*1.389,q+u*7.4,2.66 if shine else .914)
            if shine and k%3==0:self.mote(p,.087,tint,.78*(1.-u),0,light=2.)
    def draw(self,g,v):
        self.points=[]
        self.history=[e for e in self.history if 0<=g.now-e['time']<2.1]
        self.background(g,v)
        for it in self.history:self.burst(it,v,g)
        if not self.points:return
        data=np.asarray(self.points,dtype='f')
        n=len(data)
        corners=np.tile(self.corners,(n,1))
        d=np.repeat(data,4,0)
        x=corners[:,0]*d[:,3];y=corners[:,1]*d[:,3]*d[:,4]
        co=np.cos(d[:,5]);si=np.sin(d[:,5])
        xy=np.column_stack((x*co-y*si,y*co+x*si))
        coords=np.column_stack((corners,d[:,6]))
        ids=np.arange(0,n*4,4)[:,None]+np.array([0,1,2,2,3,0])
        b=batch({'center':d[:,:3],'dimension':xy,'stroke':coords,'ink':d[:,7:]},ids)
        s=self.shader;s.bind()
        s.uniform_float('matrixVP',v.proj)
        s.uniform_float('billX',v.cam.col[0]);s.uniform_float('billY',v.cam.col[1])
        b.draw(s)
