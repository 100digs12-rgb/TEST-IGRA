"""The fireside group. Furniture uses the original metre scale and interaction anchors."""
from math import cos,sin,pi,hypot,sqrt,exp
from random import Random
from mathutils import Vector
import numpy as np
import bpy
import walnut11
from cut import Cut
from models.form import circle,Rx,Ry,Rz,I
from publican11 import replace,set_uv
from hotel11 import screw,relief_mask,ribbon
from walnut11 import colour

IRON='SnugIron'
EDGE='SnugEdge'
OAK='SnugOak'
BOARD='SnugBoard'
CHIP='SnugChip'
FELT='SnugVelvet'
SEAM='SnugWelt'
SEAT='SnugCrease'
PIPING='SnugPiping'
ZERO=(0,0,0)

def weave():
    rng=np.random.default_rng(14733)
    # 256 x 204 colour cells. Four fine knots per cell retain the woven
    # edge in close-up. The pattern is rotationally symmetric at each corner.
    y,x=np.mgrid[:512,:512]
    row=(y-52)//2
    column=x//2
    u,v=np.minimum(column,255-column),np.minimum(row,203-row)
    d=np.minimum(u,v)
    fleck=rng.uniform(-1,1,(512,512))
    def grain(n):
        return rng.uniform(-1,1,(512//n,512//n))[y//n,x//n]
    dye=.142*grain(32)+.121*grain(16)+.082*grain(8)+.052*grain(4)+.065*grain(2)
    dye+=.035*fleck-.058*((x+y)%2==0)+.057*((x//12+y//12)%2)
    motif=np.zeros_like(d,dtype=bool)
    corners=(abs(u-16)+abs(v-16)<=12) & ~((abs(u-16)<=1)&(abs(v-16)<=3) | (abs(v-16)<=1)&(abs(u-16)<=3))
    motif|=corners
    for a,b,n,total in ((column,v,9,256),(row,u,7,204)):
        for i in range(1,n):
            x0=round(16+(total-33)/n*i)
            dx,dy=abs(a-x0),abs(b-13)
            motif|=(dx+dy<=6)&(dx+dy>=2)
        for i in range(1,n-1):
            x0=round(16+(total-33)/n*(i+.5))
            motif|=abs(a-x0)+abs(b-13)<=2
    motif|=(d==1)|(d==2)&((u+v)%5<3)
    base=colour('881029')+colour('bd4a3e')*dye[:,:,None]
    base[(d>3)&(d<23)]*=.78
    base[d<=0]=colour('4a1121')
    edge=(np.roll(motif,-1,axis=0)&~motif)
    base[edge]*=.63
    knot=colour('dc6521')+colour('b07632')*dye[:,:,None]
    knot+=(motif&~np.roll(motif,1,axis=0))[:,:,None]*colour('271605')
    return np.where(motif[:,:,None],knot,base).clip(0,255).astype('uint8')

def carpet(root,fit):
    w,d,h=fit['size_m']
    a=Cut('Ковёр • тканая кайма')
    a.box((0,0,h*.5),(w,d,h),'SnugRug',.008,edge=SEAM)
    me=replace(root.name+'.Geo',a).data
    set_uv(me,{'SnugRug'},lambda p,f:(p.x/w+.5,.5+p.y/d*(408/512)))

def clip(poly,x,sign):
    out=[]
    for a,b in zip(poly,poly[1:]+poly[:1]):
        left=(a.x-x)*sign>=0
        if left:out.append(a)
        if left!=((b.x-x)*sign>=0):
            out.append(a.lerp(b,(x-a.x)/(b.x-a.x)))
    return out

def inset(poly,radius):
    out=[]
    for j,b in enumerate(poly):
        a,c=poly[j-1],poly[(j+1)%len(poly)]
        u=(b-a).normalized()
        v=(c-b).normalized()
        both=u+v
        normal=Vector((-both.y,both.x)).normalized()
        out.append(b+normal*(radius/max(.29,u.x*normal.y-u.y*normal.x)))
    return out

def spike(a,p,r,angle=.0):
    # A hammered domed head, small dark washer and a thin chamfer catching light.
    with a.bind(p,Ry(angle)):
        a.disc(ZERO,r*1.092,r*.31,IRON,9,.087*r)
        a.lathe(ZERO,[(.84*r,.06*r),(r,.19*r),(.83*r,.58*r),(.59*r,.729*r),(.16*r,.774*r)],
                ['PortAged']+['PortAged']*7+['PortGold']*7+['PortBlaze']*7+['PortGold']*8,7,Rx(pi/2),.12)

def table(root,fit):
    a=Cut('Стол • дубовые клёпки')
    h=fit['size_m'][2]
    # The legs are cut square to the floor and splay below two transverse battens.
    for s in (-1,1):
        a.box((0,s*.269,.363),(.902,.175,.094),OAK,.011,edge=CHIP)
        for t in (-1,1):
            with a.bind((.274*t,.269*s,0),Rz(pi*.25*t*s)):
                rings=[]
                for r,z in [(.084,0),(.098,.014),(.083,.306),(.077,.379)]:
                    k=t*(.105-.281*z)
                    rings.append([(x+k,y,z) for x,y in [(-r+.013,-r),(r-.013,-r),(r,-r+.013),(r,r-.013),
                                                   (r-.013,r),(-r+.013,r),(-r,r-.013),(-r,-r+.013)]])
                a.loft(rings,[OAK]+([OAK,BOARD]*4)+([BOARD,OAK]*4)+[OAK]*9)
            with a.bind((.173*t,.269*s,.314),Rx(-pi/2)):spike(a,ZERO,.024)
    r=.631
    a.cyl((0,0,.427),r,.036,IRON,44,.006)
    circle_points=[Vector((r*cos(q+.046),r*sin(q+.046))) for q in circle(44)]
    for j in range(5):
        lo,hi=(j-2.5)*.251+.0029,(j-1.5)*.251-.0029
        outline=clip(clip(circle_points,lo,1),hi,-1)
        if j==0:outline=clip(circle_points,hi,-1)
        if j==4:outline=clip(circle_points,lo,1)
        face=BOARD if j in (0,2,3) else OAK
        ring=[[(p.x,p.y,z) for p in (inset(outline,k) if k else outline)]
              for k,z in ((.007,.39),(0,.415),(0,h-.008),(.008,h))]
        n=len(outline)
        a.loft(ring,[OAK]+[OAK]*(2*n)+[CHIP]*n+[face])
    # Full depth hoop around real boards (no top cover).
    a.lathe(ZERO,[(.625,.394),(.638,.39),(.65,.397),(.653,.411),(.653,.504),(.649,.52),(.642,.525),(.625,.522)],
            [IRON]*44+[EDGE]*44+[IRON]*44+[IRON]*44+[EDGE]*44+[EDGE]*44+[IRON]*44+[IRON]*44,44,phase=.046,loop=True)
    for k,q in enumerate(circle(12)):
        with a.bind(ZERO,Rz(q+.083)):spike(a,(0,-.655,.458),.041,k*.21)
    obj=replace(root.name+'.Geo',a)
    set_uv(obj.data,{OAK,BOARD,CHIP},lambda p,f:((p.y if abs(f.normal.z)>.52 else p.z)*1.42+.274,p.x*1.22))

def cushion(a,pos,r,marks,rot,seat=False):
    # A continuous face, pulled into the wadding at each button. Preserve
    # a clear silhouette at the upper corners and along the leading welt.
    w,d,h=r
    N=18 if seat else 34
    verts=[];faces=[];col=[]
    def point(u,v):
        x=w*u*(1-.123*v**8)
        z=h*v*(1-.14*u**8)
        front=.442+.499*(1-u**6)*(1-v**6)
        for bx,bz in marks:
            a,b=(u-bx)*w,(v-bz)*h
            dist=hypot(a,b)
            pull=exp(-(dist/.078)**1.346)
            cross=abs(abs(a)-abs(b)*.98)
            fold=exp(-(cross/.029)**2-(dist/.176)**2)
            front-=.275*pull+.089*fold
        # The back rolls gently away above the top line of buttons.
        if not seat:front-=max(v,0)**5*.355
        return x,-d*front,z
    for j in range(N+1):
        for i in range(N+1):
            u,v=i*2/N-1,j*2/N-1
            verts.append(point(u,v))
            if i*j:
                k=len(verts)-1
                faces.append((k-N-2,k-N-1,k,k-1))
                pin=any(abs(abs(u-1/N-bx)*w-abs(v-1/N-bz)*h)<.009 and
                        hypot((u-bx)*w,(v-bz)*h)<.19 for bx,bz in marks)
                col.append(SEAM if pin else FELT)
    stride=N+1
    edge=[*range(N)]+[N+stride*j for j in range(N)]+[stride**2-1-j for j in range(N)]+[stride*(N-j) for j in range(N)]
    border=[verts[i] for i in edge]
    welt=None
    for sy,scale,m in [(-.274,1.016,FELT),(.147,1.019,FELT),(.408,1.014,SEAM),(.808,.987,FELT),(.94,.889,SEAM)]:
        row=[]
        for x,y,z in border:
            row.append(len(verts));verts.append((x*scale,sy*d+y*.19,z*scale))
        if sy==.147:welt=[verts[k] for k in row[::2]]
        for k,last in enumerate(edge):
            faces.append((edge[k-1],row[k-1],row[k],last))
            col.append(m)
        edge=row
    faces.append(tuple(reversed(edge)));col.append(SEAT)
    with a.bind(pos,rot):
        a.mesh(verts,faces,col)
        a.tube(welt,.0043,SEAM,5,True)
        for u,v in marks:
            p=Vector(point(u,v))
            a.orb(p+Vector((0,-.032,0)),(.042,.027,.042),SEAT,12,6)
            a.orb(p+Vector((0,-.052,0)),(.033,.023,.033),PIPING,11,6)
            a.orb(p+Vector((-.006,-.07,.011)),(.012,.006,.009),CHIP,8,4)

def arm_roll(a,x,s):
    # The rolled fabric winds outwards, around the top stud and down to
    # the floor rail. Both ends are finished, also for the reverse view.
    a.box((x-s*.028,0,.433),(.216,1.066,.595),SEAM,.047,edge=FELT)
    profile=[(.128,-.555),(.17,-.533),(.178,-.479),(.182,-.287),(.18,.016),(.173,.238),(.17,.466),(.171,.532),(.144,.558)]
    a.lathe((x,0,.776),[(r,y,r*1.029) for r,y in profile],FELT,20,Rx(pi/2))
    for j in (-1,1):
        with a.bind((x,j*.527,0),Rz(pi if j==1 else 0)):
            t=-j*s
            a.box((-t*.025,-.003,.448),(.177,.059,.586),SEAM,.024)
            a.disc((0,-.019,.777),.143,.047,SEAM,20,.022,SEAT)
            # Width tapers into the small return at the free end.
            turn=[(-.117*t,.148,1),(-.117*t,.52,1.0),(-.117*t,.738,1.0)]
            for k in range(14):
                q=pi-k*.352
                turn.append((t*(.014+.132*cos(q)),.769+.136*sin(q),1.04-.029*max(0,k-8)))
            turn.append((.054*t,.636,.43))
            ribbon(a,turn,-.034,.095,.064,FELT,PIPING,SEAM,2)
            a.box((.065*t,-.017,.382),(.027,.047,.473),FELT,.009,edge=SEAM)
            for i,z in enumerate((.219,.387,.55,.762)):
                spike(a,(-t*(.03 if i<3 else .004),-.047,z),.048 if i<3 else .059,.17*i)

def seat_pressure(mesh):
    mesh.shape_key_add(name='Basis')
    key=mesh.shape_key_add(name='Weight')
    for v in key.data:
        x,y,z=v.co
        if z<.575:
            across=exp(-((x/.299)**4+(y+.085)**4/.328**4))
            v.co.z-=.029*across*max(0,min(1,(z-.334)/.16))
            v.co.x+=.006*x/.4*abs(x/.4)**3
        else:
            v.co.y+=.027*exp(-(x/.306)**4-((z-.847)/.282)**4)*max(0,min(1,(.407-y)/.254))
    key.value=0.
    mesh.active_shape_key_index=0

def couch(root,fit):
    w,d,h=fit['size_m']
    single=root.name!='Sofa'
    a=Cut('Кресло • корпус' if single else 'Диван • корпус')
    for s in (-1,1):
        for j in (-1,1):
            with a.bind((s*(w*.5-.164),j*.424,0)):
                a.box(ZERO[:2]+(.093,),(.18,.183,.186),OAK,.011,edge=BOARD)
                a.box((0,0,.144),(.197,.192,.032),BOARD,.005,edge=OAK)
        arm_roll(a,s*(w*.5-.157),s)
    a.box((0,0,.252),(w-.23,1.044,.24),SEAM,.038,edge=FELT)
    a.box((0,-.496,.254),(w-.388,.094,.224),FELT,.027,edge=SEAM)
    a.tube([(-w*.5+.17,-.521,.349),(0,-.541,.355),(w*.5-.17,-.521,.349)],.013,SEAT,6)
    a.box((0,.388,.54),(w-.318,.306,.797),SEAM,.078,edge=FELT)
    a.box((0,.455,.58),(w-.428,.199,.847),FELT,.059,edge=SEAM)
    # Continuous return on the back of the upholstered seat.
    if single:
        a.lathe((0,.37,1.021),[(.164,-.546),(.182,-.508),(.2,-.429),(.213,-.22),(.218,0),
            (.213,.22),(.2,.429),(.182,.508),(.164,.546)],FELT,16,Ry(pi*.5))
        for s in (-1,1):
            with a.bind((s*.497,.355,0),Rz(s*pi/2)):
                a.disc((0,-.038,1.013),.146,.052,SEAM,21,.017,SEAT)
                curve=[(-s*.141,.659,1),(-s*.141,.957,1)]
                for k in range(16):
                    q=pi-.287*k
                    curve.append((s*.146*cos(q),1.016+.153*sin(q),.994-.036*max(0,k-10)))
                ribbon(a,curve,-.048,.088,.056,FELT,PIPING,SEAM,2)
    replace(root.name+'.Geo',a)
    for i in range(1 if single else 3):
        n=(3 if root.name=='ChairL' else 4) if single else i
        a=Cut('Подушка '+str(n))
        bw=.433 if single else .395
        cushion(a,(0,-.118,.452),(bw,.122,.439),[],Rx(-pi/2),True)
        marks=[(-.41,.295),(.41,.295),(0,-.222)] if single else [(0,.157)]
        cushion(a,(0,.292,.884),(bw,.193,.331 if single else .394),marks,Rx(-.117))
        obj=replace(root.name+'.Seat'+str(n)+'.Geo',a)
        seat_pressure(obj)

def refit(root,fit):
    walnut11.register()
    if root.name=='Carpet':carpet(root,fit)
    elif root.name=='Table':table(root,fit)
    elif root.name=='Hearth':
        from fireside11 import hearth
        hearth(root,fit)
    else:couch(root,fit)
