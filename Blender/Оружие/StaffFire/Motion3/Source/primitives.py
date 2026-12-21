"""Motion-only meshes. Reuse the packed palette, no lights, shader effects or live scripts."""
from math import sin,cos,tau,pi,sqrt
import random,bpy
from mathutils import Vector,Matrix,Euler

def add(name,vertices,faces,keys):
    m=bpy.data.meshes.new(name)
    m.from_pydata(vertices,[],faces)
    colors=list(dict.fromkeys(keys))
    for k in colors:m.materials.append(palette[k])
    for p,k in zip(m.polygons,keys):p.material_index=colors.index(k)
    layer=m.uv_layers.new()
    for poly in m.polygons:
        for i,j in enumerate(poly.loop_indices):layer.data[j].uv=((0,.12,.12,0)[i%4],(0,0,.12,.12)[i%4])
    m.update()
    o=bpy.data.objects.new(name,m)
    group.objects.link(o)
    return o

def sweep(name,rings,color,loop=False):
    faces=[]
    keys=[]
    n=len(rings[0])
    count=len(rings)
    for j in range(count if loop else count-1):
        for i in range(n):
            l=(i+1)%n;k=(j+1)%count
            faces.append((j*n+i,j*n+l,k*n+l,k*n+i))
            keys.append(color(j,i))
    if not loop:
        faces.extend([tuple(reversed(range(n))),tuple(range((count-1)*n,count*n))])
        keys.extend([color(0,0),color(count-2,0)])
    return add(name,[v for r in rings for v in r],faces,keys)

def point(o,fr,loc,scale,rot=(0,0,0)):
    o.location=loc
    o.scale=(scale,)*3 if isinstance(scale,(int,float)) else scale
    o.rotation_euler=rot
    for channel in ('scale','location','rotation_euler'):o.keyframe_insert(channel,frame=fr)

def visible(o,first,last):
    for frame,value in ((1,True),(first,False),(last,True)):
        o.hide_viewport=value
        o.hide_render=value
        for key in ('hide_viewport','hide_render'):o.keyframe_insert(key,frame=frame)

def spark(name,key):
    return sweep(name,[[(r*cos(i*tau/5),r*sin(i*tau/5),z) for i in range(5)] for z,r in [(-1,.03),(0,1),(1,.025)]],lambda j,i:key)

def morph(name,start,end,shape,color,cycle=False,step=2):
    samples=list(range(start,end,step))
    if samples[-1]!=end-1:samples.append(end-1)
    o=sweep(name,shape(start),color)
    if not cycle:visible(o,start,end)
    o.shape_key_add(name='Basis')
    for idx,f in enumerate(samples):
        k=o.shape_key_add(name=str(f),from_mix=False)
        k.data.foreach_set('co',[x for ring in shape(f) for v in ring for x in v])
        times=set(range(max(0,idx-1),min(len(samples),idx+2)))
        if cycle:times.update((0,len(samples)-1))
        for j in sorted(times):
            k.value=float(idx==j)
            k.keyframe_insert('value',frame=samples[j])
    for layer in o.data.shape_keys.animation_data.action.layers:
        for st in layer.strips:
            for bag in st.channelbags:
                for curve in bag.fcurves:
                    for p in curve.keyframe_points:p.interpolation='LINEAR'
    return o

def ring(name,color,ripple=0,n=64):
    rings=[]
    for j in range(n):
        a=tau*j/n
        height=1+ripple*(sin(7*a)+.53*cos(13*a))
        rings.append([(r*cos(a),r*sin(a),h*height) for r,h in [(1,-.01),(1.01,0),(.989,.022),(.962,.004)]])
    return sweep(name,rings,lambda j,i:color[i],True)


def heatmaps(spec):
    import numpy as np
    # Authored temperature ramps stored as packed albedo. Inherit the project's material.
    for key,colors in spec['ramps'].items():
        mat=palette['Fire'].copy()
        mat.name='Жар • '+key
        image=bpy.data.images.new('Жар • '+key,width=64,height=96,alpha=False)
        y,x=np.mgrid[0:96,0:64]
        v=y/95+.076*np.sin(tau*x/64*3-y*.028)+.034*np.sin(tau*x/64*7+y*.059)
        rgb=np.array([list(bytes.fromhex(c)) for c in colors])/255
        data=np.ones((96,64,4),dtype='f')
        for k in range(3):data[:,:,k]=np.interp(v,np.linspace(0,1,len(colors)),rgb[:,k])
        image.pixels.foreach_set(data.ravel())
        image.pack()
        mat.node_tree.nodes.active.image=image
        palette[key]=mat

def paint(obj,n,levels,offset=0,span=1):
    m=obj.data
    coords=[]
    for p in m.polygons:
        for i,k in enumerate(p.vertices):
            row,col=divmod(k,n)
            if col==0 and i in (1,2):col=n
            coords.extend((col/n,.012+.976*(offset+span*row/levels)))
    for poly in m.polygons:poly.use_smooth=True
    m.uv_layers.active.data.foreach_set('uv',coords)
    m.update()
    return obj
