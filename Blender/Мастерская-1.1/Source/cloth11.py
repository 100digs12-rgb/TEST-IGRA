"""Hand-sized, irregular blocks of worn colour, with hand-picked values for light, mid and shadow.
These are original repeatable game textures. UV scale is chosen in metres in the rest model.
"""
from pathlib import Path
import numpy as np
from models import surface
import json
import shutil

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT.parents[1]/'Unity'/'Assets'/'Art'/'Textures'/'Workshop'
# Low values lean toward wine and indigo. Warm planes pick up the local honeyed key light.
WOVEN={
    'Chestnut':('492332','853e29','bb6131'),
    'Heather': ('663147','b86673','e29693'),
    'Lichen': ('474538','848258','c4b374'),
    'Biscuit':('915744','dfaa7a','f6cf98'),
    'Powder': ('914749','e9a293','ffcdaf'),
    'Wheat': ('71523d','ad7b4e','d99862'),
    'Saffron':('8a4428','da8027','f8ad49'),
    'Lilac': ('833758','c87596','ed95ab'),
    'Hemp': ('975842','dbac78','f6d9a9'),
    'PlushCord':('a85c39','ed9e5e','f5bc76'),
    'Velveteen':('401e30','8a2c46','c95051'),
    'Tar': ('130c1c','2f1724','4d2022'),
    'Char': ('1a1125','34202e','753439'),
    'GlazeRed': ('6d101e','b31918','ff4a1a'),
    'HotWelt': ('c3120d','fb2408','fe6511'),
    'EmbroideredX': ('fb6221','ff9c27','ffd757'),
    'ColdGem': ('46102c','8d1635','ce203e'),
    'Ruby': ('aa0c22','d71c29','f93e2e'),
    'CoalTip': ('951630','dd2116','ff4822')
}
TOUCH={'Tar':['plain'],'Char':['metal',0,.23],'GlazeRed':['metal',.26,.55],
       'HotWelt':['lamp',2.45],'EmbroideredX':['lamp',4.38],
       'ColdGem':['metal',.22,.42],'Ruby':['crystal',.82,.15],'CoalTip':['lamp',1.64]}
SKIN=['Chestnut','Heather','Lichen']
PATCH=['Saffron','Lilac','Hemp']
PAD=['Biscuit','Powder','Wheat']


def make(index,name,tones):
    side=128
    random=np.random.default_rng(4110+index*47)
    y,x=np.mgrid[:side,:side]
    def noise(s):
        return random.uniform(-1,1,(side//s,side//s))[y//s,x//s]
    def blur(a):
        return sum(np.roll(a,(h,v),(0,1)) for h in (-1,0,1) for v in (-1,0,1))/9
    # Pixel clusters, with a few chipped two-pixel flecks at the nap direction.
    rolls=noise(1)
    wool=blur(blur(noise(8)))
    fleck=blur(noise(2))*.61+noise(4)*.36
    speck=.21*rolls+.12*np.roll(rolls,1,1)
    v=.19*wool+.27*fleck+.51*speck
    v+=np.where((rolls>.86)&(fleck>.21),.136,0)
    v-=np.where((rolls<-.9)&(wool<-.18),.17,0)
    if name in TOUCH:v*=.53
    v=np.round(v*12)/12
    a,b,c=np.array([surface.rgb(h) for h in tones],dtype='f')
    low=np.minimum(v,0)[:,:,None]
    high=np.maximum(v,0)[:,:,None]
    grain=b+low*(b-a)+high*(c-b)
    return grain.astype('uint8')


def register():
    path=ROOT/'Textures'/'Albedo'
    path.mkdir(exist_ok=True,parents=True)
    base=surface.BASE
    table={}
    try:
        surface.BASE=ROOT
        for index,(name,tones) in enumerate(WOVEN.items()):
            surface.spec[name]=[tones[1]]+TOUCH.get(name,['cloth'])
            surface.png(path/(name+'.png'),make(index,name,tones))
            color,kind,glow,metal,alpha,rough=surface.values(name)
            table[name]=dict(color=color,emission=glow,metallic=metal,opacity=alpha,
                        smoothness=round(1-rough,3),texture='Textures/Workshop/'+name+'.png')
            surface.material(name)
    finally:
        surface.BASE=base
    (ROOT/'Textures'/'mapping.json').write_text(json.dumps(table,indent=2),encoding='utf8')


def publish():
    OUT.mkdir(exist_ok=True,parents=True)
    for name in list(WOVEN)+['mapping']:
        src=ROOT/'Textures'/('mapping.json' if name=='mapping' else 'Albedo/'+name+'.png')
        target=OUT/src.name
        if not target.is_file() or src.read_bytes()!=target.read_bytes():shutil.copyfile(src,target)


def grain(o,tiny):
    mesh=o.data
    slots=[s.name[5:] for s in mesh.materials]
    uv=mesh.uv_layers[0]
    # Stable texel density across seams. No random rotation on each face.
    size=.0042 if tiny else .045
    for polygon in mesh.polygons:
        material=slots[polygon.material_index]
        if material not in WOVEN:continue
        axis=abs(polygon.normal.x),abs(polygon.normal.y),abs(polygon.normal.z)
        axes=(1,2) if axis[0]>max(axis[1:]) else (0,1) if axis[2]>axis[1] else (0,2)
        for k in polygon.loop_indices:
            p=mesh.vertices[mesh.loops[k].vertex_index].co
            uv.data[k].uv=(p[axes[0]]/(size*128),p[axes[1]]/(size*128))

def spill(o,small):
    # Local, stable warm bounce from the actual incandescent stitches and
    # ring faces onto the cloth. No additional point lights are required.
    from mathutils.kdtree import KDTree
    mesh=o.data
    slots=[s.name[5:] for s in mesh.materials]
    points=[]
    for face in mesh.polygons:
        if slots[face.material_index] in ('HotWelt','CoalTip','EmbroideredX','Ruby'):
            points.extend(mesh.vertices[i].co for i in face.vertices)
            points.append(face.center)
    if not points:return
    tree=KDTree(len(points))
    for j,p in enumerate(points):tree.insert(p,j)
    tree.balance()
    distances=np.array([tree.find(v.co)[2] for v in mesh.vertices])
    radius=.042 if small else .294
    broad=np.maximum(0,1-distances/radius)**2.12
    sharp=np.maximum(0,1-distances/(radius*.407))**2.39
    indices=np.empty(len(mesh.loops),dtype='i')
    mesh.loops.foreach_get('vertex_index',indices)
    # Reserve UV2 for the relief pass in patina11. This runs afterwards.
    layer=mesh.uv_layers.new(name='Workshop Ember',do_init=False)
    layer.data.foreach_set('uv',np.stack([broad[indices],sharp[indices]],axis=1).astype('f').ravel())
    mesh.uv_layers.active_index=0
    mesh.uv_layers[0].active_render=True
    mesh.update()
