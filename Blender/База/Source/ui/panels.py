"""Tools for one local player to reproduce team and economy states."""
from game.data import L,R
from game.controls import NAMES
from ui.canvas import IVORY,GOLD,WHITE,RED,DUSK
def panel_base(a,title):
    a.center(1100,642,1.05)
    a.plate(0,0,1100,642,False,True)
    a.text(title,38,44,28,GOLD,'left','title')
    a.button('close',None,'×',1027,23,48,41,sz=29)
    for i,(cmd,label) in enumerate([('panel','Сценарии'),('tour','К локации'),('controls','Управление и звук')]):
        a.button(cmd,None,label,455+161*i,25,156,38,active=a.g.menu==cmd,sz=16)
    a.box(29,78,1042,2,'db9b52',.628)
def group(a,text,x,y,w):
    a.text(text,x,y,18,'9ae5df','left','title')
    a.line(x,y+21,x+w,y+21,1,'6fb5c3',.35)
def panel(a):
    g=a.g
    panel_base(a,'Полигон')
    a.button('staffs',None,'Испытать посохи',225,25,206,38,sz=17)
    group(a,'Ресурсы',38,110,319)
    a.icon('coin0',57,162,28)
    a.text(g.coins,79,161,19,GOLD,'left',width=65)
    for j,c in enumerate(g.gems):
        x=151+j*53
        a.gem(j,x,162,12)
        a.text(c,x+16,162,15,IVORY,'left',width=31)
    a.button('fund',None,'+ 2 500  и  по 12 кристаллов',38,190,318,38,True)
    a.button('broke',None,'Обнулить дублоны',38,238,318)
    a.button('hp',None,'40 HP',38,286,95)
    a.button('max',None,'100  /  10 000 HP и сил',141,286,215)
    group(a,'Предметы',38,360,318)
    a.text('Выдать заготовку',39,408,16,IVORY,'left')
    for j in range(4):
        x=38+j*81
        a.button('blank',j,'',x,434,74,58)
        a.icon('blank'+str(j),x+37,463,69)
    a.button('soul',None,'Душа',38,508,120)
    a.button('clear',None,'Выложить на пол',168,508,188)
    for j,item in enumerate(g.inv):
        a.box(38+j*107,559,101,54,'090c19',.87,7)
        a.text(str(j+1),52+j*107,585,15,GOLD)
        if item:a.icon(item[-1]['kind']+str(item[-1]['i']),96+j*107,586,53)
    group(a,'Лавка и арсенал',393,110,312)
    a.button('refill',None,'Все зелья и порции',393,147,312)
    a.text('На продажу',396,219,16,IVORY,'left')
    a.text('В инвентарь',552,219,16,IVORY,'left')
    for j in range(3):
        for i,k in enumerate(('offer','charm')):
            x=393+159*i+j*52
            a.button(k,j,'',x,243,48,58,active=k=='offer' and g.charms==j)
            a.icon('relic'+str(j),x+24,272,46)
    a.button('shelf',None,'Опустошить полку' if any(g.shelves['Stores']) else 'Заполнить все 30 мест',393,325,312)
    group(a,'Ближайшая ковка',393,400,312)
    for j,txt in enumerate(('Успех','Разрушение','Без изменений')):
        active=g.force==sum(g.chances[:j])+1
        a.button('forced',j,txt+'   ·   '+str(g.chances[j])+'%',393,437+j*47,312,active=active,enabled=g.chances[j]>0)
    a.button('reset',None,'Сбросить оборудование',393,582,312,34)
    group(a,'Командные состояния',739,110,321)
    a.text('Занятые места у камина',739,159,16,IVORY,'left')
    for i in range(5):
        a.button('seat',i,('Д' if i<3 else 'К')+str(i+1 if i<3 else i-2),739+i*65,183,59,39,active=i in g.occupied,enabled=g.seated!=i)
    a.button('busy',None,'Гардероб занят' if g.busy else 'Занять гардероб',739,234,319,active=g.busy)
    a.text('Занятые цвета',739,301,16,IVORY,'left')
    for j,c in enumerate(R['teams']):
        x=739+81*j
        a.button('lock_color',j,'',x,324,74,43,active=j in g.taken,enabled=j!=g.p.team)
        a.disc(x+37,345,13,c)
        if j in g.taken:a.lock(x+37,344,.744)
        elif j==g.p.team:a.text('Вы',x+37,345,14,DUSK,shadow=False)
    a.button('die',None,'Гибель всей команды',739,389,319,38,tone='ff9d87')
    group(a,'Сеанс',739,461,321)
    a.button('save',None,'Сохранить  '+a.c.key('save'),739,502,155,37)
    a.button('load',None,'Загрузить  '+a.c.key('load'),902,502,156,37)
    a.button('fresh',None,'Новый тест с начала',739,556,319,38)
    a.text('Файл сохранения останется',899,612,14,'b49c9e')

def tour(a):
    panel_base(a,'Переход')
    for j in (0,1):
        x=42+j*529
        group(a,'Главный этаж' if not j else 'Подземный этаж',x,119,484)
    for i,name in enumerate(L['stations']):
        idx=i if i<10 else i-10
        x=42+(529 if i>=10 else 0)+245*(idx%2)
        y=168+(idx//2)*76
        a.button('warp',name,name,x,y,229,59,sz=20)
    a.text('Переход сохраняет ресурсы и состояние оборудования.',550,579,18,'9be8df')
def controls(a):
    c=a.c
    panel_base(a,'Настройки')
    p=c.prefs
    for i,key in enumerate(p['bindings']):
        x=34+(i//12)*302;y=99+(i%12)*40
        a.text(NAMES[key],x,y+15,16,IVORY,'left',width=154)
        if c.waiting==key:a.button('remap',key,'Нажмите…',x+152,y,116,32,True)
        else:a.button('remap',key,c.key(key),x+152,y,116,32,sz=15)
    a.button('defaults',None,'Вернуть исходные настройки',34,583,568,35)
    x=666
    group(a,'Громкость',x,112,382)
    for j,k in enumerate(['Окружение','Эффекты','Интерфейс','Обзор']):
        y=150+j*56
        a.text(k,x,y+14,16,IVORY,'left')
        v=p['volume'][j] if j<3 else (p['sensitivity']-.0004)/.0116
        for sign,label in [(-1,'−'),(1,'+')]:
            a.button('volume' if j<3 else 'sensitivity',(j,sign) if j<3 else sign,label,x+(118 if sign<0 else 350),y-2,36,32)
        a.box(x+164,y+9,122,10,'080919',.874,3)
        a.box(x+164,y+9,122*v,10,'ffc66a',.895,3)
        a.text(str(round(v*100))+'%' if j<3 else str(round(p['sensitivity']*10000)),x+317,y+14,15,WHITE)
    group(a,'Режим нажатия',x,392,382)
    for j,k in enumerate(['duck','sprint']):
        y=432+j*46
        a.text(NAMES[k],x,y+16,16,IVORY,'left')
        a.button('toggle',k+'_toggle','Переключение' if p[k+'_toggle'] else 'Удержание',x+148,y,236,34)
    a.button('quality',None,'Свечение и тени   ·   '+('Вкл' if c.quality else 'Выкл'),x,535,384,36)
    a.text('Совпавшие клавиши поменяются местами.',x+189,600,15,'a4c4cf')
