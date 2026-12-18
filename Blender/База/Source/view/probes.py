"""Directional irradiance field for the game view, computed once during build.
Distances in metres. Arrays use [z,y,x] order, texture coordinates use [x,y,z].
No external assets and no runtime BVH or offline lightmap dependence.
"""
from pathlib import Path
import numpy as np
from game.data import read,BASE,L
from game.space import BOXES
from models.surface import linear

P=read('display')['probes']
LOW=np.array(P['min'],'f')
HIGH=np.array(P['max'],'f')
HZ=P['steps_per_m']
SHAPE=((HIGH-LOW)*HZ).astype(int)[::-1]
PATH=BASE/'Textures'/'Irradiance.bin'
def occupied():
    occ=np.zeros(SHAPE,'f')
    z,y,x=np.ogrid[0:SHAPE[0],0:SHAPE[1],0:SHAPE[2]]
    x,y,z=[(v.astype('f')+.5)/HZ+a for a,v in zip(LOW,(x,y,z))]
    for b in BOXES:
        if b.name in ('Guardrail','Service','Small','Large','Relics','Stores'):continue
        row=np.where((z[:,0,0]>=b.bottom)&(z[:,0,0]<b.top))[0]
        if not len(row):continue
        u,v=b.xy(x,y)
        footprint=(abs(u)<b.w)&(abs(v)<b.d)
        val=.49 if b.name in ('Table','Target0','Target1','Stringer') else 1.
        occ[row]=np.maximum(occ[row],footprint*val)
    occ[z[:,0,0]<L['lower']]=1.
    return occ
def soften(grid,n):
    arr=grid.copy()
    for i in range(n):
        for k in range(3):
            arr=.5*arr+.25*np.roll(arr,1,k)+.25*np.roll(arr,-1,k)
    return arr

def generate(verbose=False):
    from view.light import C,sources_data
    import time
    start=time.perf_counter()
    occ=occupied()
    blur=soften(occ,3)
    wide=soften(blur,8)
    shade=(1-.57*blur-.40*wide).clip(.16,1)
    trans=1-.86*occ-.12*blur
    dark=np.array(linear(P['ambient'][1]),'f')
    warm=np.array(linear(P['ambient'][0]),'f')
    z=LOW[2]+(np.arange(SHAPE[0],dtype='f')+.5)/HZ
    # Four extra channels store the mean direction and fire contribution.
    col=np.zeros((*SHAPE,3),'f')
    dvec=np.zeros_like(col)
    energy=np.zeros(SHAPE,'f')
    fire=np.zeros_like(energy)
    all_lights=list(sources_data())
    for i,(name,x,y,z0,intensity,tint,size) in enumerate(all_lights+C['areas']):
        is_fill=i>=len(all_lights)
        reach=P['reach']+(size*.82 if is_fill else 0)
        origin=(np.array((z0,y,x),'f')-LOW[::-1])*HZ-.5
        a=np.maximum(0,(origin-reach*HZ).astype(int))
        b=np.minimum(SHAPE,(origin+reach*HZ+1).astype(int))
        section=tuple(slice(j,k) for j,k in zip(a,b))
        Z,Y,X=(np.arange(j,k,dtype='f') for j,k in zip(a,b))
        Z=Z[:,None,None];Y=Y[None,:,None];X=X[None,None,:]
        dz,dy,dx=[(p-q)/HZ for p,q in zip(origin,(Z,Y,X))]
        d2=dx*dx+dy*dy+dz*dz
        dist=np.sqrt(d2+.0001)
        if is_fill:
            factor=intensity*P['fill']/(1+d2*.12+size*.114)*np.maximum(0,1-d2/reach**2)**2
            factor*=.43 if z0>0 else .44
        else:
            factor=intensity*P['lamps']/(d2+.19+size*size*.5)*np.maximum(0,1-d2/reach**2)**2
        # Sample simplified occluders along each ray. Avoid self-shadowing
        # the source or the surface itself and retain a little bounced light.
        visibility=np.ones_like(d2)
        taps=10 if is_fill else 7
        for j in range(1,taps):
            u=j/taps
            iz,iy,ix=[np.rint(p+(q-p)*u).astype('i') for p,q in zip((Z,Y,X),origin)]
            visibility*=trans[iz,iy,ix]
        factor*=.16+.84*visibility
        if is_fill:
            factor*=np.where((z[section[0]]>-.11)==(z0>0),1.,.04)[:,None,None]
        color=np.array(linear(tint),'f')
        scaled=factor*(.29*color[0]+.59*color[1]+.12*color[2])
        col[section]+=factor[...,None]*color
        energy[section]+=scaled
        if name in ('Fire','Coals','WickL','WickR'):fire[section]+=scaled
        # Broader emitters carry a smaller directional component.
        val=scaled/(dist+size*.48)
        for k,axis in enumerate((dx,dy,dz)):
            dvec[section][...,k]+=axis*val
    norm=.023+energy
    col+=.81*np.where((z>-.11)[:,None],warm,dark)[:,None,None,:]
    dvec/=norm[...,None]
    fire/=norm
    result=np.empty((2,*SHAPE,4),dtype='uint8')
    result[0,...,:3]=np.rint(np.sqrt(col.clip(0,12)/12)*255)
    result[0,...,3]=np.rint(shade*255)
    result[1,...,:3]=np.rint((dvec*.5+.5).clip(0,1)*255)
    result[1,...,3]=np.rint(fire*255)
    PATH.write_bytes(result.tobytes())
    if verbose:print('Lighting field',SHAPE,PATH.stat().st_size,round(time.perf_counter()-start,2),'s')
def fields():
    raw=np.fromfile(PATH,dtype='uint8').reshape((2,*SHAPE,4))
    return raw
