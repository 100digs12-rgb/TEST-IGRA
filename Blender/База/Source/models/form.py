"""Closed low-poly solids, local pivots, metric UVs. One mesh per moving assembly.
Front faces -Y, positive Z up. Colours reference Config/materials.json.
"""
from math import *
from mathutils import Vector, Matrix, Euler
import bpy
import numpy as np
from blueprints import check_docs
from game.data import L, BASE, SIZES, ZONES, R, cap
from models.surface import material, DENSITY, SIZE
CTX={}
PI=pi
TAU=2*pi
I=Matrix.Identity(3)
X=Vector((1,0,0));Y=Vector((0,1,0));Z=Vector((0,0,1))
def Rx(a):return Matrix.Rotation(a,3,'X')
def Ry(a):return Matrix.Rotation(a,3,'Y')
def Rz(a):return Matrix.Rotation(a,3,'Z')
def circle(n):return [TAU*i/n for i in range(n)]
def setup(scene):
    CTX.clear()
    CTX.update(scene=scene, groups={}, modules={}, counts={}, pivots={})

def collection(name,parent=None):
    if name not in CTX['groups']:
        c=bpy.data.collections.new(name)
        (parent or CTX['scene'].collection).children.link(c)
        CTX['groups'][name]=c
    return CTX['groups'][name]

def node(name,data,c,p=None,at=(0,0,0),angle=0):
    ob=bpy.data.objects.new(name,data)
    c.objects.link(ob)
    ob.parent=p;ob.location=at;ob.rotation_euler.z=angle
    return ob

def split_twists(mesh):
    # Preserve planar n-gons. On tightly curved trim, split only those faces
    # for which a common plane would stretch either triangle appreciably.
    def array(a,k,d=3,kind='f'):
        values=np.empty(len(a)*d,dtype=kind)
        a.foreach_get(k,values)
        return values.reshape(-1,d) if d>1 else values
    mesh.calc_loop_triangles()
    idx=array(mesh.loop_triangles,'polygon_index',1,'i')
    nt=array(mesh.loop_triangles,'normal')
    nf=array(mesh.polygons,'normal')[idx]
    divergent=np.einsum('ij,ij->i',nt,nf)<.965
    if not np.any(divergent):return
    import bmesh
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bm.faces.ensure_lookup_table()
    faces=[bm.faces[i] for i in np.unique(idx[divergent]) if len(bm.faces[i].verts)>3]
    if faces:
        bmesh.ops.triangulate(bm,faces=faces,quad_method='BEAUTY',ngon_method='BEAUTY')
        bm.to_mesh(mesh)
        mesh.update(calc_edges=True)
    bm.free()

def uv(mesh):
    # Planar mapping picks the most stable axis for every polygon. The first
    # tangent follows the longest projected edge for planks and mouldings.
    count=len(mesh.polygons)
    n=len(mesh.loops)
    if not n:return
    def read(attr,prop,m,dtype='f'):
        v=np.empty(len(attr)*m,dtype=dtype)
        attr.foreach_get(prop,v)
        return v.reshape(-1,m) if m>1 else v
    verts=read(mesh.vertices,'co',3)
    idx=read(mesh.loops,'vertex_index',1,'i')
    lengths=read(mesh.polygons,'loop_total',1,'i')
    normals=read(mesh.polygons,'normal',3)
    starts=read(mesh.polygons,'loop_start',1,'i')
    a=verts[idx]
    b=np.roll(a,-1,axis=0)
    b[starts+lengths-1]=a[starts]
    delta=b-a
    l=(delta*delta).sum(1)
    f=np.repeat(np.arange(count),lengths)
    long=np.maximum.reduceat(l,starts)
    pick=np.minimum.reduceat(np.where(l>=long[f]-1e-10,np.arange(n),n),starts)
    tangent=delta[pick]
    tangent=tangent/np.maximum(np.linalg.norm(tangent,axis=1)[:,None],1e-8)
    bitangent=np.cross(normals,tangent)
    vv=np.stack(((a*tangent[f]).sum(1),(a*bitangent[f]).sum(1)),axis=1)
    vv*=DENSITY/SIZE
    layer=mesh.uv_layers.new(name='BaseUV')
    layer.uv.foreach_set('vector',np.ascontiguousarray(vv.ravel(),'f'))

def shape_sign(v):return -1 if v<0 else 1
def power(v,p):return shape_sign(v)*(abs(v)**p)

class Part:
    def __init__(self,name,at=(0,0,0),angle=0,parent=None,c=None):
        self.name=name
        self.v=[];self.f=[];self.m=[]
        self.col=c or parent.col
        self.ob=node(name,None,self.col,parent.ob if parent else None,at,angle)
        self.ob.empty_display_size=.1
        self.matrix=I;self.shift=Vector()
        self.done=False
    def __enter__(self):return self
    def __exit__(self,typ,exc,tb):
        if not typ:self.finish()
    def finish(self):
        if self.done:return self.ob
        self.done=True
        if not self.f:return self.ob
        me=bpy.data.meshes.new(self.name)
        me.from_pydata(self.v,[],self.f)
        me.update(calc_edges=True)
        for k in dict.fromkeys(self.m):me.materials.append(material(k))
        lut={k:i for i,k in enumerate(dict.fromkeys(self.m))}
        me.polygons.foreach_set('material_index',np.array([lut[m] for m in self.m],dtype='i'))
        split_twists(me)
        uv(me)
        # Blender cannot convert an empty to a mesh in place. Keep the empty as
        # the named pivot so pivots and geometry remain independently editable.
        obj=node(self.name+'.Geo',me,self.col,self.ob)
        obj['part']=self.name
        CTX['counts'][self.name]=(len(self.v),len(self.f),sum(len(f)-2 for f in self.f))
        self.v.clear();self.f.clear();self.m.clear()
        return self.ob

    def part(self,key,at=(0,0,0),angle=0):
        name=self.name+'.'+key
        CTX['pivots'][name]=[self.name,list(at),angle]
        return Part(name,at,angle,self)

    def bind(self,at=(0,0,0),rot=I):
        from contextlib import contextmanager
        @contextmanager
        def scoped():
            old=self.matrix,self.shift
            self.shift=self.shift+self.matrix@Vector(at)
            self.matrix=self.matrix@rot
            try:yield self
            finally:self.matrix,self.shift=old
        return scoped()

    def mesh(self,vs,fs,m,at=None,rot=None):
        base=len(self.v)
        if at is not None or rot is not None:
            pivot=self.shift+self.matrix@Vector(at or (0,0,0))
            mat=self.matrix@(rot if rot is not None else I)
        else:
            pivot,mat=self.shift,self.matrix
        self.v.extend([tuple(pivot+mat@Vector(p)) for p in vs])
        if mat.determinant()<0:fs=[tuple(reversed(f)) for f in fs]
        self.f.extend([tuple(i+base for i in f) for f in fs])
        self.m.extend(m if isinstance(m,list) else [m]*len(fs))

    def loft(self,rings,m,at=None,rot=None,loop=False):
        # Rings are viewed counter-clockwise looking down from the last ring.
        n,l=len(rings[0]),len(rings)
        faces=[]
        if not loop:faces.append(tuple(reversed(range(n))))
        for j in range(l-1+int(loop)):
            a,b=j*n,(j+1)%l*n
            faces.extend((a+i,a+(i+1)%n,b+(i+1)%n,b+i) for i in range(n))
        if not loop:faces.append(tuple(range((l-1)*n,l*n)))
        self.mesh([v for ring in rings for v in ring],faces,m,at,rot)

    def box(self,p,size,m,bevel=0,rot=None,edge=None):
        a,b,c=[v/2 for v in size]
        if min(a,b,c)<=0:raise ValueError((self.name,p,size))
        r=min(bevel,.84*min(a,b,c))
        if r<.0002:
            rings=[ [(-a,-b,z),(a,-b,z),(a,b,z),(-a,b,z)] for z in (-c,c)]
        else:
            def ring(z,w,d,q):
                return [(-w+q,-d,z),(w-q,-d,z),(w,-d+q,z),(w,d-q,z),(w-q,d,z),(-w+q,d,z),(-w,d-q,z),(-w,-d+q,z)]
            rings=[ring(-c,a-r*.77,b-r*.77,r*.39),ring(-c+r,a,b,r),ring(c-r,a,b,r),ring(c,a-r*.77,b-r*.77,r*.39)]
            if edge:m=[m]+[edge]*8+[m,edge]*4+[edge]*8+[m]
        self.loft(rings,m,p,rot)

    def bar(self,p1,p2,w,d,m,bevel=0,edge=None):
        a,b=Vector(p1),Vector(p2)
        line=b-a
        if line.length<.0001:return
        rot=line.to_track_quat('Z','Y').to_matrix()
        self.box((a+b)*.5,(w,d,line.length),m,bevel,rot,edge)

    def profile(self,outline,at,depth,m,rot=None):
        # X,Z silhouette extruded in -Y, preserving the front winding.
        pts=list(outline)
        s=sum(x*z1-x1*z for (x,z),(x1,z1) in zip(pts,pts[1:]+pts[:1]))
        if s<0:pts.reverse()
        self.loft([[(x,y,z) for x,z in pts] for y in (depth/2,-depth/2)],m,at,rot)

    def lathe(self,p,profile,m,n=12,rot=None,phase=0,loop=False):
        ring=[(cos(a+phase),sin(a+phase)) for a in circle(n)]
        rows=[]
        for r,z,*ext in profile:
            sy=ext[0] if ext else r
            if len(ext)>=3:cx,cy=ext[1:3]
            else:cx=cy=0
            rows.append([(x*r+cx,y*sy+cy,z) for x,y in ring])
        self.loft(rows,m,p,rot,loop)

    def cyl(self,p,r,h,m,n=12,bevel=0,rot=None,edge=None):
        b=min(.7*r,.44*h,bevel)
        rows=[(r,-h/2),(r,h/2)]
        if b>.0001:
            rows=[(r-b,-h/2),(r,-h/2+b),(r,h/2-b),(r-b,h/2)]
            if edge:m=[m]+[edge]*n+[m]*n+[edge]*n+[m]
        self.lathe(p,rows,m,n,rot,pi/n)

    def disc(self,p,r,h,m,n=12,bevel=0,edge=None):
        self.cyl(p,r,h,m,n,bevel,Rx(pi/2),edge)

    def orb(self,p,scale,m,n=10,bands=6,rot=None,power_z=1,power_x=1):
        a,b,c=scale if isinstance(scale,(tuple,list,Vector)) else (scale,)*3
        xy=[(power(cos(q),power_x),power(sin(q),power_x)) for q in circle(n)]
        vs=[(0,0,-c)]
        for j in range(1,bands):
            q=pi*(j/bands-.5)
            r=power(cos(q),power_z)
            vs+=[(x*a*r,y*b*r,c*power(sin(q),power_z)) for x,y in xy]
        end=len(vs);vs.append((0,0,c))
        fs=[(0,1+(i+1)%n,1+i) for i in range(n)]
        for j in range(bands-2):
            v=1+j*n
            fs.extend((v+i,v+(i+1)%n,v+n+(i+1)%n,v+n+i) for i in range(n))
        fs.extend((end-n+i,end-n+(i+1)%n,end) for i in range(n))
        self.mesh(vs,fs,m,p,rot)

    def tube(self,pts,r,m,n=7,loop=False):
        path=[Vector(v) for v in pts]
        rad=r if isinstance(r,list) else [r]*len(path)
        ring=[(cos(a),sin(a)) for a in circle(n)]
        rows=[];basis=None
        for i,p in enumerate(path):
            q=path[(i+1)%len(path)] if loop or i+1<len(path) else p
            a=path[i-1] if loop or i>0 else p
            axis=(q-a).normalized()
            if basis is None or abs(basis.dot(axis))>.995:basis=Y if abs(axis.y)<.9 else X
            v=axis.cross(basis).normalized()
            basis=v.cross(axis).normalized()
            rows.append([p+rad[i]*(basis*x+v*y) for x,y in ring])
        self.loft(rows,m,loop=loop)

    def hoop(self,p,r,t,m,n=16,sides=6,rot=None,ratio=1):
        with self.bind(p,rot if rot is not None else Rx(pi/2)):
            # Use explicit torus sections so the frame is periodic at the seam.
            self.loft([[((r+t*cos(v))*cos(a),(ratio*r+t*cos(v))*sin(a),-t*sin(v)) for v in circle(sides)] for a in circle(n)],m,loop=True)

    def curl(self,p,size,m='Gilt',sign=1,angle=0,thick=.09,rot=None):
        with self.bind(p,(rot or I)@Ry(-angle)):
            pts=[(-1.28,-.48),(-.95,-.43),(-.66,-.28),(-.42,-.01),(-.11,.26),(.17,.37),(.4,.37),(.6,.27),(.72,.12),(.75,-.08),(.67,-.26),(.5,-.35),(.34,-.34),(.23,-.27),(.21,-.16),(.27,-.08),(.37,-.08)]
            self.tube([(x*size*sign,0,z*size) for x,z in pts],[size*thick*s for s in (.53,.73,.85,.96,1.08,1.18,1.27,1.24,1.22,1.15,1.05,1,.95,.89,.82,.59,.22)],m,7)

    def bolt(self,p,r=.035,m='Gilt'):
        self.orb(p,(r,r*.68,r),m,8,4)

    def text(self,key,string,p,h,m='Label',rot=None,depth=.001):
        data=bpy.data.curves.new(self.name+'.'+key,'FONT')
        data.body=string;data.align_x='CENTER';data.align_y='CENTER'
        data.size=h
        data.extrude=depth
        data.resolution_u=3
        data.font=CTX['font']
        obj=node(self.name+'.'+key,data,self.col,self.ob,self.shift+self.matrix@Vector(p))
        obj.rotation_euler=(self.matrix@(rot if rot is not None else Rx(pi/2))).to_euler()
        data.materials.append(material(m))
        return obj

def model(key,title,group='01 • Таверна',transform=None):
    check_docs()
    x,y,z,d=transform if transform is not None else ZONES.get(key,(0,0,0,0))
    c=collection(key+' • '+title,collection(group))
    c.asset_mark()
    c.asset_data.description=title+' • размеры в метрах'
    a=Part(key,(x,y,z),radians(d),c=c)
    a.ob['module']=key
    CTX['modules'][key]=c
    return a
