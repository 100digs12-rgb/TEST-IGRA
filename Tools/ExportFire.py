"""Blender 5.3, background. Export the approved staff meshes and the Motion3 deformations.
No .blend file is changed. Distances are in metres, Blender Z becomes Unity Y.
"""
from pathlib import Path
import bpy
import gzip
import json
import struct
import sys
import numpy as np
from mathutils import Vector

ROOT=Path(__file__).resolve().parents[1]
SRC=ROOT/'Blender'/'Оружие'/'StaffFire'/'Motion3'
DST=ROOT/'Unity'/'Assets'/'Resources'/'Fire'
DST.mkdir(parents=True,exist_ok=True)
DATA=json.loads((SRC/'Config'/'motion.json').read_text(encoding='utf8'))
GRIP=.264
def xyz(p):
    return p[0],p[2],p[1]

def texture(mat):
    image=next(node.image for node in mat.node_tree.nodes if node.type=='TEX_IMAGE')
    w,h=image.size
    pixels=np.empty(w*h*4,'f')
    image.pixels.foreach_get(pixels)
    rgba=np.clip(np.rint(pixels.reshape((h,w,4))*255),0,255).astype('u1')
    return rgba

# A palette-only pass keeps STF1 geometry, UV coordinates and the grip untouched.
palette_only='--palette' in sys.argv
surfaces={}
def staff(index):
    root=bpy.data.objects['StaffFire']
    inv=root.matrix_world.inverted()
    grip=bpy.data.objects['StaffFire.Grip'].location.copy()
    offset=Vector((0,0,GRIP))-grip
    core=bpy.data.objects['StaffFire.Core'].location+offset
    bowl=Vector((0,0,DATA['fire']['cup']['row']))+offset
    nozzle=Vector((0,0,1.76))+offset
    palette={}
    vertices={}
    faces=[]
    # Static visible groups only. The first collection is the superseded bowl animation.
    for c in bpy.data.collections['StaffFire'].children:
        if c.hide_render or c.hide_viewport:continue
        for o in c.all_objects:
            if o.type!='MESH' or o.hide_render:continue
            local=inv@o.matrix_world
            normal=local.to_3x3().inverted().transposed()
            m=o.data
            uv=m.uv_layers.active.data
            coords=[xyz(local@v.co+offset) for v in m.vertices]
            normals=[tuple(round(x,5) for x in xyz((normal@v.vector).normalized())) for v in m.corner_normals]
            for t in m.loop_triangles:
                mat=m.materials[t.material_index]
                slot=palette.setdefault(mat,len(palette))
                suffix=mat.name.split('.')[-1]
                lamp=1 if suffix.startswith(('Rim','Gem','Glint')) else 0
                for loop in reversed(t.loops):
                    key=(*coords[m.loops[loop].vertex_index],*normals[loop],*uv[loop].uv,slot,lamp)
                    faces.append(vertices.setdefault(key,len(vertices)))
    surfaces['StaffFire%d'%index]=[m.name.split('.')[-1] for m in palette]
    if palette_only:return
    path=DST/('StaffFire%d.staffmesh'%index)
    with path.open('wb') as output,gzip.GzipFile(filename='',fileobj=output,mode='wb',mtime=0,compresslevel=5) as out:
        out.write(struct.pack('<4siii9f',b'STF1',len(vertices),len(faces),len(palette),*xyz(core),*xyz(bowl),*xyz(nozzle)))
        out.write(np.asarray(list(vertices),dtype='<f4').tobytes())
        out.write(np.asarray(faces,dtype='<i4').tobytes())
        for mat in palette:
            pixels=texture(mat)
            h,w,_=pixels.shape
            # Array slices retain the original UV repetition and full source resolution.
            assert 512%h==128%w==0
            out.write(pixels.repeat(512//h,axis=0).repeat(128//w,axis=1).tobytes())
    print(path.name,len(vertices),'vertices',len(faces)//3,'triangles',len(palette),'textures',flush=True)

def bake(name,parts,first,length,anchor):
    samples=list(range(first,first+length,2))+[first+length]
    slots={}
    rgb=[]
    faces=[]
    objects=[]
    total=0
    for o in parts:
        mesh=o.data
        uv=mesh.uv_layers.active.data
        colors=np.zeros((len(mesh.vertices),4),dtype='u1')
        for tri in mesh.loop_triangles:
            mat=mesh.materials[tri.material_index]
            if mat not in slots:slots[mat]=texture(mat)
            image=slots[mat]
            h,w,_=image.shape
            for loop in reversed(tri.loops):
                v=mesh.loops[loop].vertex_index
                u,t=uv[loop].uv
                colors[v]=image[int(t*h)%h,int(u*w)%w]
                colors[v,3]=255
                faces.append(v+total)
        rgb.append(colors)
        objects.append((o,slice(total,total+len(colors))))
        total+=len(colors)
    data=np.zeros((len(samples),total,3),'f')
    visible=np.zeros((len(samples),len(objects)),bool)
    sc=bpy.context.scene
    for i,fr in enumerate(samples):
        sc.frame_set(fr)
        deps=bpy.context.evaluated_depsgraph_get()
        inv=anchor.matrix_world.inverted() if anchor else None
        for j,(o,region) in enumerate(objects):
            if o.hide_render:continue
            visible[i,j]=True
            evaluated=o.evaluated_get(deps)
            local=evaluated.matrix_world
            if inv is not None:local=inv@local
            sub=data[i,region]
            evaluated.data.vertices.foreach_get('co',sub.reshape(-1))
            transform=np.array(local,dtype='f')
            sub[:]=sub@transform[:3,:3].T+transform[:3,3]
            if inv is None:sub-=DATA['target_m']
    # Collapse hidden parts at their nearest visible centre, never across the screen.
    for j,(o,region) in enumerate(objects):
        indices=np.flatnonzero(visible[:,j])
        if not len(indices):continue
        a,b=indices[0],indices[-1]
        data[:a,region]=np.mean(data[a,region],axis=0)
        data[b+1:,region]=np.mean(data[b,region],axis=0)
        assert np.all(visible[a:b+1,j]),o.name
    scale=8192 if anchor else 4096
    peak=float(np.abs(data).max())
    assert peak*scale<32767,(name,peak)
    path=DST/(name+'.bytes')
    with path.open('wb') as output,gzip.GzipFile(filename='',fileobj=output,mode='wb',mtime=0,compresslevel=5) as out:
        out.write(struct.pack('<4siiiif',b'FX03',len(samples),total,len(faces),scale,length/DATA['fps']))
        out.write(np.concatenate(rgb).tobytes())
        out.write(np.asarray(faces,dtype='<i4').tobytes())
        out.write(np.rint(data[:,:,[0,2,1]]*scale).astype('<i2').tobytes())
    print(path.name,len(samples),'samples',total,'vertices',round(peak,3),'m',flush=True)

for i,tier in enumerate(DATA['tiers']):
    bpy.ops.wm.open_mainfile(filepath=str(SRC/(tier+'.blend')),load_ui=False,use_scripts=False)
    sc=bpy.context.scene
    sc.frame_set(1)
    staff(i)
    if palette_only:continue
    fx=bpy.data.collections['Чары • демонстрация'].objects
    if i==0:
        hub=bpy.data.objects['Пламя • тяга']
        bake('Bowl',[o for o in fx if o.type=='MESH' and o.parent==hub],1,DATA['fire']['cup']['period'],hub)
    kinds=('Струя','Факел','Искра потока','Контакт','Сбор жара','Ореол','Пекло','След выпуска')
    parts=[o for o in fx if o.type=='MESH' and not o.parent and not o.name.startswith(kinds)]
    bake('Impact'+str(i),parts,757,round(DATA['ultimates'][i]['life_s']*DATA['fps']),None)

catalog=ROOT/'Unity'/'Assets'/'Art'/'Textures'/'Canes'/'FireSurfaces.json'
catalog.parent.mkdir(exist_ok=True,parents=True)
catalog.write_text(json.dumps(surfaces,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(catalog.name,surfaces,flush=True)
