"""Wardrobe and armoury controls respect the two approved source frames."""
from math import *
from game.data import L,R,cap
from game.economy import item_name
from ui.canvas import GOLD,RED,WHITE,IVORY,DUSK
from view.animation import asset
def over(a,cmd,k,x,y,w,h,enabled=True):
    if enabled and a.widget(cmd,k,x,y,w,h):
        a.box(x,y,w,h,'fff0a8',.122,12)
        a.border(x+2,y+2,w-4,h-4,2,'fff2bb',.859,11)
        return True
    if not enabled:a.box(x,y,w,h,'130b20',.62,8)
    return False

def template(a,chest):
    g=a.g
    scale=min(a.w/1024,(a.h-14)/(659 if chest else 572),1.25)
    kick=12*sin(g.now*68.)*(g.flash/.42) if chest else 0
    a.center(1000,659 if chest else 562.5,scale,kick)
    a.box(0,0,1000,562.5,WHITE,style=4 if chest else 3)
    if a.widget('close',None,885 if chest else 908,45 if chest else 13,71,71):
        a.glow(919 if chest else 940,80 if chest else 45,136,135,'ffdf42',.673)
    groups=([(83,202),(294,195),(498,200),(709,213)] if chest else [(98,196),(301,185),(494,194),(695,208)])
    for i,(x,w) in enumerate(groups):
        y=137 if chest else 118
        h=55 if chest else 51
        selected=i==g.tab
        hover=a.widget('tab',i,x,y,w,h)
        if hover:a.box(x,y,w,h,'fff69d',.117,10)
        if selected:
            a.border(x-1,y-1,w+2,h+2,2,'fff88c',1.,11)
            u=x+w*.5
            v=y+h
            a.glow(u,v,w*1.32,38,'fff45d',.314)
            for q,c in [(21,'ed750c'),(16,'ffe348'),(11,'ff9b0a')]:
                a.poly([(u-q,v-3),(u+q,v-3),(u,v+q*.91)],c)
    if chest and g.flash:
        a.border(26,45,942,491,6,'ff2923',cap(g.flash*5),27)
        a.box(23,39,949,501,'ff1000',g.flash*.235,28)
def closet(a):
    g=a.g
    template(a,False)
    i=g.tab
    x,y=121,239
    a.box(x-3,y-3,124,145,('ffc461','913353'),cut=9)
    a.box(x,y,118,139,('692360','28102d'),cut=8,style=6)
    # First view of the turn-around, shown as a locked shadow only.
    a.box(x+13,y+1,92,104,WHITE,style=5,uv=(0.,.019,.375,.972))
    a.lock(x+59,y+62)
    title=R['locked'][i]
    if len(title)>12:
        for j,s in enumerate(title.split(' ')):a.text(s,x+59,y+111+j*16,14,IVORY,width=112)
    else:a.text(title,x+59,y+119,16,IVORY,width=110)
    a.text('Личный цвет',405,267,19,'ffdb9a',face='title')
    for j,c in enumerate(R['teams']):
        x0=309+j*64;y0=311
        on=g.color==j
        taken=j in g.taken
        hot=not taken and a.widget('color',j,x0-26,y0-25,52,51)
        a.glow(x0,y0,82,82,c,.497 if hot or on else .247)
        a.disc(x0,y0,25 if on else 22,'ffcd61' if hot or on else '7a3561',1,10)
        a.disc(x0,y0,22 if on else 20,'220e29',1,10)
        a.disc(x0,y0,18,c,.58 if taken else 1,10)
        if taken:a.lock(x0,y0,.736)
        if on:
            a.line(x0-9,y0,x0-3,y0+7,4,'261023')
            a.line(x0-3,y0+7,x0+11,y0-8,4,'261023')
    a.text(R['colors'][g.color],405,358,19,R['teams'][g.color],face='title')
    a.text('Сейчас   ·   '+R['colors'][g.p.team],405,391,15,IVORY)
    a.text('Новые облики пока закрыты',331,434,16,'e5abcc')
    a.text('Искатель',742,205,24,'ffcf64',face='title')
    a.preview=(578,222,328,224)
    a.widget('rotate',None,*a.preview)
    over(a,'base',None,111,468,237,39)
    over(a,'wear',None,624,450,235,61,not g.busy and g.color not in g.taken)

def tile(a,k,x,y,d,slot=None,selected=False,act=None,seq=None):
    hot=act and a.widget(act,seq,x,y,d,d)
    col=R['gems'][k['i']] if k else '335d63'
    if selected or hot:a.glow(x+d/2,y+d/2,1.71*d,1.71*d,col,.973)
    a.box(x-1,y+1,d+2,d+4,'07081c',.917,8)
    a.box(x,y,d,d,('fff69a','ff8c12') if selected or hot else ('29848d','143941'),cut=9)
    a.box(x+3,y+3,d-6,d-6,('061623','0d2532'),cut=7,style=6)
    if k:
        a.glow(x+d/2,y+d/2,d*1.4,d*1.39,col,.521)
        a.icon(asset(k),x+d/2,y+d*.479,d*.952)
        level=sum(k['levels'])
        if level:a.text('+'+str(level),x+d-9,y+d-14,13,'ffe47d','right')
        a.gem(k['i'],x+d-16,y+14,9)
    if slot is not None:a.text(str(slot),x+12,y+15,16,IVORY)
def chest(a):
    g=a.g;i=g.tab
    template(a,True)
    sel=g.selection
    a.text(R['rarities'][i],106,236,18,IVORY,'left',face='title')
    a.text(str(len(g.chest[i]))+' / '+str(g.capacity[i]),544,236,17,GOLD,'right')
    a.icon('coin0',414,236,21)
    a.text(str(g.coins),429,236,17,GOLD,'left',width=56)
    count=g.capacity[i]
    rows=ceil((count+1)/5)
    yoff=max(0,(2-rows)*50)
    for k in range(g.scroll*5,min(count+1,g.scroll*5+10)):
        x=101+(k%5)*89;y=265+(k//5-g.scroll)*93+yoff
        if k==count:
            tile(a,None,x,y,80,act='plus')
            a.text('+',x+40,y+26,37,GOLD,face='bold')
            price=g.expand_price(i)
            a.icon('coin0',x+20,y+59,21)
            a.text(str(price),x+51,y+58,16,RED if g.coins<price else GOLD,width=43)
        else:
            it=g.chest[i][k] if k<len(g.chest[i]) else None
            tile(a,it,x,y,80,selected=sel==['stored',k],act='stored' if it else None,seq=k)
    if rows>2:
        a.box(560,276,4,162,'071322')
        a.box(558,276+162*g.scroll/rows,8,324/rows,'da9951',cut=3)
        for k,y in [(-1,263),(1,454)]:
            if a.widget('scroll',k,548,y-11,28,24):a.disc(562,y,13,'1a656d')
            a.poly([(554,y-6*k),(570,y-6*k),(562,y+5*k)],GOLD)
    a.text('Колесо мыши   ·   листать ячейки' if rows>2 else '«+»   Купить ячейку этой редкости',319,479,15,'80c5c6')
    chosen=sel and sel[0]=='stored'
    if chosen:
        it=g.chest[i][sel[1]]
        a.text('Заготовка',764,245,26,GOLD,face='title')
        a.glow(761,333,358,192,R['gems'][i],.44)
        a.icon(asset(it),764,328,241)
        a.text('Урон удара   +'+str(it['levels'][0]),764,390,16,IVORY)
        a.text('Урон ультимейта   +'+str(it['levels'][1]),764,412,16,IVORY)
    else:
        a.text('Выберите заготовку',764,302,20,IVORY,face='title')
        a.text('Чтобы взять её, нужен',764,343,16,'aed8e4')
        a.text('свободный слот',764,365,16,'aed8e4')
    over(a,'take',None,644,450,246,55,bool(chosen))
    a.plate(64,544,867,107)
    a.text('Ваши слоты',93,596,20,GOLD,'left',face='title')
    slots=g.blank_slots()
    for pos,n in enumerate(slots):
        it=g.inv[n][-1]
        tile(a,it,274+pos*99,558,77,n+1,sel==['carried',n],'carried',n)
    if sel and sel[0]=='carried':
        a.button('put',None,'Положить',642,572,246,48,primary=True,sz=22)

def forge(a):
    g=a.g
    a.center(885,478,1.14)
    a.plate(0,0,885,478,accent=True)
    a.text('КУЗНЕЧНАЯ МАСТЕРСКАЯ',442,46,29,GOLD,face='title')
    a.button('close',None,'×',818,21,43,39,sz=26)
    a.box(38,80,808,2,'b87535',.86)
    a.text('Заготовка из инвентаря',206,118,20,IVORY,face='title')
    slots=g.blank_slots()
    for j,n in enumerate(slots):
        it=g.inv[n][-1]
        tile(a,it,57+j*109,157,94,n+1,g.selection==n,'smith',n)
    if slots:
        it=g.inv[g.selection][-1];i=it['i']
        a.gem(i,112,294,19)
        a.text('Стоимость   ·   1 из '+str(g.gems[i]),143,294,17,'ff5352' if not g.gems[i] else IVORY,'left')
        a.text('Выберите улучшение',618,118,20,GOLD,face='title')
        for k,name in enumerate(('Урон удара','Урон ультимейта')):
            a.button('upgrade',k,name+'   +'+str(it['levels'][k])+'   →   +'+str(it['levels'][k]+1),434,151+76*k,379,60,True,enabled=bool(g.gems[i]),sz=19)
        if not g.gems[i]:a.text('Нет кристалла нужной редкости',622,317,16,RED)
    else:
        a.text('Возьмите заготовку в оружейной',442,214,21,IVORY)
    a.box(43,351,800,70,'06131c',.84,8)
    for i,(txt,val) in enumerate(zip(['Успех','Разрушение','Без изменений'],g.chances)):
        a.text(txt+'   '+str(val)+'%',177+i*267,385,20,('64ff9f','ff695d','78dfff')[i])
    a.text('Шансы меняются от реликвий на полке',442,445,16,'bcacad')
