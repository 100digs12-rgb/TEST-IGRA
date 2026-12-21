"""Hand-painted materials for the Inn, and the fixed shooting targets.
The first UV set carries colour, the second is baked by patina11. Axes Z up.
"""
from pathlib import Path
import math,json,shutil
import numpy as np
from models import surface
ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT.parents[1]/'Unity'/'Assets'/'Art'/'Textures'/'Tavern'
# Shadows retain coloured bounce. The deep planes of the slate blocks stay cool.
TABLE={
    'InnMortar': ('100e20','24192c','392d4b','plaster'),
    'InnPlaster':('472036','773742','b35a45','plaster'),
    'InnPaver':  ('1f1b34','4b4764','776988','slate'),
    'InnBasalt': ('24213e','514b68','8b7580','slate'),
    'InnArch':   ('2c2b47','736780','a6949b','slate'),
    'InnAshlar': ('28203f','554660','907480','slate'),
    'InnGrout':  ('150f23','322642','594355','slate'),
    'InnLintel': ('351727','683128','bb6131','oak'),
    'InnElm':    ('401629','713125','b46a39','oak'),
    'InnHoney':  ('641e21','af5126','ed9d48','oak'),
    'InnTread':  ('581828','a34222','e1752b','board'),
    'InnBoard':  ('321a24','692826','ad5129','board'),
    'InnSeat':   ('301522','5e2524','a74c2e','board'),
    'InnWax':    ('41162c','782d24','b94a28','board'),
    'InnSplit':  ('150f21','371d28','70331c','oak'),
    'InnStave':  ('74301c','ba5820','f29a41','grain'),
    'InnCask':   ('8a3215','ca6425','ffad55','grain'),
    'InnRings':  ('9a391e','d57626','ffb543','target'),
    'InnEnd':    ('75331b','b25422','ef9a48','end'),
    'InnBand':   ('130c1a','332334','786277','metal'),
    'InnStrap':  ('301229','753d26','bd7026','metal'),
    'InnLatten': ('66301b','c16b20','ffcd55','metal'),
    'InnPane':   ('c4400b','ffac1f','fff6aa','pane'),
    'PortGold':  ('a44a0f','efa229','fff074','alloy'),
    'PortBlaze': ('c8681c','ffbf40','fff9b6','alloy'),
    'PortAged':  ('431523','a84f16','f7931e','alloy'),
    'PortRust':  ('251428','693835','c77037','alloy'),
    'PortIron':  ('100f23','36283b','866178','alloy'),
    'PortSteel': ('22213c','4b3b50','a78373','alloy'),
    'PortRose':  ('400623','83152b','ef5a19','oak'),
    'PortRed':   ('380c23','b2182c','ed523e','velvet'),
    'PortCord':  ('26071e','711128','c13532','velvet'),
    'PortGlass': ('b62b12','ff9c19','fff57d','milk'),
    'PortFace':  ('0a0613','14132a','4a4063','slate'),
    'PortLac':   ('890d07','f2360a','ff882b','plaster'),
    'PortPearl': ('b57026','ffe599','ffffdc','metal'),
    'PortBlue':  ('11407d','0db3ed','4ffeff','slate'),
    'SnugSlate': ('141023','413853','957a8e','shale'),
    'SnugBlue':  ('15152b','474260','97869a','shale'),
    'SnugAsh':   ('130c1e','35263b','775454','shale'),
    'SnugSoot':  ('0e0812','271723','723730','shale'),
    'SnugIron':  ('0b0813','302134','855566','alloy'),
    'SnugEdge':  ('181421','584352','ad6951','alloy'),
    'SnugElm':   ('33112b','94252a','ee7638','oak'),
    'SnugChip':  ('651628','bb4821','ffb544','oak'),
    'SnugPine':  ('632127','e78137','ffd778','end'),
    'SnugBark':  ('1a0d20','502230','c75428','oak'),
    'SnugBlack': ('140718','3b1821','c0470b','oak'),
    'SnugAshes': ('380d0a','b12f13','ff8731','slate'),
    'SnugEmber': ('8f1002','f34904','ffb20e','plaster'),
    'SnugFlame': ('b31700','ff4a00','ff8215','plaster'),
    'SnugLight': ('ff5100','ff9801','ffeb24','plaster'),
    'SnugWhite': ('ffbd14','fff160','fffbd7','plaster'),
    'SnugWax':   ('ca5c18','ffb341','ffffbf','plaster'),
    'SnugDrop':  ('d57615','ffdf79','ffffde','plaster'),
    'SnugWelt':  ('270520','650d24','cd233c','velvet'),
    'SnugVelvet':('490921','ab142b','f75242','velvet'),
    'SnugCrease':('170619','3c0d29','8d1b32','velvet'),
    'SnugPiping':('44091d','c63425','e85f31','velvet'),
    'SnugRug':   ('540820','931428','dd6036','carpet'),
    'SnugBoard': ('41172a','953126','fa863d','board'),
    'SnugOak':   ('33132a','7e2920','df7135','oak'),
    'SmithPlank':('290d1a','ab3520','ff8731','oak'),
    'SmithJoint':('1f0c1a','701e17','d46222','grain'),
    'SmithBead': ('6b1a14','e25919','ffbe44','board'),
    'SmithOak':  ('1e0a1a','631629','b1381a','oak'),
    'SmithTusk': ('240a12','972714','e68728','grain'),
    'SmithBand': ('260d23','b95513','ffae1c','alloy'),
    'SmithGold': ('521915','f39a16','fff197','alloy'),
    'SmithGlow': ('ab4e1b','ffc43a','fffee9','metal'),
    'SmithDark': ('080817','181326','523e57','shale'),
    'SmithSteel':('0f0c22','3e3253','837c9c','alloy'),
    'SmithIron': ('18132a','5d5576','bfadc7','alloy'),
    'SmithEdge': ('392244','a197b4','ebdbb9','alloy'),
    'SmithCast': ('22152e','5c516d','b39889','metal'),
    'SmithOx':   ('030c17','0c3446','14707e','oak'),
    'SmithOxL':  ('061023','0d4658','258689','oak'),
    'SmithOxD':  ('0c0c25','12243b','246374','oak'),
    'SmithTile': ('08091d','18143a','514580','slate'),
    'SmithAzure':('061139','1224a5','5344e7','slate'),
    'SmithInlay':('083e5f','12a6ba','8bffff','plaster'),
    'SmithPlasma':('006bc4','00deff','b6ffff','plaster'),
    'SmithWine': ('270618','8b0b22','d44027','plaster'),
    'SmithRed':  ('400617','ce1921','fc7632','slate'),
    'SmithRuby': ('730311','fc2510','ffbf61','plaster'),
    'SmithCoal': ('e93c0a','ff9812','fff368','plaster'),
    'SmithJade': ('005328','03bc32','9cf936','slate'),
    'SmithLeaf': ('00aa13','48ee12','ccff7a','slate'),
    'SmithDeep': ('03082c','0a47b9','187afe','plaster'),
    'SmithSand': ('02acde','5dedff','ffffff','plaster'),
    'SmithFoam': ('51e7ff','bcffff','ffffff','plaster'),
    'SmithParch':('745034','e3b272','fff7bd','plaster'),
    'SmithHide': ('19081a','621723','c34a17','velvet'),
    'SmithGlass': ('0c4285','459bfa','c2fdff','plaster'),
    'SmithFace': ('191329','625477','ddc4a0','alloy'),
    'SmithDigits': ('080719','fff3cd','fff7b1','numbers')
}
N=128

def colour(t):
    return np.array(surface.rgb(t),dtype='f')

def grain(index,kind,hues):
    y,x=np.mgrid[:N,:N]
    rng=np.random.default_rng(10863+index*17)
    def noise(h,w):
        return rng.uniform(-1,1,(N//h,N//w))[y//h,x//w]
    def blur(a):
        return (3*a+sum(np.roll(a,d,(0,1)) for d in ((-1,0),(1,0),(0,1),(0,-1))))/7
    small=noise(1,1);chips=noise(2,2)
    a,b,c=map(colour,hues)
    if kind in ('oak','grain','board','target'):
        # Long fibres go across local U except on the upright staves.
        vertical=kind in ('grain','target')
        q,p=(y,x) if vertical else (x,y)
        speed=2*math.pi/N
        crooked=1.63*np.sin(speed*q)+.74*np.sin(2*speed*p+speed*q)
        bent=np.rint(p+crooked).astype(int)%N
        runs=rng.uniform(-1,1,(N,))[bent]
        def streak(h,w):return rng.uniform(-1,1,(N//h,N//w))[q//h,bent//w]
        ratio=.76 if kind=='board' else .94
        field=runs*.174+streak(32,4)*.255+streak(8,2)*.179+streak(4,1)*.106+small*.058
        field+=np.where(streak(16,1)>.936,.216,0)-np.where((runs<-.46)&(streak(4,1)<-.75),.26,0)
        field=blur(field)*ratio+field*.18
        if kind in ('grain','target','oak'):
            for i in range(7):
                x0,y0=rng.integers(9,N-9,2)
                dx,dy=(p-x0)*2,(q-y0)
                ring=np.sqrt(dx*dx+dy*dy)
                field-=(ring<2.1)*.63+(np.abs(ring-4.1)<.76)*.18
                field+=((ring<5.4)&(p<x0)&(ring>3.1))*.29
        if kind=='target':
            radius=np.sqrt((x-63.5)**2+((y-63.5)*1.087)**2)+blur(chips)*.85
            red=(radius<14.2)|((radius>27.5)&(radius<41.5))
            paint=np.where(red[:,:,None],colour('b92014'),colour('ffc366'))
            paint+=np.where(red[:,:,None],colour('671e0b'),colour('514413'))*field[:,:,None]
            worn=(chips<-.77)&(small<-.71)
            for x0,y0,z in [(69,59,2.4),(42,71,1.9),(92,58,1.76),(63,65,2.1),(56,53,1.6),(47,87,1.3)]:
                dist=np.sqrt((x-x0)**2+1.49*(y-y0)**2)
                paint[dist<z+.65]*=.56
                paint[dist<z]*=.53
                paint[(dist<z+.65)&(y>y0)] +=colour('ca6d24')*.73
            raw=b+field[:,:,None]*(c-a)*.59
            return np.where(((radius<52.6)&~worn)[:,:,None],paint,raw).clip(0,255).astype('uint8')
    elif kind=='end':
        r=np.sqrt((x-67)**2+(y-62)**2)+noise(8,4)*.6
        field=noise(1,2)*.09+.18*np.sin(r*1.03)+.087*np.sin(.35*r)+.086*chips
        field-=np.where((r%6)<1,.32,0)
    elif kind=='velvet':
        # The nap picks up the light differently along two interwoven threads.
        weave=np.where((x+3*y)%6<2,.31,-.17)
        field=blur(noise(8,8))*.2+blur(blur(chips))*.244+weave*.34+small*.07
        field-=np.where((chips<-.86)&(small<-.21),.23,0)
        field+=np.where((chips>.89)&(small>.14),.26,0)
    elif kind=='shale':
        # Slate has large blue facets and shorter chipped, pale flakes.
        mass=noise(16,16)*.284+noise(4,8)*.194+noise(4,4)*.26
        base=blur(blur(mass))
        field=base*.71+chips*.121+small*.073
        flake=mass*.72+chips*.21+small*.27
        field-=.162*(flake<-.41)
        field+=.397*(flake>.544)+.312*((small>.895)&(base>.177))
    elif kind=='numbers':
        from ram11 import numerals
        return numerals()
    elif kind=='carpet':
        from snug11 import weave
        return weave()
    elif kind=='alloy':
        # Irregular dark pits with a turned lip on the lighter side.
        poise=blur(noise(8,4))*.24+blur(chips)*.27+small*.09
        pits=(poise+blur(noise(4,4))*.12>.234)
        field=poise*.833+np.where(np.roll(pits,1,axis=0),.59,0)-np.where(pits,.63,0)
        field-=(small>.982)*.27
    elif kind=='milk':
        u,v=(x-63.5)/64,1-y/127
        field=np.round((.951-1.6*((.34*u)**2+1.6*(v-.5)**2)+noise(8,8)*.16+chips*.033)*9)/9
        field-=.19*(np.abs(u)>.882)
    elif kind=='pane':
        # The pane is laid out once per face of the lamp.
        u,v=(x-63.5)/64,1-y/127
        field=.842-1.42*(u*u*.57+(v-.415)**2*2.013)+noise(8,8)*.111+chips*.029
        field-=.26*(np.abs(u)>.89)+.18*(v>.826)
        fire=np.abs(u-.061*np.sin(v*11))<(.033+.31*(1-v)+.135*np.sin(v*6.28))
        field=np.where(fire&(v>.135)&(v<.78),1.2,field)
    else:
        def rock(d):
            ix=((x+y)//d)% (N//d)
            iy=((y-x)//d)% (N//d)
            return rng.uniform(-1,1,(N//d,N//d))[iy,ix]
        field=.23*rock(4)+.19*rock(8)+blur(blur(noise(16,16)))*.21+small*.065
        field=blur(field)+.14*field+np.where((chips>.69)&(field>.23),.24,0)
        if kind=='metal':
            field*=.87
            field+=np.where((small>.861)&(chips>.56),.23,0)
        if kind=='plaster':field*=.67
    value=np.round(field*16).clip(-16,16)[:,:,None]/16
    return (b+np.minimum(value,0)*(b-a)+np.maximum(value,0)*(c-b)).clip(0,255).astype('uint8')

def register():
    folder=ROOT/'Tavern'/'Textures'
    albedo=folder/'Albedo'
    albedo.mkdir(parents=True,exist_ok=True)
    table={}
    original=surface.BASE
    try:
        surface.BASE=ROOT/'Tavern'
        for i,(name,record) in enumerate(TABLE.items()):
            kind=record[-1]
            tag='wood' if kind in ['target','end','board','grain','oak'] else ('metal' if kind in ('metal','alloy') else 'plain')
            if name in ('PortGlass','PortPearl','PortBlue','PortLac'):tag='plain'
            glow={'pane':.816,'milk':1.72}.get(kind,{'PortLac':.57,'PortPearl':.46,'PortBlue':1.33}.get(name,0))
            glow={'SnugAshes':.28,'SnugEmber':1.852,'SnugFlame':1.335,'SnugLight':2.127,
                  'SnugWhite':3.654,'SnugWax':.19,'SnugDrop':.32}.get(name,glow)
            glow={'SmithInlay':.38,'SmithPlasma':2.797,'SmithAzure':.102,'SmithJade':.291,
                  'SmithLeaf':.627,'SmithSand':1.084,'SmithDeep':.679,'SmithFoam':1.613,
                  'SmithRed':.046,'SmithRuby':.87,'SmithCoal':1.874,'SmithParch':.216,'SmithDigits':.934}.get(name,glow)
            alloy=.61 if tag=='metal' else 0
            surface.spec[name]=[record[1],tag,glow,alloy]
            image=grain(i,kind,record[:3])
            if name=='SmithFace':
                # Intersecting chisel nicks with one bright edge, in pixel space.
                y,x=np.mgrid[0:128,0:128]
                rng=np.random.default_rng(3887)
                for k in range(37):
                    u,v=rng.integers(0,128,2)
                    w=rng.integers(2,11)
                    mark=(x-u+np.rint((y-v)*(-.69 if k%4 else .954))==0)&(abs(y-v)<w)
                    image[np.roll(mark,1,1)]=[144,122,127]
                    image[mark]=[52,34,57]
            surface.png(albedo/(name+'.png'),image)
            surface.material(name)
            table[name]=dict(color=record[1],emission=glow,metallic=alloy,opacity=.422 if name=='SmithGlass' else 1,
                smoothness=.48 if tag=='wood' else .59 if tag=='metal' else .34,
                texture='Textures/Tavern/'+name+'.png')
    finally:surface.BASE=original
    (folder/'mapping.json').write_text(json.dumps(table,indent=2),encoding='utf8')

def publish():
    OUT.mkdir(exist_ok=True,parents=True)
    for name in list(TABLE)+['mapping','Lanterns']:
        source='mapping.json' if name=='mapping' else 'Albedo/'+name+'.png'
        src=ROOT/'Tavern'/'Textures'/source
        dest=OUT/src.name
        if name=='Lanterns':
            src=ROOT/'Config'/'Lanterns.json'
            dest=OUT.parents[2]/'Resources'/'Data'/src.name
        if not dest.is_file() or src.read_bytes()!=dest.read_bytes():shutil.copyfile(src,dest)
