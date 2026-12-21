"""Заводные игрушки. Привязка механических узлов в clockwork, движения в Runtime/View."""
from math import *
from models.form import *
from models.ornament import skull,ghost

def helix(a,start,end,radius,wire,turns,m='Brassy',sides=6,density=11):
    p=Vector(start);v=Vector(end)-p
    u=v.normalized()
    x=v.cross(Vector((0,1,0)))
    if x.length<.0001:x=v.cross(Vector((0,0,1)))
    x.normalize();y=u.cross(x)
    n=ceil(density*turns)
    pts=[p+v*(i/n)+radius*(cos(i*turns*TAU/n)*x+sin(i*turns*TAU/n)*y) for i in range(n+1)]
    a.tube(pts,wire,m,sides)

def bolt(a,p,r,metal='Brassy',edge='Gilt'):
    a.disc(p,r,.67*r,metal,9,.14*r,edge)
    a.orb((p[0],p[1]-.28*r,p[2]),(.71*r,.34*r,.71*r),edge,8,4)

def star(a,p,r,m='Gilt'):
    ring=[(cos(pi/2+k*pi/5)*r*(.46 if k%2 else 1),sin(pi/2+k*pi/5)*r*(.46 if k%2 else 1)) for k in range(10)]
    a.profile(ring,p,.15*r,'Brassy')
    vs=[(p[0]+x,p[1]-.065*r,p[2]+z) for x,z in ring]+[(p[0],p[1]-.396*r,p[2])]
    a.mesh(vs,[(j,(j+1)%10,10) for j in range(10)],[m if j%2==0 else 'Burnish' for j in range(10)])

def fire_eye(a,r):
    a.orb((0,0,0),(r,.56*r,r),'Night',10,6)
    a.hoop((0,-r*.279,0),r*.841,.111*r,'Bronze',12,5)
    a.orb((0,-.55*r,0),(.466*r,.141*r,.499*r),'Blood',10,5)
    a.orb((0,-.629*r,0),(.31*r,.104*r,.32*r),'Hex',9,4)
    a.orb((.037*r,-.711*r,.056*r),(.152*r,.083*r,.155*r),'Filament',7,4)

def mouse(a,dress=None):
    # The belly follows a line of progressively wider elliptical cross sections towards the tail.
    rows=[
        (-.306,.02,.162,.024),(-.28,.071,.168,.044),(-.22,.10,.176,.072),(-.174,.122,.185,.102),
        (-.116,.138,.19,.127),(-.049,.151,.194,.144),(.042,.16,.198,.141),
        (.118,.151,.19,.135),(.174,.121,.185,.114),(.213,.079,.18,.079),(.231,.024,.18,.03)]
    with a.part("Back",(0,0,.174)) as b:
        with b.bind((0,0,-.174)):
            n=16
            hoops=[[(cos(q)*w,y,z-sin(q)*r) for q in circle(n)] for y,w,z,r in rows]
            mats=['ToyLight']
            for j in range(len(rows)-1):
                mats+=['ToyLight' if j==0 or (0<=i<8 if j==1 else 1<=i<7) else 'Denim' for i in range(n)]
            b.loft(hoops,mats+['Denim'])
            def row_at(y):
                for i,(p,q) in enumerate(zip(rows,rows[1:])):
                    if p[0]<=y<=q[0]:
                        f=(y-p[0])/(q[0]-p[0])
                        return [x+(t-x)*f for x,t in zip(p[1:],q[1:])]
                return rows[-1][1:]
            top=[(0,y,z+r+.001) for y,w,z,r in rows[1:]]
            b.tube(top,.0016,'Soot',4)
            for i in range(17):
                y=-.273+i*.0297
                w,z,r=row_at(y)
                b.tube([(-.011,y-.002,z+r-.001),(-.004,y,z+r+.0024),(.008,y,z+r+.003),(.012,y+.001,z+r-.002)],.00254,'Teddy',5)
            for s in (-1,1):
                # Sewn fabric joint along the boundary of the pale belly.
                pts=[(s*(w*.924+.0007),y,z-r*.3827) for y,w,z,r in rows[2:]]
                b.tube(pts,.002,'Thread',4)
                for i in range(13):
                    y=-.212+.034*i
                    w,z,r=row_at(y)
                    b.bar((s*(w*.906),y-.003,z-r*.44),(s*w*.962,y+.003,z-r*.311),.0044,.0042,'Teddy')
                with b.bind((.152*s,.077,.213),Rz(pi*.5*s)@Ry(-.38)):
                    b.box((0,0,0),(.095,.012,.08),'Honey',.004,edge='Teddy')
                    for i in (-1,0,1):
                        for side in (-1,1):
                            b.bar((.034*side,-.009,i*.024),(.059*side,-.002,i*.024+.003),.0035,.0044,'ToyLight')
                            b.bar((i*.029,-.009,.034*side),(i*.029+.003,-.003,.049*side),.0035,.0044,'ToyLight')
                if dress:dress.muzzle(b,s)
                with b.bind((s*.094,-.205,.218),Rz(s*.685)):
                    fire_eye(b,.0279)
                for i in range(2):
                    b.tube([(s*.047,-.266,.175-i*.009),(s*.095,-.287,.19-i*.016),
                        (.137*s,-.308,.197-i*.022),(.185*s,-.322,.187-i*.033)],
                        [.0047,.0041,.0036,.0021],'Soot',5)
                b.tube([(s*.013,-.304,.139),(s*.058,-.279,.14),(s*.09,-.231,.151),(s*.099,-.22,.165)],.0023,'Thread',5)
                for i in range(3):
                    b.bar((s*(.042+i*.014),-.292+i*.01,.137),(.048*s+s*i*.014,-.29+i*.01,.15),.005,.0046,'Thread')
                b.box((s*.016,-.277,.115),(.028,.024,.053),'Tooth',.004,Rx(.094),edge='ToyLight')
                with b.bind((s*.107,-.123,.266),Rz(s*.927)):
                    b.orb((0,.027,0),(.025,.049,.024),'Thread',8,5)
                    bolt(b,(0,0,0),.019)
            b.orb((0,-.302,.167),(.026,.023,.024),'Circus',10,6)
            b.orb((-.007,-.323,.174),.0041,'Edge',7,4)
            b.cyl((0,.042,.341),.039,.014,'Brassy',10,.003,edge='Gilt')
            b.cyl((0,.042,.352),.022,.013,'Bronze',10,.003)
            b.disc((0,.226,.139),.027,.023,'Brassy',10,.004,edge='Gilt')
        if dress:dress.mechanism(b)
        with b.part("Key",(0,.042,.176)) as w:
            if dress:dress.stem(w)
            w.cyl((0,0,.024),.014,.055,'Brassy',10,.002)
            w.cyl((0,0,.053),.019,.026,'Gilt',10,.003,edge='Brassy')
            w.box((0,0,.063),(.068,.023,.031),'Brassy',.004,edge='Gilt')
            for s in (-1,1):
                w.lathe((s*.045,0,.056),[(.027,-.012),(.041,-.012),(.044,-.009),(.044,.009),
                    (.041,.012),(.027,.012),(.024,.009),(.024,-.009)],'Brassy',14,Rx(pi/2),loop=True)
                w.hoop((s*.045,-.012,.056),.04,.002,'Gilt',16,4)
        for i,s in enumerate((-1,1)):
            with b.part("Ear"+str(i),(s*.114,-.115,.091)) as ear:
                with ear.bind((.048*s,0,.052),Rz(s*.525)@Ry(.534*s)@Rx(-.228)):
                    if dress:dress.shell(ear)
                    else:
                        ear.orb((0,0,0),(.078,.029,.098),'Denim',14,8)
                        ear.orb((0,-.018,0),(.069,.016,.083),'Scar',14,6)
                    ear.hoop((0,-.014,0),.072,.0076,'Denim',18,5,ratio=1.217)
                    for q in circle(12):
                        ear.bar((.075*cos(q),-.011,.091*sin(q)),(.058*cos(q),-.027,.074*sin(q)),.0037,.0042,'Teddy')
            for j,(y,x) in enumerate([(-.137,.093),(.109,.115)]):
                with b.part("Leg"+str(i+j*2),(s*x,y,-.079)) as leg:
                    if dress:dress.sleeve(leg,s)
                    leg.orb((-s*.009,0,.009),.025,'Bronze',8,5)
                    leg.cyl((s*.018,0,0),.014,.015,'Brassy',9,.003,Ry(pi/2),edge='Gilt')
                    helix(leg,(0,0,-.007),(.013*s,-.009,-.057),.013,.0058,2.81,'Brassy',5,9)
                    with leg.part("Foot",(.014*s,-.009,-.061)) as foot:
                        if dress:dress.paw(foot)
                        foot.orb((0,-.006,-.013),(.036,.039,.021),'ToyLight',9,5,power_z=.77)
                        for k in (-1,0,1):
                            foot.orb((k*.017,-.031,-.018),(.012,.017,.014),'ToyLight',7,4)
        with b.part("Tail",(0,.229,-.031)) as tail:
            if dress:return dress.cable(tail)
            tail.tube([(0,0,0),(.045,.056,-.014),(.112,.095,-.051),(.193,.097,-.104),
                (.233,.056,-.129),(.251,-.051,-.13),(.197,-.14,-.13)],[.016,.014,.013,.012,.011,.01,.01],'Circus',7)
            tail.cyl((.19,-.144,-.128),.014,.029,'Brassy',9,.002,Rx(pi/2)@Ry(-.641),edge='Gilt')

def boot(a,s,dress=None):
    if dress:dress.shoe(a,s)
    else:a.cyl((0,0,-.049),.038,.229,'Iron',9,.006,edge='Tarnish')
    a.cyl((0,0,-.182),.07,.15,'Coal',10,.012,edge='Iron')
    for z in (-.126,-.23):
        a.cyl((0,0,z),.081,.029,'Iron',10,.005,edge='Tarnish')
    a.orb((0,-.043,-.234),(.094,.142,.077),'Coal',12,6,power_z=.75,power_x=.78)
    a.orb((0,-.116,-.246),(.095,.092,.063),'Brassy',10,6,power_z=.72,power_x=.8)
    a.lathe((0,-.055,0),[(.089,-.311,.139),(.101,-.296,.154),(.099,-.269,.154),(.092,-.261,.139)],'Tarnish',12)
    for i in range(2):
        with a.bind((s*.068,-.018,-.158-i*.051),Rz(pi*.47*s)):
            bolt(a,(0,0,0),.014)

def section(a,x,y,r,metal):
    a.tube([x,y],r,metal,9)
    v=Vector(y)-Vector(x)
    for t in (.11,.92):
        a.cyl(Vector(x)+t*v,r*1.17,r*.55,'Iron',9,r*.081,v.to_track_quat('Z','Y').to_matrix(),'Tarnish')

def drum(a):
    n=24
    # Dome bottom, short front wall, sloping drum head. The zigzag follows the curved brass shell.
    rings=[]
    for r,z,slope in [( .245,-.216,.092),(.276,-.183,.092),(.288,.174,.323),(.271,.19,.323)]:
        rings.append([(r*cos(v),r*sin(v),z+slope*r*sin(v)) for v in circle(n)])
    a.loft(rings,'Circus')
    ring=Rx(.314)
    a.cyl((0,0,-.19),.291,.051,'Brassy',n,.009,Rx(.091),edge='Gilt')
    a.cyl((0,0,.174),.302,.053,'Brassy',n,.009,ring,edge='Gilt')
    a.cyl((0,0,.197),.278,.012,'ToyLight',n,.004,ring,edge='Porcelain')
    a.hoop((0,0,.205),.253,.0034,'Teddy',22,4,rot=ring)
    us=[]
    for j in range(17):
        angle=j*TAU/16-pi/2
        y=.29*sin(angle)
        z=-.012+y*.169+(.058 if j%2==0 else -.054)
        us.extend([(.29*cos(angle),y,z+w) for w in (-.039,.039)])
    a.mesh(us,[(j,j+2,j+3,j+1) for j in range(0,32,2)],'ToyLight')
    for q in (-.56,.56,1.66,-1.66):
        with a.bind((.29*sin(q),-.29*cos(q),0),Rz(q)):
            z=-.29*cos(q)
            low=-.16+.092*z;high=.14+.32*z
            a.cyl((0,0,(low+high)*.5),.008,high-low,'Brassy',7)
            for i in (0,1):
                a.cyl((0,0,high-.025 if i else low+.02),.023,.046,'Brassy',8,.004,edge='Gilt')
                a.cyl((0,0,high if i else low),.014,.042,'Bronze',8)
    a.box((0,.284,.024),(.198,.027,.222),'Night',.011,edge='Tarnish')
    for s in (-1,1):
        a.box((s*.098,.299,.024),(.031,.029,.242),'Brassy',.006,edge='Glaze')
        a.box((0,.299,s*.108+.024),(.197,.029,.03),'Brassy',.005,edge='Glaze')
        for k in (-1,0,1):
            a.disc((s*.093,.316,.024+.099*k),.012,.013,'Gilt',7,.003,edge='Bronze')
    helix(a,(0,.301,-.073),(0,.301,.12),.046,.014,3.54,'Brassy',6,11)

def drummer(a,dress=None):
    for i,s in enumerate((-1,1)):
        with a.part("Boot"+str(i),(s*.124,0,.311)) as b:boot(b,s,dress)
        if dress:dress.stroke(a,s,i)
    with a.part("Kettle",(0,0,.541)) as b:
        drum(b)
        if dress:dress.kettle(b)
        for i,s in enumerate((-1,1)):
            with b.part("Arm"+str(i),(s*.298,.002,.091)) as upper:
                upper.cyl((0,0,0),.082,.071,'Brassy',12,.013,Ry(pi/2),edge='Gilt')
                upper.orb((s*.028,0,0),.056,'Iron',10,6)
                elbow=(s*.119,-.042,-.144)
                section(upper,(s*.025,0,0),elbow,.043,'Cap')
                with upper.part('Elbow',elbow) as fore:
                    if dress:dress.piston(fore,s)
                    fore.orb((0,0,0),.05,'Tarnish',10,6)
                    with fore.bind((s*.042,0,0),Rz(pi*.5*s)):bolt(fore,(0,0,0),.041)
                    wrist=(s*.018,-.071,-.154)
                    section(fore,(0,0,0),wrist,.054,'Cap')
                    with fore.part('Stick',wrist) as hand:
                        if dress:dress.mallet(hand,s)
                        hand.orb((0,-.015,0),(.068,.073,.067),'Coal',10,6)
                        for j in range(4):
                            hand.orb((s*(.042-j*.023),-.041,-.015),(.017,.048,.045),'Soot',8,5,Rx(.55))
                        hand.orb((-.061*s,-.042,.006),(.029,.044,.026),'Coal',8,5,Ry(.31*s))
                        hand.tube([(.043*s,.086,.009),(0,-.018,.001),(-.116*s,-.336,-.038)],[.017,.02,.026],'Elm',9)
                        hand.orb((-.116*s,-.336,-.038),.064,'Porcelain',11,7)
                        hand.disc((-.116*s,-.397,-.038),.017,.011,'Scar',8,.003)
        b.cyl((0,.061,.253),.087,.116,'Brassy',12,.01,edge='Burnish')
        with b.part('Head',(0,.031,.318)) as h:
            if dress:dress.mask(h)
            with h.bind((0,0,.12)):
                h.orb((0,0,.007),(.162,.143,.152),'Porcelain',16,10)
                h.orb((0,-.053,-.031),(.147,.106,.091),'ToyLight',14,8)
                for i,s in enumerate((-1,1)):
                    with h.bind((s*.068,-.129,.018),Rz(.374*s)):
                        fire_eye(h,.036)
                    with h.bind((.142*s,0,.01),Rz(pi*.5*s)):
                        h.disc((0,-.008,0),.035,.029,'Brassy',10,.005,edge='Gilt')
                        h.disc((0,-.021,0),.021,.011,'Burnish',10,.003)
                    with h.bind((s*.101,-.112,-.039),Rz(.492*s)):
                        h.disc((0,0,0),.033,.012,'Circus',12,.003)
                        bolt(h,(0,-.007,0),.012)
                h.orb((0,-.148,-.011),(.02,.016,.018),'Cherry',8,5)
                h.orb((0,-.145,-.067),(.104,.015,.037),'Night',12,7,power_z=.611)
                for j in range(-4,5):
                    h.box((.022*j,-.17+.00116*j*j,-.058+.00116*j*j),(.021,.016,.024),'Tooth',.002,
                        Rz(.173*j),edge='ToyLight')
                h.tube([(0,.139,.058),(0,.142,-.02),(.008,.127,-.065),(.01,.098,-.101)],.0024,'Thread',4)
            with h.part("Jaw",(0,-.011,.052)) as jaw:
                jaw.orb((0,-.041,-.022),(.117,.109,.046),'Porcelain',12,6)
                for j in range(-4,5):
                    jaw.box((.022*j,-.159+.00116*j*j,-.021+.00116*j*j),(.021,.016,.024),'Ivory',.002,Rz(.173*j),edge='ToyLight')
            # Tilted shako and a swept scarlet plume made of individual tufts.
            with h.bind((0,.017,.219),Ry(.334)@Rx(-.09)):
                h.lathe((0,0,0),[(.147,-.01),(.154,0),(.172,.168),(.169,.192),(.15,.202)],'Cap',18)
                h.cyl((0,0,.012),.164,.036,'Coal',18,.007,edge='Tarnish')
                h.cyl((0,0,.188),.174,.012,'Glaze',18,.003)
                h.orb((0,-.127,.002),(.172,.106,.016),'Coal',16,5,Rx(.131),.51,.828)
                star(h,(0,-.168,.111),.065)
                h.cyl((0,0,.214),.047,.031,'Brassy',10,.007,edge='Gilt')
                if dress:return dress.plume(h)
                for i,q in enumerate(circle(13)):
                    h.tube([(.027*cos(q),.027*sin(q),.221),(.044*cos(q),.044*sin(q),.307),
                        (.072*cos(q),.071*sin(q),.357-.019*abs(cos(q))),(.078*cos(q),.074*sin(q),.38-.02*abs(cos(q)))],
                        [.01,.017,.019,.006],'Cherry' if i%3 else 'Circus',5)
                h.lathe((0,0,0),[(.021,.219),(.044,.297),(.066,.35),(.042,.378)],'Cherry',10)

def grin(a,width,spiked=True):
    # Curved, asymmetric grin follows an ellipsoid. Two spaced rows of ivory teeth.
    ring=[];n=12
    for i in range(n+1):
        u=(i-n*.5)/(n*.5)
        x=width*u;y=width*(.39*u*u-.087)
        ring.extend([(x,y,-width*(.469-.527*u*u)),(x,y,width*(.18+.126*u*u))])
    a.mesh(ring,[(i,i+2,i+3,i+1) for i in range(0,n*2,2)],'Night')
    a.tube(ring[::2],width*.048,'Thread',5)
    a.tube(ring[1::2],width*.05,'Thread',5)
    for i in range(n):
        low,high,lowB,highB=(Vector(x) for x in ring[i*2:i*2+4])
        inset=Vector((0,-width*.017,0))
        up=(high+highB-low-lowB)*.5
        a.mesh([high+inset,highB+inset,(high+highB)*.5+inset-up*(.476 if i%2 else .401)],[(2,1,0)],'Tooth')
        a.mesh([low+inset,lowB+inset,(low+lowB)*.5+inset+up*(.404 if i%2 else .35)],[(0,1,2)],'Ivory')

def jester_box(a,dress=None):
    if dress:dress.trunk(a)
    w=.887;d=.765
    a.box((0,0,.189),(w,d,.09),'Coal',.02,edge='Bronze')
    for s in (-1,1):
        a.box((0,.363*s,.514),(w,.078,.646),'Jester',.015,edge='Thread')
        a.box((.406*s,0,.514),(.078,d,.646),'Jester',.012,edge='Thread')
        for z in (.206,.82):
            a.box((0,.374*s,z),(w,.076,.031),'Brassy',.005,edge='Tarnish')
            a.box((.418*s,0,z),(.067,d,.031),'Brassy',.005,edge='Tarnish')
        with a.bind((0,-.409*s,.509),Rz(pi if s<0 else 0)):
            for k in (-1,0,1):
                a.profile([(0,.212 if k else .244),(-.097,0),(0,-.212 if k else -.244),(.097,0)],
                    (k*.21,0,0),.012,'Porcelain' if k else 'Circus')
        for i in (-1,1):
            a.box((.421*s,i*.377,.503),(.048,.076,.626),'Tarnish',.009,edge='Brassy')
            for z in (.251,.775):
                a.box((s*.399,i*.371,z),(.123,.14,.121),'Brassy',.019,edge='Gilt')
                with a.bind((s*.398,i*.431,z),Rz(pi if i==1 else 0)):
                    bolt(a,(0,0,0),.047)
    a.box((0,0,.262),(.786,.658,.063),'Night')
    a.cyl((0,0,.654),.255,.317,'Night',13)
    for j in range(4):
        s=(-1,1)[j%2]
        with a.part("Wheel"+str(j),(s*.283,.337*(1 if j<2 else -1),.1216)) as wheel:
            if dress:
                dress.wheel(wheel,s)
                continue
            wheel.cyl((0,0,0),.124,.142,'Coal',16,.012,Rx(pi/2),edge='Tarnish')
            for k in (-1,1):
                wheel.disc((0,k*.068,0),.063,.044,'Brassy',11,.009,edge='Gilt')
                wheel.orb((0,k*.083,0),(.041,.032,.041),'Gilt',8,5)
    with a.part('Crank',(.446,.069,.616)) as crank:
        crank.cyl((.022,0,0),.081,.063,'Brassy',10,.011,Ry(pi/2),edge='Gilt')
        crank.tube([(.047,0,0),(.125,0,0),(.14,0,-.018),(.153,0,-.108),(.174,0,-.131),(.285,0,-.131)],.021,'Brassy',7)
        crank.orb((.298,0,-.131),.079,'Circus',12,7)
        crank.orb((.324,-.062,-.104),(.012,.009,.015),'Bunny',7,4)
    for x in (-.26,.26):a.cyl((x,.379,.832),.034,.137,'Brassy',10,.004,Ry(pi/2))
    with a.part('Cover',(0,.369,.833)) as lid:
        with lid.bind(rot=Rx(-1.929)):
            if dress:dress.lid(lid)
            lid.box((0,-.366,.029),(.908,.814,.073),'Jester',.015,edge='Tarnish')
            lid.box((0,-.364,-.011),(.837,.734,.017),'Thread',.007,edge='Brassy')
            for s in (-1,1):
                for i in (0,-1):
                    lid.box((.381*s,i*.683-.031,.031),(.153,.132,.076),'Brassy',.011,edge='Gilt')
    with a.part('Spring',(0,0,.792)) as coil:
        helix(coil,(0,0,0),(0,0,.81),.174,.043,3.126,'Iron',8,12)

def glove(a,s):
    a.cyl((0,0,.018),.146,.147,'Cherry',12,.016,edge='Gilt')
    for z in (.084,-.057):
        a.cyl((0,0,z),.148,.019,'Brassy',12,.004)
    bolt(a,(0,-.145,.017),.029)
    a.orb((0,-.035,-.166),(.14,.099,.149),'Porcelain',11,7,power_z=.8)
    for j in range(3):
        length=.116 if j==1 else .098
        x=(j-1)*s*.088
        with a.part("Digit"+str(j),(x,-.062,-.247+abs(j-1)*.025)) as part:
            part.orb((0,0,0),.047,'ToyLight',8,5)
            part.tube([(0,0,0),(.115*x,-.041,-length*.48),(.18*x,-.096,-length),
                (.231*x,-.175,-length-.019),(.251*x,-.227,-length+.027)],[.045,.046,.041,.039,.036],'Porcelain',7)
            part.orb((x*.185,-.102,-length),.045,'ToyLight',8,4)
            part.orb((x*.25,-.223,-length+.024),.036,'Porcelain',8,4)
    with a.part('Thumb',(-.109*s,-.054,-.138)) as thumb:
        thumb.orb((0,0,0),.05,'ToyLight',7,5)
        thumb.tube([(0,0,0),(-.077*s,-.061,-.027),(-.082*s,-.131,-.085),(-.054*s,-.195,-.109)],
            [.052,.051,.041,.038],'Porcelain',7)
        thumb.orb((-.054*s,-.195,-.109),.038,'ToyLight',8,4)

def jester(a,dress=None):
    jester_box(a,dress)
    for i,s in enumerate((-1,1)):
        if dress:
            dress.arm(a,s,str(i))
            continue
        with a.part("Upper"+str(i),(.324*s,0,1.731)) as up:
            up.cyl((0,0,0),.123,.096,'Brassy',13,.018,Ry(pi/2),edge='Gilt')
            section(up,(s*.041,0,0),(s*.377,0,0),.071,'Iron')
            up.cyl((s*.308,0,0),.086,.092,'Brassy',11,.007,Ry(pi/2),edge='Tarnish')
        with a.part("Lower"+str(i),(.701*s,0,1.731)) as low:
            low.orb((0,0,0),.092,'Tarnish',10,6)
            low.disc((0,-.048,0),.049,.101,'Brassy',10,.007,edge='Gilt')
            section(low,(0,0,-.034),(0,0,-.361),.069,'Iron')
            low.cyl((0,0,-.235),.088,.151,'Brassy',11,.014,edge='Gilt')
        with a.part("Palm"+str(i),(.701*s,0,1.37)) as hand:
            glove(hand,s)
    with a.part("Torso",(0,0,1.566)) as u:
        if dress:dress.frill(u)
        u.lathe((0,0,0),[(.136,-.022),(.293,.054,.192),(.349,.241,.224),(.291,.299,.199)],
            'Cherry',14)
        u.cyl((0,0,.009),.207,.069,'Tarnish',13,.009,edge='Brassy')
        for s in (-1,1):
            u.profile([(-.218,.183),(.008,-.064),(.179,.174)],(s*.129,-.205,.047),.03,
                      'Cherry' if s==1 else 'Jester',Rz(.246*s))
            u.orb((s*.131,-.233,-.034),.048,'Brassy',9,6)
        rings=[]
        for r,z in [(.138,.28),(.354,.218),(.354,.311),(.13,.351)]:
            rings.append([(r*cos(q),r*sin(q),z+(.038 if i%2 else -.038)*r/.354) for i,q in enumerate(circle(44))])
        u.loft(rings,'Porcelain',loop=True)
        for q in circle(22):
            u.bar((.152*cos(q),.152*sin(q),.333),(.344*cos(q),.344*sin(q),.263),.022,.028,'ToyLight',.006)
        with u.part('Face',(0,-.04,.532)) as h:
            if dress:dress.grin(h)
            h.orb((0,0,0),(.266,.244,.248),'Porcelain',16,11)
            for s in (-1,1):
                with h.bind((s*.108,-.212,.032),Rz(.395*s)):
                    h.profile([(-.072,0),(-.035,.13),(.056,.067),(.072,.01),(.052,-.066),(.02,-.102)],
                        (0,-.017,.012),.019,'Coal',Ry(.114*s))
                    fire_eye(h,.059)
                    h.tube([(s*.065,-.063,.053),(-s*.013,-.064,.027),(-s*.056,-.053,.021)],.012,'Thread',5)
            h.orb((0,-.252,-.015),(.064,.062,.059),'Circus',12,7)
            h.orb((-.017,-.306,.002),.012,'Bunny',8,5)
            if not dress:
                with h.bind((0,-.208,-.111),Rx(.302)):grin(h,.199)
            with h.part('Chin',(0,-.002,-.109)) as chin:
                if dress:dress.lower(chin)
                chin.orb((0,-.046,-.081),(.168,.146,.069),'Porcelain',13,6)
            h.lathe((0,.029,0),[(.264,.082,.231),(.253,.133,.237),(.18,.22,.187),(.083,.254)],'Jester',15,Rx(-.204))
            h.hoop((0,.019,.099),.252,.011,'Brassy',16,5,Rx(-.203),.902)
            for i,s in enumerate((-1,1)):
                with h.part("Cap"+str(i),(s*.125,.023,.187)) as cap:
                    if dress:dress.seam(cap,s)
                    cap.tube([(0,0,0),(.082*s,.01,.101),(.184*s,.009,.194),(.278*s,0,.203),
                        (.374*s,-.02,.108),(.438*s,-.036,-.007),(.45*s,-.048,-.089)],
                        [.144,.148,.137,.119,.084,.049,.021],'Cherry' if i else 'Jester',10)
                    with cap.part("Bell",(.45*s,-.048,-.097)) as bell:
                        if dress:dress.chime(bell,s)
                        bell.orb((0,0,-.062),.09,'Brassy',11,6)
                        bell.cyl((0,0,-.067),.095,.015,'Gilt',11,.003,Ry(.31*s))
                        bell.disc((0,-.078,-.087),.018,.021,'Night',8)
                        bell.bar((0,-.082,-.087),(.01*s,-.053,-.133),.007,.008,'Night')

def twist(a,s,points,r=.032,metal='Brassy'):
    pts=[(x*s,y,z) for x,y,z in points]
    rr=[r*(.94+.23*sin(i*2.7/len(pts))) for i in range(len(pts))]
    rr[-1]=r*.36
    a.tube(pts,rr,metal,6)
    a.tube([(x,y-r*.88,z+r*.32) for x,y,z in pts],r*.23,'Gilt',5)

def prize(a,dress=None):
    if dress:dress.inlay(a)
    w=.613;d=.421
    a.box((0,0,.082),(1.226,.832,.146),'VioletWood',.027,edge='Thread')
    a.box((0,0,.169),(1.157,.732,.062),'Night',.021)
    for s in (-1,1):
        for i in range(5):
            z=.176+i*.109
            x=.609-.049*sin(i*.777)
            a.box((0,d*s,z),(x*2,.082,.1095),'VioletWood',.011,edge='Thread')
            a.box((x*s,0,z),(.096,.851,.1095),'Purple' if i%2 else 'VioletWood',.011,edge='Thread')
        for q in (-1,1):
            a.tube([(x*s,.431*q,z) for x,z in [(.623,.083),(.598,.181),(.562,.311),(.563,.479),(.608,.684)]],
                 [.068,.041,.045,.042,.053],'Brassy',6)
            a.box((.606*s,.432*q,.076),(.174,.159,.152),'Brassy',.017,edge='Gilt')
            with a.bind((.603*s,.501*q,.077),Rz(pi if q==1 else 0)):bolt(a,(0,0,0),.032,'Tarnish')
        with a.bind((.631*s,0,.415),Rz(s*pi/2)):
            ghost(a,(0,0,0),.224,'Frost')
            for j in (-1,1):
                star(a,(j*.252,.005,.113 if s*j>0 else -.031),.041)
                a.orb((j*.237,0,.17),.01,'Glow',6,4)
            twist(a,1,[(-.281,-.008,-.197),(-.222,-.01,-.156),(-.017,-.01,-.207),(.138,-.01,-.173),(.222,-.01,-.148),(.259,-.01,-.106),(.231,-.01,-.071),(.174,-.01,-.097)],.021)
        twist(a,s,[(.079,-.498,.159),(.146,-.498,.228),(.202,-.497,.231),(.334,-.494,.178),
             (.426,-.49,.18),(.492,-.491,.222),(.5,-.491,.305),(.461,-.491,.356),
             (.382,-.491,.35),(.362,-.491,.31),(.388,-.491,.27),(.413,-.491,.294)],.029)
        a.box((0,.421*s,.652),(1.312,.114,.057),'Brassy',.009,edge='Tarnish')
        a.box((.604*s,0,.653),(.107,.84,.057),'Brassy',.009,edge='Tarnish')
        a.box((0,.428*s,.696),(1.283,.092,.032),'Rim1',.005)
        a.box((.607*s,0,.696),(.081,.884,.032),'Rim1',.005)
        a.cyl((.354*s,.448,.713),.052,.199,'Brassy',10,.012,Ry(pi/2),edge='Gilt')
    with a.part("Clasp",(0,-.483,.69)) as lock:
        if dress:dress.clasp(lock)
        shape=[(-.134,-.036),(-.094,-.004),(.094,-.004),(.134,-.039),(.134,-.221),(0,-.316),(-.134,-.221)]
        lock.profile(shape,(0,0,0),.073,'Brassy')
        lock.profile([(x*.8,(z+.142)*.791-.142) for x,z in shape],(0,-.043,0),.017,'Coal')
        for q in (-1,1):
            for z in (-.037,-.218):bolt(lock,(q*.109,-.044,z),.016,'Tarnish')
        lock.disc((0,-.055,-.119),.046,.009,'Rim1',11)
        lock.profile([(-.018,-.133),(-.038,-.213),(.038,-.213),(.018,-.133)],(0,-.053,0),.007,'Rim1')
        lock.profile([(-.041,0),(0,.049),(.041,0),(0,-.049)],(0,-.042,-.287),.028,'Gilt')
    with a.part('Cover',(0,.421,.714)) as lid:
        with lid.bind((0,-.421,0)):
            if dress:dress.lining(lid)
            lid.box((0,0,.043),(1.377,.983,.086),'VioletWood',.013,edge='Brassy')
            lid.box((0,0,-.002),(1.114,.751,.023),'Thread',.015,edge='Tarnish')
            for j in range(4):
                lid.box((0,0,.125+j*.082),(1.29-j*.129,.914-j*.127,.088),'VioletWood',.016,edge='Thread')
            for s in (-1,1):
                for i in (-1,1):
                    pts=[(s*x,(y-.021)*i,z) for x,y,z in [(.616,.489,.05),(.557,.417,.171),(.42,.29,.315),
                        (.382,.251,.426),(.438,.231,.513),(.53,.235,.518),(.606,.25,.449),
                        (.583,.266,.361),(.516,.277,.344),(.473,.272,.391),(.514,.272,.427)]]
                    lid.tube(pts,[.062,.054,.047,.048,.045,.043,.039,.037,.036,.031,.013],'Brassy',7)
                    lid.tube([(x,y+.038*i,z+.017) for x,y,z in pts],.011,'Gilt',5)
                    bolt(lid,(s*.592,i*.498,.052),.026,'Tarnish')
                twist(lid,s,[(.516,-.483,.097),(.437,-.475,.1),(.302,-.438,.107),(.256,-.414,.161),
                    (.278,-.409,.229),(.353,-.411,.251),(.391,-.431,.212),(.392,-.44,.15),(.331,-.446,.15),(.325,-.446,.182)],.026)
                lid.tube([(s*.274,-.471,.036),(s*.276,-.494,-.056),(s*.25,-.511,-.134)],[.039,.028,.002],'Tooth',8)
            skull(lid,(0,-.467,.184),.165,'Porcelain','Rim1')
    with a.part('Shine',(0,0,.421)) as shine:
        if dress:dress.glow(shine)
        else:shine.orb((0,0,0),(.52,.338,.186),'Rim1',14,7)

def build(make):
    make('Mouse','Щёлка','Фабрика-игрушек/Монстры/Щёлка','Стёганый корпус, шов по спинке, латки по бокам, два зуба, пружинки и отдельные чашечки ушей. Высота 45 см до верха ключа.',
         'Ключ заводится и делает два щелчка перед укусом. В прыжке лапы распрямлены, при промахе тело переворачивается.',
         'Проверить уши на звук, распрямление четырёх пружин, переворот и возвращение на опоры.',mouse)
    make('Drummer','Грохотун','Фабрика-игрушек/Монстры/Грохотун','Игрушечный солдатик с кивером, жестяным барабаном, латунными обручами и зигзагом из ткани. Пружина видна через прямоугольное окно.',
         'Марш на шарнирных ботинках, наклон, работа нижней челюсти и обеих палочек в ритме тревоги. Высота 1,45 м.',
         'Проверить синхронный взмах, касание пола и попадание в пружину сзади.',drummer)
    make('Jester','Сюрпризник','Фабрика-игрушек/Монстры/Сюрпризник','Потёртая музыкальная шкатулка с тремя ромбами. Клоун с полотняным воротником, рукавами на выдвижных стержнях и бубенцами на колпаке.',
         'Два состояния роста. Закрытая крышка на уровне 90 см. Раскрытый клоун достигает 2,6 м. Есть раздельное управление зацепом и хлопком.',
         'Проверить крышку, вращение рукоятки, обхват, длину захвата, доступ к пружине и погружение при гибели.',jester)
    make('Prize','Сундук с призраком','Сундуки-вариант-4','Четвёртый вариант. Изогнутые стенки, золотые завитки, резной череп, два клыка и голубой призрак. Редкость меняет огни глазниц, щель и замочную скважину.',
        'Отдельные оси крышки, замка и свечения. Подскок, раскрытие и две версии исчезновения.',
        'Проверить видимость ключа, положение индикатора и подсветку предмета при открытии.',prize)
