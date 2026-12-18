"""Forward GPU renderer drawing the open Blender scene and all interactive poses."""
import bpy,gpu,time
import numpy as np
from math import *
from mathutils import Vector,Matrix
from view.gpu_tools import *
from view.actors import Cast,action_camera
from view.animation import instances,asset,pivot_poses,signs,ROOT
from view.geometry import Geometry,digit_batch
from view.probes import fields,LOW,HIGH
from game.data import L,R,SIZES,ZONES,eye,read,world,cap
from game.target import aim
from models.surface import linear

DEFAULTS=read('display')
Params=[('MAT4','viewProjection'),('VEC4','eyeClock'),('VEC4','teamLight'),('VEC4','passData'),('VEC4','playerPos')]
Maps=[('FLOAT_2D','atlas'),('FLOAT_2D','poses'),('FLOAT_3D','fieldA'),('FLOAT_3D','fieldB')]
Inputs=[('VEC3','pointIn'),('VEC3','normalIn'),('VEC4','coordIn'),('VEC4','matIn')]
Skin=[('VEC4','boneIds'),('VEC4','boneWeights'),('VEC3','blinkIn')]
Varyings=[('VEC3','worldP'),('VEC3','normalV'),('VEC3','coordV'),('VEC4','surface'),('VEC4','paint')]
def literal(v):return 'vec3('+','.join(str(float(i)) for i in v)+')'
def programs():
    frag='#define PROBE_LOW '+literal(LOW)+'\n#define PROBE_SCALE '+literal(1/(HIGH-LOW))+'\n'+code('world.frag')
    for actor in (False,True):
        yield program('actors' if actor else 'world',Inputs+Skin if actor else Inputs,Varyings,Params,Maps,
            ('#define ACTOR 1\n' if actor else '')+code('world.vert'),frag)
def quad_shader(label,params,maps):
    return program(label,[('VEC2','corner')],[('VEC2','st')],params,[('FLOAT_2D',name) for name in maps],
        code('quad.vert'),code(label+'.frag'))
from game.space import TOP,TURN,HD,RX

# Visibility across the two storeys is restricted to the stair opening. Keep
# the shared slab in the Hall batch because its underside forms the vault ceiling.
STAIR_CORNERS=[Vector((x,y,-.13)) for x in (TOP-.29,RX+.29) for y in (-HD-.20,TURN+.29)]
BOUNDS={k:(Vector(world(k,0,0,h*.5)),hypot(w*.5,d*.5,h*.5)+
           {'Lift':4.3,'Hearth':1.26,'Forge':1.53,'Closet':1.81,'Pot':1.,'Chest':1.48}.get(k,.552))
        for k,(w,d,h) in SIZES.items()}
BOUNDS['Cook']=(Vector(world('Chef',2.,0,1.13)),5.64)
class Visibility:
    def __init__(self,cam,angle,aspect):
        tx=tan(angle*.5)
        ty=tx/aspect
        self.eye=cam.translation
        self.z=self.eye.z
        self.planes=tuple((cam.to_3x3()@Vector(k)).normalized() for k in
            ((1.,0.,-tx),(-1.,0.,-tx),(0.,1.,-ty),(0.,-1.,-ty),(0.,0.,-1.)))
        self.portal=not any(all(n.dot(c-self.eye)<-.12 for c in STAIR_CORNERS) for n in self.planes)
    def other_floor(self,mid):
        return (self.z>.17 and mid.z<-.42) or (self.z<-.46 and mid.z>=0.)
    def sphere(self,mid,r,across=True):
        if across and self.other_floor(mid) and (not self.portal or
              min(mid.y-r,self.eye.y)>TURN+.024):return False
        delta=mid-self.eye
        return all(n.dot(delta)>=-r for n in self.planes)
    def includes(self,key):
        if key=='Vault':return self.z<.24 or self.portal
        if key not in BOUNDS:return True
        return self.sphere(*BOUNDS[key])

class Renderer:
    def __init__(self,scene):
        self.opts=DEFAULTS.copy()
        self.scene=scene
        self.geo=Geometry(scene)
        self.cast=Cast(scene)
        self.solid,self.actor=programs()
        self.fieldA,self.fieldB=[upload(a.astype('f')/255,'RGBA8',True) for a in fields()]
        self.light=quad_shader('bloom',[('VEC2','sourceSize')],['sceneColor'])
        self.blur=quad_shader('blur',[('VEC2','delta')],['sceneColor'])
        self.final=quad_shader('final',[('VEC4','lens'),('VEC4','effects')],['sceneColor','sceneDepth','bloomColor'])
        self.screen=rect()
        self.last_signs=None
        self.size=(0,0)
        self.quality=1
        self.buffers={}
        self.frame=0
        self.turn=0.
        self.fx=None
        self.culling=True
        self.digits=None
    def targets(self,ww,hh,portrait):
        scale=min(1.,self.opts['pixel_limit']/ww)
        w,h=max(8,round(ww*scale)),max(8,round(hh*scale))
        if portrait not in self.buffers or self.buffers[portrait][0]!=(w,h):
            self.buffers[portrait]=((w,h),Target(w,h,'RGBA16F',True),Target(w//4,h//4),Target(w//4,h//4))
        return self.buffers[portrait]
    def prepare(self,g,override=None,portrait=False,mask=None,aspect=1.):
        self.frame+=1
        cast=self.cast
        geom=self.geo
        cast.pose_actor(g,portrait)
        angle=radians(self.opts['fov_degrees'])
        if portrait:
            cam=camera((0,-3.157,.995),(0,0,.914));angle=2*atan(aspect*1.082/3.157)
            first=False
        else:cam,first=action_camera(g,self.opts,cast.seat)
        if override is not None:
            cam,angle=override
            first=False
        self.first=first
        self.cam=cam
        self.angle=angle
        self.show_body=not first and override is None and not isinstance(portrait,str)
        d=g.action or {}
        self.show_hands=first and not portrait and d.get('name')!='auto'
        if d.get('name')=='closet' and .85<d['t']<2.31:self.show_hands=False
        self.target=aim(g)
        self.instances=[] if portrait else list(instances(g,cam,first))
        if isinstance(portrait,str):self.instances=[('Preview',portrait,mat(),1)]
        hit=self.target.part if self.target else ''
        visible=Visibility(cam,angle,aspect)
        self.active={key for key in geom.batches if not self.culling or visible.includes(key)}
        if self.culling and not portrait:
            self.instances=[item for item in self.instances if item[3] or
                visible.sphere(item[2].translation,.97,not item[0].startswith(('Drop.','Carry','Cork','Reach.')))]
        if mask is not None:self.active=set(mask)
        self.active-=set(('Seeker','FP'))
        if portrait:self.active=set()
        transforms=geom.world(pivot_poses(g)) if not portrait else {}
        self.transforms=transforms
        if self.show_body:
            rotate=mat(rot=(0,0,self.turn)) if portrait else Matrix.Identity(4)
            transforms.update({'Seeker:'+k:rotate@m for k,m in cast.body(g,portrait).items()})
        if self.show_hands:transforms.update({'FP:'+k:m for k,m in cast.hands(g,cam,transforms,{k:m for k,s,m,mode in self.instances}).items()})
        if 'Cook' in self.active:
            transforms.update({'Cook:'+k:m for k,m in cast.chef_pose(g).items()})
        poses=np.zeros((len(geom.ids)+len(self.instances),4,4),'f')
        for k,pos in transforms.items():poses[geom.ids[k]]=pos
        poses[0]=np.eye(4,dtype='f')
        poses[:,3,:]=(0,1,1,0)
        if hit in geom.ids:
            poses[geom.ids[hit],3,0]=1.
            if hit=='Closet.Carcass':
                for side in 'LR':poses[geom.ids[hit+'.Door'+side],3,0]=1.
        poses[geom.ids['Chest.Core'],3,2]=g.lid*1.29
        poses[geom.ids['Forge.Bath'],3,1]=0.
        if g.action and g.action['name']=='forge':
            it=g.action['item']
            if it and .768<g.action['t']<3.392:poses[geom.ids['Forge.Bath'],3,1:]=(1,1.3,1+it['i'])
        for j,(name,sample,m,t) in enumerate(self.instances):
            slot=len(geom.ids)+j
            poses[slot]=m
            poses[slot,3,:]=(1 if hit==name else 0,1,1,0)
        if not portrait:
            prices=tuple(signs(g))
            if prices!=self.last_signs:
                self.digits=digit_batch(geom,prices)
                self.last_signs=prices
            for k,txt,tint in prices:poses[geom.ids[k],3,3]=tint
        self.palette=upload(poses,'RGBA32F')
        self.portrait=portrait
        team=g.color if portrait else g.p.team
        self.team=(*linear(R['teams'][team]),0.)
        self.player=(g.p.x,g.p.y,g.p.z,0.)
        self.clock=(*cam.translation,g.now)

    def bind(self,s):
        s.bind()
        s.uniform_float('viewProjection',self.proj)
        s.uniform_float('eyeClock',self.clock)
        s.uniform_float('teamLight',self.team)
        s.uniform_float('playerPos',self.player)
        s.uniform_sampler('poses',self.palette)
        s.uniform_sampler('atlas',self.geo.atlas)
        s.uniform_sampler('fieldA',self.fieldA)
        s.uniform_sampler('fieldB',self.fieldB)

    def meshes(self,g,index):
        actor=self.actor
        s=self.solid
        if isinstance(self.portrait,str):
            self.bind(s)
            m=self.geo.samples[self.portrait][index]
            if m:
                s.uniform_float('passData',(float(len(self.geo.ids)),1.,0.,0.))
                m.draw(s)
        elif not self.portrait:
            self.bind(s)
            s.uniform_float('passData',(-1.,0.,0.,0.))
            for key,parts in self.geo.batches.items():
                if key!='Cook' and key in self.active and parts[index]:parts[index].draw(s)
            if index==0:self.digits.draw(s)
            for j,(key,sample,m,mode) in enumerate(self.instances):
                b=self.geo.samples[sample][index]
                if not b:continue
                if mode==0:
                    v=m.translation-self.cam.translation
                    if v.dot(self.cam.col[2].xyz)>.704 or abs(v.z)>5.21:continue
                s.uniform_float('passData',(float(len(self.geo.ids)+j),float(mode),0.,0.))
                b.draw(s)
        list_=[]
        if 'Cook' in self.active:list_.append(('Cook',0))
        if self.show_body:list_.append(('Seeker',int(self.portrait)))
        if self.show_hands:list_.append(('FP',2))
        if list_ and index==0:
            self.bind(actor)
            for k,mode in list_:
                actor.uniform_float('passData',(-1.,float(mode),self.cast.blink if k=='Seeker' else 0.,0.))
                b=self.geo.batches[k][index]
                if b:b.draw(actor)

    def draw(self,g,w,h,override=None,portrait=False,mask=None,offset=None):
        self.prepare(g,override,portrait,mask,w/h)
        dims,stage,bloom,temp=self.targets(w,h,bool(portrait))
        a,b=dims
        near,far=self.opts['near_m'],self.opts['far_m']
        self.proj=projection(w/h,self.angle,near,far)@self.cam.inverted()
        state=gpu.state
        viewport=state.viewport_get()
        clear=(.0,.0,.0,.0) if portrait else (.026,.014,.032,1.)
        with stage.draw(clear):
            state.face_culling_set('NONE')
            self.meshes(g,0)
            state.blend_set('ALPHA')
            state.depth_mask_set(False)
            self.meshes(g,1)
            if self.fx is not None and not portrait:self.fx.draw(g,self)
        if self.quality:
            with bloom.draw():
                s=self.light;s.bind()
                s.uniform_float('sourceSize',(bloom.w,bloom.h))
                s.uniform_sampler('sceneColor',stage.color)
                self.screen.draw(s)
            for source,dest,d in [(bloom,temp,(1.26/bloom.w,0)),(temp,bloom,(0,1.26/bloom.h))]:
                with dest.draw():
                    s=self.blur;s.bind()
                    s.uniform_float('delta',d)
                    s.uniform_sampler('sceneColor',source.color)
                    self.screen.draw(s)
        if offset is not None:state.viewport_set(*offset,w,h)
        else:state.viewport_set(*viewport)
        state.depth_mask_set(False);state.depth_test_set('NONE')
        state.blend_set('NONE')
        s=self.final;s.bind()
        s.uniform_sampler('sceneColor',stage.color)
        s.uniform_sampler('sceneDepth',stage.depth)
        s.uniform_sampler('bloomColor',bloom.color if self.quality else stage.color)
        s.uniform_float('lens',(float(a),float(b),near,far))
        s.uniform_float('effects',(self.opts['glow'] if self.quality else 0.,self.opts['occlusion'] if self.quality else 0.,self.opts['exposure'],2. if isinstance(portrait,str) else float(portrait)))
        self.screen.draw(s)
        state.viewport_set(*viewport)
    def project(self,at,w,h):
        q=self.proj@Vector((*at,1))
        if q.w<=.018:return None
        return (q.x/q.w*.5+.5)*w,(q.y/q.w*.5+.5)*h,q.w
