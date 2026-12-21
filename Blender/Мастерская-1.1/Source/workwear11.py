"""A single painted atlas for the Explorer's cloth and leather.
Keep the crew stripes and facial animation materials independent.
All projections are made in the *rest* pose, in metres.
"""
from pathlib import Path
from math import atan2,pi,sin,cos
from mathutils import Vector
import shutil,json
import numpy as np
from models import surface

ROOT=Path(__file__).resolve().parents[1]
FABRIC=ROOT/'Outfit'
TILES=FABRIC/'Textures'/'Albedo'
EXPORT=ROOT.parents[1]/'Unity'/'Assets'/'Art'/'Textures'/'Outfit'
# From warm ochre at the lit edges to aubergine in the soot under folded cloth.
CANVAS={
    'Canvas':('c35e1a','ffb711','fff174'),
    'Amber':('91351b','ef920c','ffdb3a'),
    'Gold':('b3490b','ffac00','ffec5a'),
    'Ochre':('692029','cb6620','ffad37'),
    'Worn':('632434','b55825','ee9031'),
    'Sun':('d9680c','ffcb23','fff991'),
    'Burnt':('501934','994124','f1881c'),
}
HIDE={
    'Leather':('1b1126','463047','936275'),
    'Trim':('23152c','5a3a51','ae736b'),
    'Strap':('27142c','573047','a06560'),
    'Plum':('371734','764064','be707c'),
    'Boot':('130f22','392e42','976451'),
    'Wine':('251324','502839','9e5863'),
    'Sole':('100b1b','251c2a','54363c'),
    'Piping':('35212a','814333','ee8c5a'),
}
# Each colour has clean, abraded and concentrated scuff variants.
IDENT={name:3*i for i,name in enumerate([*CANVAS,*HIDE])}
SIZE=128
def rgb(v):return np.array(list(bytes.fromhex(v)),dtype=float)
def swatch(kind,hue,stage):
    rng=np.random.default_rng(12871+IDENT[kind]+stage)
    base=kind in CANVAS
    a,b,c=map(rgb,hue)
    y,x=np.mgrid[:SIZE,:SIZE]
    def stroke(w,h):
        return rng.uniform(-1,1,(SIZE//h,SIZE//w)).repeat(h,0).repeat(w,1)
    # Large facets and dry brush streaks. Shadows along a fold are plum,
    # against a narrow honey highlight on the upper side.
    blocks=stroke(8,8)*.127+stroke(4,4)*.123+stroke(2,2)*.094
    grain=stroke(1,1)
    fold=(y*2+x+3*(y//21))%47
    tint=blocks+(.041 if base else .063)*grain
    tint+=np.where((fold<2)&(blocks<-.14),-.13,0)
    tint+=np.where((fold>43)&(blocks>.17),.16,0)
    # Ragged paint chips in tight groups at a knee, elbow or fingertip.
    scars=np.zeros_like(tint)
    for i in range((9,18,29)[stage]):
        u,v=rng.integers(3,126,2)
        r=(1.34,2.4,4.38)[stage]*rng.uniform(.55,1.56)
        for j in range((4,7,9)[stage]):
            x0,y0=np.round((u,v)+rng.normal(size=2)*r*1.52).astype(int)
            size=r*rng.uniform(.36,1.33)
            q=(x-x0)/max(.58,size);t=(y-y0)/max(.58,size*.816)
            spot=1.34-(q*q+t*t+q*t*.65+grain*.29)
            scars=np.maximum(scars,spot)
    scars+=stroke(2,2)*.26+grain*.18
    high=np.roll(scars,1,axis=0)
    tint+=np.where((high>.59)&(scars<.39),.37,0)
    tint+=np.where((grain>.94)&(blocks>.15),.17,0)
    tint=np.round(tint*12)[:,:,None]/12
    paint=b+np.minimum(tint,0)*(b-a)+np.maximum(tint,0)*(c-b)
    if base:
        paint=np.where((scars>.49)[:,:,None],rgb('a14b2a')+tint*85,paint)
        paint=np.where((scars>.898)[:,:,None],rgb('672c35')+tint*65,paint)
        paint=np.where((scars>1.16)[:,:,None],rgb('51263c')+tint*88,paint)
    else:
        paint=np.where((scars>.54)[:,:,None],b*.46+c*.54+tint*41,paint)
        paint=np.where((scars>1.09)[:,:,None],b*.19+c*.81+tint*49,paint)
        paint=np.where(((high>.61)&(scars<.39))[:,:,None],a*.827+b*.238,paint)
    return paint.clip(0,255).astype('uint8')

def abrasion(seed,sleeve):
    """Continuous field, crossing all the coloured panels at a bent joint."""
    rng=np.random.default_rng(seed)
    y,x=np.mgrid[:SIZE,:SIZE]
    def speck(d):
        return rng.uniform(-1,1,(SIZE//d,SIZE//d))[y//d,x//d]
    raise_edge=speck(4)*.154+speck(2)*.094+speck(8)*.076+speck(1)*.059
    fleck=speck(4)*.339+speck(2)*.442+speck(1)*.197
    warm=(1.03-y/390)+raise_edge*.39
    if sleeve:
        warm-=.105*np.cos(.24*y+.085*x+np.sin(.12*x))
        field=-.89+fleck
        for a,b,w,h in [(32,65,8,7),(30,77,5,5),(21,68,6,6),(76,62,7,6),(62,56,4,5),
                        (82,57,4,4),(60,74,6,3),(101,58,4,4),(42,71,3,3),(46,62,2,2)]:
            field=np.maximum(field,.78-((x-a)/w)**2-((y-b)/h)**2+fleck)
        field+=.22*speck(1)
    else:
        # A visibly worn knee cap, tapering into isolated chips. Open seam is at the back.
        u=(x-64)/6.94
        v=(y-64)/9.87
        field=1.03-.78*u*u-.82*v*v-.074*u*v+.89*fleck
        field=np.maximum(field,.17-(u*.65)**2-(v*.63)**2+1.17*fleck)
        for a,b,w,h in ((56,57,3,3),(50,73,3,2),(75,69,2,3),(69,49,3,2),(54,77,3,4)):
            field=np.maximum(field,.41-((x-a)/w)**2-((y-b)/h)**2+fleck)
        warm=1-.1*(y>70)+raise_edge*.41-.117*np.maximum(0,np.cos(.34*y+.08*x))
    colour=np.where((field>-.11)[:,:,None],rgb('ad5622'),rgb('ffb00e'))
    tint=np.where((field>.135)[:,:,None],rgb('803831'),colour)
    tint=np.where((field>.414)[:,:,None],rgb('662c39'),tint)
    tint=np.where((field>.765)&(np.roll(field,-1,axis=0)<.532),warm*.77,warm)[:,:,None]*tint
    tint+=np.where(((fleck>.713)&(field>.21))[:,:,None],rgb('8a4b0d'),0)
    return (tint+raise_edge[:,:,None]*30).clip(0,255).astype('uint8')

def gusset(seed):
    # A continuous panel between the crew stripe and the elbow. Closely
    # spaced dark stitches disappear under a broad honey-coloured rolled fold.
    rng=np.random.default_rng(seed)
    y,x=np.mgrid[:SIZE,:SIZE]
    def layer(side):
        return rng.uniform(-1,1,(SIZE//side,SIZE//side))[y//side,x//side]
    noise=.076*layer(4)+.065*layer(2)+.052*layer(1)
    warm=.81+noise+.064*np.sin(.221*x-.022*y)
    for u,v,slant,length in [(12,85,.31,19),(23,19,-.52,32),(48,66,.31,38),
                              (77,47,-.283,26),(97,81,.125,31),(104,15,-.4,27)]:
        bend=y-v+slant*(x-u)+np.sin(.074*x)*3+noise*5
        a=np.clip(1-abs(x-u)/length,0,1)
        warm+=a*(.28*np.exp(-((bend+5)/3.3)**2)-.423*np.exp(-(bend/4.15)**2))
    t=np.clip(warm,0,1)[:,:,None]
    tone=rgb('6d2e25')+(rgb('ffbd16')-rgb('6d2e25'))*t
    for u in (38,90):
        d=x-u+np.rint(.98*np.sin(y*.08))
        tone*=np.where((d==1)[:,:,None],.537,1.)
        tone+=np.where(((d==0)&(y%6<4))[:,:,None],rgb('294326'),0)
    stain=layer(4)*.68+layer(2)*.34+layer(1)*.25
    tone=np.where(((stain>.79)&(warm<.743))[:,:,None],rgb('904222'),tone)
    return tone.clip(0,255).astype('uint8')

def textiles():
    TILES.mkdir(parents=True,exist_ok=True)
    pixels=np.empty((8*SIZE,8*SIZE,3),dtype='uint8')
    pixels[:]=[99,57,42]
    for name,palette in {**CANVAS,**HIDE}.items():
        for stage in range(3):
            i=IDENT[name]+stage
            x,y=i%8*SIZE,(7-i//8)*SIZE
            pixels[y:y+SIZE,x:x+SIZE]=swatch(name,palette,stage)
    for i in range(48,54):
        x,y=i%8*SIZE,(7-i//8)*SIZE
        pixels[y:y+SIZE,x:x+SIZE]=abrasion(8317+i,i>=50) if i<52 else gusset(938+i)
    table={}
    original=surface.BASE
    try:
        surface.BASE=FABRIC
        for key,color,f in [('Overall','efa112',.274),('Doeskin','583549',.43)]:
            surface.spec[key]=[color,'plain',0,0]
            # Both shaders share one file in the player.
            surface.png(TILES/(key+'.png'),pixels)
            surface.material(key)
            table[key]=dict(color=color,emission=0,metallic=.036,opacity=1,
                        smoothness=f,texture='Textures/Outfit/Overall.png')
    finally:surface.BASE=original
    (TILES/'mapping.json').write_text(json.dumps(table,indent=2),encoding='utf8')

def publish():
    EXPORT.mkdir(parents=True,exist_ok=True)
    for n in ('Overall.png','mapping.json'):
        shutil.copyfile(TILES/n,EXPORT/n)

def unroll(co,mid,reach,density,vertical):
    # Tubular charts open at the inside seam. Do not interpolate across the seam.
    a=atan2(mid.x,mid.y)
    t=atan2(co.x,co.y)
    if t-a>pi:t-=2*pi
    if a-t>pi:t+=2*pi
    return .5*reach*t/pi,(co.z-vertical)*density

def dress(rig):
    textiles()
    seen=set()
    for obj in rig.children_recursive:
        if obj.type!='MESH' or obj.data in seen or obj.data.shape_keys:continue
        name=obj.name
        if name in ('Strap • woven','Hood trim • ribbon'):continue
        seen.add(obj.data)
        mesh=obj.data
        names=[m.name for m in mesh.materials]
        palette=[n.split('_')[-1] if n.startswith('Wear_') else n for n in names]
        if not any(n in IDENT for n in palette):continue
        actual=[surface.material('Overall') if n in CANVAS else surface.material('Doeskin')
                if n in HIDE else m for n,m in zip(palette,mesh.materials)]
        short=list(dict.fromkeys(actual))
        lookup=[short.index(m) for m in actual]
        tm=obj.matrix_world
        pts=[tm@v.co for v in mesh.vertices]
        centre=sum(pts,Vector())/len(pts)
        side=1 if centre.x>=0 else -1
        fore='Sleeve • forearm.' in name
        sleeve='Sleeve • ' in name
        glove=name.startswith(('Glove','Flex.','Cap.','Thenar','Cuff •','Welt •','Gauntlet','Guard •','Binding •','Basting •','Cover •','Tendon •'))
        boot=name.startswith(('Boot','Toe','Tread','Outsole','Lacing','Tongue.'))
        pants=name.startswith('Leg •')
        tex=mesh.uv_layers[0].uv
        seed=sum(ord(c)*(1+i) for i,c in enumerate(name))
        delta=.024*sin(seed*.9),.012*cos(seed*.77)
        dest=[]
        for p in mesh.polygons:
            idx=p.material_index
            dest.append(lookup[idx])
            k=palette[idx]
            if k not in IDENT:continue
            local=[pts[i] for i in p.vertices]
            mid=sum(local,Vector())/len(local)
            normal=(tm.to_3x3()@p.normal)
            axis=max(range(3),key=lambda j:abs(normal[j]))
            stage=0
            if names[idx].startswith('Wear_'):
                stage=2 if fore or 'Knee' in names[idx] else 1
            if pants and mid.y<-.028 and abs(mid.z-.456)<.072:stage=2
            if fore and .876<mid.z<.939:stage=max(stage,1)
            if boot and mid.y<-.105:stage=1
            if glove and name.startswith(('Glove.','Glove • guard','Cap.','Cuff •','Gauntlet')):stage=1
            i=IDENT[k]+stage
            knee=pants and .233<mid.z<.634 and k in CANVAS
            panel=sleeve and not fore and mid.z<1.091 and k in CANVAS
            if panel:i=52+int(side>0)
            if knee or fore:
                i=(48 if knee else 50)+int(side>0)
            for loop,co in zip(p.loop_indices,local):
                if panel:
                    pivot=Vector((.164286*side,0,0))
                    x,y=unroll(co-pivot,mid-pivot,.426,11.74,1.04365)
                elif knee or fore:
                    pivot=Vector((.131*side if knee else .164286*side,0,0))
                    pt,pc=co-pivot,mid-pivot
                    pt.y*=-1
                    pc.y*=-1
                    x,y=unroll(pt,pc,.397,1.29 if knee else 2.19,.46 if knee else .947)
                elif sleeve or pants:
                    pivot=Vector((.164286*side if sleeve else .129*side,0,0))
                    x,y=unroll(co-pivot,mid-pivot,.385,1.42 if fore else 1.16,centre.z)
                else:
                    # Planar mapping on the small fittings avoids pinched pixels at poles.
                    v=co-centre
                    r=2.84 if glove else 1.658 if boot else 1.094
                    x=(v.x if axis!=0 else v.y)*r
                    y=(v.z if axis!=2 else v.y)*r
                u=max(.051,min(.949,.5+x+(0 if knee or fore or panel else delta[0])))
                v=max(.051,min(.949,.5+y+(0 if knee or fore or panel else delta[1])))
                tex[loop].vector=((i%8+u)/8,(i//8+v)/8)
        mesh.materials.clear()
        for m in short:mesh.materials.append(m)
        for p,j in zip(mesh.polygons,dest):p.material_index=j
        mesh.update()
