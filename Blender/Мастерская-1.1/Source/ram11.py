"""Bench press with real indexed number drums, raised coin die and a two-handed lever."""
from smith11 import *
import numpy as np

def numerals():
    # 7 x 9 chunky numerals with two pixel stems. Strips on the cylinders
    # are painted in reading order with a blank gutter on either side.
    glyphs=(
        (62,127,99,99,99,99,99,127,62),
        (12,28,60,44,12,12,12,63,63),
        (62,127,99,3,14,56,96,127,127),
        (62,127,99,3,30,3,99,127,62),
        (6,14,30,54,102,127,127,6,6),
        (127,127,96,126,63,3,99,127,62),
        (30,63,96,126,127,99,99,127,62),
        (127,127,3,6,12,24,24,48,48),
        (62,127,99,99,62,99,99,127,62),
        (62,127,99,99,127,63,3,126,60),
        (0,0,0,0,62,62,0,0,0))
    y,x=np.mgrid[0:1024,0:64]
    row=y%64
    rng=np.random.default_rng(413)
    ink=np.zeros_like(x,dtype=bool)
    for idx,stamp in enumerate(glyphs):
        for j,line in enumerate(stamp):
            for i in range(7):
                if line & (64>>i):
                    ink[idx*64+j*5+9:idx*64+j*5+14,i*5+15:i*5+20]=True
    ink=np.roll(ink,0,1)
    value=(1-.48*abs(row-32)/32-.333*(abs(x-32)/32)**2+rng.uniform(-.041,.041,x.shape))
    image=np.where(ink[:,:,None],[255,236,147],[31,28,45])
    glow=np.roll(ink,1,0)&~ink
    image[glow]=[168,93,26]
    image[ink&~np.roll(ink,1,0)]=[255,255,245]
    image[((row<3)|(row>60))]=[7,4,19]
    return np.clip(image*value[:,:,None],0,255).astype('uint8')

def doubloon(a,k=1,back=True):
    # Same 12 sides and diamond stamp on either face as the currency icon.
    r=k*.045
    a.lathe(ZERO,[(.93*r,-.148*r),(r,-.082*r),(r,.082*r),(.93*r,.148*r)],
            [G]+[A]*12+[G]*12+[L]*12+[G],12,phase=pi/12)
    for i in range(24):
        q=(i+.5)*pi/12
        with a.bind(ZERO,Rz(q)):
            a.box((.974*r,0,0),(.054*r,.073*r,.157*r),A)
    for side in (-1,1):
        if not back and side==-1:continue
        with a.bind(ZERO,Rx(pi if side<0 else 0)):
            a.lathe(ZERO,[(.741*r,.139*r),(.779*r,.165*r),(.812*r,.165*r),(.843*r,.143*r)],
                [A]*12+[L]*12+[A]*24,12,phase=pi/12,loop=True)
            a.mesh([(-.488*r,0,.147*r),(0,-.496*r,.147*r),(.488*r,0,.147*r),
                    (0,.496*r,.147*r),(0,0,.213*r)],[(0,1,4),(1,2,4),(2,3,4),(3,0,4)],
                   [A,G,L,'SmithParch'])
            for q in circle(12):
                a.lathe((.676*r*cos(q),.676*r*sin(q),.143*r),
                        [(.054*r,0),(.035*r,.041*r)],L,5)

def pivot(name,parent,origin,rot=I):
    node=bpy.data.objects.new(parent.name+'.'+name,None)
    parent.users_collection[0].objects.link(node)
    node.parent=parent
    node.location=origin
    node.rotation_euler=rot.to_euler()
    return node

def place(name,p,rot=I):
    t=bpy.data.objects['Large.'+name]
    t.animation_data_clear()
    t.location=p
    t.rotation_euler=rot.to_euler()
    t.scale=(1,1,1)
    return t

def drum(j):
    pitch=pi*2/11
    # The zero position is a dash. Each turn advances 1/11 of the circumference.
    base=.116+(j-1.5)*.148
    spindle=place('Board.Reel'+str(j),(base,0,0))
    a=Cut('Арифмометр '+str(j))
    radius=.236
    for i in range(11):
        strip=[]
        for k in range(5):
            angle=(k*.25-.5+i)*pitch
            strip.extend([(x,-radius*cos(angle),radius*sin(angle)) for x in (-.069,.069)])
        a.mesh(strip,[(l,l+1,l+3,l+2) for l in (0,2,4,6)],'SmithDigits')
    for s in (-1,1):
        a.cyl((.069*s,0,0),.237,.009,F,22,.002,AXLE,A)
    obj=finish(spindle.name+'.Geo',a)
    me=obj.data
    uv=me.uv_layers[0]
    for f in me.polygons:
        if me.materials[f.material_index].name!='Base.SmithDigits':continue
        for loop in f.loop_indices:
            idx=me.loops[loop].vertex_index
            num=(idx//10-1)%11
            frac=(idx%10//2)*.25
            uv.data[loop].uv=(idx%2,1-(num+.99-.98*frac)/16)
    return spindle


def meter():
    # The window is inclined towards an eye just under the rollers.
    t=place('Board',(0,-.379,1.581),Rx(.291))
    a=Cut('Латунная маска счётчика')
    a.box((0,.169,0),(1.041,.199,.531),S,.034,edge=M)
    for s in (-1,1):
        a.box((0,-.002,s*.208),(1.057,.487,.096),F,.018,edge=M)
        a.box((0,-.215,s*.147),(1.115,.098,.159),S,.022,edge=M)
        a.box((0,-.261,s*.099),(1.014,.035,.059),A,.008,edge=G)
        a.box((0,-.28,s*.078),(.952,.011,.014),G,.003,edge=L)
        a.box((s*.48,-.039,0),(.108,.417,.481),S,.022,edge=E)
        a.box((s*.497,-.253,0),(.114,.077,.397),A,.021,edge=G)
        for z in (-.166,0,.166):peg(a,(s*.494,-.288,z),.034 if z else .023)
        a.box((0,-.261,.197*s),(.864,.018,.02),G,.004,edge=L)
    a.box((-.318,-.252,0),(.256,.051,.23),F,.012,edge=M)
    a.disc((-.311,-.284,0),.14,.043,A,20,.009,G)
    with a.bind((-.311,-.316,0),Rx(pi/2)):
        doubloon(a,2.573,False)
    for i in range(5):
        a.box((.116+(i-2)*.148,-.247,0),(.013,.029,.153),A,.003,edge=G)
    finish('Large.Board.Geo',a)
    for i in range(4):drum(i)

def keeper(a,p,r,top=G,angle=0):
    with a.bind(p,Rz(angle)):
        a.cyl((0,0,.11*r),r*1.382,r*.283,F,12,.006,edge=M)
        a.cyl((0,0,.539*r),r,r*.657,top,6,.007,edge=L)
        a.cyl((0,0,.855*r),r*.48,r*.119,A,10,.002,edge=G)

def rail(a,x,z,s=1):
    for y in (-.311,.311):
        a.lathe((x,y,z),[(.151,0),(.148,.057),(.128,.073),(.101,.084),(.094,.129),
                 (.094,.993),(.113,1.027),(.138,1.052),(.138,1.124)],
                [F]+[K]*14+[M]*14+[E]*14+[A]*14+[M]*14+[A]*14+[G]*14+[S]*14+[M],14)
        for h in (.151,.949):
            a.cyl((x,y,z+h),.113,.047,A,14,.008,edge=G)
            a.cyl((x,y,z+h-.034),.096,.016,G,14,.003,edge=L)
        for i in range(7):
            q=2*pi*(2*i+.5)/14
            a.bar((x+.092*cos(q),y+.092*sin(q),z+.203),
                  (x+.092*cos(q),y+.092*sin(q),z+.887),.017,.014,S,.003)
    # Deep web joining the two columns, with a raised ridge.
    a.box((x+.081*s,0,z+.525),(.156,.56,.996),S,.026,edge=M)
    a.box((x+.167*s,0,z+.539),(.055,.432,.894),K,.016,edge=M)
    with a.bind((x+.205*s,0,z+.548),Rz(pi*.5*s)):
        for dy in (-.296,0,.296):
            a.box((0,0,dy),(.217,.031,.184),S,.012,Ry(pi/4),M)
            peg(a,(0,-.018,dy),.047)
    # Short head braces and heavy shoes at all four corners.
    for dz,depth in ((-.058,.16),(1.098,.124)):
        a.box((x,0,z+dz),(.506,1.076,depth),S,.03,edge=M)
        for y in (-.446,.446):
            for delta in (-.145,.145):
                keeper(a,(x+delta,y,z+dz+depth/2),.052,A,delta*4)
    for sign in (-1,1):
        with a.bind((x,sign*.339,z+1.069),Rz(pi if sign>0 else 0)):
            plate(a,ZERO,[(-.255,-.026),(-.213,-.102),(-.142,-.164),(.142,-.164),
                (.225,-.084),(.256,.008),(.256,.272),(.206,.331),(-.212,.331),(-.256,.239)],
                .396,.031,S,M,F)
            a.box((0,-.202,.059),(.454,.047,.097),G,.012,edge=L)
            for dx in (-.141,0,.141):peg(a,(dx,-.231,.059),.034)

def brasswork(a):
    # A shallow receiving tray with a lip below the real payout slot.
    a.box((0,.097,.083),(3.695,.807,.166),S,.023,edge=M)
    a.box((0,0,.219),(3.457,1.007,.118),K,.015,edge=E)
    a.box((0,-.276,.082),(.96,.087,.164),F,.022,edge=S)
    a.box((0,-.324,.101),(.786,.013,.121),N,.006,edge=S)
    a.box((0,-.55,.024),(.957,.476,.048),M,.017,edge=S)
    a.box((0,-.533,.048),(.835,.411,.013),K,.004)
    for s in (-1,1):
        a.box((s*.448,-.544,.073),(.066,.482,.084),S,.012,edge=M)
        a.box((s*.448,-.549,.117),(.038,.471,.012),A,.004,edge=L)
        a.box((s*.433,-.503,.11),(.091,.081,.167),A,.012,edge=G)
        peg(a,(s*.433,-.539,.116),.028)
        a.box((s*1.122,-.411,.093),(1.281,.218,.153),S,.025,edge=M)
        for dx in (.598,.884,1.175,1.51):
            peg(a,(s*dx,-.526,.101),.041,metal=M,light=E,dark=F,n=6)
    a.box((0,-.77,.059),(.896,.041,.067),S,.013,edge=M)
    a.box((0,-.767,.095),(.903,.034,.014),G,.003,edge=L)
    a.box((0,-.512,.185),(.927,.066,.059),A,.012,edge=G)
    for x in (-.352,0,.352):peg(a,(x,-.545,.185),.023)
    a.box((0,-.507,.256),(2.66,.018,.021),G,.004,edge=L)
    for d in (-1,1):
        beam=d*1.586
        rail(a,beam,.243,d)
        a.box((beam,.002,.083),(.698,1.167,.166),S,.029,edge=M)
        a.box((beam,-.565,.132),(.562,.059,.148),K,.015,edge=E)
        for x in (-.207,.207):peg(a,(beam+x,-.601,.121),.048)


def crown(a):
    # The upper cast yoke, split bronze cooling tubes and a dark cylinder boot.
    outline=[(-1.73,1.29),(-1.612,1.244),(-1.263,1.244),(-1.053,1.331),
             (-.733,1.331),(-.54,1.249),(.54,1.249),(.733,1.331),
             (1.053,1.331),(1.263,1.244),(1.612,1.244),(1.73,1.29),
             (1.73,1.585),(1.646,1.643),(.556,1.643),(.401,1.758),(-.401,1.758),
             (-.556,1.643),(-1.646,1.643),(-1.73,1.585)]
    plate(a,ZERO,outline,.86,.036,S,M,F)
    a.lathe((0,.086,0),[(.245,1.212),(.261,1.224),(.264,1.257),(.329,1.356),
         (.363,1.442),(.363,1.789),(.337,1.817),(.333,1.909),
         (.293,1.959),(.242,1.984),(.219,1.993)],
         [F]+[M]*16+[G]*16+[K]*16+[S]*16+[F]*16+[M]*16+[S]*16+[M]*16+[A]*16+[L]*16+[M],16)
    for d in (-1,1):
        for y in (-.163,.251):
            with a.bind((0,y,0)):
                a.tube([(d*x,0,z) for x,z in (
                    (1.523,1.586),(1.523,1.711),(1.457,1.791),(1.397,1.821),
                    (.846,1.821),(.765,1.791),(.708,1.714),(.657,1.664),(.576,1.644),
                    (.477,1.657),(.351,1.73),(.216,1.793))],.049,A,10)
                for x in (.943,1.25,1.294):a.cyl((d*x,0,1.821),.063,.043,M,10,.008,AXLE,E)
                a.cyl((d*1.521,0,1.671),.072,.083,K,10,.012,edge=M)
                a.cyl((d*1.521,0,1.722),.061,.026,G,10,.005,edge=L)
        for sign in (-1,1):
            with a.bind((.911*d,sign*.434,1.477),Rz(pi if sign>0 else 0)):
                a.box(ZERO,(.85,.044,.203),A,.016,edge=L)
                a.box((0,-.021,0),(.807,.026,.162),N,.011,edge=F)
                # Repeated downward chevrons echo the fork on the ram.
                for j in (-1,0,1):
                    for k in (-1,1):
                        a.bar((.191*j,-.045,-.05),(.191*j+k*.056,-.045,.047),.03,.024,G,.003)
                for k in (-1,1):peg(a,(.334*k,-.045,0),.034)
    # Pinion driven by the lever. Open spaces between the six spokes.
    wheel=pivot('Pinion',bpy.data.objects['Large'],(-1.586,-.526,.841))
    g=Cut('Large.Pinion.Geo')
    for j in range(16):
        with g.bind(ZERO,Ry(pi*j/8)):
            g.box((0,0,.249),(.055,.078,.073),A,.006,edge=G)
    g.lathe(ZERO,[(.192,-.043),(.251,-.043),(.251,.038),(.236,.052),(.193,.052),(.182,.039)],
            [A]*16+[G]*16+[L]*16+[G]*16+[A]*32,16,Rx(pi/2),0,True)
    g.disc((0,.037,0),.092,.27,S,12,.014,M)
    for q in circle(6):
        g.bar(ZERO,(.213*cos(q),0,.213*sin(q)),.059,.063,A,.008)
    peg(g,(0,-.087,0),.069)
    g.attach(wheel)

def platen():
    t=place('Piston',(0,0,1.017))
    a=Cut('Прижимная плита')
    a.box((0,0,.035),(2.61,1.01,.07),M,.011,edge=E)
    a.box((0,0,.117),(2.567,.968,.123),S,.022,edge=K)
    for s in (-1,1):
        with a.bind((0,.492*s,.119),Rz(pi if s==1 else 0)):
            a.box(ZERO,(2.43,.018,.062),A,.006,edge=G)
            for x in (-1.103,-.664,0,.664,1.103):
                peg(a,(x,-.013,0),.033,metal=M,dark=F,light=E,n=6)
        for j in range(3):
            x=s*(.355+j*.359)
            a.box((x,0,.174),(.153,.9,.025),M,.008,edge=E)
        for y in (-.314,.314):
            a.cyl((1.141*s,y,.599),.057,.86,M,10,.008,edge=E)
    a.cyl((0,.086,.557),.195,.81,M,14,.017,edge=S)
    a.cyl((0,.086,.179),.296,.035,A,16,.009,edge=G)
    for z in (.229,.277,.327,.377,.427):
        a.cyl((0,.086,z),.207,.027,S,14,.005,edge=K)
    finish('Large.Piston.Geo',a)
    pivot('Face',t,ZERO)

def armature(root,a):
    # T handle. Left and right stops stay 26 cm apart around a brass centre.
    center=(1.61,-.481,.422)
    with a.bind(center):
        a.box((0,.126,.024),(.386,.304,.294),S,.046,edge=K)
        a.cyl((0,0,0),.148,.296,A,16,.016,AXLE,G)
        for s in (-1,1):
            a.cyl((s*.141,0,0),.162,.063,K,16,.012,AXLE,M)
            a.cyl((s*.176,0,0),.097,.06,G,10,.009,AXLE,L)
    t=place('Lever',center,Rx(radians(28)))
    b=Cut('Рукоять тяжёлого рычага')
    b.cyl((0,0,.246),.061,.391,S,10,.009,edge=M)
    b.cyl((0,0,.211),.081,.087,A,12,.011,edge=G)
    b.cyl((0,0,.436),.087,.094,A,10,.01,edge=G)
    pos=(0,0,.475)
    b.cyl(pos,.072,.118,A,12,.007,AXLE,G)
    with b.bind(pos):
        b.cyl(ZERO,.032,.47,K,12,.005,AXLE,M)
        for s in (-1,1):
            b.cyl((.067*s,0,0),.047,.031,A,12,.004,AXLE,L)
            for j in range(7):
                b.cyl((s*(.093+j*.018),0,0),.036+.002*cos(j*pi/3),.019,H if j%2 else WINE,12,.002,AXLE,RED)
            b.cyl((s*.227,0,0),.049,.039,A,12,.005,AXLE,G)
            b.cyl((s*.249,0,0),.043,.022,G,12,.004,AXLE,L)
            b.cyl((s*.266,0,0),.035,.022,RED,12,.006,AXLE,RUBY)
            pivot('GripL' if s<0 else 'GripR',t,(s*.143,0,.475))
        peg(b,(0,-.074,0),.039,metal=RED,light=RUBY)
    finish('Large.Lever.Geo',b)

def compactor(root,fit):
    a=Cut('Чугунная станина')
    brasswork(a)
    crown(a)
    meter()
    platen()
    armature(root,a)
    pivot('Bed',root,(0,0,.278))
    pivot('Hopper',root,(0,-.506,.112))
    finish('Large.Geo',a)
