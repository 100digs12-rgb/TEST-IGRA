"""Round inlays, recognisable school heads, and gripping surfaces. Metres."""
from models.form import *
from models.ornament import skull,glint

def plus(a,p,r,m='Leaf',depth=.02,rot=I):
    with a.bind(p,rot):
        a.profile([(x*r,z*r) for x,z in [(-1,-.34),(-.34,-.34),(-.34,-1),(.34,-1),(.34,-.34),(1,-.34),
              (1,.34),(.34,.34),(.34,1),(-.34,1),(-.34,.34),(-1,.34)]],(0,0,0),depth,m)

def spiral(a,gem,rim,metal,gilt):
    a.disc((0,0,.49),.079,.077,metal,18,.008,gilt)
    for side in (0,pi):
        with a.bind((0,0,.49),Rz(side)):
            a.disc((0,-.041,0),.067,.014,'Joint',18,.004)
            a.hoop((0,-.048,0),.066,.008,gilt,18)
            a.disc((0,-.05,0),.059,.011,gem,18,.005)
            pts=[]
            for j in range(34):
                q=.78+j*.26
                r=.004+j*.00136
                pts.append((r*cos(q),-.056,r*sin(q)))
            a.tube(pts,[.0065*(1-max(0,i-26)/10) for i in range(len(pts))],rim,6)
            a.orb(pts[0],.007,rim,8,4)
            for i in range(4):
                t=pi/4+pi*i/2
                a.bolt((.067*cos(t),-.054,.067*sin(t)),.006,'Edge')

def collar(a,z,r,m,trim,n=6,h=.04):
    a.cyl((0,0,z),r,h,m,12,.006,edge=trim)
    for q in circle(n):
        a.orb((cos(q)*r,sin(q)*r,z),min(.008,h*.22),trim,7,4)

def handle(a,school,rarity,gem,rim):
    worn=rarity<0
    metal='Iron' if worn else 'Bronze' if rarity==0 else 'Burnish'
    trim='Brassy' if worn else 'Gilt' if rarity==0 else 'Edge'
    wood=['Oak','BlueWood','VioletWood','Bark','Honey'][school]
    if worn:wood='Beam'
    a.lathe((0,0,0),[(.027,.046),(.033,.087),(.031,.153),(.027,.201),(.027,.326),
        (.032,.38),(.034,.449),(.025,.457)],wood,10,phase=.14)
    # Keep the exported grip at .264 m. Carry the wood through the lower ferrule.
    a.lathe((0,0,0),[(.034,-.48),(.03,-.39),(.024,-.115),(.027,.062)],wood,10,phase=.14)
    a.cyl((0,0,-.477),.043,.061,metal,10,.006,edge=trim)
    a.orb((0,0,-.51),(.038,.038,.045),gem,10,6)
    for z in (-.424,-.197,.045):
        a.cyl((0,0,z),.036,.019,trim,10,.003)
    if worn:
        for i in range(5):
            a.cyl((0,0,-.28+i*.025),.034,.021,'Fabric' if i%2 else 'Ash',9,.001,Ry(-.14))
    if rarity>0:
        for s in (-1,1):
            a.bar((s*.03,0,-.446),(s*.058,0,-.345),.016,.025,trim,.003)
            a.bar((s*.058,0,-.345),(s*.026,0,-.308),.016,.025,metal,.003)
    if rarity>=2:
        for z in (-.27,-.245,-.12):
            a.cyl((0,0,z),.031,.012,gem,10,.002)
    a.cyl((0,0,.078),.05,.038,trim,12,.006,edge=metal)
    collar(a,.113,.044,'Chain','Gunmetal' if worn else 'Brassy')
    a.cyl((0,0,.262),.029,.151,'Hide' if school==4 else 'Belt',10,.003)
    for i in range(6):
        a.cyl((0,0,.202+i*.023),.0301,.008,'Bark' if worn else 'Hide',10,.0015,Ry(.14))
    for z in (.178,.347):
        a.cyl((0,0,z),.034,.015,metal,10,.003,edge=trim)
    collar(a,.382,.046,'Gunmetal' if school==1 else 'Iron',trim)
    collar(a,.418,.049,metal,trim,h=.031)
    if worn:
        for i,z in enumerate([.102,.128,.321,.337,.367,.4]):
            a.cyl((0,0,z),.046 if i not in (2,3) else .034,.018,'Fabric' if i%2 else 'Ash',10,.002,Rx(.24-i*.08))
        for x in (-1,1):
            a.tube([(x*.021,0,.372),(x*.061,-.021,.39),(x*.087,-.026,.344),(x*.072,-.02,.315)],[.01,.012,.007,.002],'Fabric',5)
    elif rarity>=1:
        for z in (.138,.405):
            a.cyl((0,0,z),.043,.011,gem,12,.002)
        for q in circle(4):
            with a.bind((0,0,.154),Rz(q)):
                a.box((0,-.033,0),(.024,.01,.024),trim,.002,Ry(pi/4))
    spiral(a,gem,rim,metal,trim)
    a.lathe((0,0,.552),[(.042,-.015),(.064,0),(.089,.035),(.064,.046)],metal,12)
    a.cyl((0,0,.579),.086,.021,trim,12,.004,edge=metal)
    if rarity>=2:
        for s in (-1,1):
            a.curl((s*.092,0,.502),.065,trim,s,angle=.78*s,thick=.145)
            a.orb((s*.103,0,.505),.018,gem,8,5)
    return trim

def healer(a,tier,gem,rim,trim):
    wood='Honey' if tier==0 else 'Ivory'
    a.disc((0,0,.741),.128,.072,wood,12,.014,'Gilt' if tier>0 else 'Oak')
    plus(a,(0,0,.744),.154,wood,.086)
    for face in (0,pi):
        with a.bind((0,0,.744),Rz(face)):
            plus(a,(0,-.046,0),.141,'CoatD',.014)
            plus(a,(0,-.057,0),.127,'Leaf',.013)
            if tier>=1:
                a.hoop((0,-.048,0),.115,.009,trim)
                glint(a,(0,-.068,0),.041,'GreenText')
                for i in (-1,1):
                    for j in (-1,1):
                        a.orb((i*.065,-.038,j*.065),.016,gem,8,4)
    if tier>=1:
        for s in (-1,1):
            a.tube([(s*.067,0,.56),(s*.118,0,.62),(s*.17,0,.659),(s*.201,0,.769)],
                [.025,.02,.026,.002],'Jade',8)
            a.tube([(s*.087,-.011,.593),(s*.145,-.017,.643),(s*.194,-.01,.743)],[.006,.007,.0015],trim,6)
    if tier>=2:
        for s in (-1,1):
            for i in range(3):
                w=.054+i*.019
                h=.088+i*.028
                at=(s*(.109+.015*i),.01*i,.626+.029*i)
                a.profile([(0,0),(s*w,.018),(s*w*1.35,h*.55),(s*w*1.48,h),(s*w*.84,h*.72),(0,h*.5)],at,.042,'Gilt' if i!=1 else gem)
                a.bar((at[0],at[1]-.02,at[2]+.01),(at[0]+s*w*1.19,at[1]-.02,at[2]+h*.72),.008,.01,'Edge')
        a.lathe((0,0,.889),[(.014,0),(.029,.033),(.002,.089)],gem,6)
        for i in (-1,1):
            a.orb((i*.104,0,.848),.03,trim,8,4)
            a.orb((i*.104,-.022,.848),.017,gem,8,4)
    if tier==3:
        a.hoop((0,.039,.726),.212,.015,trim,22,6,ratio=.99)
        a.hoop((0,.039,.726),.228,.006,rim,22,6)
        for s in (-1,1):
            for j in range(3):
                q=s*(.43+.58*j)
                a.lathe((.198*sin(q),.037,.726+.198*cos(q)),[(.015,-.004),(.035,.035),(.02,.068),(.002,.113-.018*j)],gem,6,Ry(q))
                a.orb((.211*sin(q),.017,.726+.211*cos(q)),.013,trim,8,4)

def flame(a,worn,gem,rim,trim):
    out=[(0,-.01),(-.085,.009),(-.147,.069),(-.164,.165),(-.119,.127),(-.123,.206),(-.054,.305),
         (-.047,.375),(.031,.309),(.066,.236),(.074,.185),(.121,.234),(.144,.169),(.148,.107),(.113,.041),(.063,.013)]
    if worn:out[7:10]=[(-.052,.318),(-.011,.292),(.006,.27),(.016,.299),(.066,.236)]
    a.profile(out,(0,0,.58),.092,'Bark' if worn else 'Burnish')
    for face in (0,pi):
        with a.bind((0,0,.58),Rz(face)):
            a.profile([(x*.88,(z-.105)*.901+.105) for x,z in out],(0,-.048,0),.022,'Oak' if worn else 'Squash')
            a.profile([(0,.025),(-.053,.043),(-.102,.108),(-.054,.092),(-.063,.17),(-.02,.221),
                 (-.021,.286),(.028,.216),(.045,.126),(.091,.157),(.084,.093),(.063,.047)],(0,-.064,0),.016,'Crimson')
            a.profile([(0,.044),(-.039,.089),(-.006,.154),(-.009,.187),(.024,.151),(.042,.09)],(0,-.077,0),.02,'Flame')
            if worn:
                a.tube([(-.037,-.063,.31),(-.057,-.064,.259),(-.021,-.063,.246),(-.085,-.063,.161)],[.004,.008,.006,.001],'Pitch',5)
    for s in (-1,1):
        a.tube([(s*.039,0,.592),(s*.122,0,.613),(s*.165,0,.665),(s*.184,0,.762)],
            [.031,.023,.019,.003],trim,8)
        a.orb((s*.161,-.013,.663),.012,gem,8,4)

def snow(a,gem,rim,trim):
    with a.bind((0,0,.764)):
        for t in circle(6):
            with a.bind(rot=Ry(t)):
                a.bar((0,0,.029),(0,0,.184),.039,.041,'Silver',.005,edge='SteelBlue')
                a.lathe((0,0,.144),[(.019,0),(.03,.022),(.002,.076)],gem,6)
                for s in (-1,1):
                    a.bar((0,0,.092),(s*.059,0,.152),.023,.031,'Silver',.003,edge='SteelBlue')
                    a.bar((0,-.013,.095),(s*.059,-.013,.152),.010,.012,gem)
                a.bar((0,-.021,.05),(0,-.021,.153),.016,.011,rim,.002)
        a.disc((0,0,0),.105,.058,'SteelBlue',6,.007,trim)
        a.disc((0,0,0),.085,.066,gem,6,.007)
        for f in (0,pi):
            with a.bind(rot=Rz(f)):
                for t in circle(6):
                    a.bar((0,-.035,0),(.065*sin(t),-.035,.065*cos(t)),.013,.01,'Silver')
                a.orb((0,-.045,0),(.027,.012,.027),rim,8,4)

def poison(a,gem,rim,trim):
    a.lathe((0,0,.58),[(.082,0),(.122,.032),(.151,.123),(.131,.192),(.057,.25),(.056,.319),(.066,.324),(.065,.345)],'Glass',12)
    # The liquid belongs to the moving part. Rotate about its meniscus, not the handle.
    with a.part('Venom',(0,0,.726)) as fluid:
        fluid.lathe((0,0,0),[(.066,-.137),(.105,-.104),(.135,-.025),(.132,-.003),
            (.131,.004),(.124,.005),(.115,.001)],'Leaf',12)
        fluid.hoop((0,0,.004),.124,.003,'GreenText',12,5,Rx(0))
        for x,y,z,r in ((-.076,-.049,.011,.014),(.044,.075,.016,.018),(.081,-.046,.008,.01)):
            fluid.orb((x,y,z),r,'GreenText',7,4)
    a.cyl((0,0,.937),.048,.065,'Honey',10,.005)
    a.cyl((0,0,.873),.058,.026,'Bronze',12,.003,edge=trim)
    a.cyl((0,0,.897),.059,.015,gem,12,.003)
    for i in (-1,1):
        a.tube([(i*.06,0,.58),(i*.123,0,.629),(i*.152,0,.704),(i*.133,0,.777),(i*.058,0,.842)],.014,trim,7)
        a.orb((i*.133,-.025,.749),.014,'Leaf',8,5)
    skull(a,(0,-.116,.704),.083,'Ivory','Leaf')
    for x,z,r in [(-.07,.767,.016),(.06,.791,.012),(-.02,.821,.01),(.002,.963,.017),(.03,.996,.008)]:
        a.orb((x,-.02,z),r,'Leaf',8,5)

def rage(a,gem,rim,trim):
    a.box((0,0,.719),(.235,.144,.222),'Iron',.03,edge='Burnish')
    a.cyl((0,0,.625),.114,.065,'Brassy',9,.012,edge=trim)
    for i in range(4):
        x=(i-1.5)*.064
        z=.815-.01*abs(i-1)
        a.box((x,-.013,z),(.062,.164,.113),'Brassy',.012,Ry((i-1.5)*.065),'Gilt')
        a.box((x,-.086,z-.055),(.06,.076,.087),'Iron',.009,edge='Bronze')
        a.bolt((x,-.092,z+.014),.012,trim)
    a.box((.102,-.074,.73),(.073,.086,.164),'Burnish',.015,Ry(-.4),trim)
    a.box((.049,-.129,.763),(.145,.063,.071),'Gilt',.012,Ry(-.16),'Edge')
    for f in (0,pi):
        y=-.166 if f==0 else .081
        a.profile([(-.157,-.139),(-.064,-.037),(-.129,-.042),(.062,.194),(.01,.048),(.099,.066)],
            (-.02,y,.734),.027,gem,Rz(f))
        a.disc((-.026,y*.84,.776),.036,.051,'Brassy',8,.004)
    a.bar((-.099,-.18,.715),(.021,-.18,.879),.012,.013,rim)

def crest(a,school,tier,gem,rim,trim):
    if tier<1 or school not in (1,2,3):return
    for s in (-1,1):
        if school==1:
            # Faceted icicles grow from the socket. Keep the snowflake visible in profile.
            for j in range(tier):
                with a.bind((s*(.047+.036*j),.035,.565+.048*j),Ry(s*(.55+.18*j))):
                    a.lathe((0,0,0),[(.017,0),(.032,.086),(.001,.144+.034*tier)],'SteelBlue',5)
                    a.bar((0,-.016,.025),(0,-.025,.127),.012,.013,'Silver')
            if tier==3:
                with a.bind((s*.083,0,.827),Ry(s*.69)):
                    a.lathe((0,0,0),[(.013,0),(.027,.107),(.001,.238)],'Silver',6)
                    a.orb((0,-.026,.108),(.014,.011,.029),gem,6,4)
        elif school==2:
            a.tube([(s*.092,.02,.608),(s*.177,.02,.644),(s*.196,.02,.766),(s*.048,.02,.878)],.012,'Bronze',7)
            if tier>=2:
                with a.bind((s*.189,0,.699),Ry(.19*s)):
                    a.cyl((0,0,.003),.028,.138,'Glass',9,.004)
                    a.cyl((0,0,-.006),.022,.107,'Leaf',9)
                    for z in (-.059,.058):a.cyl((0,0,z),.032,.018,trim,9,.003)
                    a.cyl((0,0,.083),.02,.04,'Honey',8)
            if tier==3:
                a.tube([(s*.201,0,.756),(s*.246,0,.814),(s*.223,0,.911),(s*.069,0,.886)],.012,trim,6)
                a.orb((s*.233,-.016,.866),.024,'Leaf',8,5)
        else:
            a.box((s*.119,0,.693),(.062,.161,.148),'Burnish',.011,Ry(s*.182),trim)
            for i in range(tier):
                with a.bind((s*(.124+.017*i),0,.668+.048*i),Ry(s*(1.15-.21*i))):
                    a.lathe((0,0,0),[(.024,0),(.021,.044),(.001,.092+.017*i)],trim,5)
            if tier==3:
                a.profile([(s*x,z) for x,z in [(0,0),(.072,.103),(.041,.1),(.092,.226),(.006,.121),(.036,.122)]],
                    (s*.137,-.029,.727),.021,gem)
    if tier>=2:
        a.cyl((0,0,.553),.071,.019,gem,12,.003)

def staff(a,school,rarity):
    gem,rim=('Ruby','LED') if rarity<0 else ('Gem'+str(rarity),'Rim'+str(rarity))
    trim=handle(a,school,rarity,gem,rim)
    if school==4:healer(a,rarity,gem,rim,trim)
    elif school==0:flame(a,rarity<0,gem,rim,trim)
    elif school==1:snow(a,gem,rim,trim)
    elif school==2:poison(a,gem,rim,trim)
    else:rage(a,gem,rim,trim)
    crest(a,school,rarity,gem,rim,trim)
    with a.part('Grip',(0,0,.264)):pass
    with a.part('Cast',(0,0,.785)):pass
    with a.part('Core',(0,-.061,.49)):pass

def build(make):
    for i,(tag,title,shape) in enumerate([
        ('Fire','Огонь','Изогнутые языки резного пламени с более светлой сердцевиной.'),
        ('Frost','Заморозка','Шесть лучей с развилками, серебряные грани.'),
        ('Poison','Яд','Колба с ядом, пузыри и костяной череп в оправе.'),
        ('Rage','Ярость','Кулак в сегментированной краге и молния.'),
        ('Heal','Лечение','Зелёный крест на светлом древке. Отделка меняется от дерева до крыльев и нимба.')]):
        for tier in ([-1,0] if i==0 else range(4)):
            key='Staff'+('Starter' if tier<0 else tag+(str(tier) if i==4 or tier>0 else ''))
            grade='Проклятый' if tier<0 else ['Обычный','Редкий','Эпический','Легендарный'][tier]
            handle=('01-Обычный','02-Редкий','03-Эпический','04-Легендарный')[max(0,tier)]
            make(key,grade+' · '+title,'Оружие/Посох-огня/'+handle,shape+' Под навершием круглая вставка с двусторонней спиралью.'+
                (' Потёртости, обмотка и цвет проклятья пробные.' if tier<0 else ' Основной рисунок задаёт устройство рукояти и вставки. Форма школы следует описанию в «Визуале».'),
                'Ось проходит через рукоять. Grip — точка хвата, Core — спираль, Cast — место выпуска магии.',
                'Сверить хват, узнаваемость школы, отображение на земле и в карточке, попадание боевой фазы в вершину взмаха.',staff,i,tier)
