"""A raised, armoured clenched fist. Finger plates follow bent phalanges
with a saddle along the back of the hand. All profile dimensions in metres."""
from math import sin,cos,pi,sqrt
from mathutils import Vector as V, Matrix as M
from models.form import Rx,Ry,Rz,circle,X,Y,Z
from rods11 import paint as P
from heads11 import side,bands,stud,jewel,blade,mount

# dark side, plane, half light, bright cut, cuff
METAL=(
    ('Quench','Mail','Zinc','Edged','Zinc'),
    ('Tarnished','Bronzed','BrassRed','Inlay','Bronzed'),
    ('Sable','Mail','Zinc','Edged','Ferric'),
    ('Tarnished','BrassRed','HardGold','Straw','HardGold'))
# Cross-section for embossed plates. The peaked ridge on the front catches light.
HALF=[(-1,-.28),(-.86,-.78),(-.39,-1.03),(.22,-1.08),(.81,-.86),(1,-.47),
      (1,.38),(.73,.82),(.18,1.04),(-.54,.99),(-.91,.73),(-1,.36)]

def shell(a,tier,levels,edge=False):
    # width, thickness, height, shift across, forward
    dark,plane,half,hot,rim=METAL[tier]
    rings=[]
    for w,d,h,q,y in levels:
        rings.append([(q+u*w,y+v*d,h) for u,v in HALF])
    lower=[dark,plane,plane,half,plane,dark,dark,plane,half,plane,dark,dark]
    main=[plane,half,half,plane,plane,dark,plane,half,half,plane,plane,dark]
    chamfer=[half,hot,half,hot,half,plane,half,hot,hot,half,half,plane]
    mats=[P(dark)]
    for i in range(len(rings)-1):
        m=chamfer if i==len(rings)-2 or i==0 and edge else lower if i==0 else main
        mats.extend(P(c) for c in m)
    a.loft(rings,mats+[P(half)])

def hand(a,tier):
    dark,flat,field,shine,cuff=METAL[tier]
    # The palm is narrow at the heel and arches into the bases of the fingers.
    leather='Quench' if tier!=3 else 'Oxblood'
    a.lathe((0,0,0),[(.073,-.026,.061,0,.002),(.09,.011,.078,-.012,0),
        (.134,.069,.083,-.004,.003),(.145,.118,.074,0,.011),
        (.135,.172,.074,0,.015),(.105,.191,.054,-.014,.007)],P(leather),16,phase=.17)
    with a.bind((.004,0,.004),Ry(.018)):
        shell(a,tier,[(.074,.06,-.031,0,0),(.09,.07,-.008,0,.001),
            (.123,.072,.022,.005,.006),(.146,.077,.093,.003,.012),
            (.133,.073,.118,-.001,.016),(.119,.067,.123,-.004,.021)])
    # Knuckles are staggered in height and palm depth. The last two fingers
    # are tucked in and the index slopes in the opposite direction.
    for i,(x,y,z,roll,r) in enumerate([(-.112,-.004,.184,-.24,.039),
             (-.036,-.018,.209,-.064,.042),(.044,-.017,.201,.117,.039),
             (.115,-.004,.175,.257,.035)]):
        with a.bind((x,y,z),Ry(roll)@Rz(.088*(i-1))):
            a.tube([(0,.057,-.104),(0,.065,-.041),(0,.04,.01),(0,-.013,.018),
                    (0,-.061,-.008),(0,-.069,-.051),(0,-.046,-.074)],
                    [r*.88,r,r,r,r*.94,r*.86,r*.72],P('Quench'),9)
            # Direction of the broad upper knuckle is almost perpendicular
            # to that of the curled middle phalanx. An actual dark hinge separates them.
            with a.bind((0,.006,.008),Rx(1.34)):
                shell(a,tier,[(r*.74,.024,-.065,0,0),(r,.035,-.044,0,0),
                    (r*1.04,.041,.016,0,0),(r,.041,.043,0,0),(r*.78,.031,.053,0,0)],True)
                if tier>=2:
                    a.box((0,-.038,.004),(r*1.52,.012,.06),P('Ferric' if tier==2 else 'HardGold'),.005,edge=P('Inlay'))
            with a.bind((0,-.068,-.025),Rx(-.247)):
                shell(a,tier,[(r*.79,.025,-.054,0,.01),(r*.966,.035,-.044,0,.005),
                    (r,.039,.004,0,0),(r,.041,.031,0,.002),(r*.88,.034,.044,0,.006)])
                a.box((0,-.039,-.026),(r*1.52,.008,.009),P('HardGold' if tier else 'Zinc'),.003,edge=P(shine))
                if tier>=2:
                    jewel(a,0,-.041,.006,.012,.016,.005,'EmberRind' if tier==3 else 'Royal','Inlay','Bronzed')
                else:
                    stud(a,(0,-.042,.009),.004,material=shine)
            with a.bind((0,-.044,-.086),Rx(-1.07)):
                shell(a,tier,[(r*.56,.019,-.034,0,0),(r*.89,.027,-.016,0,0),
                    (r*.876,.029,.022,0,0),(r*.66,.02,.031,0,0)])
            # A bright ridge over each tendon on the back of the hand.
            with a.bind((0,.065,-.077),Rx(.063)):
                shell(a,tier,[(r*.72,.013,-.092,0,0),(r,.025,-.057,0,0),
                    (r,.03,.048,0,0),(r*.86,.019,.063,0,0)])
                a.bar((0,.029,-.05),(0,.033,.05),.012,.009,P(shine),.002)

    # Opposed thumb. The root is below the index, crosses the middle joint
    # and rests diagonally across the first two curled fingers.
    a.tube([(-.051,-.015,.009),(-.116,-.053,.042),(-.122,-.094,.088),
            (-.086,-.136,.122),(-.043,-.139,.139),(.029,-.134,.124)],
            [.066,.062,.047,.044,.036,.035],P('Quench'),11)
    with a.bind((-.104,-.098,.088),Ry(.576)@Rx(.531)):
        shell(a,tier,[(.036,.037,-.081,-.002,0),(.051,.052,-.059,0,.002),
            (.053,.047,.003,0,0),(.052,.044,.042,.005,-.001),
            (.043,.036,.055,.006,-.003)],True)
        a.disc((-.006,-.049,-.04),.019,.01,P('Mail'),12,.003,P(shine))
        a.orb((-.006,-.057,-.04),(.012,.006,.012),P(shine),8,5)
    with a.bind((-.025,-.139,.141),Ry(1.78)@Rx(.021)@Rz(.102)):
        shell(a,tier,[(.035,.035,-.068,.001,0),(.048,.043,-.056,0,0),
            (.047,.04,-.023,0,.002),(.04,.04,.038,.002,.003),
            (.029,.034,.063,.003,.008),(.023,.026,.072,.005,.009)],True)
        bands(a,[(.046,-.057),(.051,-.051),(.051,-.037),(.046,-.031)],
              [field,shine,cuff],12)
        a.box((0,-.041,.014),(.056,.009,.054),P(field),.004,edge=P(shine))
        if tier>=2:
            a.profile([(-.019,-.009),(.009,-.005),(.002,.003),(.019,.011),(-.011,.008),(-.005,.002)],
                (0,-.046,.013),.004,P('Inlay'))
    # Back of the gauntlet faces the target; a raised dorsal badge is visible
    # in over-the-shoulder shots and when the weapon rests on its side.
    with a.bind((0,.091,.059),Rz(pi)@Rx(.1)):
        a.disc((0,0,0),.074,.039,P('Sable'),10,.007,P(shine))
        a.disc((0,-.023,0),.065,.024,P(cuff),10,.006,P(field))
        jewel(a,0,-.037,.0,.044,.055,.014,('Zinc','Bronzed','Amethyst','Ferric')[tier],shine,flat)
        for t in (0,pi):stud(a,(.053*cos(t),-.036,0),.007,material=shine)

def shock(a,outline,dim):
    # Tapered, faceted lightning in high relief. Pairs of asymmetric edges
    # form the silhouette; a raised central zig-zag follows the miter.
    rings=[]
    for xl,yl,xr,yr in outline:
        w=sqrt((xr-xl)**2+(yr-yl)**2)
        d=.023*min(1,w/.031)
        xm=xl*.407+xr*.593;ym=yl*.407+yr*.593
        rings.append([(xl,-d*.27,yl),(xm,-d,ym),(xr,-d*.32,yr),
                      (xr,d*.32,yr),(xm,d,ym),(xl,d*.27,yl)])
    row=['Orpiment','GiltSpark','HardGold','GiltSpark','Orpiment','Bronzed'] if dim else [
        'GiltSpark','Thunder','HardGold','Thunder','GiltSpark','Orpiment']
    a.loft(rings,[P('Bronzed')]+[P(m) for i in range(len(rings)-1) for m in row]+[P('GiltSpark')])

def knell(a,tier):
    # The halo passes behind the head. Cutouts are real holes.
    center=1.804
    if tier==3:
        for i in (0,1):
            t=.208+.04*i
            p=[]
            for j in range(31):
                u=.455+j*.17912
                p.append((t*sin(u),center-t*cos(u),.011+.002*i))
            blade(a,p,.049,.025,'brass')
        for q in circle(12):
            with a.bind((0,.049,center),Ry(q)):
                a.box((0,0,.228),(.014,.028,.052),P('HardGold'),.004,edge=P('Inlay'))
                if abs(q)<.1 or q>5.3 or q<.76:
                    for side0 in (-1,1):
                        with a.bind(rot=M.Diagonal(V((1,side0,1)))):
                            jewel(a,0,-.014,.263,.029,.052,.028,'EmberRind','Straw','Inlay')
    for s in (-1,1):
        with side(a,s):
            if tier==0 and s==1:continue
            if tier>=1:
                blade(a,[(.03,1.574,.015),(.076,1.623,.027),(.136,1.65,.029),(.19,1.667,.018),
                    (.221,1.696,.001)],-.024,.036,'brass' if tier!=2 else 'onyx',True)
            if tier>=2:
                for i in range(2 if tier==2 else 4):
                    f=i/3
                    path=[(.06,1.55,.008),(.116,1.606,.037),(.164+.034*f,1.662-.068*f,.029),
                        (.221+.002*f,1.69-.097*f,.021),(.271-.018*f,1.708-.127*f,.018),
                        (.303-.042*f,1.751-.156*f,.011),(.313-.038*f,1.804-.196*f,.001)]
                    blade(a,path,-.012-.024*i,.039,'violet' if tier==2 else 'red',True)
                for k in (-1,1):
                    with a.bind(rot=M.Diagonal(V((1,k,1)))):
                        a.disc((.122,-.102,1.618),.049,.021,P('Inlay'),14,.008,P('Bronzed'))
                        a.orb((.122,-.116,1.618),(.032,.016,.032),P('Royal' if tier==2 else 'EmberRind'),10,6)
                        a.orb((.133,-.13,1.629),.007,P('Straw'),7,4)
            if tier==3:
                with a.bind((0,-.042,0)):
                    shock(a,[(.141,1.637,.179,1.616),(.245,1.789,.27,1.768),
                            (.295,1.81,.326,1.8),(.246,1.909,.276,1.912),
                            (.279,1.943,.307,1.95),(.243,2.035,.246,2.035)],False)
                    shock(a,[(.27,1.864,.294,1.841),(.319,1.895,.335,1.892),
                        (.355,1.988,.357,1.987)],False)
            else:
                with a.bind((0,-.006,0)):
                    shock(a,[(.043,1.646,.08,1.6),(.111,1.689,.149,1.664),(.199,1.733,.287,1.727),
                        (.156,1.888,.226,1.839),(.236,1.861,.336,1.797),(.178,1.967,.246,1.941),
                        (.153,2.043,.156,2.043)],tier<2)


def rage(a,z,tier):
    mount(a,tier)
    knell(a,tier)
    body=['Mail','Tarnished','Oxblood','Ferric'][tier]
    trim=['Zinc','Bronzed','Inlay','HardGold'][tier]
    bands(a,[(.063,1.621),(.078,1.634),(.077,1.649),(.097,1.704),(.106,1.717),
        (.103,1.73),(.089,1.739)],[trim,body,body,trim,'Inlay' if tier else 'Edged',trim],14)
    for t in circle(8):
        with a.bind(rot=Rz(t)):
            if tier>=1:
                a.bar((0,-.076,1.64),(0,-.095,1.71),.017,.009,P(trim),.003,edge=P('Inlay'))
            if tier==1:stud(a,(0,-.086,1.662),.013)
    if tier==0:
        a.hoop((0,0,1.675),.088,.011,P('DarkElm'),16,7,Ry(-.068))
        a.hoop((0,0,1.692),.093,.009,P('DarkElm'),16,7,Ry(-.12))
    with a.bind((.003,.003,1.734),Ry(.074 if tier<=1 else .018)@Rz(.045)):
        hand(a,tier)
    return 2.013
