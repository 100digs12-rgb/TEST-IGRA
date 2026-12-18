"""Shared kinematic limits for the viewport and the exported actions."""
from math import *
from mathutils import Vector,Matrix
from view.gpu_tools import mat
from game.data import L,R,EVENTS,T,cap,mix,smooth,phase,eye,local,ZONES,world,seat,wrap,grid,between
from game.actions import lever_position,chef_service,served,moving
from game.physics import coin_tracks
from game.target import near
from game.economy import item_name

I=Matrix.Identity(4)
TRAJECTORIES=coin_tracks(201)
ROOT={k:mat(at[:3],(0,0,radians(at[3]))) for k,at in ZONES.items()}

def pop(t,a,b,c,d):
    return phase(t,a,b)*(1-phase(t,c,d))
def closet_pose(t,seconds,at):
    # Positive seconds cover exactly the duration of the approved recording.
    k='Closet.Carcass'
    sec=seconds
    open1=pop(sec,.007,.319,.836,1.136)
    open2=pop(sec,2.095,2.297,2.586,2.939)
    doors=cap(open1+open2)
    tongue=pop(sec,.216,.512,.59,1.019)+.835*pop(sec,2.147,2.377,2.438,2.718)
    chew=pop(sec,1.059,1.272,2.036,2.256)
    bite=sin((sec-1.11)*19.38)
    kick=max(0.,sin((sec-1.138)*9.097))*chew
    pulse=.031*chew*bite
    animation={
        k:mat((.014*chew*bite,0,.178*kick),(0,.037*chew*cos(sec*11.),0),(1+pulse,1+pulse,1-pulse)),
        k+'.Tongue':mat((0,-.14,.696),(-.234*tongue,0,.04*tongue*sin(14*sec)),(1,.068+(.948*max(.7,min(1.724,abs(at[1])/1.905)))*tongue,1)),
        k+'.Funnel':mat((0,.112,1.319),(0,t*1.9+tau*phase(sec,.11,2.911),0))}
    for sign,side in [(-1,'L'),(1,'R')]:
        door=k+'.Door'+side
        # The ring response is the damped impulse of a short brass pendulum.
        swing=0
        for stamp,direction in [(.208,1),(.98,-1),(2.186,1),(2.695,-1)]:
            s=sec-stamp
            if s>=0:swing+=direction*exp(-s*6.66)*sin(s*16.93)
        swing*=1-phase(sec,2.786,T['closet'])
        animation[door]=mat((sign*.755,-.532,.346),(0,0,sign*1.969*doors))
        animation[door+'.Ring']=mat((sign*(.19-.755),-.193,.74),(-.033-.75*abs(swing),sign*.61*swing+.09*chew*bite,0))
    return animation

def gaze(prefix,at,t):
    lift=prefix=='Lift.Entrance'
    blink=exp(-((t%(4.39 if lift else 3.21)-(3.84 if lift else 2.729))/.083)**2)
    res={}
    for s,k in [(-1,'L'),(1,'R')]:
        origin=(s*1.54,-.522,3.47) if lift else (s*.395,-.642,2.56)
        offset=Vector(at)-Vector(origin)
        ray=offset.normalized()
        key=prefix+'.Eye'+k
        res[key]=mat(origin,scale=(1,1,max(.045,1-.963*blink)))
        res[key+'.Iris']=mat((ray.x*(.092 if lift else .127),(-.16 if lift else -.115)+.024*ray.x*ray.x,ray.z*.072))
        if lift:res[prefix+'.Gear'+k]=mat((s*1.54,-.381,3.466),(0,s*t*.197,0))
    return res

def fire_pose(t):
    out={}
    for i in range(11):
        u=7.21*t+i*3.1
        z=.947+.187*sin(u)+.126*sin(2.1*u+i)+.072*sin(t*25.121)
        out['Hearth.Fire'+str(i)]=mat(((i%6-2.5)*.298 if i<6 else (i-8)*.262,-.143 if i<6 else -.41,.35),(.095*sin(u),.163*sin(u*1.35),0),(1.58-z*.58,1.,z))
    for s in (-1,1):out['Hearth.Wick'+str(s)]=mat((s*1.592,-.35,2.629),(.03,.11*sin(t*8.15+s),0),(1,1,1+.113*sin(t*11.01+s)))
    return out

def chest_pose(lid):
    out={'Chest.Lid':mat((0,.648,.854),(-1.399*lid,0,0)),'Chest.Core':mat((0,0,.245),scale=.001+.999*lid)}
    for side in (-1,1):
        out['Chest.Lid.Clasp'+str(side)]=mat((side*.902,-1.37,.102),(-1.153*phase(lid,0,.258),0,0))
    return out

def arcade_pose(drawer,needle):
    return {'Arcade.Drawer':mat((.232,-.406-.354*drawer,1.101)),
            'Arcade.Needle':mat((-.25,-.467,1.135+.197*needle))}
def press_pose(key,t,age,placed=True):
    amount=pop(t,0,T[key],T[key]+.061,T[key]+T['return_press'])
    x,z,l,plate,_=L['press'][key]
    result={}
    part,angle=lever_position(key,t)
    ratio=1-phase(t,T[key]+.038,T[key]+T['return_press'])
    spin=cap(age/.554)
    retract=phase(t,T[key]-.147,T[key])
    descent=(.173*amount+.269*retract)*ratio
    result[key+'.Lever']=mat((x,-.159,z),(-angle*ratio,0,0))
    result[key+'.Piston']=mat((0,0,plate+.51-descent))
    for i in range(4):
        k=key+'.Board.Reel'+str(i)
        speed=2*pi*(2+i)*phase(spin,0.,.685+.093*i) if placed else 0
        result[k]=mat((-.061+i*.072,-.092,0),(speed,0,0))
    return result

def hammer_pose(t):
    pick=phase(t,1.956,2.384)*(1-phase(t,3.994,4.15))
    lift=1.
    for s in EVENTS['hit']:
        lift-=pop(t,s-.225,s,s+.026,s+.323)
    high=cap(lift)
    head=Vector((.852,.0,1.8175+.397*high))
    q=-pi/2+.969*high
    pivot=head-Vector((0,-.131*sin(q),.131*cos(q)))
    return mat((1.821,-.276,1.139),(0,1.468,0)).lerp(mat(pivot,(q,0,0)),pick)
def forge_pose(t):
    power=pop(t,.768,1.25,2.231,3.392)
    return {'Forge.Bath':mat((-.952,0,.852),scale=(1,1,.001+1.128*power)),
        'Forge.Hammer':hammer_pose(t)}

def tray_dials(g):
    d=g.action or {}
    name,t=d.get('name'),d.get('t',0)
    if name=='insert':return phase(t,0,.216),0
    if name=='revive':return 1-phase(t,.108,.403),pop(t,.168,.477,.686,.958)
    if name=='auto':return 0,pop(t,.088,.36,.549,.769)
    return (1 if g.tray else 0),0

def pivot_poses(g):
    d=g.action or {}
    name=d.get('name')
    sec=d.get('t',0)
    t=g.now
    at=local('Closet',*eye(g.p))
    if name=='closet':at=local('Closet',*d['frompos'][:3])
    poses=closet_pose(t,sec if name=='closet' else -1,at)
    poses.update(gaze('Closet.Carcass',local('Closet',*eye(g.p)),t))
    poses.update(gaze('Lift.Entrance',local('Lift',*eye(g.p)),t))
    poses.update(fire_pose(t))
    poses.update(chest_pose(g.lid))
    poses.update(arcade_pose(*tray_dials(g)))
    poses.update(forge_pose(sec if name=='forge' else 0))
    for key,m in g.machines.items():poses.update(press_pose(key,m['t'],m['age'],m['item'] is not None or m['paid']))
    if g.service:
        u=g.service['t']
        stir=sin(u*9.34)*pop(u,1.28,1.819,2.213,2.59)
        poses['Pot.Ladle']=mat((.238+.034*stir,.101,1.104),(.291*stir,.53-.121*stir,0))
    return poses

def signs(g):
    for k,i,v in [('Soup',k,g.price['soup'][k] if c else None) for k,c in enumerate(g.soup)]+[
            ('Vials',j,g.price['potion' if j<10 else 'relic'][q] if q is not None else None) for j,q in enumerate(g.vials+[g.charms])]:
        yield k+'.Tag'+str(i)+'.Price',str(v) if v is not None else '–',5 if v is not None and g.coins<v else 0
    for i,c in enumerate(g.chances):yield 'Forge.Odds.Odds'+str(i),str(c)+'%',0
    for key,m in g.machines.items():
        price=str(min(9999,m['amount'])).rjust(4,' ') if m['item'] or m['paid'] else '––––'
        for i,c in enumerate(price):
            if m['item'] and m['age']<.554*(.685+.093*i):c=str(int(m['age']*42+7*i)%10)
            yield key+'.Board.D'+str(i),c,0

def asset(item):
    return item['kind']+str(item['i'])

def carry_local(p,it):
    kind=it['kind']
    x=-.159 if kind=='potion' else 0
    z={'soul':1.172,'blank':1.061,'relic':.991,'soup':1.043,'potion':.989}[kind]
    return mat((x,-.309-.037*p.low,z-.36*p.low))

def hand_item(g,cam,first,it,d):
    act=d.get('name')
    t=d.get('t',0)
    k=it['kind']
    p=g.p
    if not first:
        root=mat((p.x,p.y,p.z),(0,0,p.yaw))
        return root@carry_local(p,it)
    bob=.0024*sin(p.time*2.83)+.013*sin(p.phase*2*pi)*p.move
    # In camera space +Y is up. Item origins remain on the contact plane.
    px,py,pz,size={'blank':(.0,-.265,-.652,.718),'relic':(.099,-.291,-.607,.593),
                  'potion':(.113,-.267,-.554,.581),'soup':(.0,-.216,-.517,.78),'soul':(.035,-.171,-.54,.719)}[k]
    q=-pi/2+.102
    zz=0.
    if act=='drink':
        v=pop(t,.028,.487,.771,1.)
        px,py,pz=between((px,py,pz),(0.,-.113,-.248),v)
        q-=v*.692
        fling=phase(t,.801,.998)
        px+=fling*.56;py+=fling*.38;pz+=fling*.38
        q-=3.17*fling
    if act=='pour':
        v=pop(t,.06,.629,.946,1.357)
        px,py,pz=between((px,py,pz),(.154,.173,-.36),v)
        zz=2.49*v
        if t>1.174:py-=phase(t,1.174,1.45)*.767
    return cam@mat((px,py+bob,pz),(0,0,zz))@mat(rot=(q,0,.031*sin(p.time*1.72)),scale=size)

def instances(g,cam,first):
    d=g.action or {}
    name=d.get('name')
    sec=d.get('t',0.)
    # Every active item is represented by (label, sample name, transform, pass).
    for i,n in enumerate(g.soup):
        for j in range(n):
            pos=(L['soup_x'][i],L['bowl_rows_y'][-1],1.022+j*L['radii'][i]*.724)
            yield 'Stack.%d.%d'%(i,j),'bowl'+str(i),ROOT['Soup']@mat(pos),0
    for j,it in enumerate(g.ready):
        if it:
            pos=ROOT['Soup']@mat(served(j))
            yield 'Ready.'+str(j),asset(it),pos,0
            if it['i']==2:
                wave=sin(g.now*2.7+j)
                yield 'Steam.'+str(j),'spirit0',pos@mat((.034*wave,.012,.414+.037*cos(g.now*2.5+j)),(0,.17*wave,.172*cos(g.now*2.6))),0
    if g.service:
        k=g.service
        t=k['t']
        i=k['i']
        body,bowl,attach,lean=chef_service(t,i,k['stock'],k['slot'])
        tilt=.063*attach*phase(t,.788,.904)*(1-phase(t,2.4,2.84))*sin(t*9.51)
        bowl_pos=ROOT['Chef']@mat(bowl,(tilt,0,0))
        yield 'Service','bowl'+str(i),bowl_pos,0
        if t>=1.914:
            level=.236+.565*phase(t,1.914,2.24)
            yield 'Filling','meal'+str(i),bowl_pos@mat((0,0,L['radii'][i]*level),scale=(.625+.469*level,.625+.469*level,1.)),0
    for j,i in enumerate(g.vials+[g.charms]):
        if i is not None:
            v=(L['vials_x'][j] if j<10 else L['relic_x'],-.066,1.065)
            yield 'Shop.'+str(j),('potion' if j<10 else 'relic')+str(i),ROOT['Vials']@mat(v),0
    for key,slots in g.shelves.items():
        for j,it in enumerate(slots):
            if it:yield key+'.Item'+str(j),asset(it),ROOT[key]@mat(grid(key,j)),0
    for obj in g.drops:
        it=obj['item']
        if it['kind']=='soul' and name=='auto':continue
        z=.143 if it['kind']=='soul' else R['physics']['blank_origin_m'] if it['kind']=='blank' else 0.
        yaw=.431*sin(g.now*2.36) if it['kind']=='soul' else obj.get('yaw',0.)
        yield 'Drop.'+str(it['id']),asset(it),mat(obj['pos'])@mat((0,0,z),(0,0,yaw)),0
    if g.tray or name=='insert':
        pos=ROOT['Arcade']@mat((.232,-.406-.354*tray_dials(g)[0],1.297),(0,0,.367*sin(3.41*g.now)))
        if name=='insert':pos=hand_item(g,cam,first,d['item'],d).lerp(pos,phase(sec,.099,d['duration']))
        yield 'Soul','soul0',pos,0
    if name in ('auto','revive'):
        start=.0 if name=='auto' else EVENTS['needle']
        if sec>start:
            u=(sec-start)/(d['duration']-start)
            fly=pop(u,0,.269,.667,.974)
            fold=phase(u,.272,.565)
            high=phase(u,.391,.747)
            origin=ROOT['Arcade']@mat((.112*(1-fold),-.52-.677*fly,1.275+.264*high+.168*sin(u*pi)))
            if name=='auto' or u<.565:
                yield 'Recall','soul0',origin@mat(rot=(.147*sin(g.now*6.4),0,u*6.),scale=max(.03,1.-phase(u,.414,.59))),0
            for j,s in enumerate((-1,1)):
                reach=fly*(.348-.17*fold)
                pivot=mat((s*(.049+reach),.082*fly,-.1*fly),(-.28+.245*high,-s*.52*fold,s*(-1.18)),max(.01,fly*.807))
                yield 'Reach.'+str(j),'hand'+str(j),origin@pivot,0
    if name=='place':
        pos=ROOT[d['key']]@mat(grid(d['key'],d['index']))
        start=hand_item(g,cam,first,d['item'],d)
        yield 'Placing',asset(d['item']),start.lerp(pos,phase(sec,0,d['duration'])),0
    for key,m in g.machines.items():
        x,z,l,top,_=L['press'][key]
        it=m['item']
        if it:
            height=.11859 if it['kind']=='gem' else R['physics']['blank_origin_m'] if it['kind']=='blank' else 0.
            delta=.12*(1-phase(m['age'],0,.35))
            # The volume gives way during the final downward stroke, then breaks.
            span={'blank':.143,'gem':.235,'relic':.478}[it['kind']]
            clearance=.449-.173*phase(m['t'],0,T[key])-.269*phase(m['t'],T[key]-.147,T[key])
            compression=cap(clearance/span,.03,1.)
            spin=m['age'] if it['kind']=='gem' else 0
            loc=mat((0,-.013,top+.056+height*compression+delta),(0,0,spin),scale=(1,1,compression))
            yield key+'.Item',asset(it),ROOT[key]@loc,0
        if m['paid']:
            for j,track in enumerate(TRAJECTORIES):
                n=int((m['t']-T[key]-.035*j)*R['step_hz'])
                if n<0:continue
                x,y,z,v=track[min(n,len(track)-1)]
                yield key+'.Coin'+str(j),'coin0',ROOT[key]@mat((x,y,z),(.64*v,.206*v,j/5),min(1.,(T[key]+T['return_press']-m['t'])*14)),0
    if name=='forge':
        it=d['item'] or (g.inv[d['slot']][-1] if g.inv[d['slot']] else None)
        if sec<EVENTS['break']:
            t=phase(sec,0,.669)
            pos=between((-.296,-1.144,1.38),(-.956,-.418,1.116),t)
            yield 'Cut','gem'+str(it['i']),ROOT['Forge']@mat(pos,(.79,0,3*sec)),0
        if it:
            pos=moving(sec,[(0,(-.08,-1.044,1.134)),(.68,(-.714,-.781,1.453)),(1.233,(-.953,0,1.215)),(1.552,(-.953,0,.856)),(1.878,(-.953,0,.856)),(2.137,(-.953,0,1.723)),(2.424,(.852,0,1.515))])
            yield 'OnAnvil',asset(it),ROOT['Forge']@mat(pos),0
    it=d['item'] if name in ('drink','pour') else None if g.concealed else g.held
    if it:
        pos=hand_item(g,cam,first,it,d)
        if name=='pour' and sec>.178:
            x,y,z=pos@Vector((0,0,.396))
            u=sec-.178
            yield 'Cork','cork0',mat((x+.41*u,y+.067*u,z+2.6*u-4.9*u*u),(u*9.3,.3,0)),0
        sample=asset(it)
        if name=='pour':
            sample='empty0'
            if sec<.935:
                level=phase(sec,.498,.934)
                yield 'Liquid','juice'+str(it['i']),pos@mat(scale=(1.-level*.526,1.-level*.526,1.-.987*level)),2 if first else 0
            if sec<=.178:yield 'Corked','cork0',pos@mat((0,0,.389+.212*phase(sec,.07,.178))),2 if first else 0
        if name=='drink':
            sample='bowl'+str(it['i'])
            if sec<.731:
                level=1.-phase(sec,.348,.731)
                yield 'Food','meal'+str(it['i']),pos@mat((0,0,(.232+.569*level)*L['radii'][it['i']]),scale=(.66+.34*level,.66+.34*level,1.)),2 if first else 0
        yield 'Carry',sample,pos,2 if first else 0
