"""A small pressure system and an abandoned moulding press.
Z up. The regulator, spindle, nozzle and ram have independent pivots.
"""
from math import sin,cos,pi
from mathutils import Vector
from models.form import I,Rx,Ry,Rz,circle
from loft11 import F,SIDE,nut,pin,sloping
from factory import stripe

def joint(a,p,r,rot=I,feet=False,n=8):
    # Round flanges with a bright centre gasket and a ring of studs.
    with a.bind(p,rot):
        a.cyl((0,0,0),r*1.275,.423*r,'Oxide',14,.03*r,edge='Rust')
        a.cyl((0,0,0),r*1.301,.11*r,'Rust',14,.013*r)
        for t in circle(n):
            x=cos(t)*1.131*r;y=sin(t)*1.131*r
            a.cyl((x,y,.256*r),r*.107,r*.142,'Glaze',6)
            if not feet:a.cyl((x,y,-.248*r),r*.108,r*.107,'Rust',6)

def elbow(a,path,r,mat='Rust',n=16):
    # Each bend has its own outer and inner radii, no mitred box corner.
    a.tube(path,r,mat,n)

def valve(a,at,r):
    x,y,z=at
    a.disc((x,y+.128,z),r*.212,.286,'Glaze',12,.013)
    a.disc((x,y+.197,z),r*.348,.073,'Oxide',10,.013,edge='Rust')
    with a.part('Wheel',at) as b:
        b.lathe((0,0,0),[(r*.876,-.052),(r*.966,-.052),(r*1.018,-.031),
            (r*1.018,.032),(r*.966,.053),(r*.876,.053),(r*.83,.026),(r*.83,-.034)],'Circus',20,F,loop=True)
        for t in circle(6):
            with b.bind(rot=Ry(t)):
                b.profile([(-.156*r,.101*r),(.156*r,.101*r),(.079*r,.86*r),(-.079*r,.86*r)],(0,0,0),.059,'Circus')
                b.orb((0,-.045,r*.91),(.018,.012,.018),'Rust',6,3)
        b.disc((0,0,0),r*.278,.128,'Circus',12,.014,edge='Rust')
        b.disc((0,-.071,0),r*.237,.034,'Rust',10,.007,edge='Glaze')
        b.disc((0,-.092,0),r*.151,.034,'Glaze',6,.005,edge='Brassy')

def dial(a,at,r):
    x,y,z=at
    a.disc((x,y+.117,z),r*.682,.241,'Oxide',12,.011,edge='Rust')
    a.disc((x,y,z),r,.139,'Tarnish',18,.018,edge='Glaze')
    a.disc((x,y-.071,z),.864*r,.026,'Porcelain',20)
    a.hoop((x,y-.073,z),r*.947,.086*r,'Brassy',20,6)
    for i in range(-8,9):
        t=i*.266
        with a.bind((x,y-.087,z),Ry(t)):
            a.box((0,0,.718*r),(.052*r if i%2==0 else .03*r,.012,.197*r if i%2==0 else .112*r),
                  'Scar' if i>5 else 'Thread')
    for t in circle(4):
        nut(a,(x+sin(t)*.949*r,y-.094,z+cos(t)*.949*r),.058*r,'Rust')
    with a.part('Pointer',(x,y-.104,z)) as b:
        b.profile([(0,.725*r),(-.054*r,.022),(-.051*r,-.412*r),(.072*r,-.412*r),(.046*r,.023)],(0,0,0),.011,'Thread')
        b.disc((0,-.006,0),r*.137,.017,'Coal',10)
        b.disc((0,-.021,0),r*.071,.015,'Glaze',8)

def relief(a,p):
    x,y,z=p
    a.cyl((x,y,z+.101),.053,.212,'Glaze',10,.006)
    a.cyl((x,y,z+.037),.089,.061,'Rust',8,.012,edge='Brassy')
    a.cyl((x,y,z+.127),.071,.058,'Tarnish',8,.009,edge='Glaze')
    a.cyl((x,y,z+.244),.021,.096,'Glaze',8)
    a.cyl((x,y,z+.277),.103,.048,'Circus',10,.01,edge='Glaze')
    a.disc((x,y-.094,z+.14),.036,.143,'Brassy',9,.006)
    a.disc((x,y-.164,z+.14),.043,.038,'Glaze',9,.005)
    a.disc((x,y-.184,z+.14),.027,.007,'Rafter',9)
    with a.part('Vent',(x,y-.188,z+.14)):pass

def hatch(a):
    # A shallow arch on a rolled red-hot sheet, with ribs obscuring the
    # centre. The visible light has a physical grate at floor level.
    with a.bind((-.112,-.661,.16)):
        def arch(w,h,z):
            return [(-w,z),(w,z)]+[(w*cos(t*pi/10),h+.223*sin(t*pi/10)) for t in range(11)]
        a.profile(arch(.487,.632,0),(0,.132,0),.34,'Rafter')
        a.profile(arch(.458,.601,.039),(0,-.036,0),.091,'Rust')
        a.profile(arch(.347,.517,.142),(0,-.086,0),.029,'Oxide')
        a.profile(arch(.285,.481,.196),(0,-.109,0),.035,'Coal')
        for i in range(-2,3):
            h=.416-i*i*.032
            x=i*.107
            a.box((x,-.128,.233+h*.5),(.069,.034,h),'RedHot',.014,edge='Blaze')
            a.box((x,-.147,.238+h*.421),(.041,.007,h*.753),'Blaze',.003)
            a.box((x,-.154,.259+h*.337),(.023,.007,h*.591),'Filament',.003)
        for j in range(6):
            t=j*pi/5
            pin(a,(.401*cos(t),-.085,.589+.171*sin(t)),.039)
        for s in (-1,1):
            pin(a,(s*.327,-.09,.098),.039)
            a.box((s*.449,-.021,.157),(.152,.136,.285),'Oxide',.024,edge='Rust')
            a.box((s*.46,-.064,-.09),(.244,.323,.14),'Oxide',.021,edge='Rust')
        for z in (.274,.522):
            a.box((-.357,-.117,z),(.105,.066,.103),'Rust',.014,edge='Glaze')
        a.box((.29,-.152,.235),(.333,.078,.073),'Rust',.009,edge='Glaze')
        a.box((.359,-.163,.223),(.059,.092,.146),'Glaze',.008,edge='Rust')
        pin(a,(.177,-.191,.237),.026)

def boiler(a):
    x=.157;y=.107
    a.lathe((x,y,0),[(.765,.023),(.83,.049),(.833,.157),(.749,.276),(.757,1.976),
        (.742,2.411),(.721,2.492),(.632,2.584),(.48,2.664),(.241,2.704)],'Patina',20)
    a.cyl((x,y,.068),.86,.132,'Oxide',18,.021,edge='Rust')
    for z,b in ((.202,.078),(1.322,.082),(2.341,.14)):
        a.cyl((x,y,z),.803,b,'Oxide',18,.013,edge='Rust')
        for t in circle(16):
            p=(x+sin(t)*.804,y-cos(t)*.804,z)
            nut(a,p,.032 if z<2 else .044,'Glaze',Rz(t)@F)
        a.hoop((x,y,z-.476*b),.799,.013,'Glaze',18,4,I)
    for s in (-1,1):
        for t in (-1,1):
            dx=x+.49*s;dy=y+.51*t
            with a.bind((dx,dy,0),Rz(pi*.25*s*(-t))):
                a.box((0,0,.089),(.298,.284,.178),'Oxide',.019,edge='Rust')
                a.profile([(-.124,.106),(.124,.106),(.076,.389),(-.076,.389)],(0,0,0),.166,'Rust')
    # Recessed access port and a low side flange.
    a.cyl((.916,.171,1.533),.387,.244,'Rafter',14,.021,SIDE,edge='Rust')
    joint(a,(1.053,.171,1.533),.342,SIDE,n=10)
    a.cyl((1.123,.171,1.533),.297,.111,'Patina',14,.014,SIDE,edge='Glaze')
    # Long return along the left edge.
    route=[(-.973,-.098,0),(-.973,-.098,.458),(-.923,-.098,.592),(-.811,-.098,.641),
        (-.781,-.098,.791),(-.781,-.098,1.946),(-.748,-.098,2.068),(-.654,-.098,2.155),
        (-.553,-.098,2.172),(-.337,-.098,2.172)]
    elbow(a,route,.129,'Rust',12)
    for p,r in (((-.973,-.098,.052),.177),((-.781,-.098,.978),.142),((-.781,-.098,1.852),.143)):
        joint(a,p,r,feet=p[2]<.1)
    # Steam dome, vent and safety spring.
    a.cyl((-.114,.151,2.765),.184,.312,'Rust',12)
    joint(a,(-.114,.151,2.855),.166)
    a.cyl((.457,.093,2.742),.086,.242,'Rust',12)
    relief(a,(.457,.093,2.846))
    for j in range(4):a.hoop((.457,.093,2.676+j*.042),.095,.019,'Glaze',12,4,I)
    hatch(a)
    a.disc((.492,-.568,1.414),.231,.318,'Oxide',14,.022,edge='Rust')
    a.disc((.492,-.734,1.414),.171,.103,'Rafter',12,.011,edge='Glaze')
    valve(a,(.492,-.868,1.414),.401)
    sloping(a,(.129,-.628,1.632),(.129,-.628,1.969),.051,'Rust')
    a.disc((.129,-.575,1.664),.107,.197,'Tarnish',10,.013)
    dial(a,(.129,-.681,2.006),.243)


def tubes(a):
    # A heavy tee, the visibly smaller return and a larger top service cap.
    elbow(a,[(-.706,.141,.031),(-.706,.141,2.322)],.363)
    elbow(a,[(-.704,.154,1.94),(.25,.154,1.94),(.411,.154,1.91),(.562,.154,1.791),
        (.648,.154,1.649),(.663,.154,1.393),(.663,.154,.038)],.263,'Rust',14)
    # Large street bend at the front displaces the handwheel into easy reach.
    elbow(a,[(-.714,.123,1.867),(-.714,.062,1.398),(-.674,-.111,1.155),
        (-.519,-.249,1.004),(-.338,-.318,.963),(.126,-.325,.963)],.288,'Oxide',14)
    elbow(a,[(.148,-.312,.965),(.441,-.282,.965),(.586,-.174,.965),
        (.663,.002,.965),(.663,.137,.965)],.146,'Rust',12)
    elbow(a,[(.663,.164,1.261),(.846,.159,1.261),(.988,.159,1.219),
        (1.05,.159,1.092),(1.05,.159,.028)],.075,'Oxide',10)
    for x,r,z in ((-.706,.371,.086),(.663,.283,.064),(1.05,.091,.022)):
        joint(a,(x,.15,z),r,feet=True)
        a.cyl((x,.15,z*.42),r*1.287,z*.84,'Oxide',14,.006,edge='Rust')
    for x,y,z,r in ((-.706,.141,2.303,.373),(-.706,.136,1.637,.364),(-.706,.101,.707,.355),
                       (.663,.153,1.456,.272),(.663,.153,.633,.267),(1.05,.159,.977,.077)):
        joint(a,(x,y,z),r)
    a.cyl((-.706,.141,2.395),.358,.132,'Oxide',16,.02,edge='Glaze')
    a.cyl((-.706,.141,2.469),.251,.048,'Rust',16,.013)
    joint(a,(-.101,.154,1.94),.264,SIDE)
    joint(a,(-.283,-.324,.962),.274,SIDE)
    a.cyl((.081,-.322,.598),.151,1.173,'Rust',12,.012)
    a.cyl((.081,-.322,.957),.263,.611,'Rafter',14,.011,edge='Rust')
    joint(a,(.081,-.322,.052),.194,feet=True)
    for z in (.694,1.221):joint(a,(.081,-.322,z),.217)
    a.disc((.081,-.547,.973),.189,.341,'Oxide',12,.022,edge='Glaze')
    valve(a,(.081,-.829,.995),.394)
    a.cyl((.425,-.323,1.117),.044,.325,'Glaze',10)
    dial(a,(.425,-.347,1.399),.186)
    relief(a,(.183,.149,2.188))

def main(a):
    # Flanges terminate IN the wall. The opening never protrudes like an
    # unattached section of drain pipe over the production line.
    r=.181
    pts=[(-1.681,-.334,2.224),(1.681,-.334,2.224)]
    for s in (-1,1):
        more=[(2.011*s,-.334,2.224),(2.163*s,-.334,2.184),
            (2.31*s,-.334,2.098),(2.399*s,-.334,1.96),(2.429*s,-.334,1.796),
            (2.429*s,-.334,.521),(2.429*s,-.29,.349),(2.429*s,-.167,.215),(2.429*s,.062,.187)]
        pts=more[::-1]+pts if s==-1 else pts+more
        joint(a,(s*1.719,-.334,2.224),r,SIDE)
        for z in (.602,1.783):joint(a,(s*2.429,-.334,z),r)
        joint(a,(s*2.429,-.08,.187),r,F)
        for x,z in [(s*2.429,1.324),(s*1.137,2.224)]:
            if z<2:
                rot=I
                a.box((x,-.062,z),(.64,.212,.192),'Oxide',.024,edge='Glaze')
                for t in (-1,1):nut(a,(x+t*.267,-.173,z),.034)
            else:
                rot=SIDE
                a.box((x,-.067,z),(.197,.212,.685),'Oxide',.024,edge='Glaze')
                for t in (-1,1):nut(a,(x,-.19,z+t*.286),.036)
            with a.bind((x,-.334,z),rot):
                a.cyl((0,0,0),.208,.147,'Rafter',14,.027,edge='Glaze')
            a.box((x,-.188,z),(.134,.162,.135),'Oxide')
    elbow(a,pts,r,'Rust',14)


def press(a):
    # Work surface with a thick casting, intake vents and edge catches.
    a.box((0,.086,.371),(1.707,1.565,.732),'Patina',.049,edge='Oxide')
    a.box((0,.071,.068),(1.808,1.673,.129),'Oxide',.024,edge='Rust')
    a.box((0,.027,.742),(1.816,1.624,.161),'Rust',.027,edge='Glaze')
    a.box((0,0,.855),(1.403,1.217,.104),'Tarnish',.023,edge='Rust')
    a.box((0,0,.923),(1.177,1.043,.056),'Rust',.013,edge='Glaze')
    a.box((0,0,.958),(.931,.838,.014),'Coal',.006)
    # A shallow button casting. Its crossed thread marks align with the ram.
    for i in range(-1,2):
        a.cyl((i*.307,0,.973),.129,.018,'Brassy',12,.003)
        for t in (0,pi/2):
            a.box((i*.307,0,.985),(.157,.019,.006),'Tarnish',.002,Rz(.76+t))
    for s in (-1,1):
        for d in (-1,1):
            nut(a,(s*.644,d*.546,.943),.063,'Glaze',I)
        a.box((s*.378,-.716,.395),(.617,.107,.342),'Oxide',.017,edge='Glaze')
        for k in range(-1,2):
            a.box((s*.381,-.784,.397+k*.087),(.487,.041,.067),'Soot',.01)
            a.box((s*.381,-.804,.405+k*.087),(.471,.024,.021),'Rust',.004,Rx(.43))
        for d in (-1,1):
            for j in (-1,1):nut(a,(s*.376+d*.278,-.78,.397+j*.127),.017,'Glaze')
        x=s*.963
        a.box((x,.045,.089),(.482,1.743,.176),'Oxide',.038,edge='Rust')
        a.box((x,.064,.348),(.402,1.685,.456),'Patina',.04,edge='Rust')
        a.box((x,.08,1.404),(.329,1.354,1.886),'Patina',.031,edge='Glaze')
        a.box((x,.058,2.1),(.438,1.539,.478),'Patina',.036,edge='Rust')
        a.box((x,.118,2.392),(.284,.858,.201),'Rafter',.018,edge='Glaze')
        a.box((x,.116,2.493),(.339,.922,.071),'Oxide',.011,edge='Rust')
        pin(a,(x,-.73,2.136),.112)
        stripe(a,.277,.643,(x,-.618,.553),.319)
        a.cyl((s*.741,-.427,1.413),.036,1.129,'SteelBlue',10)
        for z in (.854,1.898):a.cyl((s*.741,-.427,z),.086,.096,'Oxide',12,.014,edge='Glaze')
        for t in (-1,1):
            a.cyl((s*1.126,t*.419+.065,.174),.048,.107,'Rust',6,.008)
        # One flexible supply line on either side of the crown.
        points=[(s*.944,.082,2.455),(s*.9,.082,2.564),(s*.781,.082,2.622),
            (s*.52,.082,2.622),(s*.344,.082,2.511),(s*.197,.082,2.509)]
        elbow(a,points,.047,'Rafter',9)
        for i in range(5):a.cyl((s*(.53+i*.06),.082,2.622),.058,.026,'Rust',9,0,SIDE)
    a.box((0,.121,2.075),(1.94,1.396,.308),'Oxide',.023,edge='Rust')
    stripe(a,1.468,.237,(0,-.583,1.96),.457)
    a.cyl((0,0,2.372),.312,.631,'Patina',16,.022,edge='Rust')
    for z in (2.287,2.646):joint(a,(0,0,z),.283,n=12)
    a.cyl((0,0,1.949),.313,.156,'Tarnish',14,.012,edge='Glaze')
    # The lower face of the ram is at 1.526; the proud buttons end at .988.
    with a.part('Platen',(0,0,1.526)) as ram:
        ram.cyl((0,0,.672),.194,.925,'SteelBlue',16,.013)
        ram.cyl((0,0,.241),.268,.091,'Oxide',14,.012,edge='Rust')
        ram.box((0,0,.145),(1.256,1.181,.158),'Rust',.024,edge='Glaze')
        ram.box((0,0,.049),(1.115,1.021,.096),'Tarnish',.014,edge='Rust')
        for x in (-.482,.482):
            for y in (-.446,.446):
                ram.cyl((x,y,.246),.057,.069,'Glaze',6,.007)
                ram.cyl((x,y,.295),.034,.049,'Rust',10)
            pin(ram,(x,-.597,.146),.034)
    with a.part('Contact',(0,-.539,.987)):pass
    # Guarded control box in reach of the operator. Switches are decorative.
    a.box((.989,-.71,1.477),(.377,.219,.556),'Patina',.03,edge='Glaze')
    for s in (-1,1):
        for d in (-1,1):nut(a,(.991+s*.141,-.829,1.474+d*.226),.017,'Glaze')
    for z in (1.581,1.37):
        a.disc((.986,-.833,z),.103,.066,'Rafter',10,.011,edge='Rust')
        a.disc((.986,-.887,z),.078,.063,'Filament' if z>1.5 else 'Circus',12,.014,edge='Rust')
    for s in (-1,1):
        a.cyl((.994+s*.067,-.624,.885),.027,.722,'Rust',9)
    a.box((.987,-.625,.935),(.236,.103,.071),'Oxide',.008,edge='Glaze')
