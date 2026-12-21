"""Riveted ribs, enamel shades, safety barriers and the deep blue roof glass."""
from math import cos,sin,pi
from models.form import I,Rz,Rx,circle
from loft11 import F,SIDE,pin,nut,sloping
from factory import stripe

def lamp(a):
    # Bulged frosted shade inside a real six-rib basket. No bar intersects
    # the lens, even on the underside where players see the light first.
    a.lathe((0,0,0),[(.061,-.337),(.128,-.312),(.196,-.264),(.237,-.193),(.251,-.063),(.245,-.03)],'Filament',16)
    a.lathe((0,0,0),[(.353,-.056),(.373,-.044),(.373,.004),(.351,.031),
                    (.314,.036),(.298,.099),(.251,.145),(.173,.193),(.154,.226),(.135,.242),
                    (.132,.198),(.232,.111),(.267,.072),(.321,-.019),(.333,-.056)],'Oxide',16,loop=True)
    a.lathe((0,0,0),[(.351,.026),(.327,.039),(.301,.105),(.242,.158),(.176,.198),(.157,.218)],'Patina',16)
    a.hoop((0,0,-.045),.364,.013,'Glaze',16,4,I)
    a.hoop((0,0,.027),.346,.012,'Rust',16,4,I)
    a.hoop((0,0,.217),.145,.021,'Rust',16,4,I)
    a.cyl((0,0,.25),.119,.089,'Rafter',12,.013,edge='Rust')
    a.cyl((0,0,.299),.134,.034,'Rust',12,.009,edge='Glaze')
    a.cyl((0,0,-.037),.281,.061,'Rust',16,.013,edge='Glaze')
    # Rolled horizontal bands, aligned to the bowl, with crimped ribs.
    for r,z in [(.259,-.081),(.248,-.198),(.086,-.338)]:
        a.hoop((0,0,z),r,.016,'Rafter',16,4,I)
        a.hoop((0,0,z-.01),r,.005,'Rust',16,4,I)
    for angle in circle(8):
        x,y=cos(angle+pi/8),sin(angle+pi/8)
        a.tube([(r*x,r*y,z) for r,z in [(.265,-.049),(.266,-.085),(.251,-.205),(.209,-.274),(.128,-.331),(.056,-.351)]],.016,'Rafter',5)
        a.orb((.351*x,.351*y,-.012),.019,'Rust',6,3)
    a.cyl((0,0,-.351),.082,.041,'Rust',10,.008,edge='Glaze')
    a.cyl((0,0,-.379),.042,.037,'Rafter',8,.012,edge='Rust')

def pendulum(a):
    lamp(a)
    a.hoop((0,0,.361),.064,.022,'Rafter',10,5,F,1.295)
    # First contact at +.416. Axial adjustment for the two ceiling heights
    # affects the chain only, never the shade or its upper swivel.
    with a.part('Chain',(0,0,.415)) as link:
        for i in range(13):
            rot=Rz((i%2)*pi/2+pi/2)@F
            link.hoop((0,0,.051+i*.102),.037,.0127,'Rust' if i%2 else 'Oxide',8,5,rot,1.758)
        link.hoop((0,0,1.375),.049,.016,'Rafter',8,5,F,1.229)

def wall(a):
    a.box((0,.034,.435),(.278,.106,.461),'Oxide',.026,edge='Rust')
    a.box((0,-.037,.47),(.201,.055,.337),'Patina',.017,edge='Rust')
    for s in (-1,1):
        for h in (.248,.595):nut(a,(s*.091,-.023 if h<.3 else -.064,h),.024,'Glaze')
    a.disc((0,-.083,.511),.116,.081,'Rust',12,.013,edge='Glaze')
    a.tube([(0,-.104,.511),(0,-.322,.511),(0,-.397,.498),(0,-.46,.433),(0,-.473,.292)],.075,'Oxide',10)
    for y in (-.148,-.33):a.disc((0,y,.511),.094,.038,'Rust',10,.006,edge='Glaze')
    a.cyl((0,-.473,.369),.088,.053,'Rust',10,.009,edge='Glaze')
    with a.bind((0,-.473,0)):lamp(a)

def barrier(a,x):
    a.box((x,-.232,.627),(.586,.369,1.246),'Oxide',.034,edge='Rust')
    a.box((x,-.396,.654),(.593,.072,1.204),'Rust',.013,edge='Glaze')
    stripe(a,.543,1.123,(x,-.427,.089),.534)
    for s in (-1,1):
        for z in (.133,1.162):pin(a,(x+s*.225,-.474,z),.029)
    a.box((x,-.173,.066),(.611,.617,.131),'Rafter',.015,edge='Rust')
    a.box((x,-.24,1.24),(.629,.42,.061),'Rust',.016,edge='Glaze')

def portal(a):
    # Jamb, mitred chamfer and head as distinct lengths of folded metal.
    # Three exposed layers step down from the bright front lip to the cool
    # return at the back. The diagonal seam follows the cut of the extrusion.
    for s in (-1,1):
        x=s*1.954
        upright=[(1.71,0),(2.198,0),(2.198,3.407),(1.71,3.201)]
        miter=[(1.71,3.216),(2.198,3.422),(1.487,4.166),(1.274,3.68)]
        # Thin backing over the seam of both mitres.
        for patch in ([(1.711,3.124),(2.191,3.343),(2.19,3.41),(2.119,3.483),(1.711,3.294)],
                      [(1.203,3.689),(1.328,3.737),(1.52,4.104),(1.468,4.155),(1.365,4.155)]):
            a.profile([(s*dx,z) for dx,z in patch],(0,.01,0),.571,'Rafter')
        for band in [upright,miter]:
            a.profile([(s*dx,z) for dx,z in band],(0,.01,0),.625,'Rafter')
            a.profile([(s*dx,z) for dx,z in band],(0,-.305,0),.11,'Oxide')
        a.box((x,-.37,1.693),(.432,.037,3.163),'Rust',.014,edge='Glaze')
        a.box((1.713*s,-.056,1.573),(.093,.624,3.146),'Patina',.014,edge='Glaze')
        a.box((2.161*s,-.367,1.645),(.055,.058,3.29),'Rust',.01)
        a.box((s*1.742,.155,1.62),(.162,.282,3.24),'Patina',.012,edge='Glaze')
        a.bar((s*1.702,-.123,3.15),(s*1.222,-.123,3.666),.466,.098,'Patina',.011,edge='Rust')
        a.bar((s*1.961,-.364,3.319),(s*1.378,-.364,3.917),.045,.423,'Rust',.007,edge='Glaze')
        for d in (-1,1):
            for z in (1.395,2.185,3.053):
                nut(a,(x+s*d*.147,-.401,z),.033,'Oxide')
        for t in (.139,.789):pin(a,(s*(1.979-.61*t),-.398,3.317+t*.623),.056)
        barrier(a,x)
    head=[(-1.26,3.681),(1.26,3.681),(1.47,4.166),(-1.47,4.166)]
    a.profile(head,(0,.014,0),.627,'Rafter')
    a.profile(head,(0,-.324,0),.114,'Rust')
    for z in (3.703,4.138):
        a.box((0,-.373,z),(2.521 if z<4 else 2.891,.048,.045),'Oxide',.009,edge='Glaze')
    for s in (-1,1):
        for x in (.456,1.13):pin(a,(s*x,-.39,3.912),.043)
    a.box((0,-.016,3.648),(2.51,.627,.156),'Patina',.024,edge='Glaze')
    a.box((0,.04,3.55),(1.263,.325,.123),'Rafter',.031,edge='Glaze')
    a.box((0,.04,3.478),(1.09,.22,.07),'Neon',.023)
    for s in (-1,1):
        a.box((s*.546,.026,3.479),(.064,.323,.114),'Patina',.011)


def girder(a):
    # Upright with a deep web. The two shorter ribs leave a dark line
    # either side of the cap strip under very flat illumination.
    a.box((0,.027,3.349),(.213,.284,6.693),'Rafter')
    a.box((0,-.099,3.362),(.438,.085,6.673),'Oxide',.014,edge='Rust')
    a.box((0,-.146,3.344),(.302,.046,6.655),'Patina')
    for s in (-1,1):
        a.box((s*.193,-.145,3.35),(.057,.087,6.697),'Rust',.009,edge='Glaze')
        a.box((s*.152,.017,3.244),(.038,.197,6.281),'Rafter')
    a.box((0,-.015,.643),(.532,.476,1.272),'Rust',.034,edge='Oxide')
    stripe(a,.462,1.113,(0,-.259,.109),.53)
    for z,b,w,d in ((.079,.157,.638,.60),(1.251,.108,.584,.572),
                    (3.832,.15,.507,.439),(5.658,.23,.544,.492),(6.587,.226,.575,.537)):
        a.box((0,-.036,z),(w,d,b),'Oxide',.013,edge='Rust')
        for s in (-1,1):
            nut(a,(s*w*.342,-d*.5-.045,z),.037,'Glaze')
    for s in (-1,1):
        for h in (1.421,2.553,3.615,4.957,5.463,6.395):
            nut(a,(s*.117,-.179,h),.023,'Rust')

def curved(a,s):
    # Concentric outer/inner lips around a recessed, continuous web.
    # Open areas behind the tie are intentional, not painted black.
    def ring(r,i):
        t=i*pi/22
        return s*(3.897+r*sin(t)),-1.993+r*cos(t)
    for r,depth,width,key in ((1.904,.143,.212,'Rafter'),(1.973,.254,.067,'Rust'),(1.809,.254,.073,'Oxide')):
        a.profile([ring(r+width*.5,i) for i in range(12)]+[ring(r-width*.5,i) for i in range(11,-1,-1)],
                  (0,0,0),depth,key)
    shank=s*5.807
    a.box((shank,0,-1.056),(.282,.221,2.018),'Oxide',.019,edge='Rust')
    a.box((shank,0,-1.948),(.37,.319,.189),'Rust',.011,edge='Glaze')
    for j in (1,3,5,7,9):
        x,z=ring(1.893,j)
        a.disc((x,0,z),.041,.183,'Rust',6)
    for k in (3,6,9):
        x,z=ring(1.995,k)
        a.bar((x,0,z),(x,0,-.052),.114,.073,'Oxide')
    for j in (-1,1):
        nut(a,(shank+s*.071,j*.164,-1.948),.043,'Glaze')

def truss(a):
    # Secondary beams crossing the span in stair wells shorten just the
    # lower arch. The tie, struts and mounting shoes stay at ceiling level.
    for z in (0,.786):
        a.box((0,0,z),(12,.23,.123),'Rafter',.012,edge='Oxide')
        a.box((0,0,z-.07),(12,.297,.044),'Rust',.007,edge='Glaze')
    for i in range(-6,6):
        a.bar((i,0,0 if i%2 else .786),(i+1,0,.786 if i%2 else 0),.122,.095,'Oxide')
        a.bar((i,-.065,0 if i%2 else .786),(i+1,-.065,.786 if i%2 else 0),.017,.041,'Rust')
    for x in (-5.785,-4,-2,0,2,4,5.785):
        a.box((x,0,.393),(.108,.193,.772),'Oxide')
        for z in (0,.786):
            a.box((x,0,z),(.277,.277,.239),'Oxide')
            for d in (-1,1):
                a.disc((x+d*.078,0,z),.031,.312,'Rust',6)
    with a.part('Spandrels') as arc:
        for s in (-1,1):curved(arc,s)

def skylight(a):
    # Up in the roof, with irregular overlaid salvage strips and two
    # separately cracked panes. The opening faces down into the room.
    a.box((0,0,0),(3.449,2.469,.054),'Twilight')
    for i in range(-3,4):
        x=i*.57
        a.box((x,0,-.063),(.073 if abs(i)!=3 else .157,2.531,.121),'Rafter')
        if abs(i)==3:
            a.box((x,0,-.131),(.132,2.462,.045),'Oxide',.009,edge='Rust')
            for y in (-1.077,-.192,.692,1.077):nut(a,(x,y,-.162),.033,'Rust',I)
        else:
            a.box((x-.028,0,-.102),(.021,2.393,.056),'Oxide')
    for y in range(-2,3):
        a.box((0,y*.612,-.079),(3.59,.065 if abs(y)<2 else .172,.136),'Oxide')
        if abs(y)==2:a.box((0,y*.612,-.153),(3.565,.129,.048),'Rafter',.007,edge='Rust')
    for x,y,z in ((.572,.614,-.032),(-1.707,-.612,-.032)):
        for path in (((0,.48),(.207,.23),(.335,.285),(.47,.164),(.57,.059)),
                     ((.196,.251),(.219,.127),(.188,.052),(.21,-.022)),
                     ((.337,.275),(.448,.36),(.45,.497),(.519,.614))):
            a.tube([(x+dx,y+dy,z) for dx,dy in path],.007,'Soot',4)
    for sign in (-1,1):
        x=sign*1.151
        a.bar((x-.502,.058*sign,-.156),(x+.496,.114*sign,-.15),.13,.061,'Rust')

JOBS={'WorkshopLamp':pendulum,'WorkshopLight':wall,'Girder':girder,'Truss':truss,'Window':skylight,'Archway':portal}
