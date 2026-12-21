"""Isolated fire studies. All motion is baked as ordinary Blender keys."""
from pathlib import Path
import math, random, sys, bpy
from math import sin, cos, pi, tau, sqrt
from mathutils import Vector as V, Matrix
sys.path.insert(0,str(Path(__file__).parent))
import primitives as P
from primitives import point, visible, morph, paint, spark, ring
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
def clamp(x): return min(1.,max(0.,x))
def ease(x):
    x=clamp(x)
    return x*x*(3-2*x)
def polar(a): return X*cos(a)+Y*sin(a)
def keyloop(obj):
    for data in [obj,obj.data.shape_keys]:
        if not data or not data.animation_data: continue
        for layer in data.animation_data.action.layers:
            for strip in layer.strips:
                for bag in strip.channelbags:
                    for curve in bag.fcurves:
                        curve.modifiers.new('CYCLES')
                        for key in curve.keyframe_points:key.interpolation='LINEAR'

def contour(name,begin,end,hue,n,fn,cycle=False,step=2,sides=7):
    obj=morph(name,begin,end,fn,lambda i,j:hue,cycle,step)
    return paint(obj,sides,n)

def fireball(base,up,x,y,height,width,time,seed,n,drift=0):
    # Advect broad lobes first, then shear their tips apart. Narrow necks
    # periodically pinch shut while the hot knot above continues upward.
    result=[]
    for j in range(n+1):
        v=j/n
        q=11*v-time+seed
        oscill=sin(q)+.42*sin(q*2+seed+v*3)
        pinch=max(0,cos(q+1.3))**4*ease((v-.26)*2)
        r=width*(.63+.59*sin(pi*v**.72))*(1.001-v)**.52
        r*=max(.014,(1+.22*oscill)*(1-.995*pinch))
        lean=.68*width*v**1.16
        c=base+up*height*(v+.018*sin(1.5*q)*v)
        c+=x*(lean*(1.21*sin(q*.5)+.46*sin(q+seed))+drift*v**1.7)
        c+=y*(lean*(.83*cos(q*.5)+.36*cos(q+seed)))
        row=[]
        for i in range(7):
            a=tau*i/7
            radius=r*(1+.18*cos(a*3+q)+.095*sin(q*2-a))
            row.append(c+radius*(x*cos(a)+y*sin(a)+up*.14*sin(a*2+q)))
        result.append(row)
    return result

def bowl(weapon,tips,spec,on,off,charge,burst,fps):
    next(c for c in weapon.children if c.name.startswith('01')).hide_render=True
    next(c for c in weapon.children if c.name.startswith('01')).hide_viewport=True
    root=bpy.data.objects.new('Пламя • тяга',None)
    P.group.objects.link(root)
    root.parent=bpy.data.objects['StaffFire']
    root.location=Z*spec['row']
    root.rotation_mode='QUATERNION'
    flow=Z.copy()
    for f,m in enumerate(tips,1):
        q=m.to_quaternion()
        vel=(m@root.location-tips[max(0,f-4)]@root.location)*fps/3
        run=ease((f-110)/75)*ease((312-f)/38)
        jet=ease((f-on+11)/11)*ease((off+8-f)/8)
        cast=ease((f-charge)/23)*ease((burst+13-f)/11)
        push=max(jet,ease((f-burst+12)/12)*ease((burst+8-f)/8))
        buoyancy=(Z+Y*(.37*run)-vel*.083).normalized()
        wanted=(q@Z).lerp(buoyancy,.68*(1-push)).normalized()
        flow=flow.lerp(wanted,.26+.61*push).normalized()
        root.rotation_quaternion=Z.rotation_difference(q.inverted()@flow)
        root.scale=(1+.28*cast,1+.28*cast,1+.26*cast-.36*jet-.14*run)
        for k in ('rotation_quaternion','scale'): root.keyframe_insert(k,frame=f)
    period=spec['period']
    for i in range(spec['flanks']+5):
        a=i*2.39996
        inner=i<2
        outer=i>=spec['flanks']+2
        hue='Light' if inner else 'Coal' if outer else ['Torch','Sun','Tail'][i%3]
        def form(f):
            t=tau*(f-1)/period
            # Integer harmonics keep the loop continuous, including the half-frequency bend.
            age=t*(6+2*(i%3))
            beat=.5+.5*sin(t*(4+i%4)+a+.58*sin(3*t+a))
            p=a+.26*sin(t*3+a)
            radius=spec['radius']*(.19 if inner else .93 if outer else .67)
            h=spec['height']*(.72+.24*beat if inner else .23+.22*beat if outer else .31+.51*beat)
            h*=1+.09*sin(t*9+a)
            w=spec['radius']*(.73 if inner else .24 if outer else .39+.12*beat)
            return fireball(polar(p)*radius,Z,polar(p),polar(p+pi/2),h,w,age,a,19,
                            (.023 if outer else -.012)+.047*sin(4*t+a))
        obj=contour('Чаша • '+str(i),1,period+2,hue,19,form,True)
        obj.parent=root
        keyloop(obj)
    for i in range(38):
        a=i*2.4
        obj=spark('Окалина',['Heart','Cinder','Fire'][i%3])
        obj.parent=root
        for f in range(1,period+2,2):
            t=(f-1)/period
            u=(t*(3+i%4)+i*.618)%1
            r=(.012 if i%6==0 else .0045)*sin(pi*u)**1.4
            p=polar(a+.48*sin(u*5+a))*(.047+.079*u)+Z*(.086+(.21+.21*sin(a)**2)*u)
            point(obj,f,p,(r,r,r*(1.72+i%3)),(.56*sin(u*6+a),.42*cos(a+5*u),a))
        keyloop(obj)

def create(scene,weapon,tips,cfg,idx,spells,frame):
    P.group=bpy.data.collections.new('Чары • демонстрация')
    scene.collection.children.link(P.group)
    mats=[slot.material for o in weapon.all_objects for slot in o.material_slots]
    P.palette={k:next(m for m in mats if m.name.split('.')[-1].startswith(k) and 'Deep' not in m.name)
               for k in ('Fire','Cinder','Heart','Gem','Rim','Glint')}
    fps=cfg['fps']
    spec=cfg['fire']
    P.heatmaps(spec)
    rng=random.Random(spec['seed'])
    on=frame(cfg['cast_s']+cfg['raise_s'])
    off=frame(cfg['cast_s']+cfg['raise_s']+cfg['hold_s'])
    charge=frame(cfg['ultimate_s'])
    burst=frame(cfg['ultimate_s']+spells['ultimate_s'])
    bowl(weapon,tips,spec['cup'],on,off,charge,burst,fps)
    def source(f):return tips[f-1]@(Z*1.76)
    target=V(cfg['target_m'])
    def path(f):
        origin=source(f)
        d=tips[f-1].to_quaternion()@Z
        return origin,origin+d*((target.y-origin.y)/d.y)
    n=spec['jet_segments']
    # A continuous core carries energy even when the larger wakes diverge.
    def stream(f):
        start,finish=path(f)
        t=(f-on)/fps
        axis=(finish-start).normalized()
        across=axis.cross(Z).normalized()
        up=across.cross(axis)
        rows=[]
        for j in range(n+1):
            v=j/n
            phase=25*v-58*t
            r=(.046+.082*v)*(.89+.195*sin(phase)+.12*sin(2.24*phase)+.05*cos(3*phase))
            c=start.lerp(finish,v)+(.011+.026*v)*sin(pi*v)*(up*sin(phase*.56)+across*cos(phase*.77))
            rows.append([c+r*(up*sin(i*pi/4)+across*cos(i*pi/4))*(1+.18*sin(3*i+phase)) for i in range(8)])
        return rows
    contour('Струя • 0',on,off,'Light',n,stream,step=1,sides=8)
    # Irregular short flame sheets advect along the core. One moving packet
    # lives for a fraction of the cast and sheds a rising, cooling tip.
    for i in range(spec['jet_packets']):
        a=i*2.39996
        travel=round(spec['flight_s']*fps)+i%7
        def packet(f):
            start,finish=path(f)
            u=(((f-on)+i*7.318)/travel)%1
            axis=(finish-start).normalized()
            across=axis.cross(Z).normalized()
            up=across.cross(axis)
            b=a+.53*sin(u*6+a)
            side=up*sin(b)+across*cos(b)
            cross=axis.cross(side)
            pulse=sin(pi*u)**.74*min(1,(f-on+.1)/4)
            base=start.lerp(finish,u**1.15)+side*(.038+u*.16)*pulse
            h=(.38+.51*sin(a)**2)*pulse
            w=(.033+.110*u)*pulse
            rings=fireball(base,axis,side,cross,h,w,u*15,a,11,(.06+.19*u)*pulse)
            return [[p+up*(.21*u*u*(j/11)**2*pulse) for p in row] for j,row in enumerate(rings)]
        contour('Факел • '+str(i),on,off,['Tail','Torch','Sun','Coal','Torch'][i%5],11,packet,step=1)
    for i in range(spec['jet_embers']):
        o=spark('Искра потока',['Cinder','Heart','Fire'][i%3])
        visible(o,on,off)
        a=i*2.4
        dur=15+i%11
        for f in range(on,off+1):
            u=((f-on+i*9.39)/dur)%1
            root,finish=path(max(on,f-round(u*dur)))
            p=root.lerp(finish,u)+(.04+u*.52)*(X*cos(a)+Z*sin(a))+Z*.27*u*u
            r=.0082*sin(pi*u)*ease((f-on)/5)
            point(o,f,p,(r,r,r*(4+i%6)),(pi/2-.23*u,0,0))
    def flame(name,begin,end,base,height,a,hue,lean):
        def form(f):
            t=(f-begin)/fps
            u=(f-begin)/(end-begin)
            env=ease((f-begin+.35)/5)*ease((end-f)/12)
            h=height*env*(.8+.21*sin(t*24+a)+.16*sin(t*13-a))
            return fireball(base(f,u),Z,polar(a),polar(a+pi/2),h,height*.175*env,t*28,a,12,lean*h)
        contour(name,begin,end,hue,12,form)
    for i in range(12):
        a=i*2.4
        def touch(f,u):return path(min(f,off-1))[1]+polar(a)*.11-Z*.14
        flame('Контакт',on+i%3,off+12+i%8,touch,.48+.21*cos(a),a,['Torch','Tail','Light'][i%3],.38)
    ultimate(idx,cfg['ultimates'][idx],rng,source,target,charge,burst,fps,tips,flame)


def ultimate(idx,variant,rng,source,target,charge,burst,fps,tips,flame):
    size=variant['size']
    life=round(variant['life_s']*fps)
    hit=burst+6
    end=hit+life
    assert end<len(tips)
    for i in range(variant['rays']):
        obj=spark('Сбор жара','Rim' if i%2 else 'Gem')
        visible(obj,charge,burst+1)
        for f in range(charge,burst+1):
            u=(f-charge)/(burst-charge)
            a=i*tau/variant['rays']+u*(3+idx)
            d=.075+(.22+.03*idx)*sin(pi*u)
            p=tips[f-1]@(d*polar(a)+Z*(1.46+.40*u))
            w=.018*sin(pi*u)
            point(obj,f,p,(w,w,w*3.1),(tips[f-1].to_quaternion()@(Z+polar(a+pi/2)).to_track_quat('Z','Y')).to_euler())
    for i in range(1+idx):
        obj=ring('Ореол',['Rim','Gem','Glint','Gem'])
        visible(obj,charge,burst+1)
        for f in range(charge,burst+1):
            u=(f-charge)/(burst-charge)
            radius=(.16+.085*i)*sin(pi*u)**.52
            axis=tips[f-1].to_quaternion()@(Z+.53*polar(tau*u+i*2.4))
            point(obj,f,source(f),(radius,radius,radius*1.6),axis.to_track_quat('Z','Y').to_euler())
    # A finite pulse travels to the epicentre, then leaves a gap behind it.
    start=source(burst)
    direction=(target-start).normalized()
    x=direction.cross(Z).normalized()
    z=x.cross(direction)
    for i in range(6+idx):
        def pulse(f):
            v=(f-burst)/12
            front=clamp(v*2)
            tail=clamp(v*2-1)
            rows=[]
            for j in range(17):
                a=j/16
                t=front-a*(front-tail)
                angle=i*2.4+5*t+v*3
                side=x*cos(angle)+z*sin(angle)
                w=(.012+.124*sin(pi*a)**.65)*(.34 if i else 1)*(.49+.51*sin(v*pi))
                center=start.lerp(target,t)+side*(.18+.055*idx)*sin(pi*t)*(1 if i else 0)
                rows.append([center+w*(x*cos(k*tau/7)+z*sin(k*tau/7)) for k in range(7)])
            return rows
        contour('Пекло • выпуск' if not i else 'След выпуска',burst,burst+12,'Light' if not i else 'Tail',16,pulse,step=1)

    # Blade sections have a convex hot edge, broad coloured face and tapering back.
    facing=Matrix.Rotation(.66 if idx>=2 else 0,3,'Z')
    def blade(name,begin,stop,hue,width,curve,axis=X,n=27,depth=.34,rough=.12):
        def shape(f):
            u=(f-begin)/(stop-begin)
            env=ease(u/.16)*ease((1-u)/.28)
            rows=[]
            for j in range(n+1):
                a=j/n
                pos=V(curve(a,u))
                d=(V(curve(a+.0004,u))-pos).normalized()
                b=d.cross(axis)
                if b.length<.0001:b=d.cross(Y)
                b.normalize()
                front=b.cross(d)
                jitter=sin(21*a-19*u)+.46*cos(44*a-41*u)
                w=width*env*(.002+sin(pi*a)**.74)*(1+rough*jitter)
                c=target+size*(facing@(pos+b*rough*.12*jitter*sin(pi*a)))
                rows.append([c+size*w*(facing@(front*r*depth+b*v)) for r,v in
                             [(0,-1),(.74,-.45),(1,.09),(.5,.53),(0,1),(-.86,.22),(-.58,-.59)]])
            return rows
        return contour(name,begin,stop,hue,n,shape,step=2 if n>18 else 3)
    # Ground contact. A travelling crown breaks up into embers instead of a static disk.
    radius=[1.29,1.66,2.24,2.96][idx]
    floor=V((target.x,target.y,.05))
    for j in range(2):
        obj=ring('Фронт волны',['Cinder','Heart','Fire','Cinder'] if j==0 else ['Gem','Rim','Glint','Rim'],.38)
        visible(obj,hit,end)
        for f in range(hit,end+1,2):
            u=clamp((f-hit)/life)
            r=radius*(1-(1-u)**5)*(1-.18*j)*ease((1-u)/.15)
            point(obj,f,floor,(r,r,3.8*(1-u)),(0,0,u*2))
    for i in range(16+4*idx):
        a=i*2.39996
        delay=rng.randrange(0,6)
        ratio=rng.uniform(.72,1.04)
        def crest(f,u):
            r=ratio*radius*(1-(1-u)**4)
            return floor+polar(a+u*(1.78 if idx==1 else .27))*r
        flame('Пламя волны',hit+delay,hit+int(life*rng.uniform(.46,.93)),crest,rng.uniform(.22,.6),a,'Tail' if i%2 else 'Torch',.74)
    for i in range(variant['embers']):
        a=i*2.4
        obj=spark('Искра взрыва',['Heart','Rim','Fire','Cinder'][i%4])
        first=hit+rng.randrange(0,life//3)
        stop=min(end,first+int(life*rng.uniform(.42,.94)))
        travel=rng.uniform(1,1.6)*radius
        vz=rng.uniform(.48,2.4)*radius
        visible(obj,first,stop)
        for f in range(first,stop+1,2):
            u=(f-first)/(stop-first)
            fall=1.4+vz*.63
            p=target+travel*polar(a)*u+Z*(u*vz-fall*u*u)
            v=travel*polar(a)+Z*(vz-2*fall*u)
            r=.022*size*ease((1-u)/.38)*ease(p.z/.25)
            point(obj,f,p,(r,r,r*(3.25+5*(1-u))),v.to_track_quat('Z','Y').to_euler())
    for i in range(13):
        a=i*2.4
        def core(f,u):return floor+polar(a)*(.065+.46*u)+Z*(1.12*(1-ease(u/.39)))
        flame('Сердце взрыва',hit,hit+round(life*(.82 if not idx else .45)),core,1.78 if not idx else 1.29,a,'Light' if i%3 else 'Torch',.53)
    if idx==0:
        # A compact star of lances bends out and falls back under gravity.
        for i in range(14):
            a=i*2.39996
            h=rng.uniform(.78,1.82)
            spread=rng.uniform(.94,2.2)
            def ray(t,u):
                r=spread*(.1+.9*(1-(1-u)**4))*(.48*u+t*(1-.48*u))
                return polar(a+.16*t)*r+Z*(-.16+h*t*(1-(1-u)**5)-1.13*ease(u/.53)*(1-t)-1.51*u*u*t)
            blade('Разрыв',hit,hit+round(life*rng.uniform(.65,1)),['Sun','Tail','Torch'][i%3],.134,ray,Z,17,.75)
    elif idx==1:
        for i in range(7):
            def funnel(t,u):
                v=t*ease(u/.32)
                b=10.4*v-13.2*u+i*tau/7
                d=(.17+1.04*v**1.3)*(.76+.23*sin(12*v-7*u+i)+.18*u)
                return polar(b)*d+Z*(-1.27+v*(3.56+.53*u))+Y*(.34*v*v*sin(7*u))
            blade('Огненная воронка',hit+i%3,end-i%4,['Torch','Sun','Tail'][i%3],.27,funnel,Z,47,.87,.23)
        for i in range(3):
            def coil(t,u):
                v=t*ease(u/.27)
                b=8.1*v-u*15+i*tau/3
                return polar(b)*(.42+1.28*v)+Z*(-1.12+v*3.85)
            blade('Спираль',hit+4,end,'Gem' if i==0 else 'Light',.042,coil,Z,45,.8)
    elif idx==2:
        for side in (-1,1):
            first=hit+(0 if side==-1 else 9)
            for i in range(4):
                def cleave(t,u):
                    a=-1+2*t*ease(u/.22)
                    angle=side*(.68+.46*(u-.42))
                    run=a*(2.43+i*.043)
                    bend=(1-a*a)*(.93-.24*i)-.48+.38*(u-.4)-.041*i
                    return (.19*side+.15*sin(t*pi),run*cos(angle)-bend*sin(angle),
                            .48+run*sin(angle)+bend*cos(angle))
                blade('Рассекающий серп',first+i,end-i,['Gem','Tail','Sun','Light'][i],
                      [.071,.204,.163,.069][i],cleave,X,39,.32,.07)
    else:
        def beat(u):
            return ease(u/.23)*(.93+.22*sin(tau*(u-.21)))-.43*ease((u-.72)/.28)
        # Halo grows behind the head. All feathers are animated from the
        # shoulder with the tips lagging behind the second stroke.
        for i in range(3):
            def halo(a,u):
                b=tau*a+u*(1 if i else -1)
                r=(.82+.14*i)*ease(u/.27)
                return (-.46,r*cos(b),.39+beat(u)+r*sin(b))
            blade('Венец',hit,end,['Sun','Light','Gem'][i],[.104,.028,.046][i],halo,X,52,.59,.035)
        for side in (-1,1):
            for i in range(13):
                k=i/12
                def feather(a,u):
                    t=clamp(u-.055*a)
                    open_=ease(t/.22)*(.28+.72*ease((1-u)/.28))
                    flap=sin(10*t-1.6*a-.74*k)*.48+.38
                    lift=(1.34-2.52*k)*a*a+.63*sin(a*pi)+flap*a
                    reach=(.17+a*(3.52-2.4*k**1.58))*open_
                    return (.11+.29*sin(pi*a)-k*.23,side*reach,
                            .57*beat(u)+.14+lift*open_+1.47*a*(1-open_))
                blade('Крыло',hit+i//3,end-i//3,['Torch','Tail','Sun'][i%3],
                      .177-.038*k,feather,X,21,.58,.094)
            for i in range(7):
                k=i/6
                def mantle(a,u):
                    v=ease(u/.23)*ease((1-u)/.27)
                    return (.36+.095*sin(a*pi),side*v*(.05+(2.19-1.37*k)*a),
                            .62*beat(u)+v*(.59*sin(pi*a)+a*(1.12-1.83*k+.33*sin(10*u-1.6*a))))
                blade('Пух',hit+2,end-2,'Light' if i%2 else 'Sun',.141,mantle,X,17,.61)
            for i in range(3):
                def trail(a,u):
                    return (.21-.4*a,side*(.04+(.48+.42*i)*a+.21*sin(a*7-u*9)*sin(a*pi)),
                            .56*beat(u)-(1.59-.32*i)*a+.26*sin(tau*a-9*u)*a)
                blade('Хвост',hit+1,end,'Sun' if i==0 else 'Torch',.108,trail)
        def body(a,u):
            return (.46,.114*sin(tau*a),-.53+beat(u)*.72+1.45*a)
        blade('Грудь',hit,end,'Sun',.326,body,X,29,.92,.035)
        blade('Шея',hit,end,'Sun',.205,lambda a,u:(.56+.04*a,.096*sin(tau*a)-.13*a,.32+beat(u)*.72+1.23*a),X,25,.86,.025)
        blade('Голова',hit,end,'Sun',.242,lambda a,u:(.59,-.41+.66*a,1.31+beat(u)*.72+.088*sin(pi*a)),X,21,.83,.02)
        blade('Клюв',hit,end,'Light',.089,lambda a,u:(.61,-.19-.53*a,1.33+beat(u)*.72-.16*a*a),X,15,.88,.014)
        for j in range(4):
            blade('Хохолок',hit,end,'Tail' if j%2 else 'Sun',.078,
                  lambda a,u:(.55,.02+(.81-.119*j)*a,1.33+beat(u)*.72+(.13+.174*j)*a+.12*sin(pi*a)),X,17)
        for j in range(2):
            o=spark('Око феникса',['Fire','Heart'][j])
            visible(o,hit,end)
            for f in range(hit,end+1,2):
                u=(f-hit)/life
                w=ease(u/.16)*ease((1-u)/.28)
                p=target+size*(facing@V((.59+.197*w+.033*j,-.221,1.42+.72*beat(u))))
                point(o,f,p,(.039*w,.086*w*(1-.53*j),.052*w*(1-.53*j)),(.39,0,0))
