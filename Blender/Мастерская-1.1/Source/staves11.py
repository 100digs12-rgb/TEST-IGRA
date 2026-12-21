"""Long haft variants. Grip and cast sockets remain in the equipment coordinate system."""
import bpy
from math import cos,sin,pi
from models.form import collection,Part,Rx,Ry,Rz,circle
from models.ornament import glint
import equipment


def haft(a,fit):
    school=fit['school'];tier=fit['tier']
    trim='Brassy' if tier<0 else 'Burnish' if tier==0 else 'Gilt' if tier==1 else 'Edge'
    belt=['Ash','SteelBlue','Hide','Bronze','Hide'][school]
    # Wrap comes to rest inside both metal rings. Two halves leave a stepped seam at the back.
    pitch=fit['wrapPitch_m']
    turns=.141/pitch
    path=[]
    for j in range(63):
        t=j/62.
        q=2*pi*turns*t
        path.append((.0304*cos(q),.0304*sin(q),.192+.141*t))
    a.tube(path,.0029,belt,5)
    for z in (.19,.333):
        a.cyl((0,0,z),.033,.008,trim,10,.001)
        a.bolt((.0,-.031,z),.006,'Brassy')
    a.lathe((0,0,-.477),[(.023,-.053),(.03,-.04),(.042,-.028),(.042,-.019),
        (.046,-.016),(.046,-.001),(.038,.002)],trim,10)
    if tier>=0:
        for i in range(4+tier*2):
            q=2*pi*i/(4+tier*2)
            a.orb((.044*cos(q),.044*sin(q),-.478),.005,'Joint' if tier<2 else 'Gilt',6,4)
        for q in circle(tier+2):
            with a.bind(rot=Rz(q)):
                a.profile([(0,.0),(-.009,.024),(.0,.088+tier*.022),(.009,.024)],
                        (0,-.028,-.423),.008,belt)
    if tier>=2:
        for i in range(tier-1):
            z=-.152+.081*i
            a.lathe((0,0,z),[(.024,-.027),(.035,-.007),(.034,.009),(.024,.024)],trim,10)
            a.cyl((0,0,z),.036,.01,'Gem'+str(tier),10,.002)


def poison(a,tier):
    # The copper yoke wraps around the back of the glass, clear of the skull.
    a.hoop((0,0,.636),.132,.009,'Bronze',14,6,Rx(0))
    a.hoop((0,0,.78),.128,.006,'Burnish',14,6,Rx(0))
    for s in (-1,1):
        a.disc((s*.106,-.103,.703),.015,.026,'Bronze',8,.004)
        a.bolt((s*.106,-.115,.703),.011,'Gilt')
        a.tube([(s*.065,-.123,.707),(s*.118,-.09,.697),(s*.149,-.022,.699),
                (s*.141,.058,.695),(s*.102,.119,.697),(.0,.153,.701)],.014,'Burnish',7)
        if tier>=1:
            for x,z in ((.167,.641),(.185,.733)):
                a.cyl((s*x,.026,z),.022,.022,'Gilt',8,.004,Ry(.17*s))
        if tier>=2:
            a.tube([(s*.082,.033,.587),(s*.122,.014,.579),(s*.155,0,.59),(s*.176,0,.634)],
                    [.013,.012,.014,.01],'Bronze',7)
            a.cyl((s*.172,0,.626),.021,.02,'Burnish',8,.003,Ry(.18*s))
        if tier==3:
            a.tube([(.047*s,.015,.841),(.094*s,.023,.936),(.164*s,.038,.961),
                    (.247*s,.026,.909),(.245*s,.011,.811)],.012,'Bronze',7)
            for x,z in ((.105,.94),(.165,.955),(.236,.91)):
                a.orb((x*s,.032,z),.018,'Brassy',7,4)
    a.cyl((0,0,.928),.054,.013,'Bronze',10,.003)
    a.cyl((0,0,.969),.051,.012,'Bark',10,.002)


def ice_spike(a,p,r,h,rot):
    with a.bind(p,rot):
        loops=[]
        for scale,z in ((.43,0),(1,.19),(.73,.47),(.03,1)):
            loops.append([(scale*r*cos(t),scale*r*sin(t),z*h) for t in circle(5)])
        mats=['Silver']
        for j in range(3):mats+=['Frost','SteelBlue','Silver','Frost','Phantom']
        a.loft(loops,mats+['Sky'])
        a.tube([(0,-r*.7,h*.18),(0,-r*.65,h*.4),(0,-r*.23,h*.74)],[.004,.003,.001],'Frost',5)


def snow(a,tier):
    for i,angle in enumerate(circle(6)):
        with a.bind((0,0,.764),Ry(angle)):
            a.bar((0,-.013,.079),(0,-.014,.166),.017,.043,'Frost',.003)
            a.cyl((0,0,.155),.028,.013,'Silver',6,.002)
            for s in (-1,1):
                a.tube([(s*.002,-.027,.1),(s*.039,-.026,.129),(s*.065,-.024,.157)],
                       [.007,.005,.001],'Frost',5)
            if tier>=2 and i%3!=0:
                ice_spike(a,(0,.002,.131),.017,.073,Ry((-1)**i*.69))
    for sign in (-1,1):
        a.disc((0,sign*.044,.764),.038,.017,'Frost',6,.004)
        a.orb((0,sign*.057,.764),(.025,.013,.024),'Sky',7,4)
        if tier==0:continue
        a.tube([(sign*.054,.014,.568),(sign*.118,.018,.579),
              (sign*.182,.016,.615),(sign*(.181+.019*tier),.012,.653)],
             [.019,.016,.018,.011],'Silver',6)
        for j in range(tier):
            x=.108+.033*j
            z=.579+.011*j
            ice_spike(a,(sign*x,.012,z),.014+.002*j,.067+.023*tier-.011*j,Ry(pi-sign*.063))
        if tier==3:
            a.tube([(sign*.03,.011,.859),(sign*.063,.011,.927),(sign*.109,.006,.966),
                    (sign*.163,.002,.982)],[.015,.014,.012,.002],'Frost',6)
            ice_spike(a,(sign*.094,.005,.898),.018,.146,Ry(.44*sign))


def rage(a,tier):
    # The lightning is mounted on the gauntlet with two short insulated stand-offs.
    for x,z in ((-.049,.713),(-.003,.788)):
        a.disc((x,-.131,z),.019,.063,'Gunmetal',8,.004)
        a.disc((x,-.152,z),.013,.018,'Burnish',8,.002)
    a.cyl((0,0,.634),.117,.027,'Gunmetal',10,.003)
    a.hoop((0,0,.607),.106,.013,'Burnish',10,6,Rx(0))
    for j in range(4):
        x=(j-1.5)*.064
        z=.815-.01*abs(j-1)
        with a.bind((x,-.014,z),Ry((j-1.5)*.065)):
            a.box((0,-.074,.022),(.056,.026,.067),'Burnish',.008,edge='Gilt')
            a.bolt((0,-.091,.025),.01,'Edge')
            a.box((0,.058,-.014),(.051,.035,.114),'Hide' if tier==3 else 'Bronze',.006)
            if tier>=1:
                a.box((0,.002,.052),(.056,.126,.023),'Iron' if tier==1 else 'Gilt',.006,edge='Brassy')
                a.cyl((.0,-.038,.063),.011,.008,'Edge',7,.001)
            if tier>=2:
                a.box((0,-.036,.016),(.067,.017,.106),'Gilt',.005)
                a.bolt((0,.079,.011),.012,'Gem'+str(tier))
    a.box((.012,-.149,.77),(.059,.034,.057),'Brassy',.011,Ry(-.16),edge='Gilt')
    for t in circle(8):
        a.orb((.114*cos(t),.114*sin(t),.632),.011,'Gilt',7,4)
    if tier==3:
        for s in (-1,1):
            a.tube([(.064*s,.044,.529),(.128*s,.042,.555),(.173*s,.041,.603),(.157*s,.038,.684)],
                [.013,.015,.013,.01],'Hide',7)
            a.cyl((s*.172,.041,.604),.023,.024,'Gilt',8,.003,Ry(.31*s))
            a.lathe((s*.147,.021,.639),[(.023,.0),(.035,.035),(.021,.071),(.001,.144)],
                    'Burnish',6,Ry(s*1.391))
            a.orb((s*.115,-.088,.614),.018,'Edge',7,5)


def heal(a,tier):
    # Stepped double-sided enamel. The green cross remains readable at thumbnail scale.
    for turn in (0,pi):
        with a.bind((0,0,.744),Rz(turn)):
            for q in circle(4):
                with a.bind(rot=Ry(q)):
                    a.tube([(-.049,-.038,.106),(-.048,-.045,.133),(-.034,-.045,.148),
                            (.034,-.045,.148),(.048,-.045,.133),(.049,-.038,.106)],
                           .006,'Burnish' if tier==0 else 'Gilt',6)
                    a.bolt((0,-.046,.14),.008,'Brassy')
                    a.profile([(-.014,.055),(.003,.084),(.018,.056),(.015,.038),
                               (.0,.026),(-.015,.038)],(0,-.064,.0),.005,'GreenText')
            equipment.plus(a,(0,-.064,0),.097,'GreenText',.005)
            if tier>=1:
                a.orb((0,-.069,0),(.026,.008,.026),'Star',8,5)
    if tier<1:return
    for s in (-1,1):
        a.tube([(.161*s,.014,.664),(.201*s,.013,.711),(.229*s,.006,.743)],
            [.012,.017,.001],'Jade',6)
        for k in range(tier-1):
            with a.bind((s*(.113+k*.007),-.01+k*.042,.642+.072*k)):
                for j in range(3):
                    w=.11+j*.029
                    h=.036+.038*j
                    torsion=Ry(-s*(.21+k*.1))
                    a.profile([(s*x,z) for x,z in [(0,.0),(.052,-.015),(w*.66,h*.04),(w,h),
                               (w*.66,.85*h),(.025,.037)]],(0,.01*j,.0),.034,
                        ('Ivory' if tier==2 else 'Gilt') if j!=1 else 'Edge',torsion)
                    with a.bind(rot=torsion):
                        a.bar((.021*s,-.013+.01*j,.006),(.887*w*s,-.012+.01*j,.79*h),
                            .007,.011,'Burnish' if tier==3 else 'Silver',.002)
        if tier==3:
            a.orb((.215*s,.04,.721),(.03,.022,.03),'Gilt',8,5)
            a.disc((.215*s,.017,.721),.021,.009,'Gem3',7,.001)
    if tier==3:
        for q in circle(12):
            a.orb((.218*sin(q),.028,.726+.218*cos(q)),.01,'Glow',7,4)


def starter(a):
    # A couple of exposed cuts in the coloured grain and the repaired front crack.
    for side in (0,pi):
        with a.bind((0,0,.58),Rz(side)):
            for x,z,h in ((-.111,.166,.043),(.117,.139,.058),(.102,.084,.027),(-.081,.065,.037)):
                a.profile([(0,.0),(-.008,h*.55),(-.003,h),(.002,h*.49),(.008,h*.63)],
                          (x,-.06,z),.008,'Honey',Ry(.17))
            a.profile([(.097,.181),(.115,.242),(.123,.193),(.133,.222),(.139,.176),(.12,.12)],
                      (.0,-.013,.0),.043,'Oak')
            a.tube([(.049,-.055,.052),(.087,-.084,.071),(.118,-.077,.083),
                    (.135,-.058,.113),(.136,-.039,.137)],.009,'Brassy',6)
            a.bolt((.05,-.068,.051),.014,'Iron')
            a.tube([(.032,-.057,-.039),(.007,-.058,-.064),(.023,-.059,-.077),(-.015,-.061,-.099),
                    (-.022,-.061,-.136)],[.001,.005,.003,.004,.001],'Pitch',5)
    for x,z in ((.023,-.138),(-.031,-.367),(-.019,-.042)):
        a.profile([(0,0),(.006,.026),(.003,.051),(-.004,.026)],(x,-.013,z),.014,'Honey',Ry(.13))
    a.orb((.047,.015,.392),(.022,.02,.018),'Linen',7,4)
    a.bolt((.055,-.002,.393),.009,'Brassy')
    with a.part('Tie',(.047,.014,.392)) as tie:
        for i in range(2):
            with tie.bind((.004,.006*i,0),Ry(-.39-.56*i)):
                tie.profile([(-.012,0),(-.017,-.069),(-.011,-.085),(-.004,-.074),
                    (.002,-.092),(.006,-.078),(.014,-.085),(.013,-.024),(.011,0)],
                    (0,0,0),.007,'Fabric' if i else 'Linen')
                tie.bar((.009,-.004,-.061),(-.014,-.004,-.066),.004,.004,'Ash')
                tie.tube([(0,-.002,-.009),(-.003,-.005,-.047),(-.001,-.003,-.069)],
                         [.001,.002,.001],'Ash',4)
    with a.part('Ember',(0,-.089,.682)) as ember:
        ember.orb((0,0,0),(.012,.009,.017),'Glow',6,4)
        ember.lathe((0,0,.017),[(.007,-.01),(.008,.002),(.001,.022)],'Hot',5,Ry(.17))


def refit(key,fit):
    tier=fit['tier'];school=fit['school']
    with Part(key,c=collection(key)) as a:
        equipment.staff(a,school,tier)
        haft(a,fit)
        if school==0:starter(a)
        if school==1:snow(a,tier)
        if school==2:poison(a,tier)
        if school==3:rage(a,tier)
        if school==4:heal(a,tier)
    return a.ob
