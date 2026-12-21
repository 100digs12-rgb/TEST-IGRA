"""Three small cursed curios for the two-row wall case. Local zero lies on the shelf."""
from smith11 import *

def cabinet(a):
    w=2.607
    d=.584
    # Deep blue back set into the mortices. Split each inset from the rails.
    for i in range(5):
        x=(i-2)*.484
        for row in (0,1):
            z=.08+.571*row
            a.box((x,.267,z+.256),(.49,.101,.534),F,.009)
            a.box((x,.211,z+.256),(.451,.027,.503),N,.006,edge=F)
    for i in range(3):
        z=.08+.571*i
        a.box((0,-.013,z-.03),(w,d,.06),P,.008,edge=B)
        a.box((0,-.326,z-.027),(w,.062,.047),P,.004,edge=B)
        if i!=1:
            dz=.042 if i==2 else -.063
            a.box((0,-.307,z+dz),(w,.114,.071 if i==2 else .034),O,.009,edge=P)
        if i!=2:
            for j in range(4):
                a.box(((j-1.5)*.484,-.052,z+.253),(.034,.536,.511),W,.003,edge=P)
    for j in range(4):peg(a,((j-1.5)*.484,-.364,.624),.026)
    for s in (-1,1):
        a.box((s*1.253,.034,.635),(.102,.573,1.228),D,.008,edge=P)
        a.box((s*1.253,-.307,.63),(.107,.117,1.212),P,.01,edge=B)
        a.box((s*1.245,.346,.631),(.108,.113,1.188),S,.012)
        for t in (0,1):
            with a.bind((s*1.311,-.348,1.297 if t else -.004),Matrix.Diagonal((-s,1.,1.-2*t))):
                shape=[(0,0),(.193,0),(.193,.067),(.149,.079),(.102,.108),(.076,.15),(.067,.185),(0,.185)]
                plate(a,(0,0,0),shape,.063,.008,G,L,A)
                peg(a,(.053,-.034,.052),.033)
    return a

def socket(a):
    # Faceted dark plinth with a raised gilt bead on both edges.
    a.lathe(ZERO,[(.121,0),(.14,.009),(.14,.018),(.133,.059),(.126,.066),(.111,.071)],
        [S]+[A]*8+[G]*8+[S]*8+[G]*8+[A]*8+[F],8,phase=pi/8)
    a.cyl((0,0,.074),.059,.019,F,10,.004,edge=M)
    for q in circle(8):
        with a.bind(ZERO,Rz(q)):
            peg(a,(0,-.126,.037),.011,n=7)
            a.box((.051,-.122,.036),(.009,.014,.049),G,.002,Rx(-.134),L)

def clover(a):
    for k in range(4):
        # The central fold of a leaf is a ridge between two separate lobes.
        with a.bind((0,-.009,.276),Ry(pi/4+pi/2*k)):
            for s in (-1,1):
                with a.bind((0,0,.002),Matrix.Diagonal((s*.889,1.,.844))):
                    pts=[(.001,.002),(.012,.006),(.039,.032),(.058,.058),(.059,.073),
                         (.051,.086),(.033,.092),(.019,.091),(.009,.082),(.002,.067)]
                    hub=Vector((.021,.061))
                    rings=[[(p.x,y*(1.17-.34*p.y/.092),p.y) for p in (hub.lerp(Vector(coord),scale) for coord in pts)]
                        for scale,y in ((.41,.016),(.93,.01),(1,-.002),(.911,-.014),(.556,-.022),(.185,-.025))]
                    jade='SmithJade'
                    leaf='SmithLeaf'
                    a.loft(rings,[jade]+[jade]*30+[jade,leaf,jade,leaf,leaf,leaf,leaf,jade,jade,jade]+[leaf]*11)
    a.orb((0,-.023,.276),.009,'SmithLeaf',9,4)
    ribbon(a,[(.0,.273,.4),(.008,.225,.7),(.0,.194,.94),(-.019,.175,1.16)],.006,.013,.012,'SmithJade','SmithLeaf','SmithJade')
    # A thin stem connects the clover to its horseshoe at the back.
    a.tube([(-.018,.006,.178),(-.028,.014,.154),(-.03,.01,.151)],.004,'SmithJade',6)
    pts=[(-.104,.391,.806),(-.125,.344,.894),(-.142,.268,.953),(-.13,.205,.976),
         (-.084,.144,1.132),(0,.116,1.189),(.084,.144,1.132),(.13,.205,.976),
         (.142,.268,.953),(.125,.344,.894),(.104,.391,.806)]
    ribbon(a,pts,0,.071,.061,G,L,A,3)
    for s in (-1,1):
        a.box((.106*s,0,.397),(.089,.078,.049),G,.008,Ry(-s*.415),L)
        for x,z in ((.137,.308),(.141,.232)):peg(a,(x*s,-.033,z),.014)
        with a.bind((.067*s,-.031,.137),Ry(-.498*s)):
            a.box(ZERO,(.045,.009,.031),A,.004,edge=L)
            a.box((0,-.004,0),(.036,.004,.021),O,.002)
    peg(a,(0,-.033,.114),.016)

def hourglass(a):
    dark='SmithDeep'
    aqua='SmithSand'
    white='SmithFoam'
    poly=[(0,.468),(.048,.446),(.119,.419),(.172,.411),(.177,.311),
          (.158,.24),(.117,.173),(.063,.118),(0,.073),
          (-.063,.118),(-.117,.173),(-.158,.24),(-.177,.311),(-.172,.411),(-.119,.419),(-.048,.446)]
    plate(a,ZERO,poly,.052,.006,A,L,A)
    plate(a,(0,-.024,0),[(p.x,p.y) for p in folded(poly,.012)],.024,.004,G,L,A)
    plate(a,(0,-.038,0),[(p.x,p.y) for p in folded(poly,.032)],.024,.006,S,M,F)
    plate(a,(0,-.05,0),[(p.x,p.y) for p in folded(poly,.039)],.007,.002,N,F)
    for s in (-1,1):
        ribbon(a,[(s*.148,.4),(s*.075,.421),(0,.45)],-.037,.023,.021,M,E,S)
        for x,z,ang in ((.151,.393,.089),(.156,.302,.232)):
            a.box((x*s,-.04,z),(.041,.032,.048),G,.006,Ry(ang*s),L)
            peg(a,(x*s,-.059,z),.013)
    for z in (.104,.437):
        a.box((0,-.039,z),(.049,.031,.047),G,.004,Ry(pi*.25),L)
        peg(a,(0,-.058,z),.016)
    # Backplate and curved leather grip. Both ends are riveted into the reinforcing strip.
    with a.bind((0,.026,.265),Rz(pi)):
        a.box((0,0,0),(.108,.025,.211),S,.009,edge=E)
        for s in (-1,1):
            a.box((0,-.017,s*.084),(.082,.023,.039),A,.005,edge=G)
            for x in (-.03,.03):peg(a,(x,-.03,s*.084),.009,n=7)
            a.box((0,-.048,s*.066),(.039,.065,.022),H,.004,Rx(s*.418))
        a.cyl((0,-.081,0),.021,.116,H,8,.003)
        for z in (-.044,.044):a.cyl((0,-.081,z),.023,.013,G,8,.003,edge=L)
    with a.bind((0,-.105,.271)):
        for s in (-1,1):
            a.cyl((0,0,s*.099),.072,.022,G,12,.004,edge=L)
            a.cyl((0,0,s*.084),.058,.01,dark,12,.003)
        outline=[(.057,.086),(.055,.067),(.049,.051),(.041,.039),
             (.024,.022),(.011,.011),(.008,.005)]
        a.lathe(ZERO,[(x,-z) for x,z in outline]+list(reversed(outline)),'SmithGlass',14)
        a.lathe(ZERO,[(.049,-.084),(.049,-.071),(.035,-.054),(.016,-.046),(.002,-.033)],
                [dark]+[dark]*14+[aqua]*28+[white]*15,14)
        a.lathe(ZERO,[(.004,.003),(.019,.023),(.037,.041),(.042,.05),(.043,.056)],
                [aqua]+[dark]*28+[aqua]*28+[white],14)
        a.tube([(0,.001,.025),(0,.001,-.034)],.0026,white,6)
        for s in (-1,1):
            t=[(x*.841*s,-x*.542,s*z) for x,z in outline[1:]]
            a.tube(t,[.001,.0028,.0031,.0027,.0013,.0009],white,5)
            a.tube([(-x*.992,y*.71,z) for x,y,z in t],.0017,aqua,4)


def discord(a):
    # The upper and lower arc of each orbit is built around the recess, so the
    # angle of the sockets, not a painted line on a sphere, carries the scowl.
    a.lathe((0,.027,0),[(.044,.182,.047),(.089,.207,.061),(.114,.27,.078),
             (.129,.313,.087),(.112,.373,.086),(.074,.41,.054),(.016,.416,.023)],WINE,14)
    a.orb((0,-.013,.185),(.073,.044,.085),F,12,6,power_z=.69)
    a.lathe((0,.012,0),[(.023,.085,.05,0,-.028),(.057,.118,.053),(.074,.141,.058),
                    (.078,.194,.053),(.076,.233,.056)],WINE,10)
    a.lathe((0,.0,0),[(.013,.075,.037,0,-.019),(.018,.114,.048,0,-.019),(.028,.127,.05)],A,8)
    for s in (-1,1):
        with a.bind(ZERO,Matrix.Diagonal((s,1.,1.))):
            a.tube([(.071,.011,.344),(.117,.012,.357),(.147,.019,.382),(.15,.024,.401),
                    (.135,.024,.427),(.111,.023,.451),(.074,.023,.474)],
                [.063,.058,.044,.036,.027,.014,.0015],WINE,9)
            # Faceted hot side of the horn.
            rings=[]
            for x,y,z,r,q in ((.108,.014,.353,.059,.78),(.145,.019,.382,.046,.23),(.15,.024,.402,.038,-.18),
                    (.133,.024,.428,.027,-.651),(.111,.023,.451,.015,-.808),(.074,.023,.474,.0018,-1.088)):
                rings.append([(x+r*cos(q)*cos(t),y+r*sin(t),z-r*sin(q)*cos(t)) for t in circle(9)])
            a.loft(rings,[WINE]+sum((([WINE,WINE,RED,RED,WINE,WINE,RED,RED,WINE] if j<3 else
                    [RUBY,RED,RED,WINE,WINE,RED,RED,RUBY,RUBY]) for j in range(5)),[])+[RUBY])
            cheek=[(.013,.283),(.051,.297),(.075,.308),(.113,.327),(.13,.31),(.143,.288),
                   (.162,.268),(.135,.242),(.101,.229),(.072,.219),(.044,.211),(.028,.229)]
            aperture=[(.019,.264),(.036,.268),(.062,.277),(.098,.297),(.107,.288),(.108,.272),
                      (.105,.258),(.096,.244),(.08,.237),(.054,.235),(.039,.24),(.026,.248)]
            rows=[]
            for k,y in ((1.096,-.026),(1,-.068),(.785,-.088),(.186,-.094),(.0,-.091),(-.132,-.068)):
                row=[]
                for p,q in zip(cheek,aperture):
                    x,z=Vector(q).lerp(Vector(p),k)
                    row.append((x,y+.018*(x/.136)**2,z))
                rows.append(row)
            # Bridge behind the recess closes the back but leaves its centre hollow.
            a.loft(list(reversed(rows)),[WINE]*12+[RED]*12+[RED,WINE,RED,WINE,RED,RED,RED,WINE,RED,RED,RED,WINE]+[WINE]*36,loop=True)
            a.orb((.065,-.057,.267),(.052,.026,.034),F,12,6,Ry(-.213))
            a.orb((.062,-.075,.26),(.027,.011,.019),RUBY,12,6,Ry(-.2))
            a.orb((.06,-.085,.26),(.012,.006,.011),COAL,10,5)
            # Crown, the slanted eyebrow, cheekbone and forked lower jaw.
            plate(a,(0,-.053,0),[(0,.307),(.004,.403),(.042,.414),(.078,.397),(.111,.379),
                  (.123,.331),(.053,.302),(.013,.281)],.062,.009,RED,WINE)
            plate(a,(0,-.085,0),[(.001,.292),(.026,.324),(.107,.355),(.13,.324),
                    (.084,.297),(.026,.27),(.009,.272)],.042,.006,RED,WINE)
            ribbon(a,[(.088,.237,1.08),(.081,.199,.79),(.077,.154,.66),(.061,.126,.774),
                    (.0,.094,1.09)],-.052,.029,.045,WINE,RED,WINE,2)
            for x,z,d,w in ((.014,.209,-.054,.02),(.045,.209,-.041,.018),(.066,.218,-.031,.014),
                            (.0,.085,.043,.018),(.031,.102,.049,.015),(.056,.123,.039,.013)):
                if x==0 and s<0:continue
                rows=[[(x+w*b,-.08+w*c,z) for b,c in ((-1,-1),(0,-1.34),(1,-1),(1,.842),(-1,.811))],
                      [(x+w*.096*b,-.088+.087*w*c,z+d) for b,c in ((-1,-1),(0,-1.34),(1,-1),(1,.842),(-1,.811))]]
                if d<0:rows.reverse()
                a.loft(rows,[WINE,RED,WINE,RED,WINE,RED,WINE])
            plate(a,(0,-.079,0),[(.0,.206),(.005,.261),(.026,.237),(.064,.216),(.052,.204)],.026,.004,RED,WINE)
            # Black hairline splits branch off the fissure.
            for x,z,q in ((.042,.367,1),(.083,.322,-1),(.112,.242,1)):
                p=-.085 if z>.33 else (-.107 if z>.3 else -.077)
                a.tube([(x,p,z+.034),(x+q*.01,p-.001,z+.021),(x+q*.007,p,z+.015),
                        (x+q*.023,p,z-.006)],[.0004,.0026,.002,.0004],F,5)
    plate(a,(0,-.093,0),[(-.019,.219),(-.008,.243),(0,.251),(.009,.242),(.022,.215),(.014,.205),
            (0,.213),(-.011,.204)],.013,.002,F,WINE)
    mark=len(a.v)
    ribbon(a,[(.025,.426,.26),(.013,.404,1.3),(.019,.381,.781),(-.02,.344,1.2),(.003,.328,.913),
              (-.009,.302,.76),(.004,.282,.471),(0,.249,.09)],-.104,.026,.024,WINE,RED,WINE,n=1)
    ribbon(a,[(.024,.425,.113),(.008,.404,1.214),(.019,.382,.884),(-.018,.344,.94),(.003,.327,.669),
              (-.009,.302,.624),(.004,.282,.273),(0,.251,.13)],-.118,.014,.005,COAL,RUBY,RED,n=1)
    for i in range(mark,len(a.v)):
        x,y,z=a.v[i]
        # Sink the hot exposed seam into the receding forehead.
        a.v[i]=(x,y+.001+.027*max(0,min(1,(z-.324)/.066)),z)

def relic(root,fit):
    name=root.name
    a=Cut('Витрина' if name=='Relics' else ['Удача','Раздор','Отсрочка'][fit['i']])
    if name=='Relics':cabinet(a)
    else:
        socket(a)
        [clover,discord,hourglass][fit['i']](a)
    finish(name+'.Geo',a)
