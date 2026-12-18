"""Small GPU primitives shared by the live View, the HUD and headless tests."""
import gpu
from gpu import types as G
import numpy as np
from pathlib import Path
from mathutils import Vector, Matrix, Euler
from contextlib import contextmanager
DIR=Path(__file__).parent

def code(name):
    return (DIR/'shaders'/name).read_text(encoding='utf8')
def program(name,attrs,link,params,images,vertex,fragment):
    info=G.GPUShaderCreateInfo()
    for i,(type,key) in enumerate(attrs):info.vertex_in(i,type,key)
    varying=G.GPUStageInterfaceInfo('base_'+name)
    for t,k in link:varying.smooth(t,k)
    info.vertex_out(varying)
    for t,k in params:info.push_constant(t,k)
    for i,(t,k) in enumerate(images):info.sampler(i,t,k)
    info.fragment_out(0,'VEC4','outColor')
    info.vertex_source(vertex)
    info.fragment_source(fragment)
    return gpu.shader.create_from_info(info)
def batch(attrs,indices=None):
    size=len(next(iter(attrs.values())))
    fmt=G.GPUVertFormat()
    for key,v in attrs.items():fmt.attr_add(id=key,comp_type='F32',len=v.shape[1],fetch_mode='FLOAT')
    vbo=G.GPUVertBuf(format=fmt,len=size)
    for key,v in attrs.items():
        vbo.attr_fill(key,np.ascontiguousarray(v,dtype='f'))
    if indices is None:return G.GPUBatch(type='TRIS',buf=vbo)
    return G.GPUBatch(type='TRIS',buf=vbo,elem=G.GPUIndexBuf(type='TRIS',seq=np.ascontiguousarray(indices,dtype='i').reshape(-1,3)))
def rect():
    return batch({'corner':np.array([[-1,-1],[1,-1],[1,1],[-1,1]],'f')},[[0,1,2],[2,3,0]])
def upload(a,fmt='RGBA16F',smooth=False):
    arr=np.ascontiguousarray(a,dtype='f')
    tex=G.GPUTexture(tuple(reversed(arr.shape[:-1])),format=fmt,data=G.Buffer('FLOAT',arr.size,arr))
    tex.filter_mode(smooth)
    tex.extend_mode('EXTEND')
    return tex

class Target:
    def __init__(self,width,height,fmt='RGBA16F',depth=False):
        self.w=width;self.h=height
        self.color=G.GPUTexture((width,height),format=fmt)
        self.color.filter_mode(True)
        self.color.extend_mode('EXTEND')
        if depth:
            self.depth=G.GPUTexture((width,height),format='DEPTH_COMPONENT32F')
            self.depth.filter_mode(False)
            self.depth.extend_mode('EXTEND')
            self.buffer=G.GPUFrameBuffer(color_slots=self.color,depth_slot=self.depth)
        else:
            self.depth=None
            self.buffer=G.GPUFrameBuffer(color_slots=self.color)
    @contextmanager
    def draw(self,color=(0.,0.,0.,0.)):
        with self.buffer.bind():
            gpu.state.viewport_set(0,0,self.w,self.h)
            gpu.state.depth_mask_set(bool(self.depth))
            gpu.state.depth_test_set('LESS_EQUAL' if self.depth else 'NONE')
            gpu.state.blend_set('NONE')
            if self.depth:self.buffer.clear(color=color,depth=1.)
            else:self.buffer.clear(color=color)
            yield self
    def pixels(self):
        with self.buffer.bind():
            data=self.buffer.read_color(0,0,self.w,self.h,4,0,'UBYTE')
            return np.array(data,'uint8',copy=True).reshape(self.h,self.w,4)[::-1].copy()

@contextmanager
def preserve_state():
    s=gpu.state
    a,b,c,d=s.blend_get(),s.depth_test_get(),s.depth_mask_get(),s.viewport_get()
    with gpu.matrix.push_pop(),gpu.matrix.push_pop_projection():
        try:yield
        finally:
            s.blend_set(a);s.depth_test_set(b);s.depth_mask_set(c);s.viewport_set(*d)
            s.face_culling_set('NONE')

def mat(pos=(0,0,0),rot=(0,0,0),scale=(1,1,1)):
    if isinstance(scale,(int,float)):scale=(scale,)*3
    return Matrix.LocRotScale(Vector(pos),Euler(rot,'XYZ') if isinstance(rot,(tuple,list)) else rot,Vector(scale))
def camera(pos,look):
    loc=Vector(pos)
    return mat(loc,(Vector(look)-loc).to_track_quat('-Z','Y'))
def projection(aspect,angle,near,far):
    from math import tan
    x=1/tan(angle*.5)
    return Matrix(((x,0,0,0),(0,aspect*x,0,0),(0,0,(near+far)/(near-far),2*near*far/(near-far)),(0,0,-1,0)))
