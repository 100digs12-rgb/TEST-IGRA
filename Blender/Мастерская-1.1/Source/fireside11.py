"""A slate fire surround with chamfered voussoirs, split timber, animated heart and candle flames."""
from math import cos,sin,pi,hypot,sqrt
from mathutils import Vector
from random import Random
from cut import Cut
from models.form import circle,Rx,Ry,Rz,I
from publican11 import replace,set_uv
from hotel11 import relief_mask,ribbon
from snug11 import spike,inset,IRON,EDGE,CHIP,OAK,ZERO

SLATE='SnugSlate'
BLUE='SnugBlue'
ASH='SnugAsh'
SOOT='SnugSoot'
ELM='SnugElm'
BARK='SnugBark'
BLACK='SnugBlack'
COALS='SnugAshes'
HOT='SnugEmber'
RED='SnugFlame'
GLOW='SnugLight'
WARM='SnugWhite'

def rock(a,rng,outline,back,front,bevel,mat=SLATE):
    # Break each corner twice. The narrow, cooler outer planes receive
    # a second bevel at irregular depths, not a row of identical boxes.
    poly=[Vector(p) for p in outline]
    if sum(u.x*v.y-v.x*u.y for u,v in zip(poly,poly[1:]+poly[:1]))<0:poly.reverse()
    ring=[]
    for i,b in enumerate(poly):
        u,v=poly[i-1]-b,poly[(i+1)%len(poly)]-b
        width=rng.uniform(.89,2.52)*bevel
        ring.append(b+u.normalized()*min(.275*u.length,width*rng.uniform(.6,1.4)))
        ring.append(b+v.normalized()*min(.275*v.length,width*rng.uniform(.7,1.22)))
    n=len(ring)
    rows=[]
    for j,(amt,depth) in enumerate(((.217,back),(.12,front+bevel*2.7),(0,front+bevel),(.83,front))):
        scale=bevel*amt
        row=[]
        for i,p in enumerate(inset(ring,scale)):
            u=p.x+rng.uniform(-.135,.135)*bevel
            v=p.y+rng.uniform(-.106,.106)*bevel
            offset=rng.uniform(-.323,.323)*bevel if j==2 else 0
            row.append((u,depth+offset,v))
        rows.append(row)
    a.loft(rows,[ASH]+[mat]*n+[mat if rng.random()>.269 else ASH for i in range(n)]+
            [mat if rng.random()>.379 else BLUE for i in range(n)]+[mat])

def masonry(a,rng):
    # The base overhangs the grill. A shallow lip catches the orange light.
    a.box((0,-.074,.095),(3.923,1.32,.19),ASH,.021)
    for i in range(-2,3):
        x=i*.803
        rock(a,rng,[(x-.401,.003),(x+.398,0),(x+.386,.216),(x-.38,.224)],
             .60,-.785+rng.uniform(-.043,.009),.024,SLATE if i%2 else BLUE)
    # Dark firebrick, with irregular bond and charred pointing.
    a.box((0,.395,1.129),(3.572,.406,1.895),SOOT,.038)
    for j in range(7):
        z=.224+j*.254
        start=-1.396-.229*(j%2)
        for k in range(7):
            x=start+.464*k
            rock(a,rng,[(x,z),(x+.456,z+.005),(x+.463,z+.25),(x+.003,z+.252)],
                 .32,.132+rng.uniform(-.018,.021),.014,SOOT if rng.random()<.691 else ASH)
    for s in (-1,1):
        a.profile([(s*x,z) for x,z in [(1.076,.204),(1.777,.204),(1.755,2.1),(.1,2.1),
            (.3,1.799),(.7,1.667),(.89,1.57),(1.08,1.206)]],(0,.01,0),.83,ASH)
        for j,row in enumerate([
            [(1.069,.214),(1.92,.21),(1.813,.732),(1.106,.689)],
            [(1.096,.693),(1.826,.73),(1.913,1.257),(1.078,1.238)],
            [(1.387,1.255),(1.913,1.27),(1.781,2.044),(.825,2.029),(1.275,1.651)]
        ]):
            rock(a,rng,[(s*x,z) for x,z in row],.562,-(.594,.553,.512)[j],.046 if j!=2 else .043,
                BLUE if (s+j)%3==0 else SLATE)
        rock(a,rng,[(s*x,z) for x,z in [(1.251,1.48),(1.426,1.37),(1.52,2.044),(.27,2.026),(.87,1.814)]],
                 .46,-.468,.035,ASH)
    # Seven true wedges with the crown key brought forward.
    def arch(theta,outer):
        return ((1.414 if outer else 1.074)*cos(theta),
                1.217+(.824 if outer else .545)*sin(theta))
    for j in range(7):
        lo,hi=j*pi/7+.003,(j+1)*pi/7-.003
        outline=[arch(lo,False),arch(lo,True),arch(hi,True),arch(hi,False)]
        rock(a,rng,outline,.251,-.613 if j==3 else -.566+rng.uniform(-.021,.003),
             .029 if j!=3 else .037,SLATE if j%2==0 else BLUE)
    # Lay the chimney as a taper, with larger offsets than the stones below.
    h=[2.318,2.74,3.151,3.569,3.93,4.291,4.659]
    rad=[1.495,1.34,1.196,1.017,.889,.813,.761]
    for j in range(6):
        w,v=rad[j],rad[j+1]
        xs=([0,.312,.712,1] if j in (0,2,3) else [0,.406 if j%2 else .567,1])
        a.box((0,.094,(h[j]+h[j+1])*.5),(1.94*v,.781,h[j+1]-h[j]+.015),ASH,.026)
        for k,(u,t) in enumerate(zip(xs,xs[1:])):
            outline=[(w*(2*u-1),h[j]),(w*(2*t-1)-.006,h[j]),
                (v*(2*t-1)-.006,h[j+1]-.004),(v*(2*u-1),h[j+1]-.004)]
            rock(a,rng,outline,.574,-.438+.029*j+rng.uniform(-.042,.016),.046,
                 SLATE if (j+k)%3 else BLUE)

def chimney(a,rng):
    # Load-bearing oak beam with a bitten front edge and mortised corbels.
    a.box((0,-.019,2.177),(4.03,1.27,.354),ELM,.034,edge=CHIP)
    for side in (-1,1):
        with a.bind((side*1.54,0,0),Rz(pi/2)):
            outline=[(-.54,1.478),(-.26,1.552),(-.311,2.11),(-.795,2.058),
                     (-.77,1.879),(-.623,1.732),(-.604,1.512)]
            a.profile(outline,ZERO,.321,OAK)
            for s in (-1,1):
                a.profile(outline,(0,s*.138,0),.036,ELM)
        spike(a,(side*1.54,-.605,1.608),.057,.21)
        for z in (2.095,2.271):spike(a,(side*1.86,-.659,z),.052,z*side)
    # Shallow chips at both lips and two long splits. Keep clear of the mask.
    for direction in (-1,1):
        for j in range(16):
            u=rng.uniform(.224,1.84)
            z=rng.choice((2.035,2.312))+rng.uniform(-.013,.018)
            d=rng.uniform(.052,.239)
            x=u*direction
            a.profile([(x-d*.64,z+.004),(x+.22*d,z-.005),(x+d*.64,z+.013),
                       (x+d*.206,z+.026),(x-.191*d,z+.014)],(0,-.653,0),.005,CHIP if j%3 else BARK)
        for x,z in ((.653,2.101),(1.695,2.185)):
            a.profile([((x+u)*direction,z+v) for u,v in [(-.274,.027),(.002,.003),(.16,.018),
                (.276,.006),(.129,.034),(.068,.022),(-.049,.025)]],(0,-.654,0),.004,BLACK)
    relief_mask(a,(0,-.656,2.163),.163)

def candle(a,rng,x):
    with a.bind((x,-.35,2.35)):
        a.lathe(ZERO,[(.115,-.012),(.136,.008),(.179,.038),(.191,.069),(.186,.079),(.163,.073),
            (.145,.047),(.105,.026)],IRON,16)
        a.hoop((0,0,.074),.187,.006,EDGE,16,5,I)
        wax='SnugWax'
        pale='SnugDrop'
        rings=[]
        heights=[rng.uniform(-.017,.017) for q in circle(18)]
        for rad,h,warp in [(.106,.021,0),(.103,.078,0),(.106,.223,.48),(.103,.273,1),(.076,.263,.69),(.036,.246,.05)]:
            rings.append([(rad*cos(q),rad*sin(q),h+warp*heights[k]) for k,q in enumerate(circle(18))])
        a.loft(rings,[wax]*55+[pale]*36+[wax])
        for q in circle(11):
            base=Vector((cos(q),sin(q),0))
            h=rng.uniform(.04,.161)
            a.tube([base*x+Vector((0,0,z)) for x,z in [( .08,.261),(.112,.238),(.108,.214),(.104,.245-h)]],
                    [.014,.026,.015,.013],pale,7)
            a.orb(base*.104+Vector((0,0,.245-h)),(.018,.017,.024),pale,8,4)
        a.tube([(0,0,.244),(.006,0,.283),(.009,-.005,.308)],.008,SOOT,6)

def split(a,rng,p,r,length,rot,hot=False):
    # A split log has two fresh faces and an arc of intact bark.
    with a.bind(p,rot):
        outline=[Vector((x*r,y*r)) for x,y in [
            (-.984,-.714),(.948,-.728),(.991,-.55),(.411,.567),(.086,.95),
            (-.111,.929),(-.732,.313),(-1.073,-.314)]]
        profile=[]
        for z,scale in [(-.5,.937),(-.466,1),(-.062,.975),(.463,1),(.5,.922)]:
            profile.append([(v.x*scale,v.y*scale,(z+rng.uniform(-.011,.011))*length) for v in outline])
        if hot:
            # Jagged raised facets of bark, split at each burn line. The bright
            # fissures run along the grain and branch across individual chips.
            seed=Random(round((r+length)*87263))
            for side,start in enumerate(outline):
                end=outline[(side+1)%8]
                count=max(1,round((end-start).length/.063))
                def scar(u,v,h):
                    a0=start.lerp(end,u)
                    f=1-.025*(1-min(1,abs((v+.061)*2.12)))+h/r
                    return (a0.x*f,a0.y*f,length*v)
                for col in range(count):
                    u=(col+seed.uniform(.347,.673))/count
                    if side%3!=2:
                        v=seed.uniform(-.431,-.186)
                        ls=[scar(u+.021*sin(j+side),v+j*.091,.0024) for j in range(6)]
                        a.tube(ls,[.0007,.0025,.004,.002,.0031,.0007],HOT,4)
                        a.tube([ls[3],scar(u+.071,v+.317,.003),scar(u+.107,v+.396,.0021)],[.0023,.0019,.0006],HOT,4)
                    x=(col+.046)/count
                    y=(col+.926)/count
                    z=-.443
                    while z<.37:
                        t=min(.452,z+seed.uniform(.106,.256))
                        if t-z<.055:break
                        q=seed.uniform(.003,.008)
                        pts=[(x,z+.021),(.48*x+.52*y,z+.008),(y,z+.018),(y,t-.018),
                             (.24*x+.76*y,t-.007),(x,t-.012)]
                        verts=[scar(l,v,.0004) for l,v in pts]+[scar(l*.81+u*.19,v*.82+(t+z)*.09,q) for l,v in pts]
                        a.mesh(verts,[tuple(range(5,-1,-1))]+[(j,(j+1)%6,6+(j+1)%6,6+j) for j in range(6)]+[tuple(range(6,12))],
                               [BLACK]+[COALS if (j==4 and seed.random()<.54) else BLACK for j in range(6)]+[seed.choice((BLACK,BLACK,BLACK,SOOT))])
                        z=t
        mat=BLACK if hot else BARK
        cut=COALS if hot else 'SnugPine'
        stripe=HOT if hot else CHIP
        a.loft(profile,[mat]+[mat if k%8 not in (1,5,6) else (COALS if hot and k%8==5 else BLACK if hot else OAK) for k in range(32)]+[mat])
        for s in (-1,1):
            # End split visible as a honey-coloured triangular fan.
            q=inset(outline,r*.141)
            a.loft([[(v.x,v.y,s*.501*length+z*.016) for v in q] for z in (-.6,.6)],cut)
            z=s*(.501*length+.011)
            for k in (0,5,6):
                d=q[k]
                e=q[(k+1)%len(q)]
                p=d.lerp(e,.31)
                a.mesh([(p.x,p.y,z),(*p.lerp(e,.14),z),(*(p*.226),z)],
                       [(0,1,2) if s>0 else (2,1,0)],BLACK if hot else OAK)
            for v in (.54,.76):
                a.tube([(*((b*.927)*v),z) for b in q],r*.016,stripe if v>.7 else mat,4,True)
        for k in (0,2,5,6,7):
            p=outline[k].lerp(outline[(k+1)%8],rng.uniform(.24,.691))
            path=[(p.x*f,p.y*f,z*length) for f,z in ((1.011,-.454),(.988,-.218),(1.003,.023),(1.021,.39))]
            a.tube(path,[.001,.0052,.0039,.001],stripe if hot else ASH,4)

def fuel(a,rng):
    for i,(x,z) in enumerate([(-.281,.109),(0,.109),(.289,.109),(-.152,.339),(.127,.339),(0,.564)]):
        split(a,rng,(-2.208+x,-.142+rng.uniform(-.08,.04),z),.15,
              .975+rng.uniform(-.046,.043),Rx(pi/2)@Rz((.01,.066,-.061,-.19,.25,-.19)[i]))
    # Alternate split direction on the second row to lock the pile together.
    for x,z in [(-.139,.137),(.143,.137),(.025,.37)]:
        split(a,rng,(-2.208+x,-.118+rng.uniform(-.041,.033),z),.131,.961,Rx(pi/2)@Rz(pi+.069))
    for j in range(44):
        p=(rng.uniform(-.937,.937),rng.uniform(-.582,.037),rng.uniform(.229,.288))
        a.orb(p,(.109,.089,.059),rng.choice((HOT,COALS,BLACK,BLACK,ASH)),7,4,Rz(j*2.7),.67)
    # Upper pieces are in front of the flame's core. Their silhouettes break the yellow.
    for j,(x,y,z,angle,twist,r,l) in enumerate((
        (.046,-.139,.342,.21,.03,.106,1.521),(.041,-.426,.361,-.078,-.127,.124,1.444),
        (.217,-.456,.559,.376,.052,.144,1.131),(-.229,-.527,.573,-.407,-.047,.113,1.025),
        (-.148,-.32,.679,.234,-.025,.123,.93))):
        split(a,rng,(x,y,z),r,l,Ry(pi/2+angle)@Rx(twist)@Rz(.43+j*.781),True)

def fender(a):
    for s in (-1,1):
        a.box((s*.735,-.536,.271),(.137,.435,.117),IRON,.014,edge=EDGE)
        a.box((s*.735,-.688,.258),(.141,.149,.092),IRON,.009,edge=EDGE)
        curve=[(s*x,z,c) for x,z,c in [(.738,.286,1),(.74,.492,1),(.74,.598,1),
               (.666,.681,1),(.639,.775,.961),(.683,.847,.971),(.774,.873,.923),
               (.854,.813,.889),(.851,.725,.814),(.8,.683,.736),(.744,.702,.59),(.729,.745,.35),(.743,.78,.26)]]
        ribbon(a,curve,-.677,.077,.081,IRON,EDGE,IRON,2)
    for z in (.319,.512):
        a.box((0,-.685,z),(1.468,.067,.07),IRON,.009,edge=EDGE)
    for j in range(-2,3):
        a.box((j*.248,-.684,.412),(.061,.056,.184),IRON,.008,edge=EDGE)

def lick(a,p,w,h,coat,sign,amount=1):
    # Seven unequal sections create a soft helix with a cut tip. This is a true volume.
    rows=[]
    for i,(v,k,c,t) in enumerate(((0,.53,.0,.0),(.171,1,-.12,.025),(.353,.92,.16,.128),
            (.508,.661,-.17,.146),(.727,.592,.374,.121),(.829,.316,.376,.171),(.913,.231,.131,.209),
            (1,.043,.402,.349))):
        ring=[]
        for q in circle(8):
            phi=q+.119*i+.322
            step=sin(2*phi+v)*min(.042,h*.045)*k
            ring.append((w*(k*cos(phi)+sign*amount*c),w*(k*.579*sin(phi)+t),h*v+step))
        rows.append(ring)
    a.loft(rows,coat,p)

def kindle(rng,idx):
    a=Cut('Язык огня '+str(idx))
    large=idx<6
    k=idx if large else idx-6
    w=(.14,.186,.178,.204,.189,.137,.103,.124,.152,.106,.114)[idx]
    h=(.446,.857,.972,1.192,.891,.52,.371,.594,.832,.619,.438)[idx]
    sign=1 if (idx%3) else -1
    tilt=.642+idx%4*.235
    if large:
        lick(a,ZERO,w,h,RED,sign,tilt)
        lick(a,(.02,-w*.335,.013),w*.78,h*.857,GLOW,sign,tilt)
        lick(a,(-.013,-w*.697,.015),w*.534,h*.593,WARM,-sign,tilt)
        if k not in (0,5):
            lick(a,(.096,-w*.013,.074),w*.43,h*.588,RED,-sign,1.4)
    else:
        lick(a,(0,.027,.0),w,h,RED,-sign,tilt)
        lick(a,(.008,-.019,.024),w*.716,h*.78,GLOW,-sign,tilt)
        lick(a,(-.02,-.054,.024),w*.53,h*.544,WARM,sign,tilt)
    return a

def hearth(root,fit):
    rng=Random(718231)
    a=Cut('Камин • камень и железо')
    masonry(a,rng)
    chimney(a,rng)
    fuel(a,rng)
    fender(a)
    for j in (-1,1):
        candle(a,rng,1.592*j)
        wick=Cut('Огонь свечи')
        lick(wick,(.002,0,.013),.049,.166,GLOW,j,.864)
        lick(wick,(0,-.018,.016),.033,.123,WARM,j,.768)
        replace('Hearth.Wick'+str(j)+'.Geo',wick)
    for i in range(11):replace('Hearth.Fire'+str(i)+'.Geo',kindle(rng,i))
    obj=replace('Hearth.Geo',a)
    set_uv(obj.data,{ELM,BARK,CHIP,OAK,BLACK},lambda p,f:((p.y if abs(f.normal.x)>.642 else p.x)*.69,
           (p.y if abs(f.normal.z)>.73 else p.z)*1.319))
