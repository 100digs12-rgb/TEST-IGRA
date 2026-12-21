"""The cursed hotel car. Fixed scale in metres. -Y faces into the tavern.
The grate, push button, needles and rollers retain explicit pivots.
"""
from math import cos,sin,pi,atan2,sqrt,exp
from mathutils import Vector
import bpy
from cut import Cut,pivot
from models.form import circle,Rx,Ry,Rz,I
from models.ornament import skull
from models.lift import rug
from publican11 import replace
import walnut11

G='PortGold'
L='PortBlaze'
A='PortAged'
S='PortSteel'
T='PortRust'
Iro='PortIron'
R='PortRose'
N='PortFace'
ZERO=(0,0,0)

def ribbon(a,line,depth,width,thick=.03,coat=G,light=L,dark=A,n=3):
    """Catmull-Rom centreline in the drawing plane. The lip is a real facet."""
    path=[]
    for j in range(len(line)-1):
        p,q,r,s=[Vector(line[min(len(line)-1,max(0,k))]) for k in (j-1,j,j+1,j+2)]
        for k in range(n):
            t=k/n
            path.append((2*q+(-p+r)*t+(2*p-5*q+4*r-s)*t*t+(-p+3*q-3*r+s)*t*t*t)*.5)
    path.append(Vector(line[-1]))
    rows=[]
    for i,pos in enumerate(path):
        x,z=pos[:2]
        t=path[min(len(path)-1,i+1)]-path[max(0,i-1)]
        d=Vector((t.y,-t.x)).normalized()
        radius=width*.5*(pos.z if len(pos)>2 else 1)
        # A broad enamel face on the ribbon, an undercut shadow on the back.
        rows.append([(x+d.x*radius*j,depth+thick*k,z+d.y*radius*j)
           for j,k in ((-.96,.42),(-1,-.26),(-.78,-.51),(.77,-.51),(1,-.26),(.96,.42))])
    a.loft(rows,[coat]+[dark,light,coat,light,dark,dark]*(len(rows)-1)+[coat])

def scroll(a,o,side,size,start=.0,taper=.24):
    with a.bind(o,Ry(start)):
        curve=[]
        for i in range(19):
            u=i/18
            q=-.34+u*2.35*pi
            d=size*(1-.833*u)
            curve.append((side*cos(q)*d,d*sin(q),1.08-u*taper))
        ribbon(a,curve,0,size*.351,.231*size,n=2)

def screw(a,p,r,sign=1,slot=True):
    with a.bind(p):
        a.disc(ZERO,r,.26*r,Iro,10,.091*r, A)
        a.disc((0,-.165*r,0),r*.817,.35*r,G,10,.093*r,L)
        a.orb((0,-.294*r,0),(r*.773,r*.333,r*.776),G,10,5)
        if slot:
            for j in (-1,1):
                a.box((0,-.584*r,0),(1.016*r,.18*r,.174*r),Iro,.03*r,Ry(j*.7854*sign))

def relief_mask(a,p,r,eyes='PortBlue'):
    # Temple, cheek and lower jaw are separate planes, the sockets sit in a
    # raised rim and the interleaved teeth cast a line along the mouth.
    with a.bind(p):
        a.orb((0,0,.203*r),(.904*r,.511*r,.867*r),G,16,10,power_z=.829,power_x=.91)
        a.orb((0,-.227*r,-.062*r),(.711*r,.39*r,.555*r),G,14,8,power_x=.669)
        a.orb((0,-.223*r,-.734*r),(.568*r,.316*r,.253*r),A,12,5,power_z=.76)
        a.orb((0,-.299*r,-.822*r),(.516*r,.291*r,.183*r),G,12,5,power_x=.734)
        a.orb((0,-.446*r,-.493*r),(.545*r,.162*r,.312*r),'Void',12,6,power_x=.651)
        for side in (-1,1):
            a.orb((side*.506*r,-.214*r,-.429*r),(.118*r,.18*r,.412*r),G,9,5,Ry(side*.145))
            a.orb((side*.657*r,-.318*r,-.154*r),(.248*r,.182*r,.185*r),G,9,5,Ry(-side*.256))
            with a.bind((side*.395*r,-.582*r,.185*r),Ry(-side*.25)):
                a.orb((0,.149*r,0),(.373*r,.242*r,.384*r),A,12,7,power_x=.757)
                a.orb(ZERO,(.313*r,.114*r,.292*r),'Void',12,7,power_x=.768)
                if eyes!='Void':
                    a.orb((0,-.092*r,0),(.121*r,.049*r,.131*r),eyes,10,6)
                    a.orb((-.019*r,-.139*r,.043*r),.047*r,'Star',8,4)
            a.tube([(x*r*side,-.552*r,z*r) for x,z in [(0,.305),(.172,.458),(.425,.575),(.624,.55),(.8,.411)]],
                [r*d for d in (.048,.096,.106,.08,.019)],G,8)
            a.profile([(r*x*side,r*z) for x,z in [(0,.109),(.133,-.171),(.094,-.218),(0,-.148)]],
                (0,-.625*r,-.043*r),r*.064,'Void')
        for k in range(-3,4):
            q=abs(k)/3
            a.box((k*.137*r,(-.631+.109*q*q)*r,(-.384+.031*q)*r),(.126*r,.154*r,(.221-.025*q)*r),L,
                .041*r,Ry(-.068*k),G)
            a.box((k*.131*r,(-.594+.089*q*q)*r,(-.662+.012*q)*r),(.127*r,.146*r,(.163-.02*q)*r),G,
                .038*r,Ry(.051*k),L)

def looking_glass(a,fit):
    w,h=(k/2 for k in fit['mirror_m'])
    with a.bind(fit['centre_m']):
        # All dimensions relative to the reflective plane, not the rear wall.
        a.box((0,.108,0),(2*w+.272,.156,2*h+.226),Iro,.024,edge=S)
        for side in (-1,1):
            a.box((side*(w+.062),.037,0),(.137,.151,2*h+.17),R,.017,edge=T)
            a.box((0,.047,side*(h+.058)),(2*w+.235,.177,.132),R,.02,edge=T)
            for x,width,depth,coat in [(.005,.022,-.042,G),(.031,.017,-.052,A),(.094,.021,-.054,G),(.127,.017,-.025,A)]:
                a.box((side*(w+x),depth,0),(width,.042,2*h+.12),coat,.005,edge=L)
                a.box((0,depth,side*(h+x)),(2*w+.153,.049,width),coat,.005,edge=L)
            for z in (-1,1):
                cx,cz=side*(w+.016),z*(h+.019)
                a.disc((cx,-.051,cz),.113,.047,T,12,.011,A)
                a.disc((cx,-.078,cz),.087,.026,Iro,12,.01,A)
                scroll(a,(cx,-.094,cz),side,.107,.52*side*z)
                screw(a,(side*(w+.093),-.101,z*(h+.09)),.022)
                # Ogee corner bends around the clipped inner corner of the glass.
                curve=[(side*(w-.182),z*(h+.017),.68),(side*(w-.099),z*(h-.012),1),
                    (side*(w-.042),z*(h-.058),1.1),(side*(w+.021),z*(h-.185),.62)]
                ribbon(a,curve,-.051,.024,.021)
            for z in (-.95,-.62,-.226,.19,.621,.951):
                a.bolt((side*(w+.063),-.048,z),.009,G)
        a.box((0,.007,-h-.181),(1.802,.263,.102),T,.015,edge=G)
        a.box((0,-.013,-h-.119),(1.759,.219,.039),G,.008,edge=L)
        for side in (-1,1):screw(a,(side*.809,-.127,-h-.18),.031)
        # Right and left scrolls meet at a skull tenon. Crown reaches 3.03m.
        a.profile([(-.866,h+.08),(-.679,h+.157),(-.448,h+.297),(-.193,h+.268),(0,h+.31),
            (.193,h+.268),(.448,h+.297),(.679,h+.157),(.866,h+.08)],
            (0,.021,0),.122,R)
        for side in (-1,1):
            curve=[(.862,.115,1),(.717,.162,1),(.514,.288,1),(.38,.31,1),(.258,.262,1),
                (.239,.192,.93),(.289,.153,.87),(.356,.159,.77),(.368,.205,.48),(.339,.219,.32)]
            ribbon(a,[(x*side,h+z,k) for x,z,k in curve],-.064,.061,.061)
            a.box((.82*side,-.067,h+.124),(.106,.098,.098),A,.012,edge=G)
            screw(a,(.82*side,-.121,h+.124),.027)
        relief_mask(a,(0,-.099,h+.27),.163)


def silk_lamp(a,p,glazing):
    with a.bind(p):
        a.disc((0,-.116,0),.128,.074,T,14,.014,A)
        a.disc((0,-.157,0),.098,.041,A,14,.011,G)
        a.disc((0,-.189,0),.056,.053,G,12,.013,L)
        a.tube([(0,-.203,0),(0,-.234,-.048),(0,-.288,-.065),(0,-.347,-.057),
                (0,-.378,-.025),(0,-.393,.014),(0,-.393,.097)],.021,G,9)
        for s in (-1,1):a.bolt((0,-.174,s*.078),.016,L)
        with a.bind((0,-.393,.083)):
            a.lathe(ZERO,[(.039,-.049),(.07,-.023),(.086,-.012),(.087,.007),(.034,.009),(.032,.119)],G,12)
            a.cyl((0,0,.097),.051,.042,A,10,.006,edge=G)
            # Faceted fabric shade, lightly fluted by the bent wire ribs.
            first=len(a.v)
            rings=[]
            for height,rad in [(.102,.183),(.158,.159),(.297,.106),(.364,.097)]:
                rings.append([(sin(t)*rad*(1.039 if i%2 else 1),-cos(t)*rad*(1.039 if i%2 else 1),height)
                              for i,t in enumerate(circle(24))])
            a.loft(rings,'PortGlass')
            glazing.append((first,24,[0,.215,.742,1]))
            for z,r in [(.103,.193),(.367,.105)]:a.cyl((0,0,z),r,.022,G,12,.004,edge=L)
            for i,t in enumerate(circle(12)):
                if i%2:continue
                a.tube([ring[i*2] for ring in rings],.0043,A,4)

def quilt(a,w):
    # Rows of deeply tufted diamonds. A single continuous mesh preserves a
    # valley and compressed fabric at every button around the cabin.
    n=round(w/.461)
    across=n*12
    height=48
    cx=w/across
    pts=[];faces=[];colours=[]
    for j in range(height+1):
        for i in range(across+1):
            u,v=i/12,j/12
            x=cx*(i-across/2)
            z=1.145+j*1.548/height
            near=abs(sin(pi*(u+v*.5))*sin(pi*(u-v*.5)))
            h=near**.44
            crease=sin(u*14*pi)*cos(v*9*pi)*(1-h)*.0042
            y=-.078-.061*h+crease
            pts.append((x,y,z))
            if i==0 or j==0:continue
            k=j*(across+1)+i
            faces.append((k-across-2,k-across-1,k,k-1))
            colours.append('PortCord' if h<.12 else 'PortRed')
    a.mesh(pts,faces,colours)
    for j in range(5):
        for i in range(n+1):
            x=(i-n*.5+(.5 if j%2 else 0))*12*cx
            if abs(x)+.038>w*.5:continue
            z=1.145+j*1.548/4
            a.disc((x,-.096,z),.042,.029,T,8,.006,A)
            a.orb((x,-.115,z),(.032,.021,.032),G,8,4)
    for side in (-1,1):
        a.tube([(side*(w*.5-.024),-.137,1.142),(side*(w*.5-.024),-.137,2.692)],.018,'PortCord',6)

def wall(a,w,glazing,rear=False):
    a.box((0,.06,1.608),(w,.18,3.226),'InnLintel')
    a.box((0,-.036,1.912),(w,.051,1.594),'PortCord')
    quilt(a,w)
    for i in range(12):
        x=w*((i+.5)/12-.5)
        a.box((x,-.046,.512),(w/12-.014,.089,.799),'InnElm',.014,edge='InnLintel')
        a.box((x,-.083,.511),(w/12-.071,.024,.626),'InnLintel',.009,edge='InnElm')
    for z,b,m in [(.098,.193,'InnElm'),(.929,.101,'InnElm'),(1.127,.075,'InnTread'),(2.747,.106,'InnElm'),(2.971,.217,'InnElm')]:
        a.box((0,-.071,z),(w,.16,b),m,.012,edge=T)
    for z in (.19,1.149,2.705):
        a.box((0,-.149,z),(w,.024,.023),A,.005,edge=G)
    for side in (-1,1):
        x0=side*(.884 if rear else -.007)
        x1=side*(w*.5-.352)
        y=-.219
        a.tube([(x0,y,1.018),(x1,y,1.018)],.046,G,12)
        for t in (0,.374,.787,1):
            x=x0+(x1-x0)*t
            a.cyl((x,y,1.018),.055,.046,A,12,.008,Ry(pi*.5),G)
            if t==.374 or t==1:
                a.tube([(x,-.064,.981),(x,-.181,.952),(x,y,.982),(x,y,1.018)],.024,A,7)
                a.disc((x,-.099,.974),.067,.031,G,10,.007,A)
        if rear:a.orb((x0,y,1.018),.063,G,10,5)
        silk_lamp(a,(side*w*(.291 if rear else .266),0,1.924),glazing)

def drums(a,wheels=False):
    # Counterweight drums and cables sit behind a metal cage, below the beam.
    a.box((0,.101,1.579),(.676,.294,3.219),Iro,.029,edge=T)
    for x in (-.269,.269):
        a.box((x,-.096,1.597),(.076,.124,3.149),T,.014,edge=G)
        a.box((x,-.156,1.594),(.038,.041,3.041),A,.007,edge=G)
    for z in (.186,.979,2.757,3.048):
        a.box((0,-.147,z),(.693,.184,.131),S,.014,edge=T)
        for x in (-.268,.268):
            a.disc((x,-.246,z),.037,.033,Iro,8,.007,A)
            a.bolt((x,-.271,z),.024,G)
    for j in range(-2,3):
        x=j*.073
        a.cyl((x,-.106,1.575),.028,2.83,S if j%2 else Iro,8)
    for z in (.521,1.413,2.318):
        a.cyl((0,-.095,z),.133,.517,T,12,.018,Ry(pi*.5),A)
        for j in range(-4,5):
            a.hoop((j*.041,-.095,z),.131,.021,S if j%2 else A,12,5,Ry(pi*.5))
        for sign in (-1,1):
            a.cyl((sign*.207,-.093,z),.184,.049,A,14,.01,Ry(pi*.5),G)
            for q in circle(12):
                with a.bind((sign*.207,-.093,z),Rx(q)):
                    a.box((0,0,.187),(.051,.055,.048),T)
    for side in (-1,1):
        scroll(a,(side*.146,-.205,2.898),side,.107,.116*side)

def cabin(root,fit):
    # Rebuild the rear wall without any Blender demonstration scale or arrow.
    # Only the single moving Gauge prefab is installed above the grille.
    a=Cut('Lift.Interior')
    h=3.24
    glazing=[]
    a.box((0,2.1,-.104),(4.04,4.26,.207),'InnElm',.013)
    a.box((0,2.1,h+.072),(4.04,4.4,.159),'InnLintel')
    a.box((0,.144,2.763),(3.867,.252,1.008),'InnLintel',.024,edge=T)
    for j in range(16):
        a.box(((j-7.5)*.251,2.1,h-.003),(.25,4.2,.062),'InnElm' if j%3 else 'InnSeat',.004)
    for s in (-1,1):
        a.box((s*1.782,.137,1.612),(.733,.24,3.224),'InnElm',.024,edge=T)
        a.box((s*.986,2.1,h-.091),(.151,4.01,.18),'InnLintel',.015,edge='InnElm')
        a.box((0,2.1+s*.957,h-.081),(3.906,.153,.143),'InnLintel',.015,edge='InnElm')
        with a.bind((s*2.02,2.1,0),Rz(-s*pi/2)):wall(a,4.2,glazing)
        for z in (.335,3.842):
            with a.bind((s*1.716,z,0),Rz(-s*pi/4 if z>1 else -s*3*pi/4)):drums(a)
    with a.bind((0,4.20,0)):wall(a,4.04,glazing,True)
    with a.bind((0,2.1,h)):
        first=len(a.v)
        a.lathe(ZERO,[(.124,-.313),(.261,-.283),(.469,-.177),(.576,-.061),(.553,0)],'PortGlass',16)
        glazing.append((first,16,[1,.823,.467,.039,0]))
        for z,r in [(-.307,.148),(-.176,.482),(-.059,.589)]:
            a.hoop((0,0,z),r,.024,G,16,6,I)
        for q in circle(8):
            with a.bind(ZERO,Rz(q+pi/8)):
                a.tube([(.114,0,-.316),(.261,0,-.286),(.47,0,-.18),(.576,0,-.061)],.017,A,6)
        a.cyl((0,0,-.314),.141,.053,A,12,.009,edge=G)
        a.orb((0,0,-.359),(.061,.061,.067),G,12,7)
    rug(a,3.18,3.39,(0,2.10,0),True)
    rug(a,2.24,1.557,(0,-.881,.003),False)
    obj=replace('Lift.Cabin.Geo',a)
    me=obj.data
    panels={k:((i%segments)/segments,levels[i//segments])
        for start,segments,levels in glazing for i,k in enumerate(range(start,start+segments*len(levels)))}
    for f in me.polygons:
        if f.vertices[0] not in panels:continue
        pos=[panels[k] for k in f.vertices]
        seam=max(u for u,v in pos)-min(u for u,v in pos)>.5
        for loop,(u,v) in zip(f.loop_indices,pos):
            me.uv_layers[0].data[loop].uv=(1 if seam and u==0 else u,v)
    mirror=Cut('Lift.Cabin.Cornice')
    looking_glass(mirror,fit)
    mirror.attach(bpy.data.objects['Lift.Cabin'])


def gate(s,width):
    a=Cut('Lift.FoldingIron')
    outer=.148*s
    inner=outer-width*s
    xstep=(inner-outer)/5
    for j in range(5):
        x1=outer+j*xstep;x2=x1+xstep
        x=(x1+x2)*.5
        for row in range(4):
            z=.064+row*.651
            for sign in (-1,1):
                y=sign*.017
                u,v=(x1,x2) if sign>0 else (x2,x1)
                # Front and rear blades cross around the same rivet axis.
                a.bar((u,y,z),(v,y,z+.651),.043,.026,S,.0043,T)
                a.box(((u+v)*.5,y, z+.326),(.038,.031,.067),S,.004)
            a.disc((x,-.031,z+.3255),.033,.013,Iro,10,.002,T)
            a.bolt((x,-.043,z+.3255),.022,A)
            a.bolt((x,.037,z+.3255),.021,A)
    for j in range(6):
        x=outer+j*xstep
        a.box((x,.049,1.37),(.036,.024,2.656),Iro,.005,edge=S)
        for row in range(5):
            z=.064+row*.651
            a.disc((x,.005,z),.029,.132,T,8,.004,A)
            a.bolt((x,-.065,z),.019,G)
            a.bolt((x,.071,z),.018,A)
    a.box((inner-s*.028,0,1.365),(.051,.14,2.692),Iro,.009,edge=S)
    for z in (.156,1.365,2.581):
        a.box((inner-s*.03,0,z),(.054,.151,.093),T,.006,edge=A)
    return a

def gates(side,k):
    obj=replace('Lift.Entrance.Gate'+k+'.Geo',gate(side,.269))
    after=gate(side,1.62)
    assert len(obj.data.vertices)==len(after.v)
    obj.shape_key_add(name='Basis')
    key=obj.shape_key_add(name='Slide')
    for p,t in zip(key.data,after.v):p.co=t
    key.value=0
    obj.active_shape_key_index=0

def medallion(side,k):
    g=Cut('Port.Eye')
    g.orb((0,0,0),(.215,.154,.207),'Cobalt',18,10)
    g.orb((0,-.076,0),(.174,.089,.161),'PortBlue',18,10)
    g.hoop((0,-.073,0),.185,.018,'Cobalt',16,6)
    # The lids have a downturned centre, the gaze moves below them.
    curve=[(x*side,z) for x,z in [(-.225,.074),(-.143,.039),(-.018,.043),(.176,.128),(.225,.135)]]
    ribbon(g,curve,-.229,.043,.039,S,'Cobalt',Iro)
    replace('Lift.Entrance.Eye'+k+'.Geo',g)
    b=Cut('Port.Pupil')
    b.orb((0,.003,0),(.089,.035,.086),'Cobalt',12,6)
    b.orb((0,-.018,.001),(.064,.021,.071),'Void',12,6)
    b.orb((-.035,-.037,.028),.018,'Star',8,5)
    b.orb((.041,-.033,-.027),.009,'Sky',7,4)
    replace('Lift.Entrance.Eye'+k+'.Iris.Geo',b)
    g=Cut('Escapement')
    g.disc((0,0,0),.427,.161,Iro,28,.014,T)
    g.disc((0,-.063,0),.326,.054,N,28,.009,Iro)
    for q in circle(14):
        with g.bind(ZERO,Ry(q)):
            g.box((0,.016,.43),(.119,.177,.155),S,.014,edge=T)
            g.box((0,-.087,.259),(.052,.073,.163),T,.006,edge=S)
            g.disc((.078,-.124,.367),.013,.018,A,6)
    for r,y,size,m in [(.321,-.11,.018,Iro),(.36,-.09,.061,S),(.425,-.075,.01,T)]:
        g.hoop((0,y,0),r,size,m,28,8)
    replace('Lift.Entrance.Gear'+k+'.Geo',g)

def horn(a,s):
    with a.bind((s*.967,-.544,2.914),Rz(s*.362)@Rx(1.727)):
        a.lathe(ZERO,[(.074,-.197),(.088,.012),(.119,.127),(.211,.241),(.231,.304),(.21,.306),
            (.186,.252),(.112,.145),(.071,.064),(.053,.039)],A,20)
        a.cyl((0,0,.053),.067,.014,'Void',12)
        a.cyl((0,0,.127),.041,.146,G,12,.006,edge=L)
        a.orb((0,0,.197),(.059,.059,.067),G,12,6)
        for r,z,t,m in [(.089,.028,.012,G),(.219,.302,.017,G),(.223,.28,.009,L)]:
            a.hoop((0,0,z),r,t,m,20,6,I)

def entrance():
    a=Cut('Portico')
    a.box((0,-.132,3.012),(3.897,.59,.731),R,.031,edge=T)
    a.box((0,-.396,2.697),(3.282,.162,.113),T,.013,edge=G)
    a.profile([(-1.715,3.054),(-1.71,2.918),(1.71,2.918),(1.715,3.054),(1.237,3.237),
        (.941,3.51),(.756,3.549),(.473,3.54),(0,3.759),(-.473,3.54),(-.756,3.549),
        (-.941,3.51),(-1.237,3.237)],(0,-.372,0),.216,R)
    a.box((0,-.453,2.962),(1.382,.147,.596),A,.028,edge=L)
    a.box((0,-.515,2.962),(1.219,.066,.477),'Void',.024,edge=G)
    for s,k in [(-1,'L'),(1,'R')]:
        with a.bind((s*1.893,-.302,0)):
            a.box((0,0,1.556),(.571,.694,3.109),R,.038,edge=T)
            a.box((0,-.359,1.522),(.419,.081,2.108),'InnLintel',.024,edge=A)
            for x in (-1,0,1):
                a.box((x*.128,-.399,1.552),(.123,.025,1.985),R,.004,edge=T)
            for z,h,m in [(.089,.177,A),(.324,.351,Iro),(.541,.108,G),(.629,.083,T),
                        (2.588,.108,G),(2.768,.266,R),(2.939,.089,A),(3.026,.092,R)]:
                a.box((0,0,z),(.693,.824,h),m,.019,edge=G if m==A else A if m!=G else L)
            for x in (-.241,.241):
                for z in (.23,.423,2.703,2.833):screw(a,(x,-.412,z),.041,slot=False)
            # An inlaid broad ribbon cut in one flowing S, rolled into two scrolls.
            line=[(.018,.961,.32),(.074,.968,.45),(.089,.905,.64),(.036,.845,.82),
                  (-.062,.843,.91),(-.147,.932,1),(-.172,1.054,1),(-.113,1.263,1),
                  (.046,1.518,1),(.141,1.741,1),(.164,1.998,1),(.114,2.194,1),
                  (.013,2.289,.97),(-.084,2.273,.87),(-.144,2.206,.77),(-.139,2.115,.55),(-.09,2.098,.39),(-.067,2.143,.26)]
            ribbon(a,[(s*x,z,c) for x,z,c in line],-.446,.101,.076)
            for x in (-.192,.192):a.box((x,-.412,1.564),(.036,.047,1.987),A,.007,edge=G)
            scroll(a,(s*.191,-.433,2.99),s,.119,-.21*s)
            a.box((0,.151,.612),(.73,.501,.149),T,.023,edge=A)
        for h in (2.765,3.156):screw(a,(s*.629,-.531,h),.033)
        a.box((s*2.355,-.174,1.136),(.164,.231,.459),Iro,.019,edge=S)
        a.box((s*2.355,-.308,1.305),(.337,.262,.365),S,.034,edge=T)
        a.disc((s*2.355,-.445,1.305),.094,.023,N,12,.01,Iro)
        a.bolt((s*2.355,-.475,1.305),.052,T)
        for j in (-1,1):
            for i in (-1,1):
                a.bolt((s*2.355+.109*i,-.445,1.305+.124*j),.023,A)
        # Interleaved forged links wrap the outside of each counterweight gear.
        for j in range(16):
            p=j/15
            x=s*(2.335-.948*max(0,(p-.526)/.474)**2)
            z=1.382+2.55*sin(p*1.719)
            angle=max(0,(p-.4)/.6)*1.58
            a.hoop((x,-.296,z),.103,.04,S if j%2 else Iro,12,6,Ry(-angle*s)@Rz((j%2)*1.27)@Rx(pi/2),1.684)
        curve=[(1.811,3.061,.42),(1.586,3.09,.82),(1.284,3.248,1),(.983,3.476,1),
            (.703,3.551,1),(.535,3.501,1),(.476,3.384,.95),(.541,3.296,.89),
            (.669,3.293,.83),(.725,3.365,.66),(.677,3.42,.51),(.643,3.393,.34)]
        ribbon(a,[(s*x,z,t) for x,z,t in curve],-.527,.119,.099)
        horn(a,s)
        gates(s,k)
        medallion(s,k)
    relief_mask(a,(0,-.542,3.709),.409)
    a.box((0,-.04,.02),(3.33,.142,.042),A,.008,edge=G)
    for x in (-1.22,-.625,0,.625,1.22):a.cyl((x,-.047,.042),.024,.012,Iro,8)
    replace('Lift.Entrance.Geo',a)


def call_button():
    # Plate is fixed to the jamb. Only the button and its arrow have a stroke.
    b=Cut('Lift.PushPlate')
    outline=[(-.153,-.241),(-.117,-.259),(-.091,-.297),(-.041,-.319),(.041,-.319),
        (.091,-.297),(.117,-.259),(.153,-.241),(.153,.212),(.115,.224),
        (.097,.277),(.064,.302),(0,.322),(-.064,.302),(-.097,.277),(-.115,.224),(-.153,.212)]
    b.profile(outline,ZERO,.118,T)
    b.profile([(x*.92,z*.955) for x,z in outline],(0,-.061,0),.032,A)
    b.tube([(x,-.081,z) for x,z in outline+[outline[0]]],.011,G,7)
    for s in (-1,1):
        for z in (-.211,.141):screw(b,(s*.108,-.079,z),.019)
    screw(b,(0,-.084,-.244),.032)
    relief_mask(b,(0,-.092,.179),.071,'Void')
    b.disc((0,-.081,-.053),.117,.042,Iro,20,.009,T)
    b.hoop((0,-.112,-.053),.104,.016,G,20)
    b.hoop((0,-.115,-.053),.088,.006,A,20)
    body=replace('Lift.Entrance.Button.Geo',b)
    q=pivot(body.parent,'Push',(0,-.126,-.053))
    a=Cut(q.name+'.Geo')
    a.disc(ZERO,.083,.061,'PortGlass',20,.009,G)
    curve=[(-.012,.052),(.012,.052),(.012,-.014),(.033,.007),(.051,.007),(.051,-.011),
        (0,-.062),(-.051,-.011),(-.051,.007),(-.033,.007),(-.012,-.014)]
    a.profile(curve,(0,-.033,0),.007,'Burnish')
    a.attach(q)

def gauge(fit):
    a=Cut('Clock')
    # The clear area ends at the exact radius of the luminous moving sector.
    r=fit['radius_m']
    def arc(radius,n=40):return [(radius*cos(j*pi/n),radius*sin(j*pi/n)) for j in range(n+1)]
    a.profile(arc(r+.129),(0,.066,0),.173,'InnElm')
    a.profile(arc(r+.064),(0,-.012,0),.053,T)
    a.profile(arc(r+.007),(0,-.028,0),.028,N)
    for d,depth,thick,colour,lip,back in [
        (r+.091,-.027,.073,T,A,Iro),(r+.053,-.067,.079,G,L,A),
        (r+.005,-.065,.017,A,G,T)]:
        ribbon(a,arc(d),depth,thick,.062,colour,lip,back,1)
    for s in (-1,1):
        x=s*(r+.054)*cos(.591)
        z=(r+.054)*sin(.591)
        screw(a,(x,-.102,z),.026)
        a.box((s*.631,.019,.016),(.197,.096,.092),T,.017,edge=A)
        scroll(a,(s*.666,-.052,.008),-s,.099)
        scroll(a,(s*.628,-.048,.108),-s,.063,-.591*s)
    screw(a,(0,-.102,r+.054),.027)
    a.box((0,-.002,-.018),(1.218,.169,.074),T,.009,edge=A)
    a.box((0,-.114,-.023),(1.215,.062,.066),G,.008,edge=L)
    for s in (-1,1):screw(a,(s*.561,-.151,-.022),.025)
    for i in range(-3,4):
        with a.bind(ZERO,Ry(i*pi/7.87)):
            h=.071 if i%2==0 else .058
            a.box((0,-.06,r-h*.5-.013),(.018,.012,h),'PortPearl',.002,edge=L)
    a.disc((0,-.132,0),.059,.047,T,14,.005,A)
    a.disc((0,-.161,0),.052,.031,G,14,.006,L)
    a.orb((0,-.175,0),(.037,.022,.037),G,12,6)
    replace('Gauge.Geo',a)
    b=Cut('Meter hand')
    b.profile([(-.016,0),(-.014,.39),(-.047,.39),(0,.489),(.047,.39),(.014,.39),(.016,0)],
                ZERO,.024,'PortLac')
    b.profile([(-.009,0),(-.009,.396),(-.036,.397),(0,.483),(.003,.394),(.003,0)],
                (0,-.014,0),.005,'Flame')
    b.box((-.013,-.012,.213),(.006,.009,.357),'Glow',.001)
    replace('Gauge.Needle.Geo',b)

def shaft(fit):
    import clock11
    clock11.load_fabrics()
    a=Cut('CableRun')
    a.box((0,.145,0),(6,.254,4.52),'Ceiling')
    for s in (-1,1):
        x=s*2.381
        a.box((x,-.122,0),(.373,.432,4.52),'Rafter',.027,edge='Rust')
        for q in (-.119,.119):a.box((x+q,-.312,0),(.057,.1,4.52),'Oxide',.01)
        for shift in (-.182,-.056,.074,.192):
            a.cyl((1.396*s+shift,-.121,0),.062,4.52,S if shift>0 else T,9)
        for z in (-1.077,1.005):
            with a.bind((s*1.396,-.132,z)):
                a.box((0,.044,0),(.828,.31,.466),'Rafter',.025,edge='Rust')
                a.cyl((0,-.072,0),.192,.692,'Oxide',12,.016,Ry(pi/2),'Rust')
                for i in range(-4,5):a.hoop((i*.059,-.074,0),.192,.029,S,12,6,Ry(pi/2))
                for i in (-1,1):
                    a.cyl((i*.321,-.084,0),.231,.053,T,12,.011,Ry(pi/2),A)
                    for q in circle(12):
                        with a.bind((i*.321,-.084,0),Rx(q)):a.box((0,0,.233),(.058,.096,.054),A)
        a.bar((0,-.318,-2.16),(s*2.34,-.339,1.972),.171,.17,'Soot',.016,'Oxide')
        a.box((s*.824,-.289,0),(.153,.129,4.52),'Rafter',.013,edge='Rust')
        for z in (-1.412,1.632):
            for dx in (-.16,.16):
                a.box((s*1.394+dx,-.193,z),(.319,.182,.093),T,.009,edge='Rust')
                a.bolt((s*1.394+dx,-.292,z),.034,A)
        with a.bind((s*.831,-.456,.018)):
            a.box((0,.055,0),(.26,.175,1.069),'Rafter',.021,edge='Rust')
            a.cyl((0,-.073,0),.091,.787,'Filament' if s==1 else 'Neon',10)
            for i in (-1,1):
                a.cyl((0,-.071,.41*i),.124,.083,'Oxide',10,.013,edge='Rust')
                a.cyl((0,-.071,.475*i),.073,.093,T,10,.011,edge=A)
                a.box((i*.088,-.147,0),(.017,.017,.813),S)
                for j in range(3):
                    a.bar((i*.091,-.169,-.373+j*.25),(-i*.091,-.169,-.123+j*.25),.014,.013,T)
    for z in (-2.141,1.9):
        a.box((0,-.361,z),(6.1,.307,.195),'Oxide',.015,edge='Rafter')
        for x in (-2.4,-1.1,0,1.1,2.4):
            a.disc((x,-.52,z),.061,.027,S,6,.007,T)
    for j in range(3):
        a.tube([(-.876,-.272,.131*j),(-.552,-.264,.131*j),(-.23,-.27,.131*j-.149),
            (.112,-.273,.131*j-.189),(.371,-.267,.131*j-.124),(.59,-.267,.131*j),(.866,-.269,.131*j)],.042,T,7)
    a.box((0,-.278,-.055),(.091,.099,.465),'Oxide',.014,edge='Rust')
    replace('ShaftBay.Geo',a)

def refit(root,fit):
    walnut11.register()
    if root.name=='Gauge':gauge(fit)
    elif root.name=='ShaftBay':shaft(fit)
    else:
        cabin(root,fit)
        entrance()
        call_button()
    return root
