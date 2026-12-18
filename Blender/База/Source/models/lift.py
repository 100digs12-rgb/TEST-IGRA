"""Stationary hotel lift. No travel or gate-closing actions are registered."""
from models.ornament import *
from game.space import ENTRY,CAB,DEPTH,CAB_H

def button(a):
    with a.part('Button',(1.493,.35,1.281),pi) as b:
        b.box((0,0,0),(.324,.103,.656),'Bronze',.046,edge='Gilt')
        b.box((0,-.055,0),(.272,.035,.568),'Brassy',.016)
        skull(b,(0,-.109,.185),.083)
        b.disc((0,-.087,-.053),.117,.043,'Iron',18,.011)
        b.hoop((0,-.116,-.053),.093,.012,'Edge',20)
        b.disc((0,-.126,-.053),.076,.034,'Glow',18,.009)
        b.tube([(-.046,-.149,-.052),(0,-.149,-.093),(.046,-.149,-.052)],.009,'Burnish')
        b.box((0,-.149,-.048),(.017,.014,.086),'Burnish')
        for s in (-1,1):b.bolt((s*.092,-.088,-.229),.018)
def trim(a):
    for i,k in [(-1,'L'),(1,'R')]:
        with a.bind((i*1.893,-.302,0)):
            a.box((0,0,1.564),(.571,.694,3.126),'Elm',.04,edge='Bronze')
            a.box((0,-.355,1.522),(.419,.084,2.104),'Beam',.026,edge='Brassy')
            for z,h,m in [(.092,.183,'Brassy'),(.321,.352,'Gunmetal'),(.56,.145,'Gilt'),(2.612,.117,'Gilt'),(2.827,.284,'Bronze'),(3.045,.109,'Gilt')]:
                a.box((0,0,z),(.691,.822,h),m,.021,edge='Burnish')
            for x in [-.24,.24]:
                for z in [.232,.422,2.787,2.92]:a.bolt((x,-.416,z),.045)
            path=[(.143,.821),(.02,.764),(-.081,.774),(-.165,.88),(-.148,1.041),(.0,1.292),(.144,1.578),(.162,1.817),(.039,2.05),(-.121,2.205),(-.127,2.338),(-.053,2.393),(.075,2.37),(.101,2.286)]
            a.tube([(i*x,-.427,z) for x,z in path],[.039,.061,.071,.074,.071,.067,.069,.073,.064,.067,.075,.069,.059,.03],'Gilt',8)
            a.curl((i*.096,-.458,2.863),.164,'Gilt',i,.0,.144)
            for x in [-.192,.192]:a.box((x,-.41,1.564),(.043,.058,1.985),'Burnish',.009)
        a.box((i*2.351,-.175,1.249),(.158,.24,.566),'Iron',.019)
        for j in range(16):
            p=j/15
            x=i*(2.335-.948*max(0,(p-.526)/.474)**2)
            z=1.3+2.55*sin(p*1.719)
            angle=max(0,(p-.4)/.6)*1.58
            a.hoop((x,-.296,z),.1,.035,'Chain' if j%2 else 'Gunmetal',10,6,Ry(-angle*i)@Rz((j%2)*1.149)@Rx(pi/2),1.69)
        cx=i*1.54
        with a.part('Gear'+k,(cx,-.381,3.466)) as g:gear(g,(0,0,0),.507,14)
        with a.part('Eye'+k,(cx,-.522,3.47)) as e:
            e.orb((0,0,0),(.193,.135,.187),'Cobalt',12,7)
            e.orb((0,-.078,0),(.149,.091,.147),'Sky',12,7)
            with e.part('Iris',(0,-.16,0)) as pupil:
                pupil.orb((0,0,0),(.044,.028,.096),'Void',10,5)
                pupil.orb((.014,-.017,.067),.021,'Star',7,4)
        a.tube([(i*x,-.56,z) for x,z in [(.043,3.626),(.397,3.602),(.769,3.551),(1.19,3.238),(1.55,3.079),(1.856,3.048)]],.094,'Gilt',9)
        a.curl((i*.801,-.58,3.356),.342,'Gilt',-i,-.188*i,.174)
        with a.bind((i*.987,-.519,2.931),Rz(i*.403)@Rx(1.756)):
            a.lathe((0,0,0),[(.077,-.201),(.092,.018),(.138,.129),(.215,.237),(.237,.313),(.209,.321),(.167,.248),(.073,.124),(.051,.061)],'Brassy',14)
            a.cyl((0,0,.089),.078,.011,'Void',12)
            a.hoop((0,0,.307),.229,.016,'Gilt',14,6,I)
        # Compressed concertina leaves. Pivots remain independent for a later trip.
        with a.part('Gate'+k,(i*1.53,-.201,0)) as gate:
            for j in range(5):
                x=(j-2)*.061
                for t in range(4):
                    for s in [-1,1]:
                        gate.bar((x-.058*s,-.013*s,.048+t*.663),(x+.058*s,-.013*s,.711+t*.663),.021,.028,'SteelBlue',.004)
                    gate.bolt((x,-.03,.381+t*.663),.019,'Brassy')
            gate.box((-i*.172,0,1.387),(.05,.101,2.765),'Iron',.009)
    a.box((0,-.123,3.083),(3.88,.59,.79),'Beam',.06,edge='Bronze')
    a.box((0,-.425,2.96),(1.382,.172,.606),'Burnish',.055,edge='Gilt')
    a.box((0,-.512,2.962),(1.219,.063,.48),'Void',.024,edge='Brassy')
    a.text('Indicator','10',(0,-.559,2.965),.439,'Glow')
    rivets(a,.606,-.554,[2.761,3.157],.038)
    skull(a,(0,-.592,3.801),.407,'Gilt','Sky')
    a.box((0,-.04,.02),(3.33,.142,.042),'Brassy',.008)
    for x in [-1.22,-.625,0,.625,1.22]:a.cyl((x,-.047,.042),.024,.012,'Iron',8)
    button(a)
def rug(a,w,d,at,mark):
    with a.bind(at):
        a.box((0,0,.013),(w,d,.026),'VelvetD',.008)
        a.box((0,0,.027),(w-.072,d-.072,.007),'Crimson')
        for i in range(4):
            x,y=(w,d) if i%2==0 else (d,w)
            with a.bind((0,0,0),Rz(i*pi/2)):
                for r in [.057,.149]:
                    a.box((0,y/2-r,.031+i*.0004),(x-r*2,.031,.003),'Brassy')
                for t in [0,.061,.122]:
                    a.box((x/2-.117-t,y/2-.117-t,.034),(.064,.062,.003),'Gilt')
        if mark:
            with a.bind((0,0,.037)):
                a.profile([(x*.56,z*.56) for x,z in [(0,1),(.48,.91),(.772,.625),(.79,.12),(.59,-.222),(.448,-.268),(.453,-.652),(-.453,-.652),(-.453,-.271),(-.59,-.222),(-.79,.12),(-.772,.625),(-.48,.91)]],(0,0,0),.005,'Gilt',Rx(-pi/2))
                for s in (-1,1):
                    a.cyl((s*.187,.064,.005),.126,.005,'VelvetD',10)
                    a.curl((s*.824,.104,.005),.332,'Gilt',s,.002,.111,Rx(-pi/2))
                a.cyl((0,-.112,.004),.052,.007,'VelvetD',3)
                for j in range(-2,3):a.box((j*.098,-.311,.005),(.018,.138,.006),'VelvetD')

def dial(a):
    with a.bind((0,.332,2.351),Rz(pi)):
        a.profile([(.781*cos(q*pi/24),.781*sin(q*pi/24)) for q in range(25)],(0,0,0),.14,'Brassy')
        a.profile([(.704*cos(q*pi/24),.704*sin(q*pi/24)) for q in range(25)],(0,-.091,0),.042,'Night')
        a.tube([(.744*cos(t*pi/24),-.102,.744*sin(t*pi/24)) for t in range(25)],.042,'Gilt',8)
        a.box((0,-.115,0),(1.618,.132,.107),'Gilt',.012)
        for t in range(1,10):
            q=t*pi/10
            a.box((.622*cos(q),-.119,.622*sin(q)),(.026,.015,.096),'Label',.002,Ry(pi/2-q))
        a.disc((0,-.184,0),.074,.042,'Gilt',10)
        # No loading or countdown. Rest position is the left stop.
        a.profile([(-.602,.106),(-.477,.016),(-.465,.056),(.009,-.017),(.016,.017),(-.452,.131),(-.448,.175)],(0,-.147,0),.043,'Flame')
        for s in (-1,1):a.curl((s*.744,-.174,.066),.166,'Gilt',s,.114,.172)
def cab_wall(a,w):
    a.box((0,.067,1.606),(w,.18,3.226),'Beam')
    a.box((0,-.044,1.91),(w,.062,1.589),'VelvetD')
    # Diamond tufting in relief, with each button sitting between four lozenges.
    for j in range(4):
        for i in range(-4,5):
            x=.463*i+(.232 if j%2 else 0)
            z=1.332+j*.389
            if abs(x)+.199>w/2:continue
            for s in [-1,1]:
                a.tube([(x,-.089,z),(x+s*.231,-.083,z+.389)],.009,'Seam',5)
            a.bolt((x,-.108,z),.038)
        for i in range(-5,5):
            x=.463*i+(.232 if j%2==0 else .0)
            if abs(x)+.228>w/2:continue
            a.orb((x,-.051,1.321+j*.389),(.241,.052,.372),'RedD' if i%2 else 'Velour',8,6)
    for i in range(12):
        a.box((w*((i+.5)/12-.5),-.014,.514),(w/12-.014,.082,.791),'Elm',.014)
    for z,b in [(.106,.195),(.93,.101),(1.156,.098),(2.719,.086),(2.975,.231)]:
        a.box((0,-.06,z),(w,.154,b),'Oak',.017,edge='Bronze')
    a.tube([(-w/2,-.214,1.014),(w/2,-.214,1.014)],.049,'Gilt',9)
    for s in [-1,1]:
        a.tube([(s*w*.266,-.021,1.014),(s*w*.266,-.217,1.014)],.031,'Brassy',8)
        a.disc((s*w*.266,-.185,2.047),.111,.126,'Bronze',10)
        a.tube([(s*w*.266,-.152,2.023),(s*w*.266,-.331,2.022),(s*w*.266,-.331,2.122)],.025,'Gilt')
        a.lathe((s*w*.266,-.331,2.12),[(.171,0),(.096,.262)],'Glow',10)
        for z,r in [(2.122,.182),(2.371,.098)]:a.cyl((s*w*.266,-.331,z),r,.022,'Gilt',10)
def create():
    with model('Lift','Неподвижный лифт') as a:
        with a.part('Entrance') as b:trim(b)
        with a.part('Cabin') as c:
            c.box((0,DEPTH/2,-.104),(CAB*2,DEPTH+.06,.207),'Elm',.013)
            c.box((0,DEPTH/2,CAB_H+.072),(CAB*2,DEPTH+.2,.159),'Beam')
            c.box((0,DEPTH/2,CAB_H-.016),(CAB*2-.373,DEPTH-.313,.054),'Elm',.021)
            c.box((0,.144,2.763),(3.867,.252,1.008),'Beam',.026)
            for s in (-1,1):
                c.box((s*1.782,.137,1.612),(.733,.24,3.224),'Elm',.024,edge='Bronze')
                with c.bind((s*CAB,DEPTH/2,0),Rz(-s*pi/2)):cab_wall(c,DEPTH)
                for y in [.335,DEPTH-.358]:
                    with c.bind((s*1.716,y,0),Rz(-s*pi/4 if y>1 else -s*3*pi/4)):
                        c.box((0,.088,1.579),(.676,.294,3.216),'Iron',.043,edge='Bronze')
                        for dx in [-.254,.254]:c.cyl((dx,-.083,1.61),.065,3.182,'Brassy',9)
                        for j in range(7):
                            gear(c,((j%2-.5)*.192,-.094,.364+j*.395),.18,10)
            with c.bind((0,DEPTH,0)):cab_wall(c,CAB*2)
            c.lathe((0,DEPTH/2,CAB_H),[(.205,-.31),(.465,-.186),(.562,-.059),(.55,0)],'Glow',16)
            for z,r in [(-.301,.21),(-.159,.499),(-.058,.579)]:c.hoop((0,DEPTH/2,CAB_H+z),r,.024,'Gilt',16,6,I)
            for q in circle(8):
                with c.bind((0,DEPTH/2,CAB_H),Rz(q)):
                    c.tube([(.151,0,-.311),(.488,0,-.164),(.565,0,-.047)],.019,'Bronze',6)
            rug(c,3.18,3.39,(0,DEPTH/2,0),True)
            rug(c,2.24,1.557,(0,-.881,.003),False)
            dial(c)
