"""Read the actual Blender mesh loops once. Instances share one GPU batch.
The hierarchy and rest matrices are read directly from the open .blend.
"""
from collections import defaultdict
import numpy as np
from mathutils import Vector,Matrix
from view.gpu_tools import batch,upload
from models.surface import spec,linear
import bpy

SAMPLES=('soup','bowl','relic','potion','gem','blank','soul','coin','empty','cork','spirit','hand','juice','meal')
ACCENTS={'Team':-1.,'Tint':-.77,'Aqua':-.54,'Deep':-.26}
ZERO=Matrix.Identity(4)
def readprop(items,key,n=3,kind='f'):
    data=np.empty(len(items)*n,dtype=kind)
    items.foreach_get(key,data)
    return data.reshape(-1,n) if n>1 else data
def make_image(im,w,h):
    data=np.empty(w*h*4,'f')
    im.pixels.foreach_get(data)
    colors=np.clip(data.reshape(h,w,4),0,1)
    if not im.is_float and im.colorspace_settings.name=='sRGB':
        colors=np.where(colors>.04045,((colors+.055)/1.055)**2.4,colors/12.92)
    return np.sqrt(colors)
class Palette:
    def __init__(self):
        # The 96px architectural tiles and Refit3's 8-band panels share one atlas.
        self.pixels=np.ones((768+512*5,1536,4),'f')
        self.used=self.suits=0
        self.lut={}
    def add(self,m):
        if m.name in self.lut:return self.lut[m.name]
        img=next((n.image for n in m.node_tree.nodes if n.type=='TEX_IMAGE'),None) if m.node_tree else None
        key=m.get('swatch')
        special=0.
        if key:
            index=self.used;self.used+=1
            assert index<128
            x,y=index%16*96,index//16*96
            self.pixels[y:y+96,x:x+96]=make_image(img,96,96)
            kind=spec[key][1]
            if kind=='wood':special=1.
            elif kind in ('crystal','liquid','glass'):special=2.
            elif kind=='metal':special=3.
            elif kind=='cloth':special=4.
            elif kind=='lamp':special=5.
        else:
            i=self.suits;self.suits+=1
            assert i<120
            x,y=i%24*64,768+i//24*512
            index=128+i
            special=ACCENTS.get(m.name,6.)
            if img:self.pixels[y:y+512,x:x+64]=make_image(img,64,512)
            elif m.name not in ACCENTS:self.pixels[y:y+512,x:x+64]=np.sqrt(m.diffuse_color[:])
        record=(index,m.metallic,m.get('emission',0),m.get('alpha',1),special)
        self.lut[m.name]=record
        return record
    def finish(self):
        texture=upload(self.pixels,'RGBA8')
        del self.pixels
        return texture

def loops(mesh,palette,matrix,skin=None,offset=None):
    if not mesh.polygons:return None
    if not mesh.materials:return None
    mesh.calc_loop_triangles()
    counts=readprop(mesh.polygons,'loop_total',1,'i')
    normals=readprop(mesh.polygons,'normal')
    matidx=readprop(mesh.polygons,'material_index',1,'i')
    tri=readprop(mesh.loop_triangles,'loops',3,'i')
    idx=readprop(mesh.loops,'vertex_index',1,'i')
    uv=readprop(mesh.uv_layers.active.uv,'vector',2) if mesh.uv_layers.active else np.zeros((len(idx),2),'f')
    verts=readprop(mesh.vertices,'co')
    if offset is not None:verts+=np.array(offset,dtype='f')
    mats=np.array([palette.add(m) for m in mesh.materials],dtype='f')
    props=np.repeat(mats[matidx],counts,axis=0)
    coord=np.empty((len(idx),4),'f')
    coord[:,:2]=uv
    coord[:,2]=props[:,0]
    coord[:,3]=matrix
    arrays={'pointIn':verts[idx],'normalIn':np.repeat(normals,counts,axis=0),'coordIn':coord,'matIn':props[:,1:]}
    if skin:
        weights,ids=skin
        arrays['boneIds']=ids[idx]
        arrays['boneWeights']=weights[idx]
        blink=np.zeros_like(verts)
        if mesh.shape_keys:
            base=readprop(mesh.vertices,'co')
            for k in mesh.shape_keys.key_blocks:
                if 'Blink' in k.name:blink+=readprop(k.data,'co')-base
        arrays['blinkIn']=blink[idx]
    return arrays,tri

def faces(chunks):
    if not chunks:return None,None
    indices=[];n=0
    for v,i in chunks:
        indices.append(i+n)
        n+=len(v['pointIn'])
    joined={k:np.concatenate([v[k] for v,i in chunks]) for k in chunks[0][0]}
    idx=np.concatenate(indices)
    clear=joined['matIn'][idx[:,0],2]<.999
    def split(c):
        ii=idx[c]
        if len(ii)==0:return None
        if len(ii)==len(idx):return batch(joined,ii)
        used=np.zeros(n,dtype='bool')
        used[ii]=True
        remap=used.cumsum(dtype='i')-1
        return batch({k:v[used] for k,v in joined.items()},remap[ii])
    return split(~clear),split(clear)

def skin_weights(o,key,index):
    count=len(o.data.vertices)
    ids=np.zeros((count,4),'f')
    weights=np.zeros_like(ids)
    if o.parent_type=='BONE' or key=='FP':
        ids[:,0]=index[key+':'+(o['joint'] if key=='FP' else o.parent_bone)]
        weights[:,0]=1
        if key=='FP' and o['joint'].startswith('Sleeve') and 'forearm' in o.name:
            side=o['joint'][-1]
            co=readprop(o.data.vertices,'co')
            # Only the fabric above the cuff follows the elbow. Do not elongate fingers.
            f=np.clip((co[:,2]-.884)/.119,0.,1.)
            ids[:,1]=index['FP:Elbow'+side]
            weights[:,0]=1-f
            weights[:,1]=f
    else:
        lookup={g.index:index[key+':'+g.name] for g in o.vertex_groups if key+':'+g.name in index}
        for v in o.data.vertices:
            groups=[(j.weight,lookup[j.group]) for j in v.groups if j.group in lookup and j.weight>.00001]
            if not groups:
                ids[v.index,0]=index[key+':'+o.get('joint','Hip')]
                weights[v.index,0]=1.
                continue
            if len(groups)>4:groups=sorted(groups,reverse=True)[:4]
            for j,(w,i) in enumerate(groups):
                ids[v.index,j]=i
                weights[v.index,j]=w
        weights/=np.maximum(.00001,weights.sum(1,keepdims=True))
    return weights,ids

class Geometry:
    def __init__(self,scene):
        obs=scene.objects
        palette=Palette()
        self.parents={}
        self.base={}
        self.ids={}
        self.roots={}
        self.bounds={}
        self.batches={}
        self.samples={}
        self.tags={}
        self.dynamic=0
        self.ntris=0
        def slot(k):
            if k not in self.ids:self.ids[k]=len(self.ids)
            return self.ids[k]
        def hierarchy(o):
            k=o.name
            if k in self.parents:return k
            if o.parent:hierarchy(o.parent)
            self.parents[k]=o.parent.name if o.parent else None
            self.roots[k]=self.roots[o.parent.name] if o.parent else k
            self.base[k]=o.matrix_local.copy()
            slot(k)
            return k
        slot('Origin')
        for key in ('Seeker','Cook','FP'):
            for b in obs['Seeker' if key=='FP' else key].data.bones:slot(key+':'+b.name)
        for side in 'LR':slot('FP:Elbow'+side)
        chunks=defaultdict(list)
        for obj in obs:
            k=obj.name
            if obj.type=='EMPTY':
                if not k.startswith(('FP',*SAMPLES)):hierarchy(obj)
                continue
            if obj.type not in ('MESH','FONT'):continue
            if k.startswith(('Stack.','Shop.')):continue
            if k.endswith('.Geo') and k.startswith(SAMPLES):
                k=k[:-4]
                chunk=loops(obj.data,palette,0)
                if chunk:self.samples[k]=faces([chunk])
                continue
            if k.startswith('FP.') or obj.parent and obj.parent.name in ('Seeker','Cook'):
                key='FP' if k.startswith('FP.') else obj.parent.name
                if key!='FP' and (obj.hide_render or any(c.hide_render for c in obj.users_collection)):continue
                skin=skin_weights(obj,key,self.ids)
                offset=obj['offset'] if key=='FP' else obj.location
                chunk=loops(obj.data,palette,0,skin,offset)
                group=key
            elif obj.type=='FONT':
                hierarchy(obj)
                if k.endswith('.Price') or '.Board.D' in k or '.Odds.Odds' in k:
                    self.tags[k]=(obj.data.size,palette.add(obj.data.materials[0]))
                    continue
                mesh=obj.to_mesh()
                chunk=loops(mesh,palette,slot(k))
                obj.to_mesh_clear()
                group=self.roots[k]
            elif 'part' in obj and obj.parent:
                key=hierarchy(obj.parent)
                group=self.roots[key]
                chunk=loops(obj.data,palette,slot(key))
            else:continue
            if chunk is not None:
                chunks[group].append(chunk)
                self.ntris+=len(chunk[1])
        for group,parts in chunks.items():
            self.batches[group]=faces(parts)
        self.atlas=palette.finish()
        self.white=(127,0,.78,1,5)
    def world(self,changes):
        transforms={}
        for name,parent in self.parents.items():
            m=changes.get(name,self.base[name])
            transforms[name]=transforms[parent]@m if parent else m
        return transforms

# Five-column brass inlay typeface. Prices remain real 3D surfaces, occluded by hands.
GLYPHS={
    '0':(14,17,19,21,25,17,14),'1':(4,12,4,4,4,4,14),'2':(14,17,1,6,8,16,31),
    '3':(30,1,1,14,1,1,30),'4':(2,6,10,18,31,2,2),'5':(31,16,16,30,1,1,30),
    '6':(6,8,16,30,17,17,14),'7':(31,1,2,4,8,8,8),'8':(14,17,17,14,17,17,14),
    '9':(14,17,17,15,1,2,12),'%':(17,21,2,4,8,21,17),'–':(0,0,0,31,0,0,0),' ':(0,)*7}
def digit_batch(geo,values):
    coords=[];props=[];points=[]
    for name,value,alarm in values:
        h,m=geo.tags[name]
        dx=h*.085
        dy=h*.093
        for j,c in enumerate(value):
            x0=(6*j-3*(len(value)-1)-2)*dx
            for y,row in enumerate(GLYPHS[c]):
                for i in range(5):
                    if not (row & (16>>i)):continue
                    x=x0+i*dx;z=(3-y)*dy
                    for a,b in [(-.573,-.62),(.573,-.62),(.573,.62),(-.573,.62)]:
                        coords.append((.5,.5,m[0],geo.ids[name]))
                        props.append(m[1:])
                        points.append((x+a*dx,z+b*dy,.004))
    n=len(coords)
    indices=np.arange(0,n,4)[:,None]+np.array([0,1,2,2,3,0])
    return batch({'pointIn':np.array(points,'f'),'normalIn':np.tile(np.array([[0,0,1]],'f'),(n,1)),
        'coordIn':np.array(coords,'f'),'matIn':np.array(props,'f')},indices)
