"""One batched layer for geometry and image regions, plus native BLF glyphs.
Surface units use a 1280 × 720 minimum design space with a top-left origin.
"""
from functools import lru_cache
import os,json,blf,gpu
from math import *
import numpy as np
from mathutils import Matrix
from ui.assets import image,UI
from view.gpu_tools import program,code,batch
from game.data import cap,R

WHITE='ffffff'; IVORY='fff1cd'; GOLD='ffd373'; RED='ff4644'; DUSK='100c1e'
@lru_cache(None)
def rgb(code):
    return tuple(i/255 for i in bytes.fromhex(code))
def rgba(c,a):
    return (*rgb(c),a)
def font(file):
    f=os.path.join(os.environ.get('WINDIR','C:/Windows'),'Fonts',file+'.ttf')
    return max(0,blf.load(f)) if os.path.isfile(f) else 0
def fill_rounded(x,y,w,h,cut):
    d=min(cut,h*.495,w*.495)
    if d<.01:return [(x,y),(x+w,y),(x+w,y+h),(x,y+h)]
    return [(x+d,y),(x+w-d,y),(x+w,y+d),(x+w,y+h-d),(x+w-d,y+h),(x+d,y+h),(x,y+h-d),(x,y+d)]

def uishader():
    return program('graphics',[('VEC2','posIn'),('VEC2','uvIn'),('VEC4','tintIn'),('FLOAT','styleIn')],
            [('VEC2','st'),('VEC4','ink'),('FLOAT','op')],[('VEC2','screenSize'),('VEC2','selection')],
            [('FLOAT_2D',s) for s in ('iconMap','gemMap','frameMap','skinMap')],code('ui.vert'),code('ui.frag'))

class Canvas:
    def __init__(self):
        self.fonts={'regular':font('trebucbd'),'italic':font('ARIALNBI'),'title':font('georgiab'),
                    'bold':font('arialbd'),'slope':font('trebucbi')}
        self.images={}
        self.shader=uishader()
        self.icons=json.loads((UI/'icons.json').read_text(encoding='utf8'))
        self.t=0.
        self.offset=(0,0)
        self.preview=None
    def load(self,k):
        if k not in self.images:
            self.images[k]=gpu.texture.from_image(image(k))
        return self.images[k]
    def begin(self,c,v,w,h):
        self.c=c;self.g=c.game;self.v=v
        self.t=self.g.now
        self.scale=min(w/1280,h/720)
        self.width=w;self.height=h
        self.w=w/self.scale;self.h=h/self.scale
        self.widgets=[]
        self.clear()
        self.x0=self.y0=0.;self.zoom=1.
        self.pointer=(c.pointer[0]/self.scale,(h-c.pointer[1])/self.scale)
        self.preview=None
    def clear(self):
        self.points=[];self.uvs=[];self.styles=[];self.colors=[];self.tris=[]
        self.texts=[]
    def place(self,x,y):
        return self.x0+x*self.zoom,self.y0+y*self.zoom
    def center(self,w,h,scale=1.,dx=0.,dy=0.):
        self.zoom=scale
        self.x0=(self.w-w*scale)/2+dx;self.y0=(self.h-h*scale)/2+dy
    def absolute(self):
        self.x0=self.y0=0.;self.zoom=1.
    def widget(self,action,k,x,y,w,h):
        x,y=self.place(x,y);w*=self.zoom;h*=self.zoom
        self.widgets.append((x,y,w,h,action,k))
        a,b=self.pointer
        return x<=a<=x+w and y<=b<=y+h and not self.c.waiting
    def hit(self,position):
        x,y=position[0]/self.scale,(self.height-position[1])/self.scale
        for a,b,w,h,action,k in reversed(self.widgets):
            if a<=x<=a+w and b<=y<=b+h:return (action,k)
        return None
    def poly(self,points,color,a=1.,style=0,uv=None):
        n=len(points)
        if n<3 or (a<=0 and style!=8):return
        i=len(self.points)
        p=[self.place(*v) for v in points]
        self.points.extend(p)
        self.uvs.extend(uv if uv else [(0,0)]*n)
        self.styles.extend([style]*n)
        if isinstance(color,str):self.colors.extend([rgba(color,a)]*n)
        else:self.colors.extend(rgba(c,a) for c in color)
        for j in range(1,n-1):self.tris.extend((i,i+j,i+j+1))
    def box(self,x,y,w,h,color,a=1.,cut=0,style=0,uv=(0,0,1,1)):
        if w<=0.01 or h<=0.01:return
        p=fill_rounded(x,y,w,h,cut)
        uvpoints=[(uv[0]+(u-x)/w*uv[2],uv[1]+(v-y)/h*uv[3]) for u,v in p]
        if isinstance(color,tuple):color=[color[0] if v<y+h*.5 else color[1] for u,v in p]
        self.poly(p,color,a,style,uvpoints)
    def line(self,x,y,u,v,width,color,a=1.):
        d=hypot(u-x,v-y)
        if d<.001:return
        dx=(v-y)*width*.5/d;dy=-(u-x)*width*.5/d
        self.poly([(x+dx,y+dy),(u+dx,v+dy),(u-dx,v-dy),(x-dx,y-dy)],color,a)
    def border(self,x,y,w,h,thick,c,a=1.,cut=6.):
        ring=fill_rounded(x,y,w,h,cut)
        for p,q in zip(ring,ring[1:]+ring[:1]):self.line(*p,*q,thick,c,a)
    def disc(self,x,y,r,c,a=1.,n=14):
        self.poly([(x+cos(i*tau/n)*r,y+sin(i*tau/n)*r) for i in range(n)],c,a)
    def glow(self,x,y,w,h,c,a):
        self.box(x-w*.5,y-h*.5,w,h,c,a,style=7)
    def arc(self,x,y,r,width,c,a,start=0,end=tau,n=72):
        count=ceil(abs(end-start)*n/tau)
        if not count:return
        base=len(self.points)
        for j in range(count+1):
            t=start+(end-start)*j/count
            for radius in (r-width*.5,r+width*.5):self.points.append(self.place(x+radius*cos(t),y+radius*sin(t)))
            if j:
                k=base+(j-1)*2
                self.tris.extend((k,k+1,k+3,k+3,k+2,k))
        size=2*(count+1)
        self.uvs.extend([(0,0)]*size);self.colors.extend([rgba(c,a)]*size);self.styles.extend([0]*size)
    def icon(self,k,x,y,d,a=1.):
        if k in self.icons:self.box(x-d/2,y-d/2,d,d,WHITE,a,style=1,uv=self.icons[k])
    def gem(self,j,x,y,r=17):
        self.glow(x,y,r*3.93,r*3.93,R['gems'][j],.58)
        u=(.147,.383,.617,.854)[j]
        self.box(x-r,y-r,2*r,2*r,WHITE,style=2,uv=(u-.11,.231,.22,.44))
    def lock(self,x,y,d=1.):
        self.disc(x,y,16*d,DUSK,.73)
        self.arc(x,y-4*d,6*d,3*d,'fff3be',1.,pi,2*pi,32)
        self.box(x-10*d,y-4*d,20*d,14*d,('ffecab','ef8b24'),cut=2)
        self.disc(x,y+1*d,2*d,'35182d')
        self.box(x-1*d,y+1*d,2*d,5*d,'35182d')
    def length(self,text,size,face='regular'):
        f=self.fonts[face]
        blf.size(f,round(size*self.scale*self.zoom))
        return blf.dimensions(f,str(text))[0]/(self.scale*self.zoom)
    def text(self,msg,x,y,size=18,c=IVORY,align='center',face='regular',a=1.,width=None,shadow=True):
        if a<=.001:return
        px,py=self.place(x,y)
        f=self.fonts[face]
        mag=self.scale*self.zoom
        msg=str(msg)
        fs=round(size*mag)
        blf.size(f,fs)
        wide=blf.dimensions(f,msg)[0]
        if width and wide>width*mag:
            fs=max(9,round(fs*width*mag/wide))
            blf.size(f,fs)
            wide=blf.dimensions(f,msg)[0]
        px=px*self.scale-(wide*.5 if align=='center' else wide if align=='right' else 0.)
        py=self.height-py*self.scale-fs*.34
        self.texts.append((f,msg,round(px),round(py),fs,rgba(c,a),shadow))
    def plate(self,x,y,w,h,purple=False,accent=False):
        self.box(x-3,y+1,w+6,h+7,DUSK,.81,12)
        self.box(x,y,w,h,('ffe299','9f471f') if accent else ('c48747','6e361b'),cut=12)
        self.box(x+3,y+3,w-6,h-6,'281334' if purple else '102d36',cut=10)
        self.box(x+7,y+7,w-14,h-14,('461447','260c2d') if purple else ('123e43','081624'),1,8,6)
        for u in (x+10,x+w-10):
            for v in (y+10,y+h-10):
                self.disc(u,v,3,'74371a');self.disc(u,v-1,2.1,'ffc96f')
    def button(self,action,k,txt,x,y,w,h=38,primary=False,active=False,enabled=True,tone=None,sz=17):
        over=self.widget(action,k,x,y,w,h) if enabled else False
        high=active or over
        if over:self.glow(x+w/2,y+h/2,w*1.72,h*2.35,GOLD,.48)
        self.box(x,y+3,w,h,'0f091a',.84,8)
        self.box(x,y,w,h,('fff999','dc7c29') if primary or high else ('bc864f','75432b') if enabled else '443041',cut=8)
        fill=('fff294','ffae1c') if over else ('ffda5c','ef8c20')
        if not primary:fill=('214f51','226060') if high else ('282437','422337')
        self.box(x+2,y+2,w-4,h-4,fill if enabled else '24192a',cut=7,style=6)
        color='31132b' if primary else tone or (GOLD if active else 'fff0d6')
        self.text(txt,x+w*.5,y+h*.482,sz,color if enabled else '928491',face='title' if primary else 'regular',width=w-15,shadow=not primary)
        return over
    def draw(self):
        s=gpu.state
        s.depth_mask_set(False);s.depth_test_set('NONE');s.blend_set('ALPHA')
        if self.points:
            prog=self.shader;prog.bind()
            prog.uniform_float('screenSize',(self.w,self.h))
            prog.uniform_float('selection',(float(self.g.tab),self.t))
            which='Chest' if self.g.menu=='chest' else 'Closet'
            for key,im in [('frameMap',which),('skinMap','Locked'+str(self.g.tab)),('iconMap','Icons'),('gemMap','Gems')]:
                prog.uniform_sampler(key,self.load(im))
            data={'posIn':np.array(self.points,'f'),'uvIn':np.array(self.uvs,'f'),'tintIn':np.array(self.colors,'f'),'styleIn':np.array(self.styles,'f')[:,None]}
            batch(data,np.array(self.tris,'i')).draw(prog)
        if self.texts:
            w,h=self.width,self.height
            with gpu.matrix.push_pop(),gpu.matrix.push_pop_projection():
                gpu.matrix.load_identity()
                gpu.matrix.load_projection_matrix(Matrix(((2/w,0,0,-1),(0,2/h,0,-1),(0,0,-1,0),(0,0,0,1))))
                for f,msg,x,y,size,color,stroke in self.texts:
                    blf.size(f,size)
                    if stroke:
                        blf.enable(f,blf.SHADOW)
                        if isinstance(stroke,str):
                            blf.shadow(f,5,*rgb(stroke),color[3]);blf.shadow_offset(f,0,0)
                        else:
                            blf.shadow(f,6,.01,.004,.016,color[3]);blf.shadow_offset(f,0,-1)
                    blf.position(f,x,y,0.)
                    blf.color(f,*color)
                    blf.draw(f,msg)
                    if stroke:blf.disable(f,blf.SHADOW)
        self.clear()
