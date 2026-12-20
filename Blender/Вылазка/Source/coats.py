"""Source for the painted, distressed workshop surfaces and stitched fabric.
Only new materials are registered, inside the isolated library build process.
"""
import json
from pathlib import Path
import numpy as np
from models import surface as tile

# Name: hex swatch, finish, emission, metallic, opacity.
coats={
    'Patina': ['387075','metal',0,.32],
    'Rust': ['965238','metal',0,.46],
    'Oxide': ['553939','metal',0,.35],
    'Rafter': ['443340','metal',0,.27],
    'Soot': ['292332','metal',0,.17],
    'Stripe': ['ed9b27','metal',0,.18],
    'Paint': ['e17845','metal',0,.12],
    'Ceiling': ['322d44','metal',0,.2],
    'Workshop': ['43636c','plaster'],
    'WorkshopB': ['3f536b','plaster'],
    'Warehouse': ['524352','rock',0,.17],
    'Glaze': ['b97043','metal',0,.23],
    'Twilight': ['4645a1','lamp',.48,.06],
    'Neon': ['27edff','lamp',3.3,.04],
    'Filament': ['ffbc6a','lamp',5.75,.06],
    'Chalk': ['ffedcd','plain',.48],
    'Mica': ['adfdfd','glass',1.22,.13,.61],
    'MintGlass': ['84fada','glass',.86,.04,.86],
    'Bunny': ['d99ca0','cloth'],
    'Teddy': ['aa663b','cloth'],
    'Elephant': ['829579','cloth'],
    'ToyLight': ['e4c3a0','cloth'],
    'Thread': ['41222e','cloth'],
    'Scar': ['8b2f3b','cloth'],
    'Hex': ['ff2017','lamp',3.9],
    'RedHot': ['e63d15','lamp',1.64],
    'Coal': ['241928','metal',0,.44],
    'Enamel': ['37729c','metal',0,.26],
    'Circus': ['b43135','metal',0,.28],
    'Denim': ['3c5366','cloth'],
    'Porcelain': ['e8bc83','plain',0,.11],
    'Tarnish': ['604135','metal',0,.39],
    'Jester': ['633959','cloth'],
    'Cap': ['22435e','metal',0,.29],
    'Cherry': ['a12b32','cloth'],
    'BearNap': ['83402c','cloth'],
    'RoseNap': ['ad6476','cloth'],
    'MossNap': ['84815a','cloth'],
    'Ochre': ['d98234','cloth'],
    'RosePatch': ['d18d9d','cloth'],
    'Horn': ['301928','metal',0,.19],
    'Cinder': ['611533','metal',.12,.24],
    'Blaze': ['ff4931','lamp',2.4],
    'Cord': ['de9055','cloth']
}
def grain(seed,key,swatch):
    # 72 pixels per metre. The two large sheets are used by metric room UVs.
    n=384 if key in ('Workshop','WorkshopB','Warehouse','Ceiling') else 96
    y,x=np.mgrid[:n,:n]
    rng=np.random.default_rng(seed)
    def rgb(h):return np.array(tile.rgb(h),dtype=float)
    def noise(u,v=None):
        v=v or u
        return rng.random((n//v,n//u)).repeat(v,0).repeat(u,1)-.5
    def field(scale,aspect=1):
        block=scale*aspect
        h,w=n//block,n//scale
        q=rng.random((h,w))-.5
        a,b=x/scale,y/block
        i,j=a.astype(int),b.astype(int)
        u=a-i;v=b-j
        row0=q[j,i]*(1-u)+q[j,(i+1)%w]*u
        row1=q[(j+1)%h,i]*(1-u)+q[(j+1)%h,(i+1)%w]*u
        return row0*(1-v)+row1*v
    base=rgb(swatch)
    agg=field(8)+field(4)*.43+noise(2)*.25+noise(1)*.15
    a=np.broadcast_to(base,(n,n,3)).copy()
    f=agg*.38+noise(2)*.12
    if key in ('Workshop','WorkshopB'):
        # Brick and chips under a torn coat of teal paint.
        old=field(48)*1.02+field(16)*.51+field(6)*.37+noise(3)*.17+noise(1)*.061
        stain=field(6,8)*.21+field(32)*.21
        border=np.minimum(y,n-y)
        old+=np.maximum(0,(22-border)/29)
        exposed=old>.248
        undercoat=old>.153
        j=(y//12).astype(int);u=x+(j%2)*16
        joint=(y%12<1)|(u%32<2)
        brick=rgb('914938')*(.85+.22*noise(32,12)[:,:,None])
        brick[joint]=rgb('423341')
        a[undercoat]=rgb('876257')
        a[exposed]=brick[exposed]
        f+=stain+field(16)*.24
        f[(undercoat!=np.roll(undercoat,1,axis=0))]+=.32
        f[(exposed!=np.roll(exposed,-1,axis=0))]-=.37
        f-=np.maximum(0,(26-border)/53)
        f-=((noise(8,48)>.39)&(np.roll(old,-1,0)>.19))*.17
    elif key=='Warehouse':
        f+=noise(12)*.15+field(32)*.26
        wet=field(24)+.45*field(8)+.3*field(4)
        a[wet>.24]=rgb('695361')
        f+=noise(96)*.16
        f[((x%96<2)|(y%96<2))]-=.58
        f[((x%96==2)|(y%96==2))]+=.21
        rivet=((abs(x%96-48)-42)**2+(abs(y%96-48)-42)**2)
        f[rivet<5]-=.47
        f[(rivet<10)&(rivet>=5)]+=.21
        f[wet<-.18]-=.19
    elif key=='Ceiling':
        f+=.19*noise(48,96);f[x%48<2]-=.46;f[y%96<2]-=.54
        f[(x%48==2)|(y%96==2)]+=.24
    elif key in ('Patina','Oxide','Glaze','Rust','Soot','Stripe','Paint','Rafter','Enamel','Circus','Coal','Cap','Tarnish'):
        f+=noise(8,2)*.14
        peel=field(12)*.61+agg*.68+noise(2)*.13
        tint='7e3d2c' if key in ('Patina','Enamel','Circus') else '432c36'
        a[peel>.32]=rgb(tint)
        f[(peel>.257)&(peel<=.32)]+=.34
        f[(x+2*y)%48<2]+=.073
        f[(x+2*y)%48==2]-=.08
        f[noise(1)>.479]+=.18
    elif key in ('BearNap','RoseNap','MossNap','Ochre','RosePatch','Cord'):
        # Broad squares of worn nap on the larger mascots. Raised thread and embroidery use geometry.
        f=.49*noise(4)+.27*field(12)+.12*noise(2)+.066*noise(1)
        f[(x+y)%4==0]+=.052
        f[agg<-.344]-=.13
    elif key in ('Horn','Cinder'):
        f+=.17*noise(4)+.108*noise(6,2)
    elif key in ('Bunny','Teddy','Elephant','ToyLight','Thread','Scar','Denim','Jester','Cherry'):
        f+=noise(3)*.19+noise(2)*.09+noise(6)*.14
        f[(x+y)%3==0]+=.051
        f[agg>.364]+=.121;f[agg<-.358]-=.138
    else:
        f*=.54
    paint=a*(1+np.round(f*16)[:,:,None]/16)
    paint+=np.maximum(0,f-.025)[:,:,None]*np.array([63,41,12])
    return np.clip(paint,2,255).astype('uint8')

def register(folder,unity,mode):
    tile.spec.update(coats)
    if mode=='verify':return
    home=folder/'Textures'/'Albedo'
    home.mkdir(exist_ok=True,parents=True)
    target=unity/'Textures'/'Foundry'
    if mode=='all':target.mkdir(exist_ok=True,parents=True)
    records={}
    base=tile.BASE
    try:
        # Keep all texture files of the earlier base untouched.
        tile.BASE=folder
        for i,k in enumerate(coats):
            color,kind,glow,metal,alpha,rough=tile.values(k)
            data=grain(20178+i,k,color)
            tile.png(home/(k+'.png'),data)
            if mode=='all':
                tile.png(target/(k+'.png'),data)
                records[k]=dict(color=color,emission=glow,metallic=metal,opacity=alpha,
                    smoothness=.51 if k=='Warehouse' else 1-rough,texture='Textures/Foundry/'+k+'.png')
            tile.material(k)
    finally:
        tile.BASE=base
    if mode=='all':
        (target/'mapping.json').write_text(json.dumps(records,indent=2),encoding='utf8')
