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

def morph(name,start,end,shape,color):
    samples=list(range(start,end,2))
    if samples[-1]!=end-1:samples.append(end-1)
    o=sweep(name,shape(start),color)
    visible(o,start,end)
    o.shape_key_add(name='Basis')
    for idx,f in enumerate(samples):
        k=o.shape_key_add(name=str(f),from_mix=False)
        k.data.foreach_set('co',[x for ring in shape(f) for v in ring for x in v])
        for j in range(max(0,idx-1),min(len(samples),idx+2)):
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
    rng=random.Random(310)
    def jet(f,lane,flash=False):
        root=source(f)
        t=(f-start)/fps
        v=target-root
        axis=v.normalized()
        x=axis.cross(Vector((0,0,1))).normalized()
        z=x.cross(axis)
        rings=[]
        for j in range(29):
            u=j/28
            ph=t*22-u*25
            radius=(.065+.12*u)*(.87+.16*sin(ph)+.12*sin(2.4*ph+.4*t))
            center=root+v*u+z*(.043*sin(ph*.41)+.029*cos(.8*ph))*sin(pi*u)
            if flash:radius*=max(.05,1.9-(f-burst)*.21)
            if lane:
                a=lane*tau/5+u*5-6*t
                center+=(x*cos(a)+z*sin(a))*radius*(.86+.25*sin(ph+lane))
                radius*=.11+.56*(.5+.5*sin(ph*.78+lane))**1.26
            rings.append([center+radius*(x*cos(i*tau/8)+z*sin(i*tau/8))*(1+.14*sin(i*3+ph)) for i in range(8)])
        return rings
    for lane,key in enumerate(['Heart','Cinder','Fire','Cinder','Fire','Cinder']):
        morph('Струя • '+str(lane),start,end,lambda f:jet(f,lane),lambda j,i:('Cinder' if lane==0 and i in (0,3,7) else key))
    for i in range(24):
        o=spark('Огонёк струи',['Cinder','Heart','Fire'][i%3])
        visible(o,start,end)
        for f in range(start,end+2,2):
            u=((f-start+i*17)%(19+i%6))/(19+i%6)
            a=i*2.4+u*2
            pos=source(f).lerp(target,u)+(.12+u*.36)*Vector((cos(a),0,sin(a)))
            r=.026*sin(pi*u)
            point(o,f,pos,(r,r,r*(2+i%4)),(pi/2,0,0))
    def flame(name,h,key,second):
        rings=[]
        for j,(r,z) in enumerate(((.30,0),(.46,.19),(.30,.5),(.12,.77),(.003,1))):
            rings.append([((.09*sin(8*z)+r*cos(i*tau/7)),r*sin(i*tau/7),z*h) for i in range(7)])
        return sweep(name,rings,lambda j,i:second if i in (0,1,4) and j<3 else key)
    for i in range(10):
        o=flame('Поджог',1.45,'Fire','Cinder')
        a=i*tau/10
        visible(o,start,end+29)
        for f in range(start,end+31,3):
            s=.24*(1+.42*sin(f*.42+i*2.4))*min(1,max(0,(end+29-f)/27))
            point(o,f,target+Vector((.12*cos(a),.12*sin(a),-.09)),s,(.7*cos(a),.8*sin(a),a))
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
    morph('Пекло • выпуск',burst,burst+9,lambda f:jet(f,0,True),lambda j,i:'Heart' if i%3 else 'Cinder')
    # Each silhouette has its own form and lifetime. Keep gameplay radii in the rules.
    scale=variant['size']
    life=round(variant['life_s']*fps)
    def burn(name,span,callback,key='Cinder',second='Heart',delay=0):
        o=flame(name,1,key,second)
        visible(o,burst+delay,burst+delay+span)
        for t in range(0,span+2,2):
            u=min(1.,t/span)
            k=sin(pi*u**.70)**.65
            pos,dim,rot=callback(u,k)
            point(o,burst+delay+t,target+Vector(pos)*scale,Vector(dim)*scale,rot)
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
                w=width*(.001+sin(a*pi)**.66)*k
                rings.append([target+scale*(pos+w*(cos(i*tau/6)*x+sin(i*tau/6)*y)) for i in range(6)])
            return rings
        morph(name,burst,burst+life,track,lambda j,i:color[i%len(color)])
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
    # Flame columns form a dense core. Each trails off independently.
    for i in range(variant['rays']):
        a=i*2.4
        def plume(u,k):
            b=a+u*(8 if idx==1 else 1.4)
            r=(.38+.35*(i%3))*k
            h=(1.4+.68*sin(i*3+u*5))*k
            return ((r*cos(b),r*sin(b),-1.11+.42*u),(.66*k,.66*k,h),(.68*sin(b),.58*cos(b),b))
        burn('Очаг',int(life*(.68+.21*rng.random())),plume,'Fire' if i%3 else 'Cinder','Cinder' if i%3 else 'Heart')
    if idx==0:
        for i in range(8):
            a=tau*i/8
            burn('Вспышка',life,lambda u,k:((u*cos(a),u*sin(a),-.4),(.45*k,.45*k,1.6*k),(-1.07*sin(a),1.07*cos(a),a)),'Fire','Cinder')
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
                    lift=(.33+.67*sin(pi*min(1,u*1.75)))
                    reach=sin(pi*u**.74)**.48
                    root=.18+.36*(1-i/9)
                    return (.11+sin(pi*a)*.28,side*(root+(3.27-.206*i)*a)*reach,
                            .38+.38*sin(a*pi)+(1.43-.367*i)*a*a+(.66+.26*a)*lift-.42*u)
                arc('Маховое перо',(['Fire','Fire','Fire','Cinder','Cinder','Fire'] if i%2 else ['Cinder','Heart','Cinder','Rim','Gem','Cinder']),wing,.116,19)
            for i in range(3):
                arc('Шлейф',heat,lambda a,u:(.12,side*(i*.27+.15+sin(pi*a)*.45)*(1-u),.89-1.8*a+u*.44),.13,18)
        arc('Шея',heat,lambda a,u:(.4+.12*a,-.09+.25*sin(5*a),.23+a*1.63+.26*sin(tau*u)),.28,24)
        arc('Голова',['Cinder','Heart','Heart'],lambda a,u:(.55,-.03-.52*a,1.65+.26*sin(tau*u)+.08*sin(pi*a)),.26,16)
        for j in range(3):
            arc('Гребень',['Cinder','Fire','Gem'],lambda a,u:(.54,-.27+.68*a,1.63+.26*sin(tau*u)+(.26+.21*j)*a),.08,13)
        arc('Клюв',['Cinder','Heart','Rim'],lambda a,u:(.55+.05*a,-.21-.68*a,1.76+.26*sin(tau*u)-.24*a),.135,12)
    for i in range(variant['embers']):
        a=rng.random()*tau
        vel=Vector((cos(a),sin(a),rng.uniform(.24,1.36)))*rng.uniform(1,3.55)
        o=spark('Искра взрыва','Rim' if i%4==0 else 'Heart')
        span=round(life*rng.uniform(.51,1.03))
        visible(o,burst,burst+span)
        for t in range(0,span+3,3):
            u=t/span
            pos=target+scale*(vel*u-Vector((0,0,1.4*u*u)))
            r=.04*scale*max(.001,1-u*u)
            point(o,burst+t,pos,(r,r,r*3.6),vel.to_track_quat('Z','Y').to_euler())
