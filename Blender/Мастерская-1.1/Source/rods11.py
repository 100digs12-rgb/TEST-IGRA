"""1:1 handles from Motion3. Distinct sockets, centre of balance and sculpted crowns.
The rows in the drawings are represented in metres from the heel. The Unity
anchor is inside the shaft so drops still rotate around a physical point.
"""
from pathlib import Path
import math, json, shutil, hashlib
import bpy, numpy as np
from math import cos,sin,pi,tau,sqrt
from mathutils import Vector as V, Matrix as M
from models.form import collection,Part,Rx,Ry,Rz,circle,node
from models import surface

STUDIO=Path(__file__).resolve().parents[1]
ROOT=STUDIO.parents[1]
PAINT=STUDIO/'Canes'
OUT=ROOT/'Unity'/'Assets'/'Art'/'Textures'/'Canes'
FIRE=ROOT/'Blender'/'Оружие'/'StaffFire'/'Motion3'
HEELS=('Common','Rare','Epic','Legendary')

# Midtone, hue of the broad chips, roughness family, emission, metal, opacity.
COLORS={
    'Birch':('eca75e','fff2bc','wood'),
    'TealInlay':('044239','137b47','metal',.04,.39),
    'SeaFoam':('14d981','88f7ae','crystal',.31,.27),
    'Julep':('48ec7a','aeffcd','crystal',.4,.15),
    'PureMint':('b7ffe3','ffffff','crystal',.56,.16),
    'Cypress':('107039','319345','wood',.044,.08),
    'Aloe':('5aa231','91cc4a','cloth',.073,.17),
    'Emerald':('05a94c','2bf881','crystal',.21,.29),
    'Grove':('038143','20a66b','crystal',.19,.24),
    'Beryl':('18bc41','58ed86','crystal',.26,.22),
    'Nacre':('fff2da','fffff9','bone',.14,.32),
    'Petal':('e2c6e8','f8e4ed','bone',.14,.34),
    'Opal':('957cbd','cebbff','bone',.087,.41),
    'Plumage':('564981','8471ac','bone',0,.23),
    'Boreal':('133480','387bea','crystal',.18,.48),
    'Glacier':('287eda','31dfff','crystal',.33,.52),
    'Rill':('11c6ef','92faff','crystal',.44,.36),
    'IceEdge':('a0edff','ffffff','crystal',.65,.24),
    'Crystal':('4b36b5','66aaff','crystal',.27,.31),
    'SilverRim':('dbadfa','ffffff','crystal',.526,.49),
    'MintGlass':('7bded1','dafffa','glass',.04,.21,.205),
    'PearlGlass':('b9f1dc','f1ffff','glass',.12,.28,.48),
    'Glimmer':('fbffee','ffffff','crystal',.77,.16),
    'Venin':('83c716','dfff1b','liquid',.36,.1),
    'VeninDark':('33681b','70b31f','liquid',.31,.13),
    'VeninLight':('bcf216','f5ff8b','liquid',.68,.04),
    'Citron':('dcff3e','ffff9d','crystal',.85,.14),
    'CorkSeal':('ad693c','e1a559','wood'),
    'Mail':('32263b','654350','metal',0,.52),
    'Quench':('1b1528','3a2a3d','cloth'),
    'BrassRed':('d1611e','ffca67','metal',.04,.59),
    'HardGold':('f59b13','fff396','metal',.08,.54),
    'Ferric':('ae2325','f74123','metal',.07,.52),
    'Orpiment':('ff9411','ffe344','metal',.18,.39),
    'GiltSpark':('ffda4c','fffca8','crystal',.68,.17),
    'Thunder':('ffef94','ffffff','crystal',1.31,.1),
    'Sable':('1c1323','432034','metal',0,.31),
    'Zinc':('514557','918293','metal',0,.6),
    'Edged':('afa0a0','e8d9c2','metal',0,.66),
    'Inlay':('ffb437','fff6ac','metal',0,.46),
    'Bronzed':('bd5b17','f69927','metal',0,.62),
    'Tarnished':('77321a','ac5523','metal',0,.41),
    'Straw':('ffdb79','fffabe','metal',.12,.51),
    'Oxblood':('752034','b82525','metal',0,.2),
    'Amethyst':('521e73','bc47ba','metal',.08,.2),
    'Wine':('271637','63175c','metal',0,.32),
    'Royal':('8525ae','e65cfc','crystal',.38,.29),
    'Vipereye':('abfa0b','faff28','crystal',1.8,.1),
    'Tusk':('fdcf88','fff8d8','bone'),
    'Buff':('9c613b','d78d4f','bone'),
    'Pitch':('26171b','533031','wood'),
    'Peat':('322330','614336','bone'),
    'Ashen':('734028','c28d58','wood'),
    'Split':('bd814d','ffce89','wood'),
    'Garnet':('562434','a34228','cloth'),
    'Inferno':('ff6807','ffff7a','crystal',2.45,.17),
    'Cinders':('410908','e13e1c','crystal',.23,.08),
    'Wraith':('100c18','4c3335','metal',0,.26),
    'DarkElm':('5f3425','af6a38','wood'),
    'DeadIron':('453640','826257','metal',0,.5),
    'SpentCloth':('845041','ca9265','cloth'),
    'EmberRind':('c82012','ff7218','crystal',.74,.22),
}
SLOTS={}
def shade(k):return 'Rod'+k

def paint(key):
    k=shade(key)
    if k in SLOTS:return k
    low,high,kind,*args=COLORS[key]
    surface.spec[k]=[low,kind]+args
    n=128
    random=np.random.default_rng(int(hashlib.sha1(key.encode()).hexdigest()[:8],16))
    def grain(rows,cols):
        return random.uniform(-1,1,(n//rows,n//cols)).repeat(rows,0).repeat(cols,1)
    fleck=grain(2,2)
    if kind=='wood':
        light=.17*grain(32,2)+.18*grain(16,1)+.09*grain(4,1)+.26*(grain(4,2)>.93)
    elif kind=='cloth':
        light=.16*grain(8,8)+.11*grain(1,2)-.18*(grain(2,4)>.87)
    else:
        light=.092*grain(8,8)+.14*grain(4,4)+.039*grain(1,1)+.18*(fleck>.89)-.17*(fleck<-.91)
    light=np.round(light*14)/14
    if kind in ('crystal','glass'):light*=.65
    a,b=np.array([surface.rgb(h) for h in (low,high)],dtype='f')
    pixels=np.where((light>=0)[:,:,None],a+light[:,:,None]*(b-a),a*(1+light[:,:,None]*.68))
    if key=='DarkElm':
        # Strata of exposed heartwood. The occasional long split cuts across the strata.
        yy,xx=np.mgrid[:512,:64]
        col=(xx+np.rint(np.sin(yy*.04+xx*.1)*1.2)).astype('i')%64
        scratch=random.normal(.0,.8,(16,32))[yy//32,col//2]
        long=random.normal(.0,.8,(8,64))[yy//64,col]
        grain0=np.clip(scratch*.22+long*.16+random.uniform(-.06,.06,(512,64)),-.62,.75)
        pixels=(np.array((149,89,51),dtype='f')+np.round(grain0*8)[:,:,None]*(19,15,12))
        for i in range(22):
            y=int(random.integers(377));x=int(random.integers(64));d=int(random.integers(2,7))
            for j in range(int(random.integers(33,130))):
                w=1+int(d*sin(pi*j/130)**2)
                ix=(x+int(j/13)+int(sin(j*.13)))%64
                pixels[y+j,ix:ix+w]*=.52
                pixels[y+j,max(0,ix-2):ix]+=(32,23,17)
    if key=='Birch':
        # Carved pale bark and little horizontal lenticels, fitted to the tall UV island.
        rows=512;cols=64
        stroke=random.normal(.0,.6,(rows//32,cols//2)).repeat(32,0).repeat(2,1)
        wash=random.normal(.0,.6,(rows//8,cols)).repeat(8,0)
        pixels=(np.array((255,211,148),dtype='f')+np.round(stroke*4+wash*2)[:,:,None]*(3,4,4))
        for i in range(54):
            u,v=int(random.integers(cols-12)),int(random.integers(rows-7))
            w=int(random.integers(3,10))
            h=int(random.integers(1,4))
            pixels[v:v+h,u:u+w]-=(34,55,47)
            pixels[v+1:v+h+1,u+2:u+w-1]-=(44,54,39)
            pixels[v+h+1:v+h+2,u+1:u+w+1]+=(28,38,53)
            pixels[v-1:v,u+3:u+w]-=(19,34,32)
    path=PAINT/'Textures'/'Albedo'/(k+'.png')
    surface.png(path,np.clip(pixels,0,255).astype('uint8'))
    color,_,glow,metal,alpha,rough=surface.values(k)
    SLOTS[k]=dict(color=color,emission=glow,metallic=metal,opacity=alpha,
                  smoothness=round(1-rough,3),texture='Textures/Canes/'+k+'.png')
    keep=surface.BASE
    try:
        surface.BASE=PAINT
        surface.material(k)
    finally:surface.BASE=keep
    return k

def finish(mat,tier,school):
    name=mat.name.split('.')[-1]
    if tier<0:
        if name=='Ash':return surface.material(paint('DarkElm'))
        if name in ('Hide','HideEdge'):return surface.material(paint('Garnet' if name=='Hide' else 'Ashen'))
        if name in ('Gold','Brass','Bronze','Steel','SteelEdge','Seam'):return surface.material(paint({'Gold':'DeadIron','Brass':'Zinc','Bronze':'Mail','Steel':'DeadIron','SteelEdge':'Ashen','Seam':'Split'}[name]))
        if name in ('Gem0','GemDeep','Rim0'):return surface.material(paint({'Gem0':'Wraith','GemDeep':'Sable','Rim0':'Cinders'}[name]))
    if school==4 and name=='Ash':return surface.material(paint('Birch'))
    if school==4 and name in ('Rosewood','Walnut','Mahogany','Wenge','Wood'):return surface.material('Ivory')
    img=next(n.image for n in mat.node_tree.nodes if n.type=='TEX_IMAGE')
    code=mat.name.split('.')[0].replace('StaffFire','Fire')
    k='Cane'+code+name
    if k in SLOTS:return surface.MATS[k]
    # The artist's own pixel maps are packed in Motion3. Keep the paint and UV islands.
    raw=bytes(img.packed_file.data)
    assert raw[:4]==b'\x89PNG',img.name
    dest=PAINT/'Textures'/'Albedo'/(k+'.png')
    if not dest.exists() or dest.read_bytes()!=raw:dest.write_bytes(raw)
    gem=name.startswith(('Gem','Rim','Glint'))
    metallic=name in ('Gold','Brass','Bronze','Steel','SteelEdge','Shade','RubyEdge')
    glow=(1.03 if name.startswith('Rim') else .24 if name=='GemDeep' else .65) if gem else 0
    SLOTS[k]=dict(color='ffffff',emission=glow,metallic=.56 if metallic else .14 if gem else .028,
                  opacity=1,smoothness=.51 if metallic else .65 if gem else .25,texture='Textures/Canes/'+k+'.png')
    m=mat.copy();m.name='Base.'+k;m['swatch']=k
    m['emission']=glow;m['alpha']=1
    surface.MATS[k]=m
    return m

def stem(a,spec):
    src=FIRE/(spec['pole']+'.blend')
    with bpy.data.libraries.load(str(src)) as (avail,sel):
        sel.collections=['StaffFire']
        sel.objects=['StaffFire.Grip','StaffFire.Core']
    base=sel.collections[0]
    bpy.context.scene.collection.children.link(base)
    grip,core=sel.objects
    source=grip.parent
    source.animation_data_clear()
    source.parent=None
    source.matrix_parent_inverse=M.Identity(4)
    source.matrix_basis=M.Identity(4)
    bpy.context.view_layer.update()
    tier=spec['tier']
    offset=V((0,0,spec['socket_m']))-grip.location
    vertex=[];faces=[];slots={};indices=[];uv=[]
    for group in base.children:
        if group.name[:2] not in ('03','04','05','06','07'):continue
        if group.hide_render or group.hide_viewport:continue
        for o in group.all_objects:
            if o.type!='MESH' or o.hide_render:continue
            local=o.matrix_world.copy()
            part=o.data
            begin=len(vertex)
            vertex.extend(local@v.co+offset for v in part.vertices)
            palette=[]
            for src in part.materials:
                mat=finish(src,tier,spec['school'])
                palette.append(slots.setdefault(mat,len(slots)))
            # Triangulate once in Blender, retaining the seam on the inside of the leather strip.
            layer=part.uv_layers.active
            for t in part.loop_triangles:
                faces.append(tuple(begin+j for j in t.vertices))
                indices.append(palette[t.material_index])
                uv.extend(tuple(layer.uv[j].vector) for j in t.loops)
    mesh=bpy.data.meshes.new(a.name+'.Haft')
    mesh.from_pydata(vertex,[],faces)
    for m in slots:mesh.materials.append(m)
    mesh.polygons.foreach_set('material_index',np.asarray(indices,dtype='i'))
    layer=mesh.uv_layers.new(name='Surface')
    layer.uv.foreach_set('vector',np.asarray(uv,dtype='f').ravel())
    mesh.update()
    node(a.name+'.Haft',mesh,a.col,a.ob)
    assert abs(min(p.z for p in vertex)+.74177)<.01,(min(p.z for p in vertex),offset)
    with a.part('Grip',grip.location+offset):pass
    with a.part('Core',core.location+offset):pass
    with a.part('Heel',offset):pass
    with a.part('WrapTop',offset+V((0,0,1.115))):pass
    with a.part('WrapBase',offset+V((0,0,.898))):pass
    return offset.z

def publish(key):
    OUT.mkdir(exist_ok=True,parents=True)
    table=PAINT/(key+'.json')
    for f in [table]+[PAINT/'Textures'/'Albedo'/(k+'.png') for k in json.loads(table.read_text())]:
        target=OUT/f.name
        if not target.is_file() or f.read_bytes()!=target.read_bytes():shutil.copyfile(f,target)

def refit(key,fit):
    SLOTS.clear()
    (PAINT/'Textures'/'Albedo').mkdir(exist_ok=True,parents=True)
    with Part(key,c=collection(key)) as a:
        z=stem(a,fit)
        index=fit['school']
        import heads11
        top=heads11.crown(a,index,fit['tier'],z)
        with a.part('Cast',(0,0,z+top)):pass
    (PAINT/(key+'.json')).write_text(json.dumps(SLOTS,indent=2),encoding='utf8')
    return a.ob
