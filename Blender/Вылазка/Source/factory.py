"""Foundry, gantry and cage. Metric dimensions are shared with Architect.Structure."""
import math
from models.form import *
from models.ornament import gear, skull

def stripe(a,width,height,at,step=.46,depth=.009):
    with a.bind(at):
        a.box((0,0,height*.5),(width,.044,height),'Soot',.008)
        # Clip each diagonal stripe to the rectangular steel plate.
        for j in range(-4,int((width+height)/step)+3):
            lower=j*step
            upper=lower+.47*step
            pts=[]
            for x in (0,width):
                for z in (0,height):
                    if lower<=x+z<=upper:pts.append((x,z))
                for z in (lower-x,upper-x):
                    if 0<z<height:pts.append((x,z))
            for z in (0,height):
                for x in (lower-z,upper-z):
                    if 0<x<width:pts.append((x,z))
            if len(pts)<3:continue
            xm=sum(p[0] for p in pts)/len(pts)
            zm=sum(p[1] for p in pts)/len(pts)
            pts.sort(key=lambda t:math.atan2(t[1]-zm,t[0]-xm))
            a.profile([(x-width*.5,z) for x,z in pts],(0,-.026,0),depth,'Stripe')

def bolt(a,p,r=.036,m='Glaze'):
    a.disc(p,r,.027,m,6)

def lamp(a):
    a.lathe((0,0,0),[(.168,-.247),(.214,-.208),(.254,-.069),(.229,.065),(.177,.133)],'Filament',10)
    a.lathe((0,0,0),[(.308,-.032),(.347,.005),(.295,.054),(.181,.157),(.14,.203),(.112,.214)],'Patina',10)
    a.cyl((0,0,-.021),.352,.04,'Rust',10,.01)
    a.cyl((0,0,.233),.096,.089,'Oxide',8,.012)
    a.hoop((0,0,.311),.085,.024,'Rafter',9,5)
    for r,z in [(.256,-.086),(.217,-.2)]:a.hoop((0,0,z),r,.017,'Rust',10,4,Rx(pi/2))
    for angle in circle(6):
        x,y=cos(angle),sin(angle)
        a.tube([(r*x,r*y,z) for r,z in [(.281,-.034),(.232,-.205),(.124,-.267),(.04,-.278)]],.018,'Oxide',4)
    a.cyl((0,0,-.279),.082,.04,'Glaze',8)

def wall_light(a):
    a.box((0,.027,.41),(.2,.099,.411),'Rust',.014,edge='Oxide')
    a.bar((0,-.031,.454),(0,-.413,.454),.101,.103,'Rafter',.012)
    a.bar((0,-.045,.24),(0,-.339,.447),.053,.052,'Oxide')
    with a.bind((0,-.406,0)):lamp(a)

def arch(a):
    for sign in (-1,1):
        x=1.936*sign
        a.box((x,.03,1.628),(.474,.546,3.256),'Rafter',.037,edge='Rust')
        a.box((x,-.248,1.632),(.402,.09,3.17),'Oxide',.024,edge='Glaze')
        a.box((x,-.306,2.214),(.317,.045,1.813),'Patina',.013,edge='Rust')
        a.box((1.684*sign,.051,1.52),(.087,.62,3.04),'Soot',.026,edge='SteelBlue')
        a.box((1.655*sign,.056,1.46),(.044,.54,2.88),'Patina')
        a.box((x,-.269,.585),(.573,.297,1.17),'Oxide',.032,edge='Glaze')
        stripe(a,.493,1.134,(x,-.42,.022),.519)
        a.box((x,-.172,.076),(.611,.663,.151),'Rust',.021,edge='Soot')
        a.bar((x,0,3.16),(sign*1.229,0,3.914),.527,.58,'Rafter',.047,edge='Rust')
        a.bar((x,-.273,3.16),(sign*1.23,-.273,3.902),.097,.414,'Oxide',.019,edge='Glaze')
        a.bar((sign*1.663,-.179,3.073),(sign*1.175,-.176,3.62),.138,.118,'Patina',.022,edge='Rust')
        for z in (.153,1.069,1.31,2.93,3.23):
            for d in (-1,1):bolt(a,(x+d*.136,-.455 if z<1.17 else -.347,z),.03)
        for t in (.26,.71):bolt(a,(sign*(1.93-t*.689),-.344,3.157+t*.714))
    a.box((0,0,3.9),(2.914,.615,.54),'Rafter',.039,edge='Oxide')
    a.box((0,-.281,3.885),(2.664,.118,.433),'Rust',.024,edge='Glaze')
    a.box((0,-.341,3.857),(2.493,.03,.254),'Oxide',.009,edge='Glaze')
    for s in (-1,1):
        for x in (.48,1.19):bolt(a,(s*x,-.362,3.86))
    a.box((0,.02,3.609),(2.505,.521,.096),'Patina',.022)
    a.box((0,.024,3.523),(1.313,.262,.121),'Soot',.026)
    a.box((0,.025,3.463),(1.069,.207,.063),'Neon',.02)
    a.box((0,-.12,3.519),(.877,.022,.035),'Neon')

def pillar(a):
    a.box((0,0,3.35),(.386,.311,6.7),'Rafter',.021,edge='Oxide')
    a.box((0,-.159,3.35),(.226,.082,6.61),'Patina',.012)
    for x in (-.208,.208):a.box((x,-.065,3.35),(.061,.32,6.7),'Rust',.012)
    a.box((0,-.052,.717),(.639,.581,1.435),'Oxide',.029)
    stripe(a,.601,1.273,(0,-.35,.105),.576)
    for z in (.092,1.425,5.067,6.588):
        a.box((0,-.047,z),(.68,.65,.131),'Rust',.015,edge='Oxide')
        for x in (-.232,.232):bolt(a,(x,-.375,z))
    for s in (-1,1):
        pts=[(s*.19,0,4.87),(s*.434,0,5.58),(s*.855,0,6.065),(s*1.46,0,6.479),(s*2.35,0,6.65)]
        for p,q in zip(pts,pts[1:]):a.bar(p,q,.218,.193,'Rafter',.017,edge='Rust')
        a.bar((s*.19,0,5.92),(s*.843,0,6.616),.151,.113,'Rust')
        a.box((s*1.178,.002,6.578),(2.357,.28,.22),'Oxide',.02,edge='Rust')
        a.profile([(0,5.062),(s*.58,5.798),(0,5.621)],(0,-.135,0),.067,'Oxide')
    for i in (-1,1):bolt(a,(i*.121,-.209,5.393),.042)

def truss(a):
    for z in (0,.786):
        a.box((0,0,z),(12,.249,.162),'Rafter',.011,edge='Rust')
    for i in range(-6,6):
        a.bar((i,0,0 if i%2 else .786),(i+1,0,.786 if i%2 else 0),.119,.116,'Oxide')
    for x in (-5.85,-3,0,3,5.85):
        a.box((x,0,.393),(.156,.166,.81),'Rafter')
        for z in (0,.786):
            a.box((x,-.122,z),(.351,.044,.309),'Oxide',.011)
            for s in (-1,1):bolt(a,(x+.092*s,-.147,z),.036)

def skylight(a):
    a.box((0,0,0),(3.44,2.45,.063),'Twilight')
    for x in range(-3,4):
        a.box((x*.57,0,-.054),(.06 if abs(x)!=3 else .157,2.51,.112),'Rafter')
    for y in range(-2,3):
        a.box((0,y*.612,-.078),(3.59,.063 if abs(y)<2 else .172,.136),'Oxide')

def stair(a):
    pitch=5.9/16
    for i in range(16):
        x=-2.95+pitch*(i+.5)
        z=.16*(i+1)
        a.box((x,0,z-.082),(pitch+.004,2.443,.164),'Oxide',.009,edge='Rust')
        a.box((x,0,z-.029),(pitch+.019,2.449,.061),'Rafter',.009,edge='Slate')
        a.box((x-pitch*.5,0,z-.031),(.043,2.47,.063),'Glaze')
        for t in (-1,1):
            if i%2==1:a.box((x-pitch*.5-.014,t*.943,z-.063),(.028,.283,.091),'Stripe')
    for s in (-1,1):
        y=s*1.198
        a.bar((-2.974,y,.045),(2.97,y,2.518),.102,.217,'Rafter',.014,edge='Rust')
        for i in (0,4,8,12,16):
            x=-2.95+i*pitch;z=i*.16
            a.box((x,y,z+.554),(.084,.08,1.228),'Oxide',.008,edge='Rust')
            a.box((x,y,z+.128),(.137,.133,.227),'Rust',.007,edge='Soot')
        for z in (1.149,.61):a.bar((-2.95,y,z),(2.95,y,z+2.56),.104 if z>1 else .053,.088 if z>1 else .051,
            'Patina' if z>1 else 'Rust',.013,edge='Glaze')

def landing(a):
    a.box((0,0,2.407),(5.66,2.45,.302),'Rafter',.035,edge='Rust')
    for i in range(10):
        a.box(((i-4.5)*.566,0,2.531),(.557,2.43,.061),'Oxide',.006,edge='Glaze')
    for x in (-2.663,-.018,2.665):
        for y in (-1.085,1.078):
            a.box((x,y,1.18),(.22,.225,2.36),'Rafter',.023,edge='Oxide')
            for z in (.12,2.25):a.box((x,y,z),(.413,.41,.226),'Rust',.015,edge='Soot')
    for s in (-1,1):
        y=1.19*s
        for i in range(6):
            a.box((-2.83+1.132*i,y,3.116),(.074,.073,1.135),'Rust',.012,edge='Oxide')
        for z in (3.17,3.7):
            a.box((0,y,z),(5.751,.088,.078),'Patina' if z>3.5 else 'Rust',.015,edge='Glaze')
            a.box((2.83,0,z),(.088,2.388,.079),'Patina' if z>3.5 else 'Rust',.011,edge='Glaze')
    for x in (-1.77,1.77):
        a.bar((x,-1.03,2.281),(x*1.5,-1.039,1.57),.158,.165,'Oxide')
        a.bar((x,1.03,2.281),(x*1.5,1.039,1.57),.158,.165,'Oxide')

def gauge(a):
    front=[(.535*cos(t*pi/28),.535*sin(t*pi/28)) for t in range(29)]
    a.profile(front,(0,0,0),.068,'Night')
    for r,depth,t,m in [(.577,-.006,.052,'Oak'),(.544,-.033,.036,'Brassy'),(.51,-.059,.013,'Gilt')]:
        a.tube([(r*cos(i*pi/27),depth,r*sin(i*pi/27)) for i in range(28)],t,m,7)
    a.box((0,-.033,-.006),(1.215,.153,.083),'Bronze',.013,edge='Gilt')
    for s in (-1,1):
        a.curl((s*.624,-.059,.011),.101,'Brassy',s,0,.173)
        bolt(a,(s*.562,-.111,-.002),.027,'Gilt')
    for j in range(9):
        with a.bind(rot=Ry((j-4)*pi/8)):
            if j in (2,4,6):bolt(a,(0,-.061,.554),.027,'Bronze')
            if j and j<8:a.box((0,-.067,.468),(.013,.019,.062),'Edge')
    with a.part("Needle",(0,-.087,0)) as arrow:
        arrow.box((0,0,.227),(.019,.025,.451),'RedHot',.003,edge='Glow')
        arrow.profile([(-.046,.405),(0,.496),(.046,.405)],(0,0,0),.037,'RedHot')
        arrow.box((0,-.015,.227),(.007,.005,.35),'Flame')
    a.disc((0,-.112,0),.047,.048,'Gilt',10,.009,edge='Brassy')
    a.disc((0,-.142,0),.028,.018,'Burnish',8)

def shaft(a):
    a.box((0,.141,0),(6,.25,4.55),'Ceiling')
    for i in range(2):
        s=(-1,1)[i]
        x=s*2.38
        a.box((x,-.122,0),(.373,.432,4.57),'Rafter',.027,edge='Rust')
        for shift in (-.136,.136):a.cyl((1.17*s+shift,-.121,0),.101,4.52,'Oxide',8)
        a.bar((0,-.318,-2.16),(s*2.34,-.339,1.972),.171,.17,'Soot',.016,edge='Oxide')
        a.box((s*.92,-.475,.018),(.25,.213,1.064),'Rafter',.021,edge='Rust')
        a.box((s*.92,-.58,.018),(.099,.047,.834),'Filament' if s==1 else 'Neon',.013)
    for z in (-2.168,1.9):a.box((0,-.361,z),(6.1,.307,.195),'Oxide',.015,edge='Rafter')
    a.box((0,-.213,1.704),(5.89,.289,.158),'Rust')
    for x in (-2.4,-1.1,0,1.1,2.4):
        for z in (-2.14,1.9):bolt(a,(x,-.521,z),.061,'Rust')

def build(make):
    for key,label,source,detail,builder in [
        ('WorkshopLamp','Подвес с клеткой','05-Оборудование','Маслянистая эмаль, шесть выгнутых прутьев и медная обойма.',lamp),
        ('WorkshopLight','Стенной фонарь','04-Переходы','Крепление уголком. Центр колбы смещён от стены на 41 см.',wall_light),
        ('Archway','Цеховой проход','05-Оборудование','Скошенные углы, битые рыжие полосы на чёрных пластинах и бирюзовая лампа.',arch),
        ('Girder','Сдвоенный раскос','03-Швейный-цех','Пилон на башмаке с отбойником и клёпаными раскосами.',pillar),
        ('Truss','Стропильная ферма','19-Главный-зал','Перекрёстные диагонали, усилительные планки и нижнее крепление фонаря.',truss),
        ('Window','Верхнее окно','03-Швейный-цех','Секции из синего стекла с переплётом.',skylight),
        ('IronSteps','Цеховая лестница','05-Оборудование','16 ступеней по 16 см. Наклонный объём шага в игре совпадает с краями проступей.',stair),
        ('UpperDeck','Мостик цеха','04-Переходы','Коридор шириной 2,46 м на шести опорах. Ограждения по трём сторонам.',landing),
        ('ShaftBay','Секция шахты','32-Лифт','Повторяемая секция ржавых балок с двумя световыми полосами. Скрытая сторона кабины выбрана для теста.',shaft)]:
        make(key,label,'Фабрика-игрушек/'+source,detail,
            'Движется вдоль оси Z с соседними секциями во время поездки.' if key=='ShaftBay' else 'Неподвижная часть модуля.',
            'Проверить масштаб в комнате и стыки соседних элементов.',builder)
    make('Gauge','Прибор загрузки','Индикатор-загрузки-лифта',
         'Латунная полудуга, деревянная опора, семь внутренних делений и оранжевая стрелка.',
         'Ось стрелки в середине основания, размах 180°. Цветной сектор в игре строится по прогрессу всех участников.',
         'В середине подготовки стрелка вертикальна. Прибор остаётся внутри кабины во время смены сцены.',gauge)
