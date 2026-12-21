"""1.1 • Spring box, articulated mittens, folding bell caps and moving jaw."""
from math import sin,cos,pi
from mathutils import Vector
from models.form import I,Rx,Ry,Rz,circle
from monsters import bolt


def trunk(a):
    for s in (-1,1):
        for j in range(5):
            y=(j-2)*.141
            a.box((s*.442,y,.513),(.014,.136,.541),'Jester',.004,edge='Thread')
        # Fine beading over the worn edge of the painted diamond panels.
        for j in (-1,0,1):
            h=.211 if j else .242
            path=[(j*.21+x,.417*s,.51+z) for x,z in [(0,h),(-.097,0),(0,-h),(.097,0),(0,h)]]
            a.tube(path,.0047,'Bronze',5)
        for t in (-1,1):
            for z in (.252,.776):
                a.cyl((s*.459,t*.366,z),.035,.035,'Bronze',9,.006,Ry(pi*.5),edge='Gilt')
                a.cyl((s*.473,t*.366,z),.02,.022,'Brassy',9,.005,Ry(pi*.5),edge='Gilt')
            a.cyl((s*.283,t*.337,.19),.064,.108,'Tarnish',10,.006,edge='Bronze')
    a.cyl((0,0,.785),.244,.065,'Iron',16,.011,edge='Brassy')
    a.hoop((0,0,.818),.218,.014,'Bronze',17,6,I)
    for q in circle(12):
        a.cyl((.228*cos(q),.228*sin(q),.818),.013,.018,'Brassy',7,.003,edge='Gilt')


def wheel(b,s):
    b.cyl((0,0,0),.122,.13,'Coal',20,.009,Rx(pi/2),edge='Tarnish')
    for t in (-1,1):
        b.hoop((0,t*.059,0),.099,.009,'Iron',16,5)
        b.disc((0,t*.068,0),.067,.037,'Brassy',12,.007,edge='Gilt')
        b.orb((0,t*.077,0),(.043,.029,.043),'Bronze',10,5)
        for q in circle(5):
            b.disc((.081*cos(q),t*.064,.081*sin(q)),.008,.012,'Bronze',6)
    for q in circle(10):
        with b.bind(rot=Ry(q)):
            b.box((0,0,.119),(.012,.097,.005),'Tarnish',.001)


def lid(a):
    for j in (-2,-1,0,1,2):
        a.box((j*.174,-.36,.063),(.171,.769,.012),'Jester',.005,edge='Thread')
    for s in (-1,1):
        a.box((s*.392,-.369,-.019),(.031,.69,.006),'Bronze',.002)
        for y in (-.009,-.72):
            a.cyl((s*.382,y,.062),.026,.028,'Bronze',8,.004,edge='Gilt')
    a.box((0,-.725,-.018),(.794,.033,.007),'Tarnish',.002)


def arm(a,s,i):
    # Only the smooth barrels change length; end caps, collars and knuckles remain round.
    pivot=(.324*s,0,1.731)
    joint=(.701*s,0,1.731)
    with a.part("Upper"+i,pivot) as b:
        b.tube([(0,0,0),(s*.185,0,0),(s*.377,0,0)],[.071,.067,.059],'Iron',11)
    with a.part("Socket"+i,pivot) as b:
        b.cyl((0,0,0),.123,.096,'Brassy',13,.018,Ry(pi/2),edge='Gilt')
        b.orb((s*.021,0,0),.115,'Iron',12,7)
        b.cyl((.126*s,0,0),.083,.121,'Tarnish',10,.007,Ry(pi/2),edge='Burnish')
        b.cyl((.183*s,0,0),.086,.026,'Bronze',10,.005,Ry(pi/2),edge='Gilt')
    with a.part("UpperBand"+i,(s*.599,0,1.731)) as b:
        b.cyl((0,0,0),.082,.054,'Brassy',11,.007,Ry(pi/2),edge='Gilt')
        b.cyl((s*.037,0,0),.071,.011,'Tarnish',11,.002,Ry(pi/2),edge='Gilt')
    with a.part("Lower"+i,joint) as b:
        b.tube([(0,0,0),(0,0,-.183),(0,0,-.361)],[.062,.069,.074],'Iron',11)
    with a.part("Elbow"+i,joint) as b:
        b.orb((0,0,0),.096,'Tarnish',12,7)
        b.cyl((0,0,-.098),.08,.063,'Bronze',11,.009,edge='Tarnish')
        for t in (-1,1):
            b.disc((0,.086*t,0),.056,.036,'Brassy',11,.006,edge='Gilt')
            b.disc((0,.105*t,0),.028,.012,'Burnish',7,.003,edge='Gilt')
    with a.part("LowerBand"+i,(s*.701,0,1.486)) as b:
        b.cyl((0,0,0),.088,.128,'Brassy',11,.014,edge='Gilt')
        b.cyl((0,0,.063),.083,.025,'Iron',11,.004,edge='Tarnish')
    with a.part("Palm"+i,(s*.701,0,1.37)) as hand:
        palm(hand,s)


def palm(a,s):
    a.lathe((0,0,0),[(.132,-.068),(.146,-.049),(.155,.008),(.15,.065),
                      (.137,.093)],'Circus',14)
    for z in (.084,-.057):
        a.cyl((0,0,z),.15,.019,'Brassy',14,.004,edge='Gilt')
    for q in circle(6):
        with a.bind(rot=Rz(q)):
            bolt(a,(0,-.15,.016),.021)
    a.orb((0,-.035,-.166),(.14,.099,.149),'Porcelain',12,8,power_z=.82)
    for j in range(3):
        length=.116 if j==1 else .098
        x=(j-1)*s*.088
        a.tube([(x*.7,.018,-.064),(x*.89,.027,-.156),(x,.016,-.204)],
               [.034,.043,.039],'ToyLight',7)
        with a.part("Digit"+str(j),(x,-.062,-.247+abs(j-1)*.025)) as part:
            part.orb((0,0,0),.047,'ToyLight',8,5)
            part.tube([(0,0,0),(.079*x,-.018,-length*.48),(.12*x,-.046,-length)],
                      [.045,.044,.038],'Porcelain',8)
            part.orb((.12*x,-.046,-length),.041,'Teddy',8,5)
            with part.part('Fold',(.12*x,-.046,-length)) as tip:
                tip.orb((0,0,0),.04,'ToyLight',8,5)
                tip.tube([(0,0,0),(.033*x,-.045,-.039),(.04*x,-.091,-.056),
                          (.035*x,-.128,-.051)],[.038,.039,.037,.03],'Porcelain',8)
                tip.orb((x*.035,-.126,-.051),(.032,.034,.033),'ToyLight',9,5)
                tip.cyl((0,-.021,-.019),.04,.008,'Teddy',8,.002,Rx(-.855))
    with a.part('Thumb',(-.109*s,-.054,-.138)) as thumb:
        thumb.orb((0,0,0),.05,'ToyLight',8,5)
        thumb.tube([(0,0,0),(-.057*s,-.044,-.026),(-.078*s,-.088,-.055)],
                   [.052,.049,.043],'Porcelain',8)
        with thumb.part('Fold',(-.078*s,-.088,-.055)) as tip:
            tip.orb((0,0,0),.047,'Teddy',8,5)
            tip.tube([(0,0,0),(.006*s,-.05,-.027),(.047*s,-.103,-.063)],
                     [.046,.044,.038],'Porcelain',8)
            tip.orb((.047*s,-.103,-.063),.038,'ToyLight',8,5)


def frill(a):
    for q in circle(22):
        with a.bind(rot=Rz(q)):
            a.tube([(.19,0,.304),(.25,-.019,.314),(.331,-.034,.338),
                   (.356,-.05,.344),(.361,-.041,.277),(.34,0,.213)],
                   [.018,.017,.021,.017,.014,.009],'ToyLight',6)
    for s in (-1,1):
        a.tube([(s*.246,-.167,.188),(s*.187,-.214,.063),
                (s*.125,-.228,-.028)],.008,'Bronze',6)
        a.orb((s*.125,-.23,-.032),.051,'Brassy',11,6)
        a.disc((s*.125,-.278,-.041),.008,.01,'Tarnish',7,.002)
        a.profile([(-.218,.183),(.008,-.064),(.179,.174)],
                  (s*.129,.19,.047),.03,'Cherry' if s==1 else 'Jester',Rz(-.246*s))


def grin(a):
    for s in (-1,1):
        a.orb((s*.17,-.152,-.063),(.073,.051,.056),'ToyLight',11,5)
        a.tube([(s*.106,-.22,.048),(s*.176,-.177,.081),(s*.192,-.165,.068),
                (s*.222,-.127,.074)],.0037,'Teddy',4)
        a.tube([(s*.182,-.159,-.071),(s*.192,-.174,-.049),
                (s*.204,-.166,-.044)],.011,'Teddy',6)
    a.orb((0,-.169,-.117),(.201,.066,.094),'Night',16,8)
    upper=[]
    for j in range(-5,6):
        x=j*.035
        z=-.094+.044*(j/5)**2
        y=-.245+.068*(j/5)**2
        upper.append((x,y+.004,z+.008))
        a.lathe((x,y,z),[(.002,-.046+.011*(abs(j)%2)),(.016,-.012),(.018,.006)],'Tooth',6,
                Ry(-j*.064)@Rx(-.09))
    a.tube(upper,.013,'ToyLight',8)


def lower(a):
    lip=[]
    for j in range(-4,5):
        x=j*.036
        z=-.071+.058*(j/4)**2
        y=-.266+.058*(j/4)**2
        lip.append((x,y,z-.007))
        a.lathe((x,y,z),[(.018,-.007),(.015,.014),(.002,.049-.012*(abs(j)%2))],
                'Ivory',6,Ry(-j*.072)@Rx(-.24))
    a.orb((0,-.185,-.066),(.147,.067,.061),'Night',14,7)
    a.orb((0,-.175,-.096),(.158,.082,.043),'Porcelain',12,6)
    a.tube(lip,.016,'ToyLight',7)
    a.tube([(x,y+.016,z-.021) for x,y,z in lip],.028,'Porcelain',8)


def seam(a,s):
    a.tube([(s*.017,-.136,.01),(s*.128,-.131,.144),(s*.233,-.119,.192),
            (s*.313,-.101,.177),(s*.384,-.097,.087),(s*.434,-.073,-.031)],
           [.004,.005,.006,.004,.004,.003],'Thread',5)
    a.cyl((s*.451,-.048,-.071),.044,.05,'Brassy',10,.005,Ry(-s*.15),edge='Gilt')


def chime(a,s):
    a.cyl((0,0,-.021),.036,.051,'Bronze',9,.007,edge='Gilt')
    a.hoop((0,0,-.066),.093,.006,'Burnish',13,5,Ry(.31*s))
    a.disc((0,-.083,-.085),.02,.021,'Night',8)
    a.bar((0,-.086,-.091),(.009*s,-.061,-.133),.008,.01,'Night')
