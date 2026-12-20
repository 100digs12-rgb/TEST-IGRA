"""Felt padding, raised seams and chalk strokes. Animal indices match Expedition.json."""
from models.form import *
import random

fabrics=['Teddy','Bunny','Elephant']
def seam(a,at,rx,ry,rz,other=False):
    for sign in (-1,1):
        pts=[(0,sign*ry*cos(t)*1.012,rz*sin(t)) for t in (i*pi/12 for i in range(-5,6))]
        a.tube(pts,.0024,'Thread',5)
        for i in range(1,len(pts),2):
            x,y,z=pts[i]
            a.bar((-.0132,y*1.012,z-.002),(.012,y*1.012,z+.0022),.0042,.0054,'ToyLight')
    if other:
        with a.bind((.066,-.104,-.019),Rz(.545)@Rx(-.15)@Ry(-.519)):
            a.orb((0,0,0),(.041,.009,.038),'ToyLight',7,4,power_z=.59,power_x=.67)
            for s in (-1,1):
                for i in range(-1,2):
                    a.box((s*.036,-.006,.022*i),(.015,.005,.0027),'Thread')
                    a.box((.021*i,-.005,s*.036),(.0027,.006,.016),'Thread')

def horns(a,s,r=.041):
    a.tube([(s*.067,-.024,.103),(s*.086,-.023,.151),(s*.09,-.021,.18),
            (s*.081,-.019,.203),(s*.068,-.017,.226)],[r,r*.774,r*.524,r*.29,.001],'Coal',8)
    a.tube([(s*.086,-.019,.193),(s*.079,-.018,.209),(s*.068,-.017,.226)],[r*.345,r*.225,.0008],'RedHot',7)
    a.orb((s*.074,-.028,.116),(.052,.049,.024),'Scar',8,4,Ry(.31*s))
    a.tube([(s*.102,-.024,.153),(s*.088,-.057,.147),(s*.054,-.032,.137)],.0037,'Rust',5)

def face(a,kind,marked=False,tiny=False):
    m=fabrics[kind]
    a.orb((0,0,0),(.155,.14,.139),m,16 if not tiny else 9,10 if not tiny else 5,power_z=.94)
    if not tiny:seam(a,None,.155,.14,.139)
    if kind==2:
        path=[(0,-.116,-.021),(0,-.16,-.036),(0,-.189,-.062),(0,-.226,-.093),(0,-.27,-.093),(0,-.293,-.069)]
        a.tube(path,[.047,.042,.039,.037,.034,.033],m,8)
        if not tiny:
            for j in (1,2,3,4):
                t=path[j]
                a.hoop(t,.042-j*.002,.0028,'Thread',10,4,Rx(1.957 if j==4 else .897))
        a.orb((0,-.291,-.059),(.022,.016,.009),'Thread',6,4)
    else:
        a.orb((0,-.122,-.059),(.084,.036,.052),'ToyLight',10,6)
        a.orb((0,-.162,-.035),(.021,.016,.015),'Scar' if kind==1 else 'Thread',8,4)
        a.bar((0,-.164,-.04),(0,-.164,-.077),.004,.003,'Thread')
    if not tiny:
        pos=[(.121,-.095,-.05),(.097,-.124,-.072),(.071,-.145,-.079)] if kind==2 else [(.071,-.144,-.058),(.056,-.153,-.07),(.026,-.157,-.076)]
        a.tube([(-x,y,z) for x,y,z in pos]+[(x,y,z) for x,y,z in reversed(pos)],.0029,'Thread',5)
    for s in (-1,1):
        if marked:horns(a,s,.032 if kind==1 else .037)
        if kind==0:
            with a.bind((s*.139,.011,.086),Rz(s*.311)):
                a.orb((0,0,0),(.075,.044,.074),m,10,5)
                a.orb((0,-.032,0),(.049,.018,.05),'ToyLight',8,5)
                a.hoop((0,-.037,0),.046,.005,'Thread',10,4)
        elif kind==1:
            hanging=s>0
            path=[(.083,.022,.088),(.14,.015,.151),(.204,.004,.119),(.241,-.012,.051),(.269,-.019,-.039),(.274,-.029,-.063)] if hanging else [
                (-.085,.024,.087),(-.109,.021,.181),(-.141,.007,.264),(-.153,.016,.321),(-.131,.045,.36),(-.097,.056,.373)]
            a.tube(path,[.043,.055,.061,.061,.045,.024],m,8)
            a.orb(path[-1],.027,m,8,4)
            if not tiny:
                a.tube([(x,y-.041,z) for x,y,z in path],[.008,.022,.025,.025,.013,.004],'Scar',7)
        else:
            with a.bind((s*.186,.032,.024),Ry(.196*s)@Rz(.412*s)):
                a.orb((0,0,0),(.124,.044,.151),m,12,6)
                a.orb((0,-.039,0),(.1,.014,.134),'ToyLight',12,6)
                a.hoop((0,-.043,0),.102,.008,m,12,5,ratio=1.293)
        with a.bind((s*.071,-.128,.014),Rz(s*.457)):
            if marked:
                a.disc((0,0,0),.038,.017,'Coal',12,.003)
                a.disc((0,-.012,0),.033,.013,'Circus',12,.006,edge='RedHot')
                a.hoop((0,-.019,0),.03,.004,'Hex',12,5)
            for k in (-1,1):
                a.bar((-.017,-.022 if marked else -.004,-.016*k),(.017,-.022 if marked else -.004,.016*k),
                    .006,.007,'Thread' if not marked else 'Coal')
        if not tiny:
            for k in range(3):
                x=(.069 if kind==2 else .022)+k*.018
                y=(-.155 if kind==2 else -.162)+(.013 if kind==2 else .004)*k
                a.bar((s*x,y,-.083+k*.005),(s*x-.005,y,-.066+k*.005),.0039,.004,'Thread')

def doll(a,kind,marked,tiny=False,quiet=False):
    m=fabrics[kind]
    with a.bind((0,0,.411)):
        face(a,kind,marked and not quiet,tiny)
    with a.bind((0,0,.162)):
        a.orb((0,0,0),(.131,.12,.167),m,16 if not tiny else 8,9 if not tiny else 5)
        if not tiny:
            seam(a,None,.131,.12,.167,True)
            with a.bind((-.088,-.093,-.012),Rz(-.769)@Ry(-.584)):
                a.tube([(0,-.002,-.054),(0,-.003,.004),(.002,.003,.055)],.004,'Thread' if quiet else 'Hex',5)
                for k in (-2,-1,0,1,2):
                    a.bar((-.011,-.005,.023*k),(.009,-.005,.023*k+.004),.004,.004,'Scar')
    for s in (-1,1):
        if s<0 and marked:
            with a.bind((-.121,0,.244),Rz(-1.138)):
                a.disc((0,0,0),.049,.017,'Scar',10)
                a.hoop((0,-.011,0),.043,.007,'Thread' if quiet else 'Hex',9,5)
                a.orb((0,-.022,0),(.033,.035,.034),'ToyLight',9,4)
                for i in range(5):a.orb((.023*cos(i*2),-.046,.024*sin(i*2)),.017,'Linen',7,4)
        else:
            a.orb((s*.135,0,.193),(.052,.054,.096),m,10,6,Ry(-s*.537))
        a.orb((.128*s,-.056,.066),(.068,.103,.071),m,10,6,Rz(-s*.17))
        a.orb((.126*s,-.146,.064),(.057,.023,.058),'Bunny' if kind==1 else 'ToyLight',9,5)
        if not tiny:a.hoop((s*.128,-.149,.066),.057,.004,'Thread',10,4)

def pile(a,kind):
    m=fabrics[kind]
    rnd=random.Random(384+kind)
    def flatten(first):
        low=min(z for x,y,z in a.v[first:])
        a.v[first:]=[(x,y,max(0,z-low)*.87) for x,y,z in a.v[first:]]
    # Stack an irregular pyramid. Leave the foreground free for the quest item.
    for ring,r,j,h in [(0,.823,7,.069),(1,.522,4,.692),(2,0,1,1.139)]:
        for i in range(j):
            t=i*2*pi/j+(ring%2)*.57
            k=1.905+rnd.random()*.245
            x,y=sin(t)*r,-cos(t)*r
            if ring==0 and i==0:y+=.112
            angle=t+rnd.uniform(-.478,.49)
            lean=rnd.uniform(-.42,.121) if ring==0 else rnd.uniform(-.243,.42)
            before=len(a.v)
            with a.bind((x,y,h),Rz(angle)@Rx(lean)@Ry(rnd.uniform(-.782,.701))@Matrix.Scale(k,3)):
                doll(a,kind,False,True)
            if ring==0:flatten(before)
    for j in range(7):
        t=(j+.49)*2*pi/7
        x,y=.972*sin(t),-.972*cos(t)
        before=len(a.v)
        with a.bind((x,y,.267),Rz(t)@Ry(rnd.uniform(-1.07,1.31))@Matrix.Scale(1.862,3)):
            face(a,kind,False,True)
            a.orb((.177,-.027,-.085),(.074,.131,.086),m,8,4,Ry(-.91))
        flatten(before)
    for x in (-.11,.195):
        a.orb((x,.086,.359),(.293,.378,.359),m,8,5)

def instruction(a,kind,step):
    rng=random.Random(257+kind)
    # Distinct geometry for the powdered chalk, following the two numbered rows of the artist sheet.
    def stroke(points,w=.019,loop=False):
        pts=[];thickness=[]
        segments=list(zip(points,points[1:]+([points[0]] if loop else [])))
        for (x,z),(u,v) in segments:
            n=max(1,int(hypot(x-u,z-v)/.052))
            for j in range(n):
                pts.append((x+(u-x)*j/n+rng.uniform(-.005,.005),-.015,z+(v-z)*j/n+rng.uniform(-.005,.005)))
                thickness.append(w*rng.uniform(.72,1.21))
        if not loop:
            x,z=points[-1]
            pts.append((x,-.015,z));thickness.append(w*.8)
        a.tube(pts,thickness,'Chalk',4,loop)
    def oval(x,z,w,h,ang=0,t=.016):
        stroke([(x+w*cos(q)*cos(ang)-h*sin(q)*sin(ang),z+w*cos(q)*sin(ang)+h*sin(q)*cos(ang)) for q in circle(18)],t,True)
    def guide(x):
        oval(x,.294,.215,.183)
        oval(x,-.088,.242,.291)
        stroke([(x,-.317),(x,.058)],.009)
        for k in range(3):stroke([(x-.039,-.223+.091*k),(x+.052,-.217+.091*k)],.009)
        for sign in (-1,1):
            stroke([(x+sign*.106,.447),(x+sign*.123,.548),(x+sign*.215,.608),(x+sign*.217,.708)],.015)
            oval(x+.081*sign,.322,.012,.014,t=.012)
            oval(x+.196*sign,-.519,.094,.201,sign*.453)
            if kind==0:oval(x+sign*.221,.399,.083,.086)
            elif kind==1:
                if sign==1:oval(x+.28,.332,.076,.193,.515)
                else:oval(x-.286,.21,.076,.311,-.381)
            else:
                oval(x+sign*.324,.283,.187,.241,-sign*.346)
        oval(x+.375,-.048,.191,.084,-.441)
        for i in range(4):stroke([(x-.241+.08*cos(i*.785),.041+.071*sin(i*.785)),
                                   (x-.241-.08*cos(i*.785),.041-.071*sin(i*.785))],.011)
        if kind==2:
            stroke([(x-.056,.272),(x-.086,.119),(x-.061,-.024),(x+.018,-.063),(x+.052,-.008),(x+.006,.111),(x+.054,.256)],.013)
            for i in range(3):stroke([(x-.058,.16-i*.07),(x+.009,.135-i*.06)],.008)
        else:
            stroke([(x-.039,.247),(x,.269),(x+.039,.247)],.012)
            stroke([(x-.033,.224),(x+.031,.274)],.012)
            stroke([(x,.276),(x,.214),(x+.052,.191)],.009)
    if step==1:
        stroke([(-1.888,.172),(-1.56,.501),(-1.66,-.434)],.026)
        guide(1.43)
        stroke([(.871,-.032),(.352,-.039),(.497,.106)],.023)
        stroke([(.346,-.039),(.517,-.157)],.021)
        with a.bind((-.693,0,-.116)):
            stroke([(-.796,-.297),(-.755,-.144),(-.592,-.068),(-.556,.082),(-.354,.17),(-.348,.361),(-.167,.39),
                (-.103,.575),(.156,.612),(.289,.481),(.32,.33),(.528,.279),(.547,.116),(.671,.083),(.738,-.122),(.864,-.276)],.017)
            for x,z in [(-.425,-.117),(.061,-.189),(.453,-.092),(-.161,.113),(.219,.085),(.026,.38)]:
                oval(x,z,.146,.125,t=.012)
                for s in (-1,1):
                    oval(x+s*.128,z+.083,.048,.045,t=.011)
                    oval(x+s*.062,z+.02,.011,.011,t=.008)
                stroke([(x-.041,z-.042),(x,z-.023),(x+.041,z-.042)],.009)
            for i in range(6):oval(-.632+.256*i,-.37,.144,.076,rng.uniform(-.96,.79),.012)
    else:
        stroke([(-1.96,.228),(-1.93,.394),(-1.794,.482),(-1.65,.43),(-1.608,.291),(-1.636,.124),(-1.934,-.341),
            (-1.987,-.43),(-1.877,-.399),(-1.688,-.426),(-1.533,-.413)],.027)
        guide(-.766)
        stroke([(-.041,-.028),(.712,-.019),(.517,.155)],.023)
        stroke([(.712,-.019),(.531,-.186)],.021)
        oval(1.437,.095,.297,.049,t=.022)
        stroke([(1.145,.091),(1.148,.023),(1.243,-.041),(1.243,-.294),(1.123,-.345),(1.111,-.441),
            (1.743,-.453),(1.726,-.353),(1.617,-.298),(1.609,-.039),(1.73,.019),(1.735,.095)],.022)
        for i in range(-2,3):stroke([(1.443+i*.154,.325),(1.448+i*.237,.574-abs(i)*.041)],.018)

def build(make):
    for k,label in enumerate(['Медведь','Заяц','Слон']):
        ref='Фабрика-игрушек/'
        leaf=ref+['12-Медвежонок','13-Зайчонок','14-Слонёнок'][k]
        make('Toy'+str(k),label+' с одним целым плечом',leaf,
            'Сшитая из лоскутов игрушка, рога с горячими кончиками, красные глаза и набивка в разрыве правой лапы.',
            'В покое сидит. Бросок, перехват и перенос в двух руках задаются положением корпуса игрушки в Unity.',
            'Проверить повреждённое правое плечо, хват, приземление и отсутствие среза ушей в камере.',doll,k,True)
        make('Calm'+str(k),label+' после разрыва сердца',leaf,
            'После уменьшения исчезают рога, красное свечение и остриё. Виден шов и кусочек набивки на месте правой лапы.',
            'Игрушка падает на пол и растворяется за последнюю секунду сцены гибели.',
            'Проверить переход масштаба, момент касания пола и растворение в голубой пыли.',doll,k,True,False,True)
        make('Pile'+str(k),'Куча игрушек · '+label,ref+'07-Кучи-игрушек',
            'Три неровных слоя обычных мягких игрушек, изломанные швы и вышитые мордочки. Стеклянных глаз нет.',
            'Неподвижная куча с местом под особую игрушку перед ней.',
            'Проверить расстояние подбора и вид на выбранный предмет со входа.',pile,k)
        hint=ref+['09-Подсказка-медведь','10-Подсказка-заяц','11-Подсказка-слон'][k]
        for j in (1,2):
            make('Chalk'+str(k)+'Step'+str(j),label+' · рисунок '+str(j),hint,
                'Белые линии мела разной толщины, скруглённые лапы и шов с тремя стежками. Рога и оторванная лапа на всех вариантах.',
                'Два ряда на стене старта. Повтор нужного шага у кучи или постамента.',
                'Сверить направление стрелок, рога, положение номеров и выбор вида игрушки в игре.',instruction,k,j)
