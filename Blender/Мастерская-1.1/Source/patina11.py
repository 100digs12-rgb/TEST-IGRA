"""Bake broad ambient pockets and edge dye into UV2 in the art file.
The visible paint remains authored in UV1. No screen-space filter or camera-dependent noise.
"""
from math import cos,sin,pi,sqrt
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import numpy as np


def read(values,field,width,dtype='f'):
    data=np.empty(len(values)*width,dtype=dtype)
    values.foreach_get(field,data)
    return data.reshape((-1,width)) if width>1 else data


def shade(key,objects):
    meshes=[o for o in objects if o.type=='MESH' and len(o.data.polygons)]
    points=[];triangles=[];offsets=[]
    for o in meshes:
        me=o.data
        start=len(points)
        offsets.append(start)
        tm=o.matrix_world
        points.extend(tm@v.co for v in me.vertices)
        me.calc_loop_triangles()
        faces=read(me.loop_triangles,'vertices',3,'i')+start
        triangles.extend(faces.tolist())
    if not points:return
    tree=BVHTree.FromPolygons(points,triangles,all_triangles=True,epsilon=0.)
    xyz=np.asarray(points)
    extent=float(np.ptp(xyz,axis=0).max())
    reach=min(.42,max(.023,extent*.109))
    margin=max(.00021,.0069*reach)
    dirs=[]
    for i in range(34):
        z=(i+.5)/17-1
        radius=sqrt(1-z*z)
        dirs.append(Vector((radius*cos(i*2.399963),radius*sin(i*2.399963),z)))
    for o,start in zip(meshes,offsets):
        me=o.data
        if me.get('dyed11'):continue
        nw=o.matrix_world.to_3x3().inverted_safe().transposed()
        vertices=read(me.vertices,'normal',3)
        damp=np.empty(len(vertices),dtype='f')
        for index,v in enumerate(vertices):
            normal=(nw@Vector(v)).normalized()
            src=points[start+index]+normal*margin
            total=.00001;shade_sum=0
            for d in dirs:
                k=normal.dot(d)
                if k<.014:continue
                total+=k
                _,_,_,length=tree.ray_cast(src,d,reach)
                if length is not None:shade_sum+=k*(1-length/reach)**1.39
            damp[index]=max(.13,1-1.177*shade_sum/total)
        # One pass of edge diffusion keeps cross-stitches legible, with no persistent shadows on moving parts.
        edges=read(me.edges,'vertices',2,'i')
        if len(edges)>0:
            flat=edges.reshape(-1)
            totals=np.bincount(flat,weights=damp[edges[:,::-1].reshape(-1)],minlength=len(vertices))
            degree=np.bincount(flat,minlength=len(vertices))
            damp=.61*damp+.39*((totals+damp)/(degree+1))
        vi=read(me.loops,'vertex_index',1,'i')
        vn=vertices[vi]
        poly=np.repeat(np.arange(len(me.polygons)),read(me.polygons,'loop_total',1,'i'))
        fn=read(me.polygons,'normal',3)[poly]
        dots=(vn*fn).sum(axis=1).clip(0,1)
        edge=np.minimum(1,np.maximum(.0,(1-dots)*5.85))
        # Most planes stay crisp. Only continuously rounded forms receive a broader painted terminator.
        sm=(np.clip((dots-.52)/.36,0,1)*.66)[:,None]
        if key in ('Vault','Hall','Stairs'):sm*=.12
        normals=fn*(1-sm)+vn*sm
        normals/=np.maximum(.00001,np.linalg.norm(normals,axis=1)[:,None])
        me.polygons.foreach_set('use_smooth',np.ones(len(me.polygons),dtype=bool))
        me.normals_split_custom_set(normals.tolist())
        layer=me.uv_layers.new(name='Workshop Relief',do_init=False)
        layer.data.foreach_set('uv',np.stack([damp[vi],edge],axis=1).astype('f').ravel())
        me.uv_layers.active_index=0
        me.uv_layers[0].active_render=True
        me['dyed11']=True
        me.update()
    print('ATELIER patina',key,len(points),'samples',round(reach,3),'m')
