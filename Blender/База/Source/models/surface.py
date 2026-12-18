"""Tileable pixel art built from integer swatches and multiscale grain.
TextureAuthor works with bundled NumPy. BlenderMaterial is a separate adapter.
"""
from pathlib import Path
import zlib,struct,hashlib
import numpy as np
from game.data import BASE,R,read
spec=read('materials')
for i,c in enumerate(R['gems']):
    spec['Gem'+str(i)]=[c,'crystal',.94]
    spec['Rim'+str(i)]=[c,'lamp',2.55]
for i,c in enumerate(R['potion']['colors']):spec['Liquid'+str(i)]=[c,'liquid',.92]
SIZE=96
DENSITY=72

def rgb(code):return tuple(bytes.fromhex(code))
def srgb(code):return tuple(x/255 for x in rgb(code))
def linear(code):
    return tuple(((v+.055)/1.055)**2.4 if v>.04045 else v/12.92 for v in srgb(code))

def png(path,arr,level=8):
    def chunk(key,data):
        return struct.pack('>I',len(data))+key+data+struct.pack('>I',zlib.crc32(key+data)&0xffffffff)
    h,w,c=arr.shape
    body=b''.join(b'\x00'+row.tobytes() for row in arr.astype('uint8'))
    raw=b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',w,h,8,{1:0,3:2,4:6}[c],0,0,0))+chunk(b'IDAT',zlib.compress(body,level))+chunk(b'IEND',b'')
    if not path.exists() or path.read_bytes()!=raw:path.write_bytes(raw)

def brush(name,kind,color):
    n=SIZE
    Y,X=np.mgrid[:n,:n]
    rng=np.random.default_rng(int(hashlib.sha1(name.encode()).hexdigest()[:8],16))
    def grain(w,h):
        return rng.random((n//h,n//w)).repeat(h,0).repeat(w,1)-.5
    def speck():
        return grain(2,2)*.12+grain(3,3)*.10+grain(1,1)*.075
    v=speck()
    if kind=='wood':
        knot=np.sin(X*np.pi/48+np.sin(Y*np.pi/24))
        flow=Y+np.sin(X*np.pi/24)*.7+np.sin((X+Y)*np.pi/48)*1.25+knot*1.6
        f=np.round(flow).astype(int)%n
        v+=grain(16,3)*.2+grain(12,1)[f,X]*.19+.062*np.sin(flow*2.35)
        for _ in range(44):
            j,k=rng.integers(n,size=2)
            v[(f==j)&((X-k)%n<rng.integers(3,28))]+=rng.choice([-.23,-.16,.14])
        v+=.14*grain(24,8)
    elif kind in ('metal','bone','hair'):
        v+=.10*grain(8,3)+.08*grain(12,6)
        if kind=='metal':
            glint=((X+2*Y+np.floor(grain(4,4)*2))%48)
            v+=(glint<3)*.105-(glint==4)*.08
            v+=.09*grain(6,1)
    elif kind in ('rock','plaster'):
        v+=.19*grain(12,8)+.15*grain(6,4)+.09*grain(3,2)
        for j in range(6):
            a,b=rng.integers(n,size=2)
            for i in range(13):
                if rng.random()<.54:a+=1
                b+=rng.integers(0,2)
                v[b%n,a%n]-=.11
                v[b%n,(a+1)%n]+=.075
    elif kind in ('cloth','leather'):
        v+=.19*grain(6,6)+.125*grain(3,3)+.032*((X+Y)%2)
        v+=.11*(grain(2,2)>.41)
    elif kind in ('crystal','liquid','glass'):
        v+=.16*grain(6,6)+.09*grain(12,12)
        for i in range(13):
            a,b=rng.integers(n-5,size=2)
            v[a:a+2,b:b+2]+=.35
            v[a+2:a+4,b+2:b+4]+=.21
    elif kind=='plain':v*=.16
    else:v*=.53
    v=np.round(v*16)/16.
    a=np.array(rgb(color))[None,None,:].astype(float)
    base=a*(1+v[:,:,None])
    dark=np.minimum(v,0)[:,:,None]
    base+=dark*np.array([6,18,-28])
    if kind in ('metal','wood','cloth'):base+=np.maximum(0,v-.08)[:,:,None]*np.array([55,43,20])
    return np.clip(base,1,255).astype('uint8')

def values(k):
    item=spec[k]
    color,kind=item[:2]
    strength,metal,alpha=([0,0,1] if len(item)==2 else (item[2:]+[0,0,1][len(item)-2:]))
    rough={'glass':.19,'metal':.36,'liquid':.21,'crystal':.23,'cloth':.83,'bone':.54,'wood':.56}.get(kind,.72)
    return color,kind,strength,metal,alpha,rough

def generate():
    import json
    target=BASE/'Textures'
    out={}
    for folder in ('Albedo','Emission','Opacity'):(target/folder).mkdir(exist_ok=True)
    for k in spec:
        color,kind,glow,metal,alpha,rough=values(k)
        arr=brush(k,kind,color)
        for folder,a in [('Albedo',arr),('Emission',np.full((SIZE,SIZE,1),255 if glow else 0)),('Opacity',np.full((SIZE,SIZE,1),round(255*alpha)))]:
            png(target/folder/(k+'.png'),a)
        out[k]=dict(color=color,kind=kind,emission=glow,metallic=metal,opacity=alpha,smoothness=round(1-rough,3),pixels_per_m=DENSITY)
    (target/'mapping.json').write_text(json.dumps(out,indent=2),encoding='utf8')
    return out

MATS={}
def material(k):
    import bpy
    if k in MATS:return MATS[k]
    name='Base.'+k
    m=bpy.data.materials.new(name)
    color,kind,glow,metal,alpha,rough=values(k)
    m.diffuse_color=(*linear(color),alpha)
    m.metallic=metal;m.roughness=rough
    m['swatch']=k
    m['emission']=glow
    m['alpha']=alpha
    m.use_nodes=True
    nodes=m.node_tree.nodes
    bs=next(n for n in nodes if n.type=='BSDF_PRINCIPLED')
    bs.inputs['Metallic'].default_value=metal
    bs.inputs['Roughness'].default_value=rough
    bs.inputs['Alpha'].default_value=alpha
    bs.inputs['Base Color'].default_value=m.diffuse_color
    tex=nodes.new('ShaderNodeTexImage')
    tex.image=bpy.data.images.load(str(BASE/'Textures'/'Albedo'/(k+'.png')),check_existing=True)
    tex.image.pack()
    tex.interpolation='Closest';tex.extension='REPEAT'
    tex.location=(-470,290)
    nodes.active=tex
    m.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
    if glow:
        m.node_tree.links.new(tex.outputs['Color'],bs.inputs['Emission Color'])
        bs.inputs['Emission Strength'].default_value=glow
    if alpha<1:
        m.surface_render_method='BLENDED'
        m.use_transparency_overlap=False
    MATS[k]=m
    return m
