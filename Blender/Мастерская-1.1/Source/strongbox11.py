"""A low blue footlocker. The clasp catches the front plate and pivots free before the lid rises."""
from smith11 import *

def rune(a,p,w,size):
    with a.bind(p):
        a.box(ZERO,(w,.003,.006),BLUE)
        for s in (-1,1):
            t=s*(w/2-.009)
            for q in (1,-1):
                a.bar((t,0,0),(t-s*size,0,q*size),.006,.005,BLUE)
                a.bar((t-s*size,0,q*size),(t-s*size*1.854,0,0),.005,.004,BLUE)

def corner(a,x,y):
    with a.bind((x*1.414,y*.698,0),Matrix.Diagonal((-x,-y,1.))):
        for s in (0,1):
            with a.bind(ZERO,Matrix(((0,1,0),(1,0,0),(0,0,1))) if s else I):
                a.box((.063,-.004,.356),(.141,.056,.637),A,.008,edge=G)
                for z in (.082,.278,.449,.602):
                    peg(a,(.064,-.037,z),.044 if z==.082 else .026)
                for dz,flip in ((.002,1),(.681,-1)):
                    with a.bind((0,0,dz),Matrix.Diagonal((1,1,flip))):
                        poly=[(-.024,.0),(.281,0),(.281,.101),(.246,.102),
                            (.216,.115),(.207,.142),(.206,.168),(-.024,.168)]
                        plate(a,(0,-.015,.0),poly,.067,.009,G,L,A)
                        peg(a,(.067,-.051,.081),.042)
                        peg(a,(.237,-.051,.061),.017,n=7)

def front(a,s):
    # Latch bed, two ears and a relieved lock plate.
    with a.bind((s*.786,-.694,.423)):
        plate(a,(0,-.025,.043),[(-.137,-.074),(-.109,-.1),(.109,-.1),(.137,-.074),
                    (.137,.189),(.113,.212),(-.113,.212),(-.137,.189)],.058,.01,A,G)
        a.box((0,-.066,.153),(.214,.046,.138),F,.014)
        for k in (-1,1):
            a.box((k*.114,-.089,.154),(.039,.101,.145),G,.012,edge=L)
            peg(a,(k*.095,-.057,-.027),.011,n=7)
        a.cyl((0,-.101,.209),.026,.236,G,10,.004,AXLE,L)
        peg(a,(0,-.061,.026),.049)

def hasp(s):
    a=Cut('Защёлка')
    a.cyl(ZERO,.047,.263,G,14,.009,AXLE,L)
    # Hook profile lies in YZ, the width is along the hinge axis.
    poly=[(.041,.032),(-.025,.044),(-.054,.031),(-.076,-.049),(-.07,-.117),
        (-.049,-.151),(-.012,-.163),(.025,-.148),(.026,-.112),(-.007,-.116),
        (-.027,-.091),(-.025,-.067),(-.011,-.038),(.038,-.012)]
    plate(a,ZERO,poly,.162,.006,G,L,A,Rz(pi/2))
    for k in (-1,1):
        a.cyl((k*.087,0,0),.051,.013,A,14,.003,AXLE,L)
    finish('Chest.Lid.Clasp'+str(s)+'.Geo',a)

def chest(root,fit):
    h=fit['hinge_m']
    pivot=.658
    lid=bpy.data.objects['Chest.Lid']
    lid.location=(0,pivot,h)
    lid.rotation_euler=ZERO
    core=bpy.data.objects['Chest.Core']
    core.location=(0,0,.267)
    core.scale=(1,1,1)
    a=Cut('Оружейная • окованный корпус')
    b=Cut('Оружейная • крышка')
    a.box((0,0,.078),(2.766,1.363,.143),DARK,.014,edge=SOFT)
    a.box((0,0,.171),(2.606,1.172,.104),F,.012)
    for s in (-1,1):
        for i,col in enumerate((DARK,SOFT,LIGHT,SOFT)):
            a.box((0,.628*s,.166+i*.145),(2.696,.133,.146),col,.009,edge=DARK)
            a.box((1.344*s,0,.166+i*.145),(.129,1.372,.144),col,.009,edge=DARK)
        for sign in (-1,1):corner(a,s,sign)
        a.box((0,.624*s,.664),(2.776,.143,.044),A,.006,edge=G)
        a.box((1.336*s,0,.664),(.141,1.368,.044),A,.006,edge=G)
        with a.bind((s*1.411,0,.388),Rz(pi*.5*s)):
            a.box((0,-.014,.069),(.309,.048,.077),A,.005,edge=G)
            for k in (-1,1):
                a.cyl((k*.104,-.055,.052),.042,.059,G,10,.005,AXLE,L)
            a.tube([(-.097,-.058,.051),(-.134,-.062,-.026),(-.104,-.081,-.11),
                    (.104,-.081,-.11),(.134,-.062,-.026),(.097,-.058,.051)],.019,G,8)
        front(a,s)
        rune(a,(s*.706,-.697,.132),.715,.013)
        rune(a,(s*.453,-.697,.567),.311,.018)
        rune(a,(s*1.033,-.697,.567),.151,.011)
        for sign in (-1,1):
            diamond=[(0,.039),(.04,0),(0,-.039),(-.04,0),(0,.039)]
            for j in range(4):
                x,z=diamond[j];xx,zz=diamond[j+1]
                a.bar((x+.439*s+sign*.024,-.699,.214+z+sign*.011),
                      (xx+.439*s+sign*.024,-.699,.214+zz+sign*.011),.008,.005,BLUE)
        # Three leaves on each solid barrel. Fixed leaves are screwed into the back wall.
        x=.822*s
        a.box((x,.601,h-.064),(.302,.137,.107),A,.011,edge=G)
        a.cyl((x,pivot,h),.023,.304,S,12,.003,AXLE)
        for k in (-1,1):
            a.cyl((x+.112*k,pivot,h),.047,.082,G,12,.006,AXLE,L)
            peg(a,(x+k*.105,.532,h-.063),.013)
    badge(a,(0,-.702,.399),.246)
    finish('Chest.Geo',a)
    # Inside face is kept flat enough to catch the blue reflected glow.
    for j in range(5):
        b.box((0,-1.318+(.5+j)*.266,.072),(2.769,.264,.127),LIGHT if j in (1,4) else SOFT,.009,edge=DARK)
    for s in (-1,1):
        x=s*.822
        b.box((0,-pivot+s*.657,.072),(2.81,.091,.133),SOFT,.007,edge=DARK)
        for z in (.018,.131):b.box((0,-pivot+s*.67,z),(2.826,.093,.028),A,.004,edge=G)
        b.box((1.345*s,-pivot,.071),(.118,1.374,.151),G,.011,edge=L)
        b.box((x,-.089,.013),(.286,.108,.041),A,.008,edge=G)
        b.cyl((x,0,0),.047,.132,A,12,.008,AXLE,G)
        for k in (-1,1):
            peg(b,(x+.098*k,-.079,-.014),.012,Rx(pi/2))
            with b.bind((s*1.394,-pivot+k*.696,0),Matrix.Diagonal((-s,-k,1.))):
                b.box((.098,.089,.092),(.263,.214,.143),G,.012,edge=L)
                b.box((.138,.118,.139),(.271,.253,.057),G,.01,edge=L)
                peg(b,(.073,.073,.164),.039,FLAT)
                for dx in (.028,.218):peg(b,(dx,.197,.167),.01,FLAT,n=7)
        x=s*.786
        b.box((x,-1.315,.096),(.293,.138,.119),G,.011,edge=L)
        for k in (-1,1):peg(b,(x+k*.106,-1.29,.156),.014,FLAT)
        t=bpy.data.objects['Chest.Lid.Clasp'+str(s)]
        t.location=(x,-pivot-.755,.07)
        t.rotation_euler=ZERO
        hasp(s)
    finish('Chest.Lid.Geo',b)
    mist=Cut('Исток свечения')
    mist.box((0,0,.015),(2.572,1.132,.063),WELL,.026)
    finish('Chest.Core.Geo',mist)
