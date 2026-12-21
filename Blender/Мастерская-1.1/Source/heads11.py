"""Hand-shaped mounts for the five schools. All dimensions in metres from the heel."""
import math
from math import sin,cos,pi,tau,sqrt
from mathutils import Vector as V, Matrix as M
from models.form import Part,Rx,Ry,Rz,circle,X,Y,Z
from rods11 import paint as P
from contextlib import contextmanager

@contextmanager
def side(a,s):
    with a.bind(rot=M.Diagonal(V((s,1,1)))):yield

def bands(a,profile,mats,n=16,center=(0,0,0),rot=None):
    assert len(mats)==len(profile)-1
    colors=[P(mats[0])]+[P(m) for m in mats for i in range(n)]+[P(mats[-1])]
    a.lathe(center,profile,colors,n,rot,pi/n)

def stud(a,p,r,sign=1,material='Inlay'):
    x,y,z=p
    a.disc(p,r*1.22,r*.55,P('Tarnished'),10,r*.1)
    a.orb((x,y-.27*r*sign,z),(r,.56*r,r),P(material),9,5)

def jewel(a,x,y,z,w,h,d,stone='Royal',edge='Straw',base='Inlay',mirror=True):
    # Faceted lozenge cut around a flush central keel, backed by an actual setting.
    def cut(verts,values):
        rings=[]
        for sy,width,height in verts:
            rings.append([(x+width,y+sy,z),(x,y+sy,z+height),(x-width,y+sy,z),(x,y+sy,z-height)])
        a.loft(rings,[P(values[0][0])]+[P(k) for row in values for k in row]+[P(values[-1][0])])
    cut([(d,w*.83,h*.84),(.55*d,w,h),(-d*.53,w,h),(-d*.87,.87*w,.86*h)],
        [(base,edge,base,'Bronzed'),(base,'Bronzed','Tarnished','Bronzed'),(edge,base,'Bronzed',base)])
    light='Royal' if stone=='Amethyst' else 'Straw' if stone=='Bronzed' else stone
    cut([(-.84*d,.78*w,.77*h),(-1.06*d,.65*w,.65*h),(-1.46*d,.071*w,.282*h)],
        [(stone,light,stone,light),(light,stone,light,stone)])
    if mirror:
        a.profile([(w*.43,h*.21),(w*.1,h*.64),(w*.05,h*.28)],(x,y-1.309*d,z),.0025,P('Glimmer'))

def blade(a,points,y,depth,style='brass',mirror=False):
    # A tapered hairline of gold, broad bevel and a recessed field.
    # Tangents are evaluated in the plane of the design, independent of the depth taper.
    scheme={
        'brass':('Tarnished','Bronzed','Inlay','Straw','Inlay','Bronzed'),
        'onyx':('Sable','Zinc','Bronzed','Inlay','Zinc','Sable'),
        'violet':('Sable','Wine','Inlay','Straw','Amethyst','Wine'),
        'silver':('Sable','Zinc','Edged','Glimmer','Edged','Zinc'),
        'steel':('Sable','Sable','Zinc','Edged','Zinc','Sable'),
        'bone':('Buff','Tarnished','Tusk','Straw','Tusk','Buff'),
        'red':('Sable','Tarnished','Bronzed','Inlay','Oxblood','Sable'),
        'ice':('Boreal','Boreal','Rill','IceEdge','Glacier','Boreal'),
        'jade':('TealInlay','TealInlay','Inlay','Straw','SeaFoam','TealInlay'),
        'jadeLeaf':('TealInlay','TealInlay','SeaFoam','PureMint','SeaFoam','TealInlay'),
        'feather':('Plumage','Opal','Petal','Nacre','Petal','Opal'),
        'giltFeather':('Plumage','Opal','Inlay','Straw','Nacre','Petal'),
        'leaf':('TealInlay','Cypress','Aloe','Julep','Aloe','Cypress'),
        'azure':('Sable','Boreal','Inlay','Straw','Glacier','Boreal'),
        'oak':('DarkElm','DarkElm','Buff','CorkSeal','DarkElm','DarkElm')
    }
    shadow,base,edge,rim,inner,ink=scheme[style]
    box=[(-1,-.38),(-.78,-.75),(-.41,-.934),(.04,-1.03),(.67,-.82),(1,-.41),
         (1,.41),(.68,.81),(.065,1),(-.38,.95),(-.78,.74),(-1,.36)]
    row=[edge,rim,edge,inner,ink,shadow,ink,inner,edge,rim,edge,base]
    rings=[]
    for j,(x,z,w,*ext) in enumerate(points):
        prev=points[max(j-1,0)];nxt=points[min(j+1,len(points)-1)]
        dx=nxt[0]-prev[0];dz=nxt[1]-prev[1]
        l=max(.00001,sqrt(dx*dx+dz*dz))
        thickness=depth*(.13+.87*min(1,w/.031))
        cy=y+(ext[0] if ext else 0)
        rings.append([(x+i*dz*w/l,cy+k*thickness,z-i*dx*w/l) for i,k in box])
    mats=[P(shadow)]+[P(k) for j in range(len(rings)-1) for k in row]+[P(rim)]
    a.loft(rings,mats)
    if mirror:
        with a.bind(rot=M.Diagonal(V((1,-1,1)))):blade(a,points,y,depth,style)

def mount(a,tier):
    n=16
    if tier<=0:
        bands(a,[(.051,1.539),(.062,1.56),(.077,1.573),(.086,1.583),(.091,1.617),
                 (.091,1.627),(.082,1.636)],['Sable','Edged','Sable','Zinc','Edged','Zinc'],n)
    else:
        bands(a,[(.05,1.54),(.066,1.56),(.067,1.57),(.059,1.576),(.078,1.591),(.098,1.603),
                 (.105,1.613),(.1,1.622),(.082,1.637)],['Bronzed','Straw','Tarnished','Inlay','Bronzed','Inlay','Straw','Tarnished'],n)
    for t in circle(9):
        r=.089 if tier<=0 else .097
        with a.bind(rot=Rz(t)):stud(a,(0,-r,1.604),.009)

def skull(a,point,scale):
    with a.bind(point,M.Diagonal(V((scale,scale,scale)))):
        a.disc((0,0,0),.044,.015,P('Bronzed'),16,.004,P('Inlay'))
        a.disc((0,-.008,0),.039,.006,P('Sable'),16,.002)
        a.orb((0,-.014,.005),(.031,.01,.027),P('Tusk'),12,8,power_z=.82)
        a.box((0,-.016,-.016),(.042,.014,.017),P('Tusk'),.005)
        for x in (-.013,0,.013):
            a.box((x,-.018,-.024),(.01,.012,.014-abs(x)*.28),P('Tusk'),.0018)
        for s in (-1,1):
            a.orb((s*.013,-.024,.005),(.0095,.0036,.0116),P('Sable'),8,5,Ry(-s*.23))
            a.orb((s*.022,-.021,-.007),(.005,.003,.006),P('Buff'),7,4)
        a.profile([(-.004,-.013),(.0001,-.004),(.004,-.013)],(0,-.024,0),.004,P('Sable'))

def flask(a,z,tier):
    # Transparent bulb and a water-tight hemispherical liquid. The free surface
    # rotates around the actual centre of the bulb, never around the staff root.
    center=1.766
    mount(a,tier)
    with a.bind((0,0,center),Ry(.214 if tier<3 else 0)):
        a.lathe((0,0,0),[(.04,-.156),(.079,-.139),(.111,-.114),(.141,-.078),
            (.154,-.041),(.159,0),(.154,.041),(.142,.075),(.116,.111),(.081,.138),
            (.056,.147),(.046,.16),(.046,.208),(.04,.222)],P('MintGlass'),18,phase=.07)
        bands(a,[(.044,.156),(.053,.161),(.051,.168),(.044,.17),(.049,.192),
            (.058,.194),(.058,.209),(.051,.214)],['Inlay','Bronzed','Straw','Sable',
            'Edged','Zinc','Edged'] if tier<2 else ['Inlay','Bronzed','Straw','Wine','Straw','Inlay','Bronzed'])
        if tier<3:
            bands(a,[(.037,.203),(.042,.213),(.046,.25),(.041,.258)],
                ['Tarnished','CorkSeal','Buff'],10)
            a.cyl((0,0,.257),.036,.003,P('CorkSeal'),10)
            for i,t in enumerate(circle(9)):
                with a.bind(rot=Rz(t)):
                    a.box((0,-.044,.225+.012*(i%3)),(.004,.003,.008),P('DarkElm'),.001,Ry(sin(t)))
        else:
            bands(a,[(.038,.21),(.059,.218),(.049,.23),(.017,.244)],['Tarnished','Straw','Inlay'])
            jewel(a,0,-.002,.269,.057,.058,.044)
            for t in circle(6):
                with a.bind(rot=Rz(t)):
                    blade(a,[(.049,.212,.013),(.058,.23,.012),(.053,.255,.002)],0,.011,'brass')
        a.hoop((0,0,.173),.048,.005,P('Inlay'),18,6,Rx(0))
    with a.part('Venom',(0,0,z+center)) as liquid:
        bands(liquid,[(.036,-.151),(.076,-.134),(.106,-.109),(.133,-.075),(.149,-.038),
             (.153,0),(.152,.011),(.146,.016),(.114,.012),(.067,.011)],
             ['VeninDark']*3+['Venin','Venin','VeninLight','Citron','VeninLight','VeninLight'],18)
        for side0 in (-1,1):
            for i,(x,h,r) in enumerate([(-.078,-.027,.013),(-.043,-.063,.008),(.022,-.021,.021),
                    (.07,-.044,.011),(.017,-.089,.009),(-.084,-.056,.006),(.074,-.015,.005)]):
                y=sqrt(max(.0,.151**2-x*x-h*h))
                liquid.orb((x,-side0*(y-r*.52),h),r,P('VeninLight'),9,5)
                liquid.orb((x-r*.26,-side0*(y+.17*r),h+.45*r),r*.307,P('Citron'),7,4)
    for flip in (0,pi):
        with a.bind((0,0,center),Rz(flip)):
            # Specular crescent follows two rings of the blown glass on both sides.
            for x1,x2,lo,hi,m in [(-.095,-.063,.068,.107,'PearlGlass'),(-.107,-.097,.063,.078,'Glimmer'),(.089,.111,.032,.069,'PearlGlass')]:
                def point(x,h):
                    return (x,-sqrt(max(.0,.1615**2-x*x-h*h)),h)
                vs=[point(x1,lo),point(x2,lo+.018),point(x2+.022,hi),point(x1+.02,hi-.011)]
                a.mesh(vs,[(0,1,2),(2,3,0)],P(m))
    # Each air bead has its own travel distance. Centre is the origin of the liquid.
    for i,(x,y) in enumerate([(-.047,-.093),(.04,.053),(.027,-.081),(-.074,.042)]):
        with a.part('Bead'+str(i),(x,y,z+center)) as b:
            r=.007+i*.00148
            b.orb((0,0,0),r,P('VeninLight'),9,5)
            b.orb((.002,-.82*r,.44*r),.38*r,P('Citron'),7,4)
    cord=[(-.034,.0,1.932),(.004,-.061,1.915),(.062,-.079,1.912),(.101,-.071,1.882),
            (.114,-.095,1.856),(.122,-.104,1.836)]
    a.tube(cord,.006,P('Bronzed'))
    a.hoop((.117,-.102,1.844),.013,.0034,P('Inlay'),10,5)
    a.hoop((.126,-.117,1.832),.011,.003,P('Inlay'),9,5,Ry(pi/2))
    with a.part('Pendant0',(.126,-.116,1.826+z)) as charm:
        charm.hoop((0,0,-.004),.008,.0029,P('Straw'),9,5)
        with charm.bind((0,-.002,-.037),Rz(.376)):
            skull(charm,(0,0,0),.825 if tier<2 else .739)

def poison(a,z,tier):
    flask(a,z,tier)
    if tier==0:
        for i in range(5):
            with a.bind(rot=Rz((.5+i)*tau/5)):
                blade(a,[(.062,1.583,.009),(.094,1.632,.016),(.145,1.688,.018),(.167,1.742,.003)],0,.023,'steel')
    elif tier==1:
        for q in (0,pi):
            with a.bind(rot=Rz(q)):
                line=[];gloss=[]
                for i in range(27):
                    u=i/26
                    h=-.13+u*.181
                    theta=1.36*pi*u-2.418
                    radius=sqrt(.166**2-h*h)
                    line.append((radius*cos(theta),radius*sin(theta),1.766+h))
                    gloss.append(((radius+.013)*cos(theta),(radius+.013)*sin(theta),1.769+h))
                a.tube(line,.015,P('Bronzed'),8)
                a.tube(gloss,.005,P('Inlay'),6)
                with a.bind(line[-1],Rz(theta+pi/2)):
                    a.disc((0,0,0),.024,.027,P('Bronzed'),12,.005,P('Inlay'))
                    a.orb((0,-.018,0),(.016,.01,.016),P('Vipereye'),10,5)
        blade(a,[(.043,1.599,.015),(.121,1.626,.021),(.167,1.701,.017),
            (.177,1.815,.013),(.204,1.883,.018),(.213,1.942,.016),(.177,1.976,.012),
            (.145,1.958,.014),(.165,1.941,.002)],.005,.028)
    elif tier==2:
        for s in (-1,1):
            with side(a,s):
                blade(a,[(.045,1.567,.011),(.116,1.618,.032),(.204,1.686,.031),
                         (.245,1.742,.036),(.216,1.82,.017),(.183,1.868,.002)],0,.036,'onyx')
                blade(a,[(.047,1.574,.012),(.107,1.661,.038),(.209,1.689,.03),
                         (.246,1.665,.02),(.27,1.608,.001)],-.058,.037,'violet',True)
                blade(a,[(.085,1.587,.019),(.148,1.639,.022),(.196,1.636,.017),(.229,1.597,.002)],
                      -.038,.02,'steel',True)
                blade(a,[(.208,1.718,.009),(.238,1.778,.028),(.219,1.844,.017),(.183,1.885,.002)],0,.035)
                blade(a,[(.018,1.593,.008),(.046,1.674,.018),(.108,1.73,.001)],-.125,.023,'violet',True)
                for f in (0,pi):
                    with a.bind(rot=Rz(f)):jewel(a,.087,-.137,1.64,.024,.035,.012)
    else:
        serpents(a)
    return 2.035 if tier!=3 else 2.092

def soften(points,samples=3):
    out=[]
    for i in range(len(points)-1):
        p,q,r,s=map(V,[points[max(0,i-1)],points[i],points[i+1],points[min(len(points)-1,i+2)]])
        for j in range(samples):
            t=j/samples
            out.append(tuple(.5*(2*q+(r-p)*t+(2*p-5*q+4*r-s)*t*t+(3*q-p-3*r+s)*t*t*t)))
    return out+[points[-1]]

def serpents(a):
    for s in (-1,1):
        with side(a,s):
            # Two tapering serpents grow out of the lip and curl away from the flask.
            for i in range(4):
                t=i/3
                path=[(.05,1.564,.014),(.109+.021*t,1.637-.06*t,.029),
                    (.176+.041*t,1.742-.177*t,.021),(.275+.042*t,1.757-.135*t,.024),
                    (.331-.043*t,1.829-.23*t,.002)]
                blade(a,soften(path),.048-.022*i,.026,'violet')
            path=soften([(.049,1.552,.019),(.082,1.599,.036),(.171,1.687,.041),(.214,1.763,.037),
                (.218,1.812,.033),(.186,1.887,.034),(.184,1.937,.038),(.223,1.971,.045),
                (.26,1.971,.042),(.309,1.949,.016)])
            blade(a,path,-.014,.056,'brass')
            blade(a,[(.101,1.581,.01),(.208,1.685,.033),(.274,1.752,.02),
                (.303,1.839,.002)],.012,.045,'brass')
            for i in range(5,21,2):
                x,h,w=path[i]
                angle=math.atan2(path[i+1][0]-path[i-1][0],path[i+1][1]-path[i-1][1])
                for b in (-1,1):
                    with a.bind((x,-.014+b*.053,h),Ry(angle)):
                        a.profile([(-.019,.005),(.0,-.013),(.021,.007),(.001,.001)],
                            (0,.002*b,0),.009,P('Tarnished'))
                        a.profile([(-.016,.009),(.0,-.006),(.016,.01),(.001,.016)],
                            (0,.004*b,.003),.011,P('Inlay'))
                        if i%4==1:a.orb((0,.012*b,.007),(.005,.003,.008),P('Royal'),8,4)
            for angle in (0,pi):
                with a.bind(rot=M.Diagonal(V((1,1 if angle==0 else -1,1)))):
                    blade(a,[(.187,1.955,.006),(.222,1.99,.022),(.27,1.986,.019),(.325,1.953,.002)],
                          -.036,.033,'brass')
                    a.profile([(-.028,.002),(.016,.01),(.029,-.006),(-.014,-.011)],
                        (.268,-.054,1.951),.013,P('Sable'))
                    a.orb((.267,-.063,1.952),(.012,.006,.008),P('Vipereye'),9,5,Ry(.31))
                    a.box((.269,-.069,1.952),(.002,.003,.013),P('Sable'),.0007)
                    a.orb((.301,-.034,1.957),(.005,.005,.003),P('Sable'),7,4)
                    blade(a,soften([(.244,1.985,.013),(.222,2.008,.014),(.205,2.049,.001)]),
                       -.024,.022,'brass')
                    blade(a,soften([(.253,1.989,.008),(.249,2.005,.011),(.241,2.027,.001)]),
                       -.018,.021,'onyx')
            blade(a,[(.233,1.944,.023),(.266,1.94,.014),(.315,1.935,.005)],0,.039,'onyx')
            blade(a,[(.225,1.941,.01),(.249,1.906,.013),(.289,1.898,.002)],0,.027,'brass')
            for y in (-.016,.016):
                a.lathe((.291,y,1.93),[(.001,-.024),(.009,.001)],P('Tusk'),7)
            a.tube([(.254,.0,1.923),(.282,.0,1.883),(.309,.0,1.884)], [.008,.006,.002],P('Royal'),6)
            blade(a,[(.027,1.568,.017),(.062,1.626,.026),(.129,1.708,.007),(.149,1.769,.002)],
                -.116,.03,'brass',True)
    for t in (0,pi):
        with a.bind(rot=Rz(t)):jewel(a,0,-.087,1.62,.041,.067,.039)

def crown(a,school,tier,z):
    import gauntlet11,lily11,ash11
    with a.bind((0,0,z)):
        return {0:ash11.cursed,1:winter,2:poison,3:gauntlet11.rage,4:lily11.heal}[school](a,z,tier)


def prism(a,height,w,d,fillet=True,kind='blue'):
    # Two opposed deep keels, twelve individual facets and an offset, stepped frost tip.
    rows=[(.012,0),(.68,.16),(1,.54),(.87,.75),(.016,1)]
    points=[(-1,0),(-.87,-.47),(-.19,-1),(.62,-.747),(1,0),(.71,.61),(.038,1),(-.64,.72)]
    rows=[[(x*w*r,y*d*r,z*height) for x,y in points] for r,z in rows]
    swatches={
        'blue':('Boreal','Glacier','Rill','IceEdge','Glimmer','Crystal','SilverRim'),
        'mint':('TealInlay','SeaFoam','Julep','PureMint','Glimmer','Cypress','PureMint'),
        'gold':('Tarnished','Bronzed','Inlay','Straw','Glimmer','Oxblood','Inlay'),
        'onyx':('Sable','Wine','Oxblood','EmberRind','Straw','Sable','Oxblood'),
    }[kind]
    colors=[(0,1,2,1,1,0,1,2),(5,1,2,3,1,0,2,1),(0,2,1,3,2,1,2,5),
            (3,6,4,2,3,4,6,2) if fillet else (1,2,3,2,1,2,3,2)]
    a.loft(rows,[P(swatches[0])]+[P(swatches[i]) for band in colors for i in band]+[P(swatches[3])])

def fork(a,length,tier):
    # Main ray has a sunken backspine and a diamond point. Side forks are contiguous.
    w=.021 if tier<=1 else .018
    m=length
    blade(a,[(0,.0,.01),(0,.047,w*.93),(0,m*.69,w),(0,m*.907,.022),(0,m,.004)],0,.018,'ice')
    with a.bind((0,0,m*.63)):
        prism(a,m*.405,.031,.023)
    for s in (-1,1):
        with side(a,s):
            for i,where in enumerate([.462] if tier==0 else [.444,.657]):
                with a.bind((.004,0,m*where),Ry(.757)):
                    prism(a,.069 if i==0 else .058,.0131,.014)
                if tier>=2 and not i:
                    with a.bind((.004,.003,m*.217),Ry(1.088)):
                        prism(a,.054,.0095,.009,False)
            for x,v in [(.012,.908),(.019,.863),(.009,.948)]:
                a.orb((x,-.002,v*m),(.007,.012,.008),P('IceEdge'),6,4)

def winter(a,z,tier):
    mount(a,tier)
    radius=(.166,.208,.211,.193)[tier]
    center=1.61+radius
    with a.bind((0,0,center)):
        for t in circle(6):
            with a.bind(rot=Ry(t)):fork(a,radius,tier)
        for t in (0,pi):
            with a.bind(rot=Rz(t)):
                a.disc((0,-.013,0),.041+.005*tier,.024,P('Boreal'),12,.005,P('Rill'))
                for i,q in enumerate(circle(6)):
                    with a.bind(rot=Ry(q)):
                        a.mesh([(0,-.026,0),(-.022,-.033,.036),(.0,-.048,.06),
                            (.022,-.033,.036),(.0,-.07,0)],[(1,0,4),(1,4,2),(2,4,3),(3,4,0)],
                            [P('Boreal'),P('Rill'),P('IceEdge'),P('Glacier')])
                if tier>=1:
                    a.hoop((0,-.036,0),.048,.003,P('IceEdge'),12,5)
                if tier==3:
                    a.orb((0,-.068,0),.014,P('Glimmer'),6,4)
        if tier>=2:
            for t in circle(6):
                with a.bind((0,.026,0),Ry(t+pi/6)):
                    prism(a,.115,.015,.013,False)
    for s in (-1,1):
        with side(a,s):
            if tier==1:
                blade(a,[(.06,1.596,.023),(.089,1.651,.028),(.13,1.684,.025),
                    (.214,1.717,.03),(.254,1.749,.036),(.265,1.789,.028),
                    (.25,1.841,.018),(.208,1.883,.0015)],-.007,.038,'silver')
                blade(a,[(.056,1.578,.013),(.108,1.622,.021),(.159,1.652,.018),(.202,1.654,.002)],
                    .009,.029,'steel')
                for t in (0,pi):
                    with a.bind(rot=M.Diagonal(V((1,1 if t==0 else -1,1)))):stud(a,(.087,-.044,1.639),.017)
            if tier==2:
                for i in range(2):
                    blade(a,[(.035,1.55,.006),(.096,1.625,.029),(.165,1.669,.022+i*.013),
                        (.229+.02*i,1.698+i*.033,.027),(.282+.01*i,1.713+.052*i,.017),
                        (.299+.016*i,1.746+.072*i,.002)],
                        -.037+.056*i,.028,'violet' if i==0 else 'onyx')
                blade(a,[(.069,1.602,.015),(.192,1.72,.026),(.243,1.812,.033),
                    (.246,1.885,.028),(.211,1.949,.016),(.173,1.997,.0015)],.01,.036,'steel')
                blade(a,[(.06,1.599,.009),(.123,1.659,.025),(.202,1.692,.016),
                    (.272,1.701,.005)],-.078,.024,'silver')
                for k in (-1,1):
                    with a.bind(rot=M.Diagonal(V((1,k,1)))):
                        jewel(a,.241,-.031,1.836,.037,.077,.014,'Amethyst','Edged','Zinc')
                        a.disc((.119,-.092,1.629),.031,.02,P('Inlay'),12,.004,P('Straw'))
                        a.orb((.119,-.104,1.629),(.024,.012,.024),P('Royal'),10,5)
            if tier==3:
                arc=[]
                for i in range(17):
                    q=.32+i*.149
                    w=.026*(.895+.08*sin(i*.77))
                    if i>11:w*=1-(i-11)*.19
                    arc.append((.261*sin(q),center-.255*cos(q),w))
                blade(a,arc,.032,.029,'brass')
                for i in range(3):
                    t=i*.5
                    blade(a,soften([(.058,1.572,.013),(.128,1.623-.036*t,.026),
                        (.196,1.67-.06*t,.025),(.271,1.676-.083*t,.019),
                        (.329-.048*t,1.726-.127*t,.001)]),-.033-i*.019,.026,'azure',True)
                with a.bind((.133,.033,2.012),Ry(.61)):
                    prism(a,.083,.022,.021)
                for i in range(3):
                    with a.bind((.178+.035*i,.034,1.991-.047*i),Ry(.752+i*.206)):
                        prism(a,.086-.014*i,.023,.02)
                blade(a,[(.035,1.579,.015),(.12,1.633,.019),(.209,1.679,.022),
                    (.269,1.743,.024),(.315,1.827,.002)],-.012,.031,'brass')
                blade(a,[(.064,1.592,.024),(.183,1.644,.021),(.249,1.677,.002)],.003,.024,'onyx')
                for k in (-1,1):
                    with a.bind(rot=M.Diagonal(V((1,k,1)))):
                        jewel(a,.132,-.069,1.636,.048,.049,.024,'Glacier','Straw')
                    with a.bind((.242,.032+.031*k,1.891),Ry(.39)@M.Diagonal(V((1,-k,1)))):
                        jewel(a,0,0,0,.044,.054,.017,'Glacier','Straw')
                # Two pointed star terminals bridge the ring and the outer frost tips.
                with a.bind((.186,.0,center),Ry(pi/4)):
                    a.box((0,0,0),(.021,.017,.021),P('Straw'),.003)
    if tier==3:
        with a.bind((0,.009,1.978)):prism(a,.125,.043,.028)
    if tier==2:
        for i in range(4):
            x=(-.18,-.116,.116,.18)[i]
            h=1.607 if i in (0,3) else 1.491
            high=1.664 if i in (0,3) else 1.613
            root_x=x if i in (0,3) else .71*x
            a.tube([(root_x,-.005,high),(x,-.007,h+.035),(x,0,h+.016)],
                [.013,.008,.006],P('Bronzed'),8)
            a.orb((x,-.007,h+.035),(.014,.014,.017),P('Inlay'),9,5)
            a.hoop((x,0,h+.014),.009,.0031,P('Straw'),9,5,Ry(pi/2))
            with a.part('Icicle'+str(i),(x,0,h+z)) as pendent:
                for j in range(3):
                    pendent.hoop((0,0,-.014*j),.009,.0026,P('Inlay'),9,5,
                        Rx(0) if j%2==0 else Ry(pi/2))
                pendent.orb((0,0,-.041),.014,P('Inlay'),9,6)
                with pendent.bind((0,0,-.047),Rx(pi)):prism(pendent,.113,.019,.018)
    return 2.084 if tier==3 else center+radius
