"""A jammed line of toys, distinct from the glowing objective dolls."""
from loft11 import *
from mascot11 import sphere,swatch,piping

def surface_stitch(a,on,u,low,high,n):
    def at(x,t,lift=.0014):return on(x+u,t,lift)
    a.tube([at(0,low+(high-low)*i/(2*n)) for i in range(2*n+1)],.0026,'Thread',5)
    for i in range(n):
        t=low+(high-low)*(i+.41)/n
        a.tube([at(-.079,t-.022,0),at(0,t,.0031),at(.083,t+.018,0)],.0037,'Thread',5)

def cross(a,on,x,z):
    for k in (-1,1):
        a.tube([on(x+.107*t,z+.113*t*k,.0029) for t in (-1,0,1)],.0059,'Thread',6)

def cap(a,m,bunny=False):
    radius=(.166,.152,.145)
    a.orb((0,0,0),radius,m,16,11)
    on=sphere((0,0,0),radius)
    surface_stitch(a,on,.015,.025,1.854,7)
    for s in (-1,1):
        cross(a,on,.423*s,.039)
        if not bunny:
            a.orb((s*.139,.011,.107),(.054,.031,.056),m,12,8)
            a.orb((s*.138,-.016,.107),(.032,.014,.033),'BearNap',10,7)
            a.hoop((s*.139,-.022,.107),.038,.0095,'Ochre',12,6)
    face=(0,-.139,-.037)
    a.orb(face,(.086,.049,.052),'ToyLight' if bunny else 'Ochre',13,8,power_z=.839)
    a.orb((0,-.184,-.022),(.028,.014,.017),'Thread',9,6)
    a.tube([(0,-.187,-.027),(0,-.187,-.061)],.0033,'Thread',5)
    for s in (-1,1):
        a.tube([(0,-.186,-.052),(.017*s,-.183,-.066),(.039*s,-.173,-.067),
            (.062*s,-.169,-.056),(.073*s,-.156,-.044)],.0034,'Thread',5)
    surface_stitch(a,on,-1.726,-1.14,1.337,9)

def bear(a):
    x=.017;y=-.222
    scale=(.153,.139,.174)
    at=(x,y,.156)
    a.orb(at,scale,'Teddy',15,11,power_z=.903)
    on=sphere(at,scale)
    surface_stitch(a,on,0,-1.369,1.067,10)
    swatch(a,on,.191,.083,.466,.407,.28,'Scar',thread='Thread',r=.003)
    for s in (-1,1):
        p=(x+s*.173,y-.059,.081)
        a.orb(p,(.076,.138,.081),'Teddy',12,8,Rz(s*.394))
        a.orb((x+s*.221,y-.165,.081),(.068,.063,.078),'Ochre',11,8)
        a.hoop((x+s*.225,y-.201,.08),.051,.004,'BearNap',12,5,Rz(s*.2)@F,1.122)
        a.orb((x+s*.16,y-.021,.203),(.055,.058,.132),'Teddy',12,8,Ry(-s*.616))
        a.orb((x+s*.224,y-.042,.118),(.051,.055,.063),'Ochre',11,7)
        a.tube([(x+s*.211,y-.096,.138),(x+s*.218,y-.095,.111),(x+s*.238,y-.088,.085)],.0036,'Thread',5)
    with a.part('Look',(x,y-.006,.391)) as head:
        with head.bind((0,0,0),Rz(-.192)@Ry(-.14)):cap(head,'Teddy')

def long_ear(a,points,small=False):
    width=.039 if small else .044
    span=[width*w for w in (.7,.96,1.24,1.376,1.18,.79,.193)]
    a.tube(points,span,'ToyLight',10)
    core=[Vector(q)+Vector((0,-span[i]*.803,0)) for i,q in enumerate(points)]
    a.tube(core[1:],[w*.48 for w in span[1:]],'RosePatch',8)

def fallen(a):
    with a.bind((-.875,.148,.085),Rz(-.328)):
        a.orb((0,0,0),(.134,.202,.085),'ToyLight',13,8)
        for s in (-1,1):
            a.orb((.092*s,.211,0),(.054,.131,.058),'ToyLight',11,7,Rz(-s*.369))
            a.orb((.169*s,-.107,-.014),(.107,.055,.054),'ToyLight',11,7,Rz(-s*.58))
            a.orb((.266*s,-.171,-.024),(.061,.053,.054),'Bunny',10,6)
        with a.bind((0,-.236,.058),Ry(.43)@Rz(.62)@Rx(-.319)):cap(a,'ToyLight',True)
        path=[(-.082,-.231,.194),(-.13,-.214,.239),(-.189,-.184,.203),(-.245,-.177,.149),
              (-.308,-.144,.079),(-.356,-.13,.002),(-.412,-.138,-.056)]
        long_ear(a,path)
        with a.bind((.032,-.194,-.022),Rz(-.71)):
            long_ear(a,[(.039,0,.142),(.087,0,.142),(.14,0,.082),(.188,0,.046),
                      (.244,.005,.028),(.294,0,-.016),(.327,.015,-.03)])

def sample(a):
    x=.921
    scale=(.181,.153,.151)
    pos=(x,.031,.126)
    a.orb(pos,scale,'Bunny',16,10)
    on=sphere(pos,scale)
    surface_stitch(a,on,-.139,-1.014,1.602,10)
    for s in (-1,1):
        a.orb((x+.121*s,-.094,.035),(.064,.062,.047),'ToyLight',10,7)
        a.tube([(x+.121*s,-.157,.034),(x+.121*s,-.139,.063),(x+.121*s,-.106,.084)],.0027,'Thread',4)
    long_ear(a,[(x-.065,0,.247),(x-.11,0,.318),(x-.143,.014,.38),(x-.147,.033,.44),
        (x-.126,.039,.488),(x-.083,.034,.504),(x-.043,.026,.495)],True)
    with a.part('Fold',(x+.041,0,.232)) as ear:
        long_ear(ear,[(0,0,0),(.049,0,.065),(.077,.021,.127),(.136,.028,.199),(.174,.031,.201),
            (.211,.03,.182),(.224,.018,.155)],True)
    a.orb((x+.139,-.043,.161),(.042,.073,.088),'Thread',10,6)
    for i in range(10):
        y=-.047+.036*sin(2.79*i)
        z=.152+.052*cos(2.79*i)
        a.orb((x+.172+.012*sin(3.1*i),y,z),(.041,.032,.031),'ToyLight',8,5)
    a.tube([(x+.175,-.051,.092),(x+.212,-.114,.038),(x+.252,-.142,.006),
            (x+.285,-.224,.005),(x+.252,-.268,.005),(x+.197,-.251,.006),
            (x+.163,-.198,.005),(x+.096,-.177,.006)],.0031,'Scar',5)
    for i in range(6):
        a.orb((x+.167+.028*cos(2.35*i),-.149+.017*sin(i*2.35),.021),.021,'ToyLight',7,5)

def frame(a):
    a.box((0,0,.676),(2.761,1.322,.286),'Soot',.037,edge='Rafter')
    for s in (-1,1):
        x=s*1.352
        a.disc((x,0,.674),.182,1.356,'Soot',16)
        with a.part('Rotor'+str(int(s>0)),(x,0,.674)) as b:
            for t in (s*i*pi/8 for i in range(-4,5)):
                b.box((s*.171*cos(t),0,s*.171*sin(t)),(.042,1.287,.061),'Rafter',.005,Ry(-t),edge='Oxide')
            for pos in (-1,1):
                b.disc((0,pos*.789,0),.093,.037,'Rust',10,.007,edge='Glaze')
                b.disc((0,pos*.814,0),.065,.038,'Oxide',8,.004)
                nut(b,(0,pos*.837,0),.036,'Glaze')
                nut(b,(.047,pos*.838,0),.009,'Soot')
        with a.bind((0,.711*s,0),Rz(pi if s>0 else 0)):
            pts=[(1.352+.192*cos(i*pi/8),.676+.192*sin(i*pi/8)) for i in range(-4,5)]
            a.profile(pts+[(-x,y) for x,y in pts[::-1]],(0,0,0),.104,'Oxide')
            for i in (-1,1):
                a.box((0,-.005,.676+.166*i),(2.719,.123,.049),'Rust',.009,edge='Glaze')
                a.disc((i*1.352,-.034,.671),.154,.072,'Tarnish',12,.007,edge='Rust')
                a.hoop((i*1.352,-.055,.671),.178,.018,'Rust',16,6)
            for x in (-1.085,-.371,.371,1.085):
                outer=abs(x)>.5
                a.box((x,.048,.367),(.167,.165,.717),'Oxide',.017,edge='Rust')
                a.box((x,.048,.067),(.242,.246,.134),'Rust',.013,edge='Oxide')
                if outer:
                    stripe(a,.17,.431,(x,-.071,.139),.248)
                    pin(a,(x,-.111,.189),.021)
                for z in (.115,.603):pin(a,(x,-.061,z))
                if not outer:
                    a.disc((x,-.068,.676),.112,.077,'Rust',10,.011,edge='Glaze')
                    pin(a,(x,-.11,.676),.066)
            a.box((0,.14,.245),(2.284,.072,.076),'Rafter',.007,edge='Oxide')
    for x in (-1.091,1.091):a.box((x,0,.293),(.122,1.252,.103),'Oxide',.012,edge='Rust')

def build(a):
    frame(a)
    with a.part('Run',(0,0,.873)) as sheet:
        for i in range(-10,11):
            sheet.box((i*.128,0,-.024),(.124,1.312,.048),'Rafter' if i%4 else 'Soot',.007,edge='Oxide')
        fallen(sheet)
        bear(sheet)
        sample(sheet)
