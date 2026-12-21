"""A treadle machine. All moving parts have a physical axis, in metres."""
from loft11 import *
from interior import workbench

def press(a):
    # Treadle hinge, return link, tensioning post and slotted sole plate.
    sloping(a,(-1,-.28,.306),(.999,-.28,.306),.038,'Oxide',10)
    for s in (-1,1):
        a.cyl((s*.44,-.28,.306),.064,.098,'Rust',12,.009,SIDE,edge='Glaze')
        sloping(a,(s*.439,-.28,.348),(s*.439,-.28,.791),.026,'Oxide')
    with a.part('Treadle',(0,-.28,.306)) as pedal:
        for dy in (-.287,.21):
            pedal.box((0,dy,0),(.782,.043,.059),'Rust',.009,edge='Glaze')
        for s in (-1,1):
            pedal.box((s*.378,-.04,0),(.059,.54,.051),'Rust',.007,edge='Glaze')
        for i in range(-5,6):
            pedal.box((.063*i,-.039,.004),(.033,.474,.021),'Rafter',.005,edge='Rust')
        for j in range(-1,2):pedal.box((0,-.021+.102*j,.005),(.713,.028,.021),'Glaze')

def column(a):
    # Single C-shaped iron casting. Turned bevel between the face and the deep return.
    outer=[(-.842,1.278),(-.842,1.684),(-.778,1.77),(-.671,1.814),(-.501,1.814),
        (-.49,1.795),(.387,1.794),(.596,1.735),(.704,1.637),(.738,1.503),
        (.694,1.191),(.734,.95),(.148,.95),(.214,1.199),(.196,1.309),(.146,1.386),
        (.086,1.416),(-.372,1.416),(-.425,1.39),(-.472,1.278)]
    def edge(p,q,r):
        u=(Vector(q)-Vector(p)).normalized()
        v=(Vector(r)-Vector(q)).normalized()
        d=(u+v).normalized()
        return Vector((d.y,-d.x))/max(.574,u.dot(d))
    def ring(y,cut):
        pts=[]
        for j,(x,z) in enumerate(outer):
            u,v=edge(outer[j-1],outer[j],outer[(j+1)%len(outer)])
            pts.append((x+u*cut,y,z+v*cut))
        return pts[::-1]
    a.loft([ring(.227,.031),ring(.189,0),ring(-.189,0),ring(-.227,.031)],'Patina')
    a.box((.432,0,.939),(.666,.624,.104),'Patina',.021,edge='Rust')
    a.box((.432,0,.899),(.747,.674,.031),'Oxide',.01,edge='Glaze')
    for s in (-1,1):
        for t in (-1,1):
            a.cyl((.432+s*.267,t*.266,.994),.022,.023,'Tarnish',6,.003)
    a.box((-.655,0,1.544),(.383,.513,.562),'Patina',.037,edge='Rust')
    a.box((-.655,0,1.281),(.331,.49,.038),'Glaze',.012)
    a.box((-.642,0,1.26),(.321,.407,.055),'Oxide',.009,edge='Glaze')
    a.box((-.651,0,1.229),(.273,.356,.025),'Filament',.007)
    a.box((-.807,-.026,1.143),(.074,.131,.223),'Rust',.018,edge='Glaze')
    a.cyl((-.812,-.027,1.041),.026,.144,'Glaze',10,.006)
    nut(a,(-.812,-.067,1.037),.026)
    a.box((-.811,-.031,.936),(.056,.116,.089),'Rafter',.007,edge='Glaze')
    a.box((-.68,-.031,.899),(.387,.236,.024),'Glaze',.01,edge='Rust')
    for s in (-1,1):
        with a.bind((.0,0,0),Matrix.Diagonal((1,-s,1))):
            a.box((-.097,-.236,1.616),(.494,.022,.09),'Rust',.009,edge='Glaze')
            a.box((-.097,-.25,1.616),(.357,.014,.049),'Oxide',.003)
            for x in (-.31,.119):pin(a,(x,-.249,1.615),.016)
            for i in range(4):a.box((-.225+.079*i,-.257,1.615),(.04,.003,.009),'Glaze')
            for x in (-.752,-.55):
                for z in (1.71,1.374):pin(a,(x,-.259,z),.015)
    a.box((.432,.238,1.335),(.347,.035,.532),'Patina',.02,edge='Glaze')
    for s in (-1,1):
        for t in (-1,1):nut(a,(.432+s*.143,.261,1.335+t*.217))
    a.disc((.431,-.233,1.547),.129,.077,'Tarnish',18,.011,edge='Rust')
    a.disc((.431,-.278,1.547),.097,.032,'Oxide',16,.006,edge='Glaze')
    pin(a,(.431,-.304,1.547),.047)
    a.disc((.431,-.235,1.143),.062,.056,'Glaze',12,.008,edge='Rust')
    pin(a,(.431,-.271,1.143),.036)

def spindle(a):
    axle=(.849,.046,1.49)
    a.cyl((.777,.046,1.49),.079,.413,'Oxide',14,.009,SIDE)
    a.box((.894,.04,.999),(.255,.424,.228),'Rafter',.032,edge='Rust')
    a.box((.894,.04,.906),(.34,.50,.051),'Patina',.01,edge='Glaze')
    with a.part('Wheel',axle) as w:
        # Revolve about X so the tread sits on the bearing in all views.
        w.lathe((0,0,0),[(.212,-.056),(.251,-.056),(.263,-.042),(.263,.036),(.25,.054),
             (.216,.054),(.203,.041),(.203,-.041)],'Rust',24,SIDE,loop=True)
        for t in circle(8):
            w.bar((0,0,0),(0,.224*sin(t),.224*cos(t)),.052,.044,'Oxide',.008,'Rust')
        w.cyl((0,0,0),.087,.171,'Rust',12,.017,SIDE,edge='Glaze')
        w.cyl((.101,0,0),.054,.058,'Rafter',8,.006,SIDE,edge='Glaze')
        w.cyl((.137,0,0),.029,.038,'Glaze',6,0,SIDE)
        nut(w,(.057,0,.226),.021,'Glaze',SIDE)
        w.cyl((.071,-.145,.192),.027,.073,'Glaze',10,.005,SIDE)
        w.cyl((.148,-.145,.192),.034,.112,'Soot',10,.004,SIDE,edge='Rust')
    a.cyl((.872,.044,1.091),.067,.184,'Rust',12,.008,SIDE,edge='Glaze')
    a.hoop(axle,.262,.011,'Soot',24,5,SIDE)
    # Belt travels on the inside of the crank.
    for sign in (-1,1):
        sloping(a,(.828,.046+sign*.261,1.496),(.828,.044+sign*.067,1.08),.018,'Soot',7)
    a.box((.641,.028,1.799),(.606,.446,.076),'Patina',.012,edge='Glaze')
    a.cyl((.62,.043,1.816),.078,.174,'Oxide',10,.008)

def spool(a,p,r,h,cloth='ToyLight',roll=False):
    a.cyl((p[0],p[1],p[2]+h*.513),r*.08,h*1.094,'Glaze',10)
    def winding(b):
        for z in (.058,.94):
            b.cyl((0,0,h*z),r,h*.116,'Rust',16,h*.024,edge='Glaze')
            b.cyl((0,0,h*z),r*.442,h*.131,'Rafter',16,h*.018,edge='Rust')
        b.cyl((0,0,h*.5),r*.853,h*.797,cloth,18,.003)
        for i in range(13):
            rot=Ry(.097*sin(i*1.64))@Rx(.071*cos(i*3.978))
            b.hoop((0,0,h*(.18+i*.052)),r*.841,r*(.047+.017*sin(i*2.35)),cloth,18,5,rot)
        # One visible diagonal crossing, tucked between two outer windings.
        for j in range(3):
            b.tube([(r*.87*sin(t),-r*.87*cos(t),h*(.154+j*.228+.07*(t+1.6)))
                    for t in [i*.236 for i in range(-7,8)]],r*.022,'Porcelain' if cloth=='ToyLight' else cloth,5)
    if roll:
        with a.part('Spool',p) as b:winding(b)
    else:
        with a.bind(p):winding(a)

def make_cloth(a):
    # Draped sheet as a continuous curved parameterisation. Every stitch and
    # frayed corner uses the same surface on both sides of the table edge.
    def at(u,l,d=0):
        spill=max(0,min(1,(l-.751)*3.2))
        x=-.622+u*.318+.013*sin(l*5.2)+spill*(.019*sin(8*u+l))
        fold=(.022*sin(10*u+3.1*l)+.009*cos(15*u-2*l))*(.19+.81*spill)
        if l<.764:
            return Vector((x,-l,.924+d+fold+.0029*cos(14*l+u*5)))
        if l<.853:
            t=pi*.5*(l-.764)/.089
            return Vector((x,-.764-sin(t)*(.073+d+fold),.851+cos(t)*(.073+d+fold)))
        return Vector((x,-.837-d-fold-.014*spill,.851-(l-.853)))
    def panel(u):return 1.316-.357*abs(u)+.016*sin(u*8.15)
    lengths=[-.421,-.351,-.21,-.073,-.026,.061,.161,.255,.391,.524,.614,.705,.743,.764,.779,.794,.812,.837,.853,.882]
    m=18
    verts=[]
    for i in range(-m,m+1):
        u=i/m
        for l in lengths:verts.append(at(u,l))
        for j in range(1,7):verts.append(at(u,.882+(panel(u)-.882)*j/6))
    n=len(lengths)+6
    faces=[]
    for i in range(2*m):
        for j in range(n-1):
            p=n*i+j
            faces.append((p,p+1,p+n+1,p+n))
    a.mesh(verts,faces,'ToyLight')
    a.mesh([v+Vector((0,.003,-.003)) for v in verts],[v[::-1] for v in faces],'ToyLight')
    def edge(u):return at(u,panel(u),.002)
    a.tube([edge(i/m) for i in range(-m,m+1)],.0078,'ToyLight',6)
    for i in range(-26,27):
        t=i/26
        p=edge(t)
        a.tube([p,p+Vector((.003*sin(i*3.1),-.006,-.013)),
            p+Vector((.008*sin(i*2.7),-.003,-.026-.01*sin(i*1.72)))],[.006,.0044,.001],'ToyLight',4)
    for s in (-1,1):
        a.tube([at(s,l) for l in lengths]+[edge(s)],.005,'ToyLight',5)
        def place(t,d=0):return at((2*t-1)*.74*s,.708+.314*t,d)
        a.tube([place(i/24,.004) for i in range(25)],.005,'Scar',6)
        for k in range(10):
            t=(.42+k)/10
            a.tube([at(((2*t-1)*.74+u*.043)*s,.708+.314*t-u*.022,.006+.006*(1-abs(u))) 
                    for u in (-1,0,1)],.008,'Scar',6)
    for k in range(8):
        y=.026+k*.056
        a.tube([at(-.048,y,.004),at(-.045,y+.02,.009),at(-.047,y+.038,.003)],.005,'Scar',5)

def feed(a):
    # Presser foot remains against the cloth. The fine needle runs through
    # the longitudinal notch and has a sliding upper shaft.
    x=-.645
    for s in (-1,1):
        a.tube([(x+s*.021,-.088,.957),(x+s*.021,-.066,.941),
            (x+s*.021,.021,.939),(x+s*.021,.064,.963)],.013,'Glaze',7)
    a.box((x,.056,.971),(.067,.038,.03),'Glaze',.006)
    a.cyl((x,.057,1.112),.019,.292,'Rust',10,.003)
    a.cyl((x,-.03,1.168),.039,.111,'Glaze',12,.007,edge='Rust')
    with a.part('Needle',(x,-.03,1.083)) as rod:
        rod.cyl((0,0,.048),.018,.132,'Silver',9,.004)
        rod.cyl((0,0,-.013),.028,.051,'Glaze',8,.004)
        rod.lathe((0,0,0),[(.001,-.156),(.007,-.131),(.008,-.064),(.011,-.014)],'Silver',9)
        rod.disc((0,-.029,-.006),.011,.023,'Tarnish',8)
    for x,z in [(-.636,1.967),(-.39,1.927),(.147,1.927)]:
        a.cyl((x,0,1.812),.046,.078,'Rust',10,.007,edge='Glaze')
        a.cyl((x,0,(z+1.814)*.5),.022,z-1.812,'Tarnish',10)
        a.cyl((x,0,z),.031,.03,'Glaze',10,.004)
    a.disc((-.633,-.268,1.538),.064,.066,'Rust',14,.009)
    a.disc((-.633,-.313,1.538),.04,.031,'Glaze',12,.005)
    a.tube([(.623,-.143,1.991),(.142,-.022,1.902),(-.391,-.021,1.905),(-.637,-.025,1.916),
            (-.66,-.251,1.773),(-.692,-.287,1.55),(-.686,-.296,1.514),(-.655,-.291,1.482),
            (-.623,-.26,1.345),(-.621,-.218,1.238),(-.637,-.064,1.029),(-.645,-.038,.929)],
           .0048,'ToyLight',5)

def tools_on_bench(a):
    with a.bind((.311,-.539,.8895),Rz(.21)):
        from loft11 import pattern
        pattern(a)
    for i in range(2):
        s=2*i-1
        with a.bind((.71,-.517,.892+.009*i),Rz(.305+s*.15)):
            a.profile([(-.061,-.008),(.253,-.009),(.194,.012),(-.064,.014)],(0,0,0),.009,
                      'Silver',Rx(pi/2))
            a.hoop((-.087,.018*s,0),.034,.009,'Oxide',14,6,I,.81)
            sloping(a,(-.057,.011*s,0),(-.015,.002*s,0),.012,'Rust',6)
    a.cyl((.71,-.517,.897),.015,.018,'Glaze',8)
    spool(a,(1.016,.516,.89),.112,.294,'Bunny')
    spool(a,(.747,.562,.89),.103,.246,'Scar')

def build(a):
    workbench(a,2.351,1.564,.86)
    for j in range(-2,3):pin(a,(.387*j,-.786,.76),.023)
    press(a)
    column(a)
    spindle(a)
    spool(a,(.62,.043,1.84),.263,.463,roll=True)
    make_cloth(a)
    feed(a)
    tools_on_bench(a)
