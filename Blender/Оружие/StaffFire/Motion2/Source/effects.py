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

def morph(name,start,end,shape,color,cycle=False):
    samples=list(range(start,end,2))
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

def curl(t,v,seed):
    # The crests are advected from the base. Faster eddies shear and curl the tip.
    a=7.2*v-t*3+seed
    b=13*v-t*5+seed*3.1
    return (.75*sin(a)+.27*sin(b)+.057*cos(2*b+a),
            .57*cos(a)+.21*sin(14*v-6*t+seed))
def lick(t,seed,x,y,height,width,flare,levels=16,n=9):
    rings=[]
    for j in range(levels+1):
        v=j/levels
        a,b=curl(t,v,seed)
        phase=seed+v*11-t*5
        r=width*(.58+.57*sin(pi*v**.72))*(1-v+.002)**.65
        r*=1+.19*sin(phase)+.083*sin(2*phase+seed)
        z=height*v*(1+.052*sin(phase*.6+seed)*v)
        bend=(.018+v**1.35)*width*.9
        cx=x*(1+flare*sin(pi*v*.77))+.94*a*bend
        cy=y*(1+flare*sin(pi*v*.77))+.94*b*bend
        rings.append([(cx+r*cos(tau*i/n)*(.96+.08*sin(phase+2*i)),
                       cy+r*sin(tau*i/n)*(.92+.08*cos(phase+i)),
                       z+.12*r*sin(i*2+phase)*sin(pi*v)) for i in range(n)])
    return rings

def cup(scene,weapon,matrices,spec,start,end,charge,burst):
    stand=bpy.data.objects['StaffFire']
    # Preserve the approved source data and replace the flame only in these motion scenes.
    old=next(c for c in weapon.children if c.name.startswith('01'))
    old.hide_viewport=old.hide_render=True
    style=spec['cup']
    period=style['period']
    origin=bpy.data.objects.new('Пламя • тяга',None)
    group.objects.link(origin)
    origin.parent=stand
    origin.location=(0,0,style['row'])
    origin.rotation_mode='QUATERNION'
    smooth=Vector((0,0,1))
    prev=None
    for f,m in enumerate(matrices,1):
        q=m.to_quaternion()
        up=Vector((0,0,1))
        axis=q@up
        loc=m@origin.location
        vel=(loc-(matrices[max(0,f-3)]@origin.location))*30
        wind=Vector((0,.24*max(0,min(1,(f-68)/45,(310-f)/40)),0))
        pull=max(0,min(1,(f-start+7)/7,(end+7-f)/7))
        power=max(0,min(1,(f-charge)/23,(burst+10-f)/12))
        wanted=(axis*.67+(.55*up+wind-vel*.066)*(1-pull)).normalized()
        smooth=smooth.lerp(wanted,.24+.35*pull).normalized()
        rot=up.rotation_difference(q.inverted()@smooth)
        if prev and prev.dot(rot)<0:rot.negate()
        prev=rot.copy()
        origin.rotation_quaternion=rot
        origin.scale=(1+.15*power,1+.15*power,1+.25*power-.28*pull)
        for k in ('rotation_quaternion','scale'):origin.keyframe_insert(k,frame=f)
    r,h=style['radius'],style['height']
    def loop(o):
        o.parent=origin
        for data in [o,o.data.shape_keys]:
            if data and data.animation_data:
                for layer in data.animation_data.action.layers:
                    for strip in layer.strips:
                        for bag in strip.channelbags:
                            for curve in bag.fcurves:curve.modifiers.new('CYCLES')
    def form(f):
        t=tau*(f-1)/period
        p=i*2.39996
        a=p+.38*sin(3*t+p)
        z=length*h*(.89+.14*sin(4*t+p)+.08*sin(7*t+2*p)+.045*sin(t*11+p))
        return lick(t,p,dist*r*cos(a),dist*r*sin(a),z,width*r,spread,18,10)
    specs=[(0,1,1.08,0,'Torch')]
    for j in range(style['flanks']):
        specs.append((.59,.45+.31*sin(4*j)**2,.39+.145*cos(j)**2,.86,'Coal' if j%2 else 'Tail'))
    for j in range(5):specs.append((.81,.43+.15*sin(j*3.4)**2,.29,.41,'Light'))
    for i,(dist,length,width,spread,key) in enumerate(specs):
        o=morph('Чаша • '+str(i),1,period+2,form,lambda j,k:key,True)
        loop(paint(o,10,18))
    rng=random.Random(67)
    for i in range(28):
        o=spark('Уголёк',('Heart','Cinder','Heart')[i%3])
        a=i*2.4
        dy=rng.uniform(.19,.42)
        for f in range(1,period+2,2):
            t=(f-1)/period
            u=(t*(2+i%3)+i*.618)%1
            d=.062+.067*u
            pos=Vector((d*cos(a+2*u)+.033*sin(tau*t*4),d*sin(a-u),.082+u*dy))
            r0=.005*sin(pi*u)**1.35
            point(o,f,pos,(r0,r0,r0*(1.9+i%3)),(.3*sin(a),.44*cos(a),a))
        loop(o)
def create(scene,weapon,tips,cfg,idx,spells,frame):
    global group,palette
    group=bpy.data.collections.new('Чары • демонстрация')
    scene.collection.children.link(group)
    mats=[slot.material for o in weapon.all_objects for slot in o.material_slots]
    palette={k:next(m for m in mats if m.name.split('.')[-1].startswith(k)) for k in ('Fire','Cinder','Heart','Gem','Rim','Glint')}
    palette['Gem']=next(m for m in mats if m.name.split('.')[-1].startswith('Gem') and 'Deep' not in m.name)
    fps=cfg['fps']
    target=Vector(cfg['target_m'])
    rule=spells['schools']['fire']
    def source(f):return tips[f-1]@Vector((0,0,1.835))
    start=frame(cfg['cast_s']+cfg['raise_s'])
    end=frame(cfg['cast_s']+cfg['raise_s']+cfg['hold_s'])
    charge=frame(cfg['ultimate_s'])
    burst=frame(cfg['ultimate_s']+spells['ultimate_s'])
    spec=cfg['fire']
    heatmaps(spec)
    cup(scene,weapon,tips,spec,start,end,charge,burst)
    rng=random.Random(spec['seed'])
    n=spec['jet_segments']
    def jet(f,lane,flash=False):
        root=source(f)
        t=(f-start)/fps
        axis=(target-root).normalized()
        x=axis.cross(Vector((0,0,1))).normalized()
        z=x.cross(axis)
        rings=[]
        # Convection speed is independent of the motion of the nozzle.
        for j in range(n+1):
            u=j/n
            phase=u*24-32*t
            swell=1+.16*sin(phase)+.086*sin(2.07*phase+u*5)+.045*sin(3.71*phase)
            radius=(.055+.146*u)*swell
            lead=min(1.,.04+max(0,f-start)/6) if not flash else 1
            q=u*lead
            v=source(max(start,f-round(8*q)))
            center=root.lerp(v,min(1,q*2)).lerp(target,q)
            center+=z*(.061*sin(.54*phase)+.024*sin(phase*1.41)+.006*cos(phase*3))*sin(pi*u)
            center+=x*.064*cos(phase*.66)*sin(pi*u)
            if flash:radius*=max(.02,1.55-(f-burst)*.175)
            if lane:
                a=lane*2.39996+.27*sin(phase*.64+lane)+u*2
                amplitude=.5+.5*sin(phase*.83+lane*1.45)
                lift=.12*u*amplitude+.26*u*u*max(0,sin(a))
                center+=(x*cos(a)+z*sin(a))*radius*(.54+.63*amplitude)+z*lift
                radius*=.053+.61*amplitude**1.5
            rings.append([center+radius*(x*cos(i*tau/8)+z*sin(i*tau/8))*(1+.14*sin(i*3+phase)) for i in range(8)])
        return rings
    for lane in range(spec['jet_strands']):
        key='Light' if not lane else ['Torch','Coal','Tail'][lane%3]
        paint(morph('Струя • '+str(lane),start,end,lambda f:jet(f,lane),lambda j,i:key),8,n,0,.92)
    for i in range(spec['jet_embers']):
        o=spark('Огонёк струи',['Cinder','Heart','Fire'][i%3])
        visible(o,start,end)
        for f in range(start,end+2,2):
            u=((f-start+i*17)%(19+i%6))/(19+i%6)
            a=i*2.4+u*2
            pos=source(f).lerp(target,u)+(.12+u*.36)*Vector((cos(a),0,sin(a)))+Vector((0,0,.26*u*u))
            r=.011*sin(pi*u)*min(1,(f-start)/6)
            point(o,f,pos,(r,r,r*(2+i%4)),(pi/2-.23*u,0,0))
    def tongue(name,i,begin,stop,base,size,key,lean=0):
        phase=i*2.39996+rng.random()*tau
        levels=spec['plume_segments']
        def shape(f):
            u=(f-begin)/(stop-begin)
            t=(f-begin)/fps*3.34
            power=min(1,(f-begin+.35)/5,(stop-f)/13)
            strength=power*(.91+.21*sin(4*t+phase)+.12*sin(7*t+2*phase))
            length=size*(1+.25*sin(i*7.7))*strength
            height=length*(1+.16*sin(4*t+phase))
            w=.19*size*power
            raw=lick(t,phase,.16*w*cos(phase),.18*w*sin(phase),height,w,1.65,levels,8)
            pivot=base(u,t)
            direction=Vector((cos(phase),sin(phase),0))
            return [[pivot+Vector(p)+direction*lean*length*(j/levels)**1.54 for p in ring] for j,ring in enumerate(raw)]
        paint(morph(name,begin,stop,shape,lambda j,k:key),8,levels)
    for i in range(14):
        a=i*2.4
        def impact(u,t):
            return target+Vector((.18*cos(a),.18*sin(a),-.13+.044*sin(t*4+a)))
        tongue('Попадание',i,start+4+i%4,end+13+i%15,impact,.52,['Tail','Coal','Light'][i%3],.53)
    # Separate flying tongues start inside the stream and peel away as hot air rises.
    for i in range(47):
        a=i*2.4
        born=start+4+(i*19)%72
        fraction=rng.uniform(.09,.83)
        def detach(u,t):
            v=min(1,fraction+.33*u)
            offset=(.025+.15*v+.1*u)*Vector((cos(a),0,sin(a)))
            return source(round(born+u*13)).lerp(target,v)+offset+Vector((0,0,.27*u*u))
        tongue('Язык струи',i,born,born+14,detach,.33,'Tail' if i%2 else 'Torch',.32)
    variant=cfg['ultimates'][idx]
    rng.seed(433+idx)
    # The weapon collects light from the spiral. The stream and locomotion above are shared.
    for i in range(variant['rays']):
        o=spark('Заряд','Rim' if i%2 else 'Gem')
        visible(o,charge,burst+5)
        for f in range(charge,burst+6,2):
            u=(f-charge)/(burst-charge)
            a=tau*i/variant['rays']+u*(2+idx)
            rad=.12+.21*sin(pi*u)
            pos=tips[f-1]@Vector((rad*cos(a),rad*sin(a),1.49+.46*u))
            r=max(.001,sin(pi*u))* (.02+.003*idx)
            point(o,f,pos,(r,r,r*2.6),(u*4,a,0))
    if idx in (1,2,3):
        for j in range(1 if idx==1 else 2):
            o=ring('Печать',['Gem','Rim','Glint','Gem'])
            visible(o,charge,burst+5)
            for f in range(charge,burst+6):
                u=(f-charge)/(burst-charge)
                rot=tips[f-1].to_3x3()@Euler((pi*.5 if idx==3 else .4*(-1)**j,0,pi*u)).to_matrix()
                r=(.32+.14*j)*max(0,sin(pi*u))**.45
                point(o,f,source(f),(r,r,1.2*r),rot.to_euler())
    paint(morph('Пекло • выпуск',burst,burst+9,lambda f:jet(f,0,True),lambda j,i:'Torch'),8,n)
    # Each silhouette has its own form and lifetime. Keep gameplay radii in the rules.
    scale=variant['size']
    life=round(variant['life_s']*fps)
    def arc(name,color,fn,width,n=42):
        def track(f):
            u=min(1,(f-burst)/life)
            k=sin(pi*u**.67)**.6
            rings=[]
            for j in range(n+1):
                a=j/n
                pos=Vector(fn(a,u))
                d=(Vector(fn(a+.001,u))-pos).normalized()
                y=d.cross(Vector((1,0,0))).normalized()
                if y.length<.05:y=d.cross(Vector((0,1,0))).normalized()
                x=d.cross(y)
                phase=a*25-u*19
                ripple=.05 if name in ('Шея','Клюв','Голова','Солнце') else .31
                w=width*(.001+sin(a*pi)**.66)*k*(1+ripple*(sin(phase)+.41*sin(2.4*phase)))
                pos.z+=ripple*.19*sin(phase*.6)*sin(pi*a)
                rings.append([target+scale*(pos+w*(cos(i*tau/6)*x+sin(i*tau/6)*y)) for i in range(6)])
            return rings
        o=morph(name,burst,burst+life,track,lambda j,i:color[i%len(color)])
        if name in ('Вихрь','Лезвие','Маховое перо','Шлейф','Солнце'):
            thermal='Tail' if name=='Маховое перо' and i%2 else 'Torch'
            if 'Gem' not in color or name=='Маховое перо':
                o.data.materials.clear()
                o.data.materials.append(palette[thermal])
                for p in o.data.polygons:p.material_index=0
                paint(o,6,n)
            if name in ('Вихрь','Лезвие','Маховое перо'):
                count={'Лезвие':8,'Вихрь':10,'Маховое перо':3}[name]
                for h in range(count):
                    b=(h+.6)/count
                    hue=['Coal','Torch','Tail'][h%3]
                    def trail(u,t):
                        phase=min(.996,b+.095*sin(t+h))
                        return target+scale*Vector(fn(phase,u))
                    tongue('Искры • '+name,h,burst,burst+life,trail,scale*(.37 if name=='Маховое перо' else .62),hue,.41)
    heat=['Fire','Cinder','Fire','Cinder','Heart','Cinder']
    for j in range(variant['rings']+1):
        tint=['Fire','Cinder','Heart','Cinder'] if j<2 else ['Gem','Rim','Glint','Rim']
        o=ring('Волна • '+str(j),tint,.52)
        origin=Vector((target.x,target.y,.054))
        visible(o,burst,burst+life)
        for t in range(0,life+2,2):
            u=min(1,max(0,(t-j*3)/(life-j*3)))
            rad=variant['wave_scale']*(rule['wave_m'] if not j else rule['radius_m']/sqrt(j))*(1-(1-u)**3)
            point(o,burst+t,origin-Vector((0,0,.068*u**6)),(rad,rad,4*(1-u)),(0,0,u*1.6))
    # A front of secondary flames travels away from the ignition point. 
    for i in range(variant['rays']+9):
        a=i*2.39996
        dist=.22+.72*((i*7)%17)/17
        delay=int(7*dist)
        def plume(u,t):
            b=a+u*(7 if idx==1 else 1.04)+.19*sin(t*4+a)
            r=dist*(.16+1.1*(1-(1-u)**3))
            return target+scale*Vector((r*cos(b),r*sin(b),-.82+.16*u+.066*sin(t*3+a)))
        tongue('Пекло • языки',i,burst+delay,burst+int(life*(.68+.26*rng.random())),plume,
               (2.31-1.11*dist)*scale,'Light' if i%5==1 else 'Torch' if i%2 else 'Coal',.45)
    for i in range(12+4*idx):
        a=i*2.39996
        def rim(u,t):
            r=variant['wave_scale']*rule['radius_m']*(1-(1-u)**3)
            return Vector((target.x+r*cos(a),target.y+r*sin(a),.045))
        tongue('Гребень волны',i,burst,burst+life,rim,(.23+.32*rng.random())*scale,'Torch' if i%2 else 'Tail',.45)
    if idx==0:
        for i in range(9):
            a=tau*i/9
            def sparkline(u,t):
                return target+scale*Vector((u*cos(a),u*sin(a),1.3*u-1.9*u*u))
            tongue('Вспышка',i,burst,burst+life-3,sparkline,.8*scale,'Coal',1.45)
    elif idx==1:
        for i in range(3):
            def helix(a,u):
                b=3*pi*a-10*u+i*tau/3
                r=(.28+1.23*a)*(.42+.58*sin(pi*u))
                return (r*cos(b),r*sin(b),-1.42+a*(3.25+u*1.35))
            arc('Вихрь',heat if i else ['Gem','Cinder','Rim','Heart'],helix,.32 if i else .14,54)
    elif idx==2:
        for side in (-1,1):
            for j in range(3):
                def cleave(a,u):
                    t=(a-.5)*pi*1.20+side*(u-.42)*2.1
                    h=2.15+.22*j
                    return (side*(.21+.85*cos(t)),side*(h*sin(t)*.95-.68*cos(t)),1.44*cos(t)+1.62*sin(t)+.14)
                arc('Лезвие',heat if j<2 else ['Gem','Rim','Glint'],cleave,[.31,.16,.064][j])
    else:
        # A solar disk opens into two banks of rising primary feathers.
        for j in range(2):
            def sun(a,u):
                b=tau*a
                r=(1.1+.22*j)*sin(pi*u**.67)**.5
                return (-.38,r*cos(b),.65+r*sin(b))
            arc('Солнце',heat if not j else ['Gem','Rim','Heart'],sun,.13 if not j else .045)
        for side in (-1,1):
            for i in range(9):
                def wing(a,u):
                    lift=.25+.68*sin(pi*min(1,u*1.72))+.19*sin(10*u-1.4*a)
                    reach=sin(pi*u**.74)**.48
                    root=.18+.36*(1-i/9)
                    return (.11+sin(pi*a)*.28,side*(root+(3.27-.206*i)*a)*reach,
                            .38+.38*sin(a*pi)+(1.28-.343*i)*a*a+(.58+.33*a)*lift-.39*u+.31*a*sin(9*u-1.44*a))
                arc('Маховое перо',(['Fire','Fire','Fire','Cinder','Cinder','Fire'] if i%2 else ['Cinder','Heart','Cinder','Rim','Gem','Cinder']),wing,.116,19)
            for i in range(3):
                arc('Шлейф',heat,lambda a,u:(.12,side*(i*.27+.15+sin(pi*a)*.45)*(1-u),.89-1.8*a+u*.44),.13,18)
        arc('Шея',heat,lambda a,u:(.4+.12*a,-.09+.25*sin(5*a),.23+a*1.63+.26*sin(tau*u)),.28,24)
        arc('Голова',['Cinder','Heart','Heart'],lambda a,u:(.55,-.03-.52*a,1.65+.26*sin(tau*u)+.08*sin(pi*a)),.26,16)
        for j in range(3):
            arc('Гребень',['Cinder','Fire','Gem'],lambda a,u:(.54,-.27+.68*a,1.63+.26*sin(tau*u)+(.26+.21*j)*a),.08,13)
        arc('Клюв',['Cinder','Heart','Rim'],lambda a,u:(.55+.05*a,-.21-.68*a,1.76+.26*sin(tau*u)-.24*a),.135,12)
        # A tiny dark eye rimmed in warm light, following the same vertical beat as the head.
        for j,key in enumerate(('Fire','Heart')):
            o=spark('Око феникса',key)
            visible(o,burst,burst+life)
            for t in range(0,life+1,2):
                u=t/life
                k=sin(pi*u**.67)**.6
                point(o,burst+t,target+scale*Vector((.55+.266*k+.018*j,-.39,1.73+.26*sin(tau*u))),(.045*k,.093*k*(1-j*.55),.059*k*(1-j*.55)),(.18,0,0))
    for i in range(variant['embers']):
        a=rng.random()*tau
        vel=Vector((cos(a),sin(a),rng.uniform(.24,1.36)))*rng.uniform(1,3.55)
        o=spark('Искра взрыва','Rim' if i%4==0 else 'Heart')
        span=round(life*rng.uniform(.51,1.03))
        visible(o,burst,burst+span)
        for t in range(0,span+3,3):
            u=t/span
            pos=target+scale*(vel*u-Vector((0,0,1.4*u*u)))
            r=.024*scale*max(.001,1-u*u)
            point(o,burst+t,pos,(r,r,r*3.6),vel.to_track_quat('Z','Y').to_euler())
