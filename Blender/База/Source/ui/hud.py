"""HUD in world-facing units. Every caption uses the current input map."""
from math import *
from game.data import L,world,R,T,cap,phase
from game.space import in_range
from game.economy import item_name
from view.animation import asset
from ui.canvas import GOLD,RED,WHITE,IVORY,DUSK
from ui.staffs import overlay

def count(n):
    if n<=0:return '0'
    return f'{ceil(n-.0001):,}'.replace(',',' ')
def floating(g):return g.now

def life(a):
    p=a.g.p
    hp,maximum=(a.g.practice.owner.hp,a.g.practice.owner.maximum) if a.g.practice else (p.hp,p.maxhp)
    for j,(value,maximum,c,shade) in enumerate([(hp,maximum,'7cff98','0aa94e'),(p.energy,p.maximum,'ffe342','ee8809')]):
        x,y=44,41+36*j
        a.glow(x+54,y,211,74,'070514',.54)
        a.glow(x,y,56,56,shade,.58)
        if j==0:
            a.poly([(x-2,y-11),(x+6,y-11),(x+1,y+11),(x-7,y+11)],c)
            a.poly([(x-10,y-4),(x+12,y-4),(x+10,y+4),(x-12,y+4)],c)
        else:
            q=[(-1,-12),(10,-12),(2,-2),(10,-2),(-9,13),(-4,3),(-11,3)]
            a.poly([(x+u,y+v) for u,v in q[:3]+[q[6]]],c)
            a.poly([(x+u,y+v) for u,v in q[2:6]],c)
            a.poly([(x+u,y+v) for u,v in [q[2],q[5],q[6]]],c)
        msg=count(value)
        w=a.length(msg,35,'italic')
        a.text(msg,x+21,y,35,c,'left','italic',shadow=shade)
        a.text('/ '+count(maximum),x+w+26,y-3,19,c,'left','italic',shadow='241023')

def resource(a,changes):
    g=a.g
    values=[g.coins,*g.gems]
    sizes=[max(67,43+a.length(count(n),21,'bold')) for n in values]
    x=a.w-22-sum(sizes)
    y=39
    for j,v in enumerate(values):
        w=sizes[j]
        shade=R['gems'][j-1] if j else 'c88727'
        a.glow(x+w*.4,y,w*1.56,68,'0c041d',.62)
        if j==0:a.icon('coin0',x+15,y,33)
        else:a.gem(j-1,x+15,y,14.5)
        a.text(count(v),x+34,y,21,WHITE if j else GOLD,'left','bold',shadow=True)
        if j and g.near_small():
            a.box(x-2,y+21,34,21,'160b21',.74,4)
            a.text(a.c.key('gem'+str(j-1)),x+15,y+31,15,'ffeda9',width=33)
        same=[e for e in changes if e['index']==j-1]
        for k,it in enumerate(same[-3:]):
            dt=(a.t-it['time'])/1.26
            u=phase(dt,.07,1.)
            a.text('+'+str(it['value']) if it['value']>0 else str(it['value']).replace('-','−'),x+40,y+11+(1-u)*(49+17*k),
                18,'7bff91' if it['value']>0 else 'ff6045',face='bold',a=1-u)
        x+=w

def inventory(a):
    g=a.g
    y=a.h-94
    step=89.
    for j,items in enumerate(g.inv):
        x=a.w/2+(j-1)*step
        active=j==g.active
        a.box(x-41,y,82,69,'140b19',.714 if active else .518,4)
        if active:
            a.border(x-41,y,82,69,2,'ffd47c' if not g.flash else RED,.91,4.)
            a.box(x-29,y+65,58,4,'ffba45',.954,1)
        if items:
            it=items[-1]
            a.icon(asset(it),x,y+34,67 if it['kind']=='blank' else 57)
            a.text(a.c.key('slot'+str(j)),x-29,y+10,14,GOLD if active else WHITE,width=20)
            if it['kind']=='soup':a.text(str(len(items)),x+29,y+54,18,WHITE,face='bold')
        else:a.text(a.c.key('slot'+str(j)),x,y+33,26,WHITE,face='bold',a=.72 if active else .51,width=78)
    it=g.held
    if it and not g.concealed:
        msg=item_name(it)
        if it['kind']=='soup':msg+='   +'+str(R['soup']['heal'][it['i']])+' HP'
        if it['kind'] in ('soup','potion'):msg+='     ['+a.c.key('use')+'] '+('Выпить' if it['kind']=='soup' else 'Применить')
        msg+='     ['+a.c.key('drop')+'] Бросить'
        a.text(msg,a.w*.5,y-19,16,IVORY,width=455)

def charge(a):
    g=a.g
    player=g.practice.owner if g.practice else g
    left=player.streak/R['step_hz'] if g.practice else g.combo_left
    x,y=a.w-105,a.h-87
    a.glow(x,y,152,152,DUSK,.446)
    a.box(x-55,y-55,110,110,WHITE,player.charge,style=8)
    if g.practice:a.text(f'{int(player.charge*100)}%',x,y,17,IVORY)
    if left>0:
        a.text('×'+str(player.combo),x+36,y+43,29,WHITE,'left','slope',width=65,a=min(1.,left*3))
def aim_hint(a):
    g=a.g;p=g.p
    x,y=a.w*.5,a.h*.5
    target=a.v.target
    a.disc(x,y,3.8,'0c0820',.83)
    a.disc(x,y,2.1,WHITE,.98)
    if not g.practice and (target and target.cmd!='hit' or g.seated is not None):
        a.arc(x,y,9,1.3,'ffdc8d',.89)
        if g.seated is not None:
            if g.action:return
            key,txt=a.c.key('interact'),'Встать'
        else:
            key,txt=a.c.hint(target)
        y+=164 if g.seated is not None and not p.first else 43
        if key:txt='['+key+']  '+txt
        wide=min(492,a.length(txt,18)+26)
        a.box(x-wide*.5,y-16,wide,33,DUSK,.71,6)
        a.text(txt,x,y,18,'ffd694' if key else IVORY,width=474)
    if g.note and g.message:a.text(g.message,x,y+92,20,IVORY,a=cap(g.note*3),width=540)
    if in_range(p.x,p.y,p.z):
        for j,(value,left) in enumerate(g.practice.damage if g.practice else g.targets):
            if not value or not left:continue
            u=1-left/R['damage_s']
            pos=a.v.project(world('Target'+str(j),0,-.116,2.144+u*.318),a.w,a.h)
            if pos and 18<pos[0]<a.w-18:
                a.text(f'{value:g}',pos[0],cap(a.h-pos[1],19,a.h-32),35,'ff362c',face='bold',a=1-u*u)
    for it in a.history:
        if it['name']!='outcome':continue
        pos=a.v.project(it['at'],a.w,a.h)
        if not pos:continue
        u=cap((g.now-it['time'])/1.84)
        if 0<pos[0]<a.w:
            a.text(it['text'],cap(pos[0],206,a.w-206),cap(a.h-pos[1]-27-u*35,70,a.h-126),23,
                ('73ff9a','ff4941','89dcff')[it['outcome']],face='bold',a=1-phase(u,.54,1))
def draw(a):
    g=a.g
    life(a)
    resource(a,[it for it in a.history if it['name']=='delta'])
    if g.practice:overlay(a)
    else:inventory(a)
    charge(a)
    aim_hint(a)
    if g.now<10.5:
        a.text('['+a.c.key('panel')+']   Сценарии и управление',26,a.h-29,16,IVORY,'left',a=cap(10.5-g.now))
    if g.busy and g.menu is not None:return
    if g.action and g.action['name']=='auto':
        a.box(0,0,a.w,a.h,'0c124c',.48)
        a.text('Возвращение души',a.w*.5,a.h*.31,29,'7ff8ff',face='title')
