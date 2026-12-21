"""A stockroom made of thread wound on wood, bolts of cloth and crated consignments."""
from math import sin,cos,pi
from mathutils import Vector
from models.form import I,Rz,Rx,Ry,circle
from loft11 import F,SIDE,pin,nut,sloping
from factory import stripe
from print11 import Brush

def reel(a,x,y,z,r,h,m):
    with a.bind((x,y,z)):
        # Open hole through the centre. The dimensions are shared by the
        # cheek plates and the spindle, so no thread floats over an end.
        a.lathe((0,0,0),[(r*.242,h*.018),(r*.77,h*.038),(r*.77,h*.981),(r*.242,h*.981)],'Beam',14,loop=True)
        for t in (0,h*.904):
            a.lathe((0,0,t),[(r*.24,.006),(r*.92,0),(r,.015),
                (r,h*.074),(r*.953,h*.096),(r*.239,h*.096)],'Oak',16,loop=True)
            a.hoop((0,0,t+.061*h),r*.995,.007,'Glaze',16,4,I)
            a.hoop((0,0,t+.089*h),r*.29,.014,'Honey',14,4,I)
        a.cyl((0,0,h*.5),.824*r,h*.813,m,16)
        for i in range(13):
            rot=Ry(.107*sin(i*1.35))@Rx(.061*cos(i*3.71))
            a.hoop((0,0,h*(.158+i*.057)),r*.807,r*(.068+.014*sin(i*1.317)),m,16,5,rot)
        # Crossing loose windings with different pitch and tension.
        for j in range(4):
            path=[]
            for i in range(-9,10):
                u=i*.192
                path.append((r*.853*sin(u),-r*.853*cos(u),h*(.236+j*.16+.071*u*(-1 if j%2 else 1))))
            a.tube(path,r*.037,m,5)

def roll(a,p,length,r,cloth,angle=0):
    with a.bind(p,Rz(angle)):
        a.cyl((0,0,0),r,length,cloth,14,.019,SIDE)
        for s in (-1,1):
            # A thin, raised spiral and core tube at both ends.
            x=length*.5*s
            a.cyl((x+.002*s,0,0),r*.902,.007,'Thread',14,0,SIDE)
            spiral=[]
            for j in range(48):
                t=j*.421;radius=(.16+.718*j/47)*r
                spiral.append((x+.007*s,radius*sin(t),radius*cos(t)))
            a.tube(spiral,.093*r,cloth,5)
            a.hoop((x+.005*s,0,0),r*.889,.076*r,cloth,14,5,SIDE)
            a.hoop((x+.006*s,0,0),r*.153,.043*r,'Oak',10,5,SIDE)
            a.hoop((s*length*.288,0,0),r*1.008,.011,'Scar' if cloth=='ToyLight' else 'Cord',14,4,SIDE)

def sack(a,p,rad,h,m,lean=0):
    with a.bind(p,Rz(lean)):
        # Creases gather into a tight pleated collar, with a folded inner edge.
        def ring(r,z,pucker):
            row=[]
            for t in circle(24):
                pleats=pucker*sin(t*8+.4*sin(z*9+t))+sin(t*3+z*2)*.029
                row.append((rad*((r+pleats)*cos(t)+.114*z*z),
                    rad*(r+pleats)*sin(t)*.95,h*(z+(.046*sin(t*3) if z>.89 else 0))))
            return row
        a.loft([ring(r,z,k) for r,z,k in ((.73,0,.066),(.984,.049,.063),(.977,.271,.019),
            (.873,.508,.026),(.705,.615,.058),(.335,.739,.088),(.228,.786,.021),
            (.437,.909,.091),(.597,.957,.112),(.512,.945,.115),(.206,.813,.031))],m)
        a.cyl((.094*rad,0,.849*h),.24*rad,.046,'Thread',14)
        for z in (.757,.783):
            a.hoop((.075*rad,0,z*h),.336*rad,.021,'Cord',14,5,I,.95)
        for s in (-1,1):
            x=.076*rad;y=-.32*rad;z=h*.769
            a.hoop((x+.086*s,y,z+.03),.092,.014,'Cord',10,5,Ry(-s*.434)@F,.49)
            a.tube([(x,y,z),(x+.063*s,y-.12,z-.044),(x+.097*s,y-.148,z-.118),
                (x+.086*s,y-.199,z-.192)],[.019,.015,.013,.005],'Cord',5)
        a.orb((x,y-.025,z),(.047,.031,.036),'Honey',9,4)

def fringe(a,at,width,depth,cloth):
    # Sewn triangle with a pivot on the upper edge. Each stitch uses
    # the same parametric fold as the panel it is attached to.
    with a.part('Fringe',at) as b:
        def pos(u,h):
            edge=depth*(.412+.578*(1-abs(u))+.048*sin(12*u))
            pleat=(sin(9*u+1.01*h)*.019+.013*cos(14*u+h))*(h+.17)
            return Vector((width*.5*u,-h*.051+pleat,-h*edge))
        vs=[pos(i/9,j/6) for i in range(-9,10) for j in range(7)]
        faces=[]
        for i in range(18):
            for j in range(6):
                q=i*7+j
                faces.append((q,q+1,q+8,q+7))
        b.mesh(vs,faces,cloth)
        b.mesh([v+Vector((0,.004,0)) for v in vs],[f[::-1] for f in faces],cloth)
        b.tube([pos(i/9,1) for i in range(-9,10)],.007,cloth,4)
        for i in range(-11,12):
            u=i/11
            foot=pos(u,1)
            b.tube([foot,foot+Vector((.008*sin(i*.78),-.009,-.014)),
                foot+Vector((.003,-.014,-.023-.011*sin(i*2.7)))],[.007,.005,.002],cloth,4)
            if abs(i)<10:
                b.tube([pos(u+t*.03,.843)+Vector((0,-.007,0)) for t in (-1,0,1)],.006,'Scar',4)

def frame(a):
    for s in (-1,1):
        for d in (-1,1):
            x=s*1.067;y=d*.824
            a.box((x,y,1.091),(.137,.127,2.156),'Patina',.013,edge='Rust')
            a.box((x,y,.071),(.228,.221,.142),'Rust',.014,edge='Glaze')
            for z in (1.064,2.094):
                a.bar((x,y,z-.355),(x-s*.312,y,z-.045),.092,.088,'Patina',.007,edge='Rust')
                a.box((x,y,z),(.218,.212,.176),'Oxide',.014,edge='Rust')
                pin(a,(x,y-.106,z),.033)
            if d<0:stripe(a,.117,.591,(x,y-.082,.211),.301)
        for z in (.179,1.064,2.094):
            a.box((s*1.06,0,z),(.127,1.722,.135),'Oxide',.01,edge='Rust')
            a.box((0,s*.82,z),(2.206,.134,.139),'Patina',.012,edge='Rust')
        a.bar((s*1.071,.729,.19),(s*1.07,-.737,1.047),.071,.073,'Oxide')
    a.box((0,.883,1.142),(2.133,.096,2.031),'Rafter')
    for s in (-1,1):
        a.bar((s*.986,.947,.201),(-s*.986,.947,2.086),.063,.104,'Rust')
        for z in (.226,2.015):nut(a,(.922*s,.986,z),.03,'Glaze')
    a.box((0,.975,1.108),(.211,.037,.179),'Patina',.012,edge='Rust')
    nut(a,(0,1.002,1.111),.046,'Rust')
    for z in (.179,1.064,2.094):
        for j in range(8):
            a.box((0,(j-3.5)*.198,z+.015),(2.109,.192,.102),'Elm' if j%2 else 'Oak',.006)
        a.box((0,-.86,z),(1.942,.106,.114),'Rust' if z>2 else 'Oak',.011,edge='Glaze')
        for s in (-1,1):nut(a,(s*.891,-.918,z),.02,'Oxide')

def rack(a,burlap):
    frame(a)
    for i in (-1,0,1):
        m=(['RoseNap','Denim','Ochre'] if burlap else ['Jester','Cherry','ToyLight'])[i+1]
        reel(a,i*.617,-.456,1.135,.283 if i else .321,.588+(i+1)*.059 if i else .788,m)
    for i in (-1,1):
        reel(a,i*.474,.336,1.135,.354,.563,'Denim' if i<0 else 'Scar')
    if burlap:
        for i in (-1,1):
            sack(a,(i*.423,.355,.249),.347,.727,'Teddy',.22*i)
            sack(a,(i*.617,-.453,.249),.279,.61,'Ochre' if i<0 else 'Teddy',.38*i)
        sack(a,(.001,-.361,.249),.332,.813,'Teddy',-.15)
    else:
        roll(a,(0,.397,.436),1.812,.191,'Jester',-.082)
        roll(a,(.024,-.521,.43),1.684,.181,'ToyLight',.037)
        roll(a,(-.031,-.108,.458),1.766,.199,'Denim',-.037)
        roll(a,(-.071,-.272,.774),1.511,.167,'Scar',.082)
        a.box((.364,-.631,.254),(.625,.561,.022),'ToyLight',.009)
        # The end hangs just clear of the floor.
        fringe(a,(.364,-.921,.258),.622,.209,'ToyLight')


def stamp(a):
    p=Brush(a)
    for s in (-1,1):
        p.oval(1,'ToyLight',.071*s,.187,.041,.107,-.39*s,10)
        p.oval(1,'ToyLight',.115*s,-.161,.046,.078,.439*s,10)
        p.oval(1,'ToyLight',.119*s,-.05,.037,.078,.63*s,10)
        p.oval(3,'Thread',.051*s,.074,.013,.017,0,8)
    p.oval(1,'ToyLight',0,.067,.135,.109,0,14)
    p.oval(1,'ToyLight',0,-.091,.103,.119,0,14)
    p.shape(3,'Thread',[(-.025,.05),(.026,.05),(0,.022)])
    p.stroke(3,'Thread',[(0,.023),(0,-.202)],.003)
    for v in range(3):p.stroke(3,'Thread',[(-.019,-.041-v*.055),(.019,-.057-v*.055)],.004)

def box(a,p,w,d,h,angle=0,mark=False):
    with a.bind(p,Rz(angle)):
        a.box((0,0,.5*h),(w-.095,d-.115,h-.072),'Bark',.023)
        for i in range(6):
            wood=('Elm','Beam','Plank2','Elm','Board','Beam')[i]
            x=(i-2.5)*(w-.114)/6
            a.box((x,0,h-.021),((w-.114)/6-.007,d-.085,.047),wood)
            for s in (-1,1):
                a.box((x,s*(d*.5-.053),h*.5),((w-.11)/6-.007,.032,h-.117),wood)
        for s in (-1,1):
            x=s*(w*.5-.053)
            for z in (.055,h-.055):
                a.box((0,s*d*.5,z),(w,.085,.109),'Oak',.008,edge='Honey')
                a.box((x,0,z),(.101,d-.069,.109),'Oak',.008,edge='Beam')
            for j in (-1,1):
                y=j*d*.5
                a.box((x,y,h*.5),(.103,.091,h-.116),'Oak',.007,edge='Beam')
                for z in (.055,h-.055):
                    a.box((x,y,z),(.113,.093,.092),'Rust',.009,edge='Glaze')
                    nut(a,(x,y+.05*j,z),.023,'Glaze')
            a.bar((s*(w*.5-.065),d*.5-.098,h-.112),(s*(w*.5-.065),-d*.5+.098,.106),.073,.093,'Elm',.007,edge='Honey')
            if not mark or s==1:
                a.bar((w*.5-.113,s*(d*.5-.015),h-.109),(-w*.5+.113,s*(d*.5-.015),.11),.086,.092,'Oak',.007,edge='Beam')
        if mark:
            with a.bind((-.148,-d*.5+.03,h*.465)):stamp(a)
        else:
            a.box((w*.196,-.5*d+.02,.396*h),(.184,.024,.131),'ToyLight')
            for j in (-1,1):
                a.bar((w*.196+.055*j,-.5*d+.006,.396*h-.042),(w*.196-.055*j,-.5*d+.006,.396*h+.042),
                      .012,.017,'Thread')

def crates(a):
    box(a,(-.427,-.449,0),1.457,.739,.783)
    box(a,(.786,-.381,0),.789,.643,.761,-.049)
    box(a,(.427,.427,0),1.437,.734,.783)
    box(a,(-.77,.407,0),.793,.746,.793)
    box(a,(-.144,-.183,.785),1.131,.898,.878,.026,True)
    # A tied bundle and a couple of thread cores interfere with the recognisable
    # outline of a perfect triangle, particularly from a low first-person view.
    sack(a,(.808,-.338,.762),.302,.684,'Teddy',-.376)
    reel(a,.738,.471,.785,.292,.531,'Denim')
    a.box((.174,-.36,1.679),(.314,.615,.023),'ToyLight',.007)
    fringe(a,(.175,-.676,1.681),.311,.511,'ToyLight')
