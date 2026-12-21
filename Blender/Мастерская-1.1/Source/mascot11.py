"""Cut the three workshop mascots from the same sewing pattern at two scales.
Blender -Y is forward.  All lengths in metres, all angles in radians.
"""
from math import sin,cos,pi,sqrt,atan2
from mathutils import Vector, Matrix
from models.form import circle,Rx,Ry,Rz,I
from cloth11 import SKIN,PATCH,PAD

F=Rx(pi/2)
TAU=2*pi
def blend(x):
    x=max(0,min(1,x))
    return x*x*(3-2*x)


def sphere(center,scale,rot=I,pear=0):
    def on(u,v,d=0):
        x,y,z=scale
        r=cos(v)*(1-pear*sin(v))
        return Vector(center)+rot@Vector(((x+d)*r*sin(u),-(y+d)*r*cos(u),(z+d)*sin(v)))
    return on


def piping(a,surface,lo,hi,count,span=.075,r=.018,thread='PlushCord',h=.012):
    # A hand-sewn seam: each stitch sinks into the cloth at both ends.
    a.tube([surface(0,lo+(hi-lo)*i/(2*count),h) for i in range(2*count+1)],r*.65,'Tar',5)
    for i in range(count):
        v=lo+(hi-lo)*(i+.5)/count
        slant=sin(i*4.63)*.011
        ends=[surface(s*span,v+s*slant,h-.007) for s in (-1,1)]
        a.tube([ends[0],surface(-span*.58,v+.001,h+.017),
                surface(span*.51,v+.003,h+.016),ends[1]],[r*.75,r,r,r*.75],thread,6)
        for end in ends:
            a.orb(end,r*1.22,'Tar',6,3)


def swatch(a,surf,x,z,w,h,ang,m,thread='PlushCord',r=.015):
    # Lift the uneven hem off the curved surface. Underneath, the shadow edge
    # follows the same fold. Corners are turned in instead of cutting the body.
    def p(i,j,d):
        k=1-.106*(abs(i*j)**3)
        u=i*k*w*(1+.044*cos(j*6+i))
        v=j*k*h*(1+.039*sin(i*8-j))
        return surf(x+u*cos(ang)+v*sin(ang),z+v*cos(ang)-u*sin(ang),d)
    n=6
    verts=[p(i/n*2-1,j/n*2-1,.014+.005*sin(i*4.62+j*5.56))
           for j in range(n+1) for i in range(n+1)]
    faces=[]
    for j in range(n):
        for i in range(n):
            k=j*(n+1)+i
            faces.append((k,k+1,k+n+2,k+n+1))
    a.mesh(verts,faces,m)
    for d in (-1,1):
        for axis in (0,1):
            def at(i,j,g):return p(i,d*j,g) if axis else p(d*j,i,g)
            hem=[at(i/3,1,.011) for i in range(-3,4)]
            a.tube(hem,r*.693,m,5)
            for i in range(-1,2):
                t=i*.62+sin(i*3+axis+d)*.052
                lean=.03+.088*sin(i*4.43+d+axis)
                stitch=[at(t-lean,.777,.017),at(t,.951,.038),at(t+lean,1.142,.007)]
                a.tube(stitch,[r*.78,r,r*.75],thread,6)
                a.orb(stitch[0],r*.95,thread,6,3)
                a.orb(stitch[-1],r*.92,thread,6,3)
            for j in (-1,1):
                u=.3*j
                a.tube([at(u-.05,1,.014),at(u+.043,1.107,.018)],[r*.63,r*.15],m,4)


def repair(a,on,start,end,count,lit=False):
    x,z=start
    dx,dz=end[0]-x,end[1]-z
    step=1/max(.05,sqrt(dx*dx+dz*dz))
    def p(v,w,d):
        return on(x+v*dx-w*dz*step,z+v*dz+w*dx*step,d)
    n=count*2+2
    for d,r,m in [(0,.031,'Tar'),(.022,.014,'HotWelt' if lit else 'Char')]:
        a.tube([p(i/n,.006*sin(i*2.7),d) for i in range(n+1)],r,m,6)
    for i in range(count):
        v=(i+1)/(count+1)
        slant=.017*sin(i*8.15)
        cross=[p(v+slant,-.094,.008),p(v,-.062,.037),p(v,.037,.048),p(v-slant,.096,.008)]
        a.tube(cross,[.014,.019,.018,.012],'Saffron' if lit else 'PlushCord',6)
        for end in (cross[0],cross[-1]):a.orb(end,.021,'Tar',6,3)


def button(a,live,calm):
    # Glazed ceramic bowl with an inset disc, four drilled holes, a raised
    # double stitch and two reflected chips of light, never a flat neon sign.
    ink='Char' if calm else 'GlazeRed'
    bowl='Tar' if calm else 'ColdGem'
    a.lathe((0,0,0),[(.141,-.041),(.18,-.019),(.174,.012),(.136,.028)],'Tar',20,F)
    a.lathe((0,0,0),[(.119,-.009),(.153,.013),(.16,.042),(.145,.065),(.119,.067),
                     (.109,.051),(.081,.046),(.032,.042)],ink,22,F)
    a.disc((0,-.046,0),.109,.011,bowl,22)
    a.hoop((0,-.059,0),.135,.011,ink if calm else 'Ruby',22,6)
    for s in (-1,1):
        for t in (-1,1):
            a.disc((s*.055,-.055,t*.055),.026,.018,'Tar',9,.004)
        a.tube([(-.056,-.061,-.056*s),(-.035,-.076,-.032*s),
                (0,-.081-.009*s,0),(.035,-.071,.035*s),(.056,-.062,.056*s)],
               [.012,.017,.016,.017,.012],'EmbroideredX' if live else 'Tar',7)
    a.orb((-.073,-.073,.111),(.025,.008,.009),'Biscuit' if calm else 'EmbroideredX',8,4,Ry(-.59))
    a.orb((.078,-.069,-.104),(.017,.007,.006),'PlushCord',8,4,Ry(-.48))


def horn(a,s):
    p=[(s*x,y,z) for x,y,z in [(0,0,0),(.041,-.025,.074),(.073,-.052,.168),
        (.082,-.081,.247),(.068,-.114,.324),(.039,-.149,.399),(-.021,-.177,.477),(-.099,-.191,.543)]]
    r=[.136,.152,.135,.117,.091,.069,.043,.002]
    a.orb((0,-.008,.007),(.167,.157,.108),'Tar',14,7,Ry(s*.48))
    a.tube(p,r,'Char',12)
    for k in range(1,6):
        axis=(Vector(p[k+1])-Vector(p[k-1])).to_track_quat('Z','Y').to_matrix()
        a.hoop(p[k],r[k]-.002,.007,'Tar' if k<5 else 'CoalTip',12,5,axis)
    for j,m in [(4,'ColdGem'),(5,'CoalTip'),(6,'HotWelt')]:
        a.tube(p[j:],[v+.002*j/4 for v in r[j:]],m,12)
    a.tube([(p[i][0]+s*r[i]*.32,p[i][1]-r[i]*.97,p[i][2]) for i in range(3,8)],
           [.002,.006,.007,.009,.002],'EmbroideredX',5)
    for i in (-1,0,1):
        a.tube([(s*.046+i*.07,-.125,.011),(.038*s+i*.058,-.171,.075)],[.016,.005],
               'CoalTip' if i==0 else 'ColdGem',5)


def rounded_ear(a,k,s):
    large=k==2
    m=SKIN[k]
    x=.662 if large else .326
    z=.721 if large else .326
    ink='Wheat' if large else 'Biscuit'
    with a.bind((0,0,0),Rz(s*(.381 if large else .277))@Ry(s*.182)):
        rings=[]
        colors=[m]
        cuts=[(.26,.236,m),(.222,.594,m),(.145,.812,m),(.018,.968,m),
              (-.105,1,m),(-.183,.963,m),(-.216,.849,m),
              (-.198,.782,m),(-.145,.723,ink if large else 'Chestnut'),
              (-.057,.623,ink),(.038,.428,ink),(.064,.217,ink)]
        for j,(y,r,dye) in enumerate(cuts):
            rings.append([((x*cos(t)-.147*s*z*sin(t))*r,
                         (y+.029*cos(t*2)*r)*(.78 if large else .59),
                         z*sin(t)*r*(1-.056*s*cos(t))) for t in circle(20)])
            if j:colors.extend([dye]*20)
        a.loft(rings,colors+[ink])
        a.tube(rings[6],.013 if large else .009,m,5,loop=True)


def long_ear(a,s):
    m=SKIN[1]
    # The same facing sections run all the way to the tip. Vertex weights
    # are painted along the arc, so even the long folded ear has no open joints.
    rows=[(0,0,0,.147),(.107,.019,.256,.19),(.188,.039,.517,.216),
          (.204,.052,.734,.25),(.161,.041,.958,.278),(.087,.004,1.129,.263),
          (-.013,-.024,1.283,.208),(-.091,-.068,1.349,.134),(-.151,-.087,1.383,.038)]
    if s>0:
        rows=[(0,0,0,.14),(.101,.059,.193,.173),(.278,.09,.319,.189),
              (.472,.058,.33,.198),(.674,-.018,.194,.244),(.829,-.127,.024,.285),
              (.934,-.237,-.113,.238),(1.004,-.297,-.21,.152),(1.043,-.315,-.267,.046)]
    path=[Vector((x*s,y,z)) for x,y,z,r in rows]
    ts=[(1,0),(.91,.67),(.66,1),(.34,1.18),(0,1.24),(-.34,1.18),(-.66,1),(-.91,.67),
        (-1,0),(-.95,-.75),(-.81,-1.05),(-.625,-1),(-.53,-.63),(-.286,-.45),
        (0,-.37),(.286,-.45),(.53,-.63),(.625,-1),(.81,-1.05),(.95,-.75)]
    rings=[];colors=[m]
    for i,p in enumerate(path):
        delta=path[min(len(path)-1,i+1)]-path[max(0,i-1)]
        angle=atan2(delta.x,delta.z)
        r=rows[i][3]
        rings.append([p+Ry(angle)@Vector((x*r,y*min(.123,.722*r),0)) for x,y in ts])
        if i:
            colors+=['Velveteen' if (1<i<len(rows)-1 and 11<=j<17) else m for j in range(len(ts))]
    a.loft(rings,colors+[m])
    for j in (10,18):
        a.tube([r[j] for r in rings[1:-1]],.013,'Powder',5)
    return path


def trunk(a):
    path=[Vector(p) for p in [(0,0,0),(0,-.13,-.022),(.006,-.237,-.064),
        (.038,-.356,-.128),(.093,-.438,-.218),(.145,-.521,-.322),
        (.197,-.592,-.405),(.228,-.675,-.475),(.211,-.778,-.499),
        (.153,-.867,-.483),(.095,-.928,-.403),(.068,-.969,-.331)]]
    radii=[.221,.216,.193,.174,.156,.141,.129,.117,.109,.106,.114,.125]
    a.tube(path,radii,'Wheat',16)
    for i in range(1,len(path)-1):
        rot=(path[i+1]-path[i-1]).to_track_quat('Z','Y').to_matrix()
        a.hoop(path[i],radii[i]-.002,.009,'Char',16,5,rot)
    t=(path[-1]-path[-2]).normalized()
    rot=t.to_track_quat('Z','Y').to_matrix()
    a.hoop(path[-1],.101,.027,'Wheat',16,6,rot)
    a.cyl(path[-1]+.01*t,.081,.013,'Tar',14,.006,rot)
    return path

def soft_nose(a,kind,tall):
    y=-.835 if tall else -.804
    z=-.169 if tall else -.163
    pts=[(-.112,.027),(-.088,.068),(.093,.066),(.117,.031),(.027,-.058),(-.024,-.058)]
    pts.reverse()
    color='Velveteen' if kind==1 else 'Tar'
    a.loft([[(x*r,y+d,z+v*r) for x,v in pts] for d,r in [(.048,.86),(-.012,1),(-.064,.75),(-.084,.34)]],color)
    a.orb((-.016,y-.062,z+.043),(.043,.008,.009),'Powder' if kind==1 else 'Wheat',8,4)
    a.tube([(0,y-.042,z-.026),(0,y-.022,z-.097),(0,y-.011,z-.155)],.012,'Tar',5)


def masquerade(a,k,little):
    # A pear-shaped shell broadens below the eyes. Draw the cheeks back
    # a little behind the lip of the open mouth so the roar has depth.
    width=[.697,.68,.718][k]
    point=sphere((0,0,0),(width,.637,.624),pear=.074)
    def on(x,z,h=0):
        p=point(x,z,h)
        if not little:
            p.y+=.153*blend((-p.y-.281)*4.2)*blend((-p.z-.14)*6.8)
        return p
    n=36 if not little else 28
    rows=[-1.54+j*3.08/18 for j in range(19)]
    a.loft([[on(t,q) for t in circle(n)] for q in rows],SKIN[k])
    piping(a,on,-.235,pi+.873,17,.103,.0157)
    if k!=1:
        swatch(a,on,.491,.79,.382,.362,-.397,PATCH[k],r=.014)
    repair(a,on,(-1.28,-.263),(-.863,-.601),2)
    if k!=2:
        for s in (-1,1):
            for j in range(3):
                a.orb(on(s*(.636+.056*j),-.216-.036*(j%2),.004),.015 if j==1 else .011,'Char',6,3)
    return on


def gentle(a,k):
    muzzle=(0,-.565,-.273)
    size=(.404,.26,.267)
    if k==2:muzzle=(0,-.436,-.276);size=(.48,.19,.272)
    a.orb(muzzle,size,SKIN[k] if k==2 else 'Biscuit',22,12)
    if k!=2:soft_nose(a,k,False)
    surface=sphere(muzzle,size)
    def point(v,z=0):return surface(v*1.013,-.225+.43*v*v+z,.006)
    a.tube([point(i/10) for i in range(-10,11)],.014,'Tar',6)
    for i in (-5,-4,-2,-1,1,2,4,5):
        h=.181 if abs(i)<5 else .141
        v=i/5
        a.tube([point(v-.035,-h),point(v,.01),point(v+.045,h)],.011,'Tar',5)


def snarl(a,k,lower):
    # Two distinct shaped halves of the cloth muzzle joined by a black pleated
    # lining. Opposed peaks meet at the mouth seam when the jaw is at rest.
    elephant=k==2
    fabric=SKIN[k] if elephant else 'Biscuit'
    count=20
    def point(i,f=0,add=0,inner=0):
        u=(i/count-.5)*2
        q=sqrt(max(.009,1-u*u))
        x=u*(.483 if elephant else .414)
        y=(-.726 if elephant else -.853)+(.324 if elephant else .274)*u*u
        base=-.331+.123*u*u
        tooth=q*(.055 if i%2 else -.041)
        edge=base+tooth+(-.01 if lower else .01)
        high=base+q*(-.231 if lower else .236)
        return Vector((x*(1-.025*f),y+(.222 if lower else .234)*f**1.67*q+.062*(1-q)-add+inner,
                       edge+(high-edge)*f))
    rows=[0,.14,.41,.69,.88,1]
    vs=[point(i,f) for f in rows for i in range(count+1)]
    back=[point(i,0,inner=.221)+Vector((0,0,.03 if lower else -.03)) for i in range(count+1)]
    faces=[];colors=[]
    for j in range(len(rows)-1):
        for i in range(count):
            x=j*(count+1)+i
            face=(x,x+1,x+count+2,x+count+1)
            faces.append(face[::-1] if lower else face)
            colors.append('Wheat' if j==0 and not elephant else fabric)
    depth=len(vs)
    for i in range(count):
        face=(i,depth+i,depth+i+1,i+1)
        faces.append(face[::-1] if lower else face)
        colors.append('Tar')
    a.mesh(vs+back,faces,colors)
    a.tube([point(i,0,.004) for i in range(count+1)],.0145,'Tar',6)
    for j in range(1 if lower else 2,count,2):
        a.tube([point(j-.075,0,.009),point(j+.07,.159,.01),point(j+.12,.331,.008)],
               [.015,.013,.004],'Tar',5)
        if j%3==0:
            a.tube([point(j-.23,.172,.013),point(j+.24,.151,.011)],.008,'Tar',5)
    if not lower:
        a.orb((0,-.435,-.309),(.403,.191,.209),'Tar',20,10)
        if not elephant:
            a.orb((0,-.641,-.204),(.344,.209,.121),fabric,20,11)
            for s in (-1,1):
                a.orb((.322*s,-.465,-.24),(.113,.145,.132),fabric,13,9)
            soft_nose(a,k,True)
    else:
        a.orb((0,-.499,-.395),(.39,.153,.176),'Tar',18,10)
        a.orb((0,-.527,-.45),(.38,.186,.139),fabric,18,10)
        for side in (-1,1):
            a.orb((.29*side,-.506,-.42),(.113,.118,.119),fabric,14,9)
        a.orb((0,-.591,-.354),(.198,.09,.078),'Velveteen',14,7)


def chain(a,path,ids):
    anchors=[path[0]]+[path[i] for i in ids]
    with a.part('Fold',anchors[1]) as b:
        with b.part('Tip',anchors[2]-anchors[1]):pass
    return (a.name.split('.',1)[1],path,ids)


def mask(a,kind,live=True,calm=False):
    on=masquerade(a,kind,not live)
    joints=[]
    for i,s in enumerate((-1,1)):
        origin=(s*.674,.065,.37) if kind==0 else (s*.361,.109,.389) if kind==1 else (s*.988,.106,.183)
        where=(s*.32,-.081,.477)
        if live:
            with a.part('Ear'+str(i),origin) as ear:
                if kind==1:joints.append(chain(ear,long_ear(ear,s),(3,6)))
                else:rounded_ear(ear,kind,s)
            with a.part('Horn'+str(i),where) as tip:horn(tip,s)
        else:
            with a.bind(origin):
                if kind==1:long_ear(a,s)
                elif kind==2:
                    with a.bind((-.137*s,-.043,.003),Matrix.Scale(.889,3)):rounded_ear(a,kind,s)
                else:rounded_ear(a,kind,s)
            if not calm:
                with a.bind(where):horn(a,s)
        with a.bind(on(s*.462,.045,.011),Rz(s*.392)@Rx(-.051)):
            button(a,live,calm)
    trunkRoot=(0,-.569,-.106)
    if kind==2:
        if live:
            with a.part('Trunk',trunkRoot) as nose:joints.append(chain(nose,trunk(nose),(4,8)))
        else:
            with a.bind(trunkRoot,Matrix.Diagonal((1,.654,.787))):trunk(a)
    if not live:gentle(a,kind)
    else:
        snarl(a,kind,False)
        pivot=Vector((0,-.329,-.208))
        with a.part('Maw',pivot) as chin:
            with chin.bind(-pivot):snarl(chin,kind,True)
    return joints


def paint_folds(col,paths):
    # Seamless bends on fabric extensions only. Each vertex receives the
    # two surrounding joints, with a smooth transition at the fold.
    mesh=next(o for o in col.all_objects if o.type=='MESH')
    for key,path,indices in paths:
        name='J.'+key
        groups=[mesh.vertex_groups.get(k) or mesh.vertex_groups.new(name=k)
                for k in (name,name+'.Fold',name+'.Fold.Tip')]
        origin=mesh.parent.data.bones[name].head_local
        for v in mesh.data.vertices:
            if not any(g.group==groups[0].index for g in v.groups):continue
            co=v.co-origin
            best=(1e6,0)
            for i,(p,q) in enumerate(zip(path,path[1:])):
                axis=q-p
                t=max(0,min(1,(co-p).dot(axis)/axis.length_squared))
                best=min(best,((co-p-axis*t).length,i+t))
            along=best[1]
            head=blend((along-indices[0])/2.72+.5)
            tip=blend((along-indices[1])/2.72+.5)
            for g,w in zip(groups,(1-head,head-tip,tip)):
                if w<.00015:g.remove([v.index])
                else:g.add([v.index],w,'REPLACE')
    mesh.data.update()

def doll(a,k,quiet):
    m=SKIN[k]
    with a.bind((0,0,.411),Matrix.Scale(.241,3)):
        mask(a,k,False,quiet)
    # Work in relative units to keep the stitches consistent with the big puppet.
    with a.bind((0,0,.15),Matrix.Scale(.202,3)):
        on=sphere((0,0,0),(.673,.633,.797),pear=.15)
        a.loft([[on(t,q) for t in circle(24)] for q in [-1.52+3.04*i/14 for i in range(15)]],m)
        piping(a,on,-1.34,pi+1.24,21,.109,.019)
        swatch(a,on,.519,.019,.326,.302,.399,PATCH[k])
        swatch(a,on,pi-.77,-.064,.45,.315,-.64,PATCH[k])
        repair(a,on,(-1.029,.56),(-.116,-.312),4,not quiet)
        repair(a,on,(pi-.24,-.176),(pi+.178,.126),2,not quiet)
        with a.bind((.703,-.044,.217),Ry(-.528)@Rx(-.24)):
            arm=sphere((0,0,0),(.24,.26,.517))
            a.orb((0,0,0),(.24,.26,.517),m,16,10)
            if k==0:swatch(a,arm,.261,-.262,.585,.329,.291,PATCH[k],r=.011)
        # One torn shoulder, an irregular crown of fabric and a handful of cotton.
        with a.bind((-.538,-.058,.44),Rz(-1.324)@Rx(-.234)):
            a.disc((0,.027,0),.253,.189,'Tar',16,.033,m)
            n=32
            r=[(.279,.112),(.277,.013),(.227,-.06),(.186,-.042)]
            rings=[[(radius*cos(t),y+(.039*(-1)**i if j==2 else 0),radius*sin(t))
                    for i,t in enumerate(circle(n))] for j,(radius,y) in enumerate(r)]
            a.loft(rings,['Tar']+[m]*n+[m]*n+['PlushCord' if quiet else 'HotWelt']*n+['Tar'])
            a.tube(rings[2],.013,'PlushCord' if quiet else 'HotWelt',5,loop=True)
            a.orb((0,-.076,0),(.167,.157,.157),'Biscuit',10,7)
            for i,t in enumerate(circle(9)):
                a.orb((.099*cos(t),-.123-.054*cos(i*4.77),.101*sin(t)),.073+.016*sin(i*3.86),'Linen',7,5)
            a.orb((.023,-.214,0),.092,'Linen',9,6)
    for s in (-1,1):
        with a.bind((.116*s,-.072,.066),Rz(s*.124)):
            a.orb((0,0,0),(.075,.106,.08),m,16,10,power_z=.893)
            a.orb((0,-.081,-.001),(.061,.036,.063),PAD[k],16,10)
            a.hoop((0,-.093,-.002),.056,.0037,m,16,5,ratio=1.061)
            for t in circle(9):
                a.tube([(.064*cos(t),-.084,.063*sin(t)),(.058*cos(t),-.097,.059*sin(t)),
                        (.052*cos(t),-.099,.054*sin(t))],.0014,'PlushCord',4)
    a.v[:]=[(x,y,max(.0002,z)) for x,y,z in a.v]

def jewel(a):
    # A cut red stone. Two offset rows of facets surround the spiral.
    n=26
    xy=[(-.354*sin(t)**3,(13*cos(t)-5*cos(2*t)-2*cos(3*t)-cos(4*t))*.024+.045)
        for t in circle(n)]
    rings=[[(x*r,y,z*r+.023*(1-r)) for x,z in xy]
           for y,r in [(.211,.23),(.141,.756),(-.012,1),(-.168,.912),(-.247,.583),(-.264,.326)]]
    colors=['ColdGem']
    for i in range(len(rings)-1):
        for j in range(n):
            colors.append('Velveteen' if i==0 else 'ColdGem' if i<2 or (i+j*3)%7==1 else
                          'HotWelt' if (j*7+i)%11==0 else 'Ruby')
    a.loft(rings,colors+['Ruby'])
    a.tube(rings[3],.008,'CoalTip',5,loop=True)
    curl=[]
    for j in range(36):
        r=.188-.0049*j
        curl.append((r*sin(j*.36),-.274+.016*(j/36),r*cos(j*.36)-.012))
    a.tube(curl,.017,'EmbroideredX',6)
    a.orb((0,-.275,-.016),.036,'EmbroideredX',9,5)
    for s in (-1,1):
        a.tube([(s*.157,-.206,.218),(s*.232,-.171,.268),(s*.292,-.125,.242)],
               [.006,.017,.002],'EmbroideredX',5)


def body(b,k):
    outer=SKIN[k]
    # height, half-width, depth, offset and half-angle of the heart pocket
    section=[(-.43,.148,.157,.021,0),(-.363,.389,.395,.059,0),(-.245,.581,.546,.061,0),
         (-.086,.706,.68,.054,0),(.067,.761,.789,.052,0),(.137,.789,.82,.036,.242),
         (.232,.806,.872,.033,.44),(.363,.828,.909,.011,.605),(.532,.885,.931,.003,.712),
         (.675,.938,.954,.0,.737),(.823,1.008,.961,.017,.71),(.967,1.064,.963,.031,.632),
         (1.123,1.113,.94,.062,.46),(1.248,1.138,.934,.099,.272),(1.342,1.111,.90,.104,0),
         (1.53,1.019,.847,.114,0),(1.713,.912,.759,.142,0),(1.856,.708,.604,.176,0),
         (1.962,.5,.456,.177,0),(2.028,.187,.219,.184,0)]
    def shape(z):
        for row,other in zip(section,section[1:]):
            if row[0]-.0001<=z<=other[0]+.0001:
                f=(z-row[0])/(other[0]-row[0])
                return [p+f*(q-p) for p,q in zip(row[1:],other[1:])]
        raise ValueError(z)
    def on(u,z,d=0):
        x,y,c,_=shape(z)
        return Vector(((x+d)*sin(u),c-(y+d)*cos(u),z))
    # A continuous back. Chest panels use the same vertices as the rim of
    # this opening; no slit above the collar or through to the back.
    width=34
    rows=[]
    for z,x,y,base,angle in section:
        rows.append([on(angle+(2*pi-2*angle)*i/width,z) for i in range(width+1)])
    faces=[]
    for j in range(len(rows)-1):
        for i in range(width):
            p=j*(width+1)+i
            faces.append((p,p+1,p+width+2,p+width+1))
    b.mesh([p for ring in rows for p in ring],faces,outer)
    for z,x,y,c,_ in (section[0],section[-1]):b.orb((0,c,z),(x*1.03,y*1.09,.046),outer,14,4)
    piping(b,on,-.349,.067,3,.107,.017)
    piping(b,on,1.339,1.942,4,.094,.019)
    piping(b,lambda x,y,d:on(pi+x,y,d),-.335,1.962,14,.082,.021)
    swatch(b,on,pi+.535,1.151,.322,.283,-.464,PATCH[k],r=.018)
    swatch(b,on,pi-.687,-.014,.341,.212,-.51,PATCH[k],r=.017)
    repair(b,on,(1.807,.067),(1.46,.651),3)
    b.orb((0,-.158,.652),(.788,.514,.919),'Tar',22,13)
    # Stitch the dark lining to the opening, always behind the closed lips.
    rim=[on(row[-1],row[0],0) for row in section[4:15]]
    rim+=[on(-row[-1],row[0],0) for row in reversed(section[5:14])]
    mid=Vector((0,-.524,.681))
    b.loft([[mid+(p-mid)*r for p in rim] for r in (.11,.61,.834,1.002)],
           ['Tar']+['Tar']*len(rim)+['ColdGem']*len(rim)+['Tar']*len(rim)+['Tar'])
    # Remove the front cap so the gem can emerge from the dark recess.
    b.f.pop()
    b.m.pop()
    for side in (-1,1):
        pivot=Vector((side*.641,-.667,.675))
        with b.part('Flap'+str(int(side>0)),pivot) as flap:
            def at(u,z,d=0):return on(u,z,d)-pivot
            ns=7
            grid=[]
            for row in section[4:15]:
                z=row[0]
                d=max(.004,row[-1])
                grid.append([at(side*d*i/ns,z) for i in range(ns+1)])
            inset=[p+Vector((0,.079,0)) for row in grid for p in row]
            count=len(inset)
            cuts=[];mats=[]
            for j in range(len(grid)-1):
                for i in range(ns):
                    start=j*(ns+1)+i
                    face=(start,start+1,start+ns+2,start+ns+1)
                    if side<0:face=face[::-1]
                    cuts.extend([face,tuple(v+count for v in face[::-1])])
                    mats.extend([outer,'Velveteen'])
                u=j*(ns+1)
                edge=(u,u+ns+1,u+ns+1+count,u+count)
                cuts.append(edge if side>0 else edge[::-1])
                mats.append('Tar')
            flap.mesh([p for row in grid for p in row]+inset,cuts,mats)
            if side==1:
                piping(flap,at,.072,1.335,8,.085,.018)
                swatch(flap,at,.398,.708,.229,.253,.441,PATCH[k],r=.016)
                repair(flap,at,(.004,.518),(.188,.311),1,True)
            else:repair(flap,at,(-.518,1.016),(-.004,.52),5,True)
            lip=[row[0]+Vector((0,.05,0)) for row in grid]
            flap.tube(lip,.016,'HotWelt',6)
            for i,pt in enumerate(lip[1:-1]):
                flap.tube([pt-Vector((0,.018,.021)),pt+Vector((side*.042,.055,.012)),
                          pt+Vector((side*(.065+.021*sin(i*31)),.106,.037*sin(i*4)))],[.028,.028,.004],'CoalTip',5)
    with b.part('Heart',(0,-.513,.675)) as heart:jewel(heart)


def flex_panels(col):
    skin=next(o for o in col.all_objects if o.type=='MESH')
    parent=skin.vertex_groups['J.Spine']
    for name in ('J.Spine.Flap0','J.Spine.Flap1'):
        grp=skin.vertex_groups[name]
        for v in skin.data.vertices:
            if not any(g.group==grp.index for g in v.groups):continue
            u=abs(atan2(v.co.x,max(.1,-v.co.y)))
            height=(v.co.z-2.37)/.635
            pocket=max(0,1-height*height)
            span=.696*sqrt(pocket)
            factor=blend((span-u)/.191)*blend(pocket*4)
            if factor<.001:
                grp.remove([v.index])
                parent.add([v.index],1,'REPLACE')
            elif factor<.999:
                grp.add([v.index],factor,'REPLACE')
                parent.add([v.index],1-factor,'REPLACE')
    skin.data.update()

def drill(a):
    tip=Vector((-.802,-.463,-2.613))
    axis=tip.normalized()
    # Broad hard dark faces and thin, incandescent recessed rings. The broken
    # helical ridges alternate the leading edge and the exposed inner heat.
    cross=axis.to_track_quat('Z','Y').to_matrix()
    n=18
    profile=[(.079,.394,'Tar'),(.135,.492,'Char'),(.186,.505,'Char'),
        (.259,.484,'Char'),(.333,.446,'Char'),(.364,.423,'Char'),(.371,.398,'ColdGem'),
        (.386,.387,'CoalTip'),(.393,.42,'Char'),(.462,.382,'Char'),(.544,.322,'Char'),
        (.564,.296,'ColdGem'),(.578,.285,'CoalTip'),(.586,.319,'Char'),(.648,.263,'Char'),
        (.714,.209,'Char'),(.729,.188,'ColdGem'),(.746,.18,'CoalTip'),(.753,.195,'Char'),
        (.801,.158,'Char'),(.856,.109,'ColdGem'),(.867,.101,'CoalTip'),(.887,.088,'ColdGem'),
        (.935,.048,'CoalTip'),(1,.001,'HotWelt')]
    colors=['Char'];rings=[]
    for j,(t,r,m) in enumerate(profile):
        ring=[]
        for i,q in enumerate(circle(n)):
            g=t+.027*sin(q+.53+t*2.7)*min(1,r*7)
            u=q+t*1.04
            band=r*(1+.012*cos(q*3-.07*j))
            ring.append(tip*g+cross@Vector((band*cos(u),band*sin(u),0)))
            if j:
                color=m
                if m=='Char' and i in (0,1,7,12):color='Tar'
                if m=='ColdGem' and i%7==5:color='GlazeRed'
                if m=='CoalTip' and i%6==1:color='HotWelt'
                colors.append(color)
        rings.append(ring)
    a.loft(rings,colors+['EmbroideredX'])
    for j in (0,5,11,14):
        path=[row[j] for row in rings[12::2]]
        a.tube(path,[.002,.007,.011,.008,.005,.004,.001],'CoalTip',5)
    a.tube(rings[1],.042,'HotWelt',7,loop=True)
    for i,c in enumerate(circle(n)):
        perp=cross@Vector((cos(c+.162),sin(c+.162),0))
        v=rings[1][i]
        a.tube([v-axis*.102-perp*.049,v-axis*.036+perp*.031,
                v+axis*.045+perp*.032,v+axis*.116+perp*.007],
               [.028,.024,.021,.013],'Saffron' if i%4!=0 else 'CoalTip',6)
        a.orb(v+axis*.116+perp*.007,.017,'GlazeRed',6,4)


def mitten(a,k):
    m=SKIN[k]
    # The broad mitten pad remains one value in silhouette. Three rounded
    # curled fingers and the opposing thumb unroll during a sweep.
    a.orb((0,.026,.057),(.505,.492,.508),m,20,13)
    a.orb((.014,-.33,-.141),(.354,.197,.297),PAD[k],18,11,power_z=.82)
    proj=sphere((0,.026,.057),(.505,.492,.508))
    swatch(a,proj,.357,.401,.581,.25,-.344,PATCH[k],r=.015)
    swatch(a,proj,pi-.661,.143,.522,.49,.354,PATCH[k],r=.014)
    for i in range(3):
        x=i-1
        with a.part('Finger'+str(i),(.194*x,-.23,-.243+.035*x*x)) as f:
            p=(.027*x,-.021,-.085)
            f.orb(p,(.155,.249,.229),m,14,9,Ry(-x*.147),power_z=.834)
            f.orb((.036*x,-.173,-.062),(.132,.126,.159),PAD[k],13,8,power_z=.83)
            f.tube([(.122,-.166,-.174),(.125,-.205,-.101),(.109,-.206,-.039)],.006,'Tar',5)
    with a.part('Thumb',(-.337,-.097,-.037)) as thumb:
        thumb.orb((-.055,-.099,-.078),(.189,.211,.256),m,14,10,Ry(.47)@Rx(-.45))
        thumb.orb((-.079,-.226,-.156),(.129,.096,.142),PAD[k],13,7)
    a.tube([(.292*cos(t),-.346-.138*cos(t*1.3),-.204+.173*sin(t)) for t in
           (-1.71,-1.23,-.88,-.43,0,.49,.981,1.33)],.008,PAD[k],5)


def arms(b,k):
    m=SKIN[k]
    for s in (-1,1):
        saddle=(s*.761,.153,1.591)
        b.orb(saddle,(.575,.612,.362),m,16,10,Ry(s*.346))
    with b.part('Spike',(-1.026,-.036,1.41)) as a:
        a.orb((.02,-.023,.014),(.521,.538,.526),m,18,11)
        a.orb((-.104,-.041,-.137),(.514,.541,.492),m,18,11)
        with a.part('Needle',(-.096,-.026,-.064)) as needle:drill(needle)
    with b.part('Arm',(1.014,.007,1.42)) as a:
        a.orb((.023,0,.019),(.463,.538,.49),m,18,11)
        mid=(.178,-.036,-.32)
        arm=(.433,.452,.601)
        a.orb(mid,arm,m,18,12,Ry(-.49))
        on=sphere(mid,arm,Ry(-.49))
        repair(a,on,(1.573,.191),(1.54,-.933),5)
        swatch(a,on,2.973,-.317,.628,.328,.271,PATCH[k],r=.014)
        with a.part('Elbow',(.334,0,-.641)) as low:
            low.orb((0,-.019,0),(.365,.373,.338),m,16,10)
            fore=(.109,-.041,-.272)
            pad=(.453,.484,.59)
            low.orb(fore,pad,m,18,12,Ry(-.371))
            swatch(low,sphere(fore,pad,Ry(-.371)),.454,.139,.658,.396,-.31,PATCH[k],r=.016)
            with low.part('Paw',(.204,-.065,-.552)) as paw:mitten(paw,k)


def flex_arm(col):
    # Gradient along the long axis in bind space. The elbow receives the
    # bottom of the sleeve but the shoulder pad keeps its shape when raised.
    o=next(o for o in col.all_objects if o.type=='MESH')
    top=o.vertex_groups['J.Spine.Arm']
    mid=o.vertex_groups['J.Spine.Arm.Elbow']
    org=o.parent.data.bones[top.name].head_local
    d=o.parent.data.bones[mid.name].head_local-org
    for v in o.data.vertices:
        if not any(g.group==top.index for g in v.groups):continue
        fraction=(v.co-org).dot(d)/d.length_squared
        k=.848*blend((fraction-.324)/.794)
        if k<.0002:continue
        mid.add([v.index],k,'REPLACE')
        top.add([v.index],1-k,'REPLACE')
    o.data.update()


def foot(a,k,s):
    m=SKIN[k]
    with a.bind((.018*s,0,0),Rz(s*.124)):
        # A continuous sole, flattened at -359 mm. The panel over the toes
        # and two inset seam lines read at player viewpoint and at ankle height.
        a.lathe((0,0,0),[(.436,-.359,.628,0,-.136),(.512,-.295,.741,0,-.151),
            (.535,-.159,.77,0,-.149),(.523,-.031,.752,0,-.154),(.476,.101,.686,0,-.126),
            (.395,.21,.553,0,-.083),(.334,.302,.42,0,-.015),(.236,.374,.275,0,.019),
            (.11,.401,.136,0,.02)],m,24)
        a.orb((0,-.713,-.187),(.436,.286,.27),PAD[k],22,13,power_z=.845)
        for i in (-1,0,1):
            a.orb((.20*i,-.728+.051*i*i,-.191),(.225,.278,.248-.024*i*i),
                  PAD[k],16,10,Rz(i*.218),power_z=.821)
        for i in (-1,1):
            a.tube([(.113*i,-.938,-.334),(.116*i,-.994,-.242),(.118*i,-.997,-.168),
                   (.124*i,-.985,-.095),(.118*i,-.932,-.016),(.118*i,-.867,.031)],
                   [.005,.008,.012,.011,.008,.004],'Char',5)
        path=[(.419*sin(t),-.657-.157*cos(t),-.291+.382*cos(t)) for t in
              [i*.16 for i in range(-9,10)]]
        a.tube(path,.016,m,6)
    a.v[:]=[(x,y,max(-.359,z)) for x,y,z in a.v]


def legs(a,k):
    m=SKIN[k]
    for i,s in enumerate((-1,1)):
        with a.part('Thigh'+str(i),(.451*s,.033,1.866)) as top:
            mid=(s*.151,-.087,-.302)
            scale=(.392,.43,.634)
            rot=Ry(-s*.433)@Rx(-.163)
            top.orb(mid,scale,m,20,12,rot)
            on=sphere(mid,scale,rot)
            if i==0:swatch(top,on,-.29,-.056,.647,.44,.302,PATCH[k],r=.015)
            else:
                repair(top,on,(-.267,.373),(.528,-.768),6)
                swatch(top,on,1.429,.416,.352,.351,-.21,PATCH[k])
            with top.part('Knee',(.268*s,-.138,-.625)) as low:
                low.orb((0,-.038,-.023),(.341,.36,.334),m,16,10)
                low.orb((s*.092,.097,-.506),(.451,.462,.621),m,18,12,
                    Ry(-s*.139)@Rx(.154),power_z=.884)
                low.tube([(0,.005,-.032),(.078*s,.049,-.487),(.14*s,.117,-.883)],
                         [.326,.414,.365],m,15)
                if i==0:repair(low,sphere((0,-.038,-.023),(.341,.36,.334)),(2.851,.508),(3.715,-.655),3)
                with low.part('Foot',(.141*s,.145,-.882)) as ankle:foot(ankle,k,s)


def beast(a,k):
    legs(a,k)
    with a.part('Spine',(0,0,1.675)) as b:
        body(b,k)
        arms(b,k)
        with b.part('Head',(0,-.411,1.958)) as h:
            return mask(h,k)
