"""Drummer — moving shafts, plumed shako, shell and mallet fittings."""
from math import sin,cos,pi
from mathutils import Vector
from models.form import I,Rx,Ry,Rz,circle


def shoe(a,s):
    a.lathe((0,0,0),[(.066,-.139),(.075,-.132),(.074,-.105),(.069,-.101),(.063,-.098)],'Cap',12)
    a.cyl((0,0,-.116),.078,.012,'Bronze',12,.003,edge='Gilt')
    a.cyl((0,0,-.108),.052,.017,'Iron',12,.003,edge='Tarnish')
    for j in range(2):
        a.cyl((.069*s,-.019,-.16-.05*j),.018,.018,'Brassy',9,.004,Ry(pi*.5),edge='Gilt')
    a.hoop((0,-.049,-.27),.093,.004,'Bronze',12,5,I,ratio=1.56)
    for x in (-1,1):
        for j in range(5):
            a.tube([(x*.09,-.082+j*.026,-.289),(x*.099,-.078+j*.026,-.295),
                    (x*.096,-.071+j*.026,-.295)],.0024,'Soot',4)


def stroke(a,s,i):
    # Rigid brass sleeve; the black shaft runs from the underside of the drum into the upper boot collar.
    with a.part('Rod'+str(i),(s*.124,0,.389)) as b:
        b.orb((0,0,0),.059,'Bronze',10,6)
        b.cyl((0,0,-.101),.039,.212,'Cap',10,.006,edge='Tarnish')
        b.cyl((0,0,-.046),.048,.078,'Iron',10,.008,edge='Tarnish')
        b.cyl((0,0,-.084),.051,.019,'Brassy',10,.0025,edge='Gilt')
        for h in (.113,.147):
            b.cyl((0,0,-h),.042,.006,'Tarnish',10)
        b.orb((0,0,-.193),.046,'Tarnish',10,6)


def kettle(b):
    for q in circle(16):
        with b.bind(rot=Rz(q)):
            z=-.001
            with b.bind((0,-.277,0),Rx(.06)):
                b.cyl((0,0,z),.004,.296,'Bronze',6)
        for rim,z,r,t in [(1,.182,.293,.314),(-1,-.193,.282,.091)]:
            center=(0,0,z)
            with b.bind(center,Rx(t)):
                b.cyl((r*cos(q),r*sin(q),rim*.012),.009,.036,'Bronze',8,.003,edge='Glaze')
    with b.bind((0,0,.207),Rx(.314)):
        for s in (-1,1):
            b.hoop((s*.092,-.175,0),.037,.0018,'Teddy',12,4,I)
            b.hoop((s*.092,-.175,-.001),.025,.0018,'Teddy',12,4,I)
            for i in range(3):
                x=s*(.143+.012*i)
                b.tube([(x,-.187,.001),(x+.005,-.179,.001)],.0014,'Teddy',4)
    for k in (-1,1):
        b.box((0,.313,.023+k*.107),(.158,.021,.017),'Burnish',.005,edge='Gilt')
        for x in (-.059,0,.059):
            b.disc((x,.324,.023+k*.108),.009,.012,'Brassy',8,.002)
        b.cyl((0,.3,.025+k*.091),.049,.016,'Bronze',12,.003,edge='Glaze')
    b.cyl((0,.061,.274),.098,.047,'Bronze',16,.006,edge='Gilt')
    b.cyl((0,.061,.315),.09,.043,'Iron',14,.006,edge='Glaze')
    b.hoop((0,.061,.307),.089,.008,'Brassy',14,5,I)


def piston(fore,s):
    fore.cyl((s*.056,0,0),.047,.017,'Brassy',12,.005,Ry(pi/2),edge='Gilt')
    fore.cyl((s*.063,0,0),.033,.014,'Iron',12,.004,Ry(pi/2),edge='Tarnish')
    fore.cyl((s*.072,0,0),.025,.014,'Bronze',10,.004,Ry(pi/2),edge='Glaze')
    v=Vector((s*.018,-.071,-.154))
    fore.cyl(v*.86,.062,.032,'Tarnish',12,.004,v.to_track_quat('Z','Y').to_matrix(),edge='Gilt')
    fore.cyl(v*.76,.058,.009,'Brassy',12,.003,v.to_track_quat('Z','Y').to_matrix(),edge='Gilt')


def mallet(h,s):
    v=Vector((-.116*s,-.336,-.038))
    r=v.to_track_quat('Z','Y').to_matrix()
    h.cyl(v*.797,.029,.037,'Brassy',10,.004,r,edge='Bronze')
    h.cyl(v*.74,.025,.007,'Burnish',10,0,r)
    h.cyl((s*.043,.086,.009),.021,.031,'Teddy',10,.005,r,edge='Bronze')
    for j in range(4):
        h.orb((s*(.047-j*.024),-.066,-.009),(.017,.027,.031),'Coal',7,5,Rx(.20))
    h.tube([(-.063*s,-.036,0),(-.055*s,-.063,.025),(-.03*s,-.08,.017),
            (-.009*s,-.075,.012)],[.028,.027,.023,.013],'Soot',8)
    h.cyl((-.116*s,-.336,-.038),.0645,.014,'Scar',12,.002,r,edge='Teddy')


def mask(h):
    for s in (-1,1):
        h.orb((s*.109,-.096,.088),(.036,.036,.035),'ToyLight',10,6)
        with h.bind((s*.111,-.133,.084),Rz(s*.54)):
            h.disc((0,0,0),.033,.016,'Scar',11,.004,edge='Circus')
            h.disc((0,-.007,0),.021,.02,'Brassy',10,.003,edge='Gilt')
            h.disc((0,-.017,0),.009,.012,'Tarnish',6,.002)
        with h.bind((s*.068,-.129,.138),Rz(s*.374)):
            h.hoop((0,-.004,0),.041,.006,'Teddy',13,5)
            h.orb((-.009,-.024,.012),.0037,'Edge',6,4)
        h.tube([(s*.093,-.126,.101),(s*.104,-.125,.114),
                (s*.112,-.109,.108),(s*.128,-.088,.143)],.0023,'Teddy',5)
        h.tube([(s*.11,-.109,.092),(s*.08,-.143,.085),
                (s*.074,-.158,.082),(s*.067,-.167,.077)],.006,'Thread',6)
        h.disc((s*.043,.134,.125),.012,.013,'Teddy',7,.001)
    h.orb((0,-.156,.109),(.022,.02,.018),'Circus',8,5)
    h.orb((.005,-.174,.115),.004,'Ivory',6,4)
    h.hoop((0,.031,.008),.081,.008,'Gilt',14,5,I)
    h.cyl((0,.031,0),.081,.035,'Bronze',14,.006,edge='Gilt')


def plume(h):
    h.cyl((0,0,.184),.175,.017,'Bronze',18,.004,edge='Glaze')
    h.cyl((0,0,.033),.159,.008,'Brassy',18,.002,edge='Gilt')
    for s in (-1,1):
        h.cyl((s*.155,0,.018),.027,.023,'Brassy',10,.004,Ry(pi/2),edge='Gilt')
        h.cyl((s*.166,0,.018),.016,.016,'Burnish',10,.003,Ry(pi/2))
    h.lathe((0,0,.208),[(.045,0),(.049,.01),(.043,.027),(.04,.033)],'Brassy',10)
    r=h.matrix.copy()
    at=h.shift+r@Vector((0,0,.223))
    with h.part('Plume',at) as f:
        with f.bind(rot=r):
            for i,q in enumerate(circle(15)):
                length=.146+.025*sin(2*q)+.009*(i%3)
                f.tube([(.022*cos(q),.025*sin(q),-.011),(.045*cos(q),.041*sin(q),.07),
                        (.076*cos(q),.069*sin(q)+.004,length-.033),
                        (.085*cos(q),.081*sin(q)+.006,length)],
                       [.008,.015,.017,.007],'Cherry' if i%3 else 'Circus',5)
            f.lathe((0,0,0),[(.019,-.004),(.044,.075),(.068,.129),(.042,.153)],'Cherry',10)
