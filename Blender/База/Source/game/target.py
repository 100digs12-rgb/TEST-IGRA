"""Shared ray selection. A target always identifies the exact operable subpart."""
from math import dist, hypot, radians, degrees, sin, cos, inf
from collections import namedtuple
from game.data import L, R, ZONES, H, world, local, seat, grid, eye, front, T
from game.space import Box,zone_box,wall_range,in_range
from game.actions import served,lever_position
from game.economy import item_name

Target=namedtuple('Target','cmd arg where pos extent label part range')
def near(p,zone,d):
    x,y,z,_=ZONES[zone]
    return hypot(p.x-x,p.y-y)<d and abs(p.z-z)<2.2

def points(g):
    p=g.p
    if near(p,'Sofa',5.9) or near(p,'Table',5.5):
        for i in range(5):
            if i in g.occupied:continue
            zone,x=seat(i)
            yield 'seat',i,zone,(x,-.014,.713),(.783,1.016,.944),'Сесть',zone+'.Seat'+str(i),()
    if near(p,'Closet',4.4):
        yield 'closet',None,'Closet',(0,-.29,1.464),(1.803,.867,2.638),'Занято' if g.busy else 'Открыть','Closet.Carcass',()
    if near(p,'Lift',5.3):
        yield 'lift',None,'Lift',(1.493,.35,1.268),(.383,.465,.708),'Отправление отключено','Lift.Entrance.Button',()
    if near(p,'Arcade',4.6):
        label='Активировать' if g.tray else 'Поместить душу' if g.held and g.held['kind']=='soul' else 'Нужна душа  ·  F1'
        yield 'arcade',None,'Arcade',(0,-.32,1.173),(1.279,.953,2.214),label,'Arcade.Needle' if g.tray else 'Arcade.Drawer',()
    for zone in ('Soup','Vials'):
        if not near(p,zone,6.6):continue
        if zone=='Soup':
            for j,it in enumerate(g.ready):
                if not it:continue
                x,y,z=served(j)
                yield 'ready',j,zone,(x,y,z+.077),(.385,.41,.267),'Забрать','Ready.'+str(j),()
            for i,x in enumerate(L['soup_x']):
                if not g.soup[i]:continue
                msg='Готовится' if g.service else 'Купить  +'+str(R['soup']['heal'][i])+' HP    '+str(g.price['soup'][i])+' ◇'
                yield 'soup',i,zone,(x,L['bowl_rows_y'][-1],1.22),(.534,.561,.542),msg,'Stack.'+str(i)+'.'+str(g.soup[i]-1),()
                yield 'soup',i,zone,(x,-.538,.876),(.562,.163,.196),msg,'Soup.Tag'+str(i),()
        else:
            for j,q in enumerate(g.vials+[g.charms]):
                if q is None:continue
                kind='potion' if j<10 else 'relic'
                x=L['vials_x'][j] if j<10 else L['relic_x']
                msg='Купить  ·  '+R[kind]['names'][q]+'    '+str(g.price[kind][q])+' ◇'
                yield kind,j,zone,(x,-.089,1.264),(.357,.399,.492),msg,'Shop.'+str(j),()
                yield kind,j,zone,(x,-.543,.871),(.399,.168,.192),msg,zone+'.Tag'+str(j),()
    for zone in ('Stores','Relics'):
        if not near(p,zone,6):continue
        what='припасы' if zone=='Stores' else 'реликвию'
        can=g.shelf_accepts(zone)
        n,m,dx,dz,b,y=L['slots'][zone]
        for j,it in enumerate(g.shelves[zone]):
            x,y,z=grid(zone,j)
            msg='Забрать  ·  '+item_name(it) if it else 'Поставить' if can else 'Возьмите '+what
            yield 'shelf',(zone,j),zone,(x,y,z+.235),(dx-.009,.437,dz-.062),msg,zone+'.Item'+str(j),(('Forge',) if zone=='Relics' else ())
    if near(p,'Chest',4.9):
        yield 'chest',None,'Chest',(0,0,.526),(2.901,1.494,1.112),'Открыть','Chest.Lid',()
    if near(p,'Forge',5.8):
        yield 'forge',None,'Forge',(0,0,.667),(4.638,1.373,1.345),'Выбрать улучшение','Forge.Hammer',()
    for zone in ('Small','Large'):
        if not near(p,zone,4.3):continue
        d=g.machines[zone]
        if d['running']:continue
        x,z,l,plate,_=L['press'][zone]
        if d['item']:
            yield 'lever',zone,zone,(x,-.124,z+l*.48),(.305,.362,l+.251),'Потянуть рычаг',zone+'.Lever',('Bench',)
            yield 'withdraw',zone,zone,(0,-.061,plate+.211),(.523 if zone=='Small' else 1.49,.649,.426),'Забрать',zone+'.Item',('Bench',)
        else:
            msg='Положить'
            if zone=='Small' and not(g.held and g.held['kind']=='relic'):msg='Выберите кристалл или реликвию'
            if zone=='Large' and not(g.held and g.held['kind']=='blank'):msg='Возьмите заготовку'
            yield 'press',zone,zone,(0,-.045,plate+.103),(.897 if zone=='Small' else 1.869,.899,.815),msg,zone,('Bench',)
    for i,body in enumerate(g.drops):
        if body['wait']>0:continue
        what=body['item']['kind']
        r=body['radius']
        x,y,z=body['pos']
        if dist((p.x,p.y,p.z),(x,y,z))<4.2:
            yield 'drop',i,'',(x,y,z+.088),(1.17 if what=='blank' else max(.246,r*2),max(r*2,.24),.321),'Подобрать  ·  '+item_name(body['item']),'Drop.'+str(body['item']['id']),()
    if in_range(p.x,p.y,p.z):
        for j in [0,1]:
            key='Target'+str(j)
            for coords,span in [((0,0,1.11),(.661,.69,.829)),((0,0,1.739),(.427,.448,.502)),((0,0,1.336),(1.216,.201,.242)),((0,0,.499),(.25,.25,.489))]:
                yield 'hit',j,key,coords,span,'Удар',key,()

def aim(g):
    if g.menu or g.action or g.seated is not None or g.pulling:return None
    p=g.p
    o=eye(p);v=front(p.yaw,p.pitch)
    winner=None
    for cmd,arg,key,where,size,label,part,ignore in points(g):
        box=zone_box(key,where,size) if key else Box('',where[0],where[1],size[0],size[1],where[2]-size[2]/2,where[2]+size[2]/2)
        if cmd=='drop' and g.drops[arg]['item']['kind']=='blank':
            box=Box('',where[0],where[1],1.18,.245,where[2]-.11,where[2]+.11,degrees(g.drops[arg].get('yaw',0.)))
        limit=min(R['attack_range_m'] if cmd=='hit' else R['reach_m'],winner.range if winner else inf)
        k=box.ray(o,v,limit)
        if k is None:continue
        if wall_range(o,v,k,(key,*ignore))+1e-4<k:continue
        center=world(key,*where) if key else where
        winner=Target(cmd,arg,key,center,size,label,part,k)
    return winner
