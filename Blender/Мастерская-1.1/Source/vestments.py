"""Two lined gores per robe and the rolled wizard hood. Metres in local rest space."""
from math import sin,cos,pi
from models.form import Rx,Ry,Rz,circle
from models.ornament import glint
from cut import Cut
import skins


def brocade(a,x,y,z,r,moon=False,s=1):
    # The motif sits on a small stitched backing, not a floating plane.
    if moon:
        skins.crescent(a,(x,y,z),r,s)
    else:
        glint(a,(x,y,z),r,'Edge')
    a.orb((x,y+.005,z-r*.65 if moon else z),(.007,.009,.006),'Gilt',6,4)


def wizard_face(b,fit):
    # Open hood, built from back to front. The golden hem folds back into the lining.
    right=[(0,-.196,-.052),(.087,-.195,.021),(.244,-.173,.073),(.344,-.147,.169),
           (.294,-.186,.236),(.151,-.241,.322),(0,-.275,.39)]
    section=right+[(-x,y,z) for x,y,z in right[1:-1][::-1]]
    rim=fit['hoodRim_m']
    rows=[]
    for f,side,dz,dy in ((.35,0,.172,.252),(.78,0,.161,.19),(.99,0,.165,.082),
            (1.055,.33,.173,.013),(1.04,.93,.188,.0),(1.025,1,.177,-.003),
            (.993,1,.175,-rim),(.917,1,.173,-rim),(.896,1,.171,.0),
            (.762,1,.167,.056),(.59,.87,.171,.102),(.25,.68,.18,.114)):
        rows.append([(x*f,y*side+dy,dz+(z-.17)*f) for x,y,z in section])
    mats=['VioletWood']
    for colour in ['VioletWood','VioletWood','VioletWood','Purple','VioletWood',
                    'Burnish','Gilt','Edge','Teal','Jade','Teal']:
        mats.extend([colour]*len(section))
    b.loft(rows,mats+['Teal'])
    b.orb((0,.039,.045),(.203,.167,.099),'VioletWood',12,6)
    b.orb((0,-.077,.181),(.198,.139,.177),'Void',12,8,power_z=.79,power_x=.78)
    # A closed gusset joins the peak and curled end. Raised symbols follow its relief.
    b.lathe((0,0,0),[(.274,.205,.157,0,.014),(.317,.244,.191,0,.014),
        (.234,.413,.18,-.009,.017),(.208,.524,.164,.0,.025),(.156,.603,.144,.059,.068),
        (.127,.65,.128,.108,.086)],'VioletWood',12,phase=pi/12)
    high=[(0,-.285,.407),(.151,-.246,.342),(.294,-.198,.25),(.328,-.16,.203)]
    for s,side in ((1,'L'),(-1,'R')):
        pts=[(x*s,y,z) for x,y,z in high]
        closed=[pts,[(0,-.209,.573),(.124*s,-.202,.499),(.208*s,-.168,.405),(.264*s,-.155,.293)]]
        for j in range(3):
            loop1=[closed[0][j],closed[0][j+1],closed[1][j+1],closed[1][j]]
            if s==1:loop1.reverse()
            b.loft([loop1,[(x,y+.156,z-.04) for x,y,z in loop1]],'VioletWood')
        b.tube(pts,[.014,.016,.018,.009],'Purple',7)
        with b.bind((s*.139,-.223,.43),Rz(.318*s)@Rx(-.32)):
            brocade(b,0,0,0,.031)
        with b.bind((s*.078,-.218,.511),Rx(-.39)):
            brocade(b,0,0,0,.021)
        with b.part('Eye'+side,(.074*s,-.212,.233)) as e:
            e.orb((0,0,0),(.041,.019,.049),'Glow',10,7,Ry(s*.45),.74)
            e.orb((-.009*s,-.016,.005),(.026,.011,.036),'Hot',9,6,Ry(s*.39))
            e.orb((-.01*s,-.024,.021),(.007,.005,.011),'Star',7,4)
            e.tube([(.01*s,0,.014),(.019*s,0,.04),(.011*s,0,.057)],[.021,.014,.001],'Glow',6)
    with b.bind((0,-.255,.483),Rx(-.43)):
        brocade(b,0,0,0,.064,True)
        b.profile([(0,.066),(.068,.008),(.086,-.073),(0,-.065),(-.081,-.074),(-.063,.038)],(0,.026,0),.049,'VioletWood')
    with b.part('Curl',(.092,.092,.606)) as tip:
        tip.tube([(-.037,-.016,-.051),(.016,0,.011),(.098,.014,.046),(.189,.024,.021),
                 (.251,.006,-.046),(.248,0,-.116),(.199,-.011,-.157),(.152,-.012,-.151),(.133,0,-.12),(.148,0,-.092),(.174,0,-.097)],
                [.149,.125,.099,.085,.066,.056,.046,.037,.029,.019,.002],'VioletWood',9)
        tip.tube([(-.065,-.127,.008),(.014,-.119,.022),(.096,-.091,.055),(.172,-.058,.026),(.203,-.053,-.007)],
                [.012,.017,.013,.012,.002],'Purple',6)
    with b.part('Smile',(0,-.213,.132)) as j:
        j.tube([(-.101,.012,.034),(-.068,.002,.006),(-.025,-.002,-.011),(0,-.003,-.012),
                 (.041,-.002,-.008),(.076,.004,.008),(.103,.012,.042)],
               [.005,.009,.012,.013,.013,.008,.003],'Glow',7)
        for s in (-1,1):
            j.profile([(s*.028,.0),(s*.054,.0),(s*.043,-.021)],(0,-.003,0),.009,'Glow')


def robe(a,k,s,fit):
    king=k==4
    outer='Velvet' if king else 'VioletWood'
    inner='VelvetD' if king else 'Teal'
    n=13
    drop=fit['mantleDrop_m']
    def vertex(index,h,offset=0):
        edge=.051+h*h*.17
        q=edge+(pi-2*edge)*index/(n-1)
        w=.225+.11*h**1.5+(.008 if index%2 else -.002)*h
        d=.159+.063*h+(.008 if index%2 else -.002)*h
        z=.118-h*drop+.039*h*h*sin(q)
        return (s*((w+offset)*sin(q)-.129),-(d+offset)*cos(q),z)
    # Cross-sections are concentric shells. Reverse the left half to keep positive volume.
    loops=[]
    mats=['Gilt']
    for i,factor in enumerate((1.028,.989,.92,.72,.44,.17,0)):
        row=[vertex(j,factor) for j in range(n)]
        row.extend([vertex(j,factor,-.021) for j in reversed(range(n))])
        loops.append(row if s>0 else row[:n][::-1]+row[n:][::-1])
        if i:
            colour=inner if i==1 else 'Gilt' if i==2 else outer
            mats.extend([colour]*(n-1)+['Gilt']+[inner]*(n-1)+['Gilt'])
    a.loft(loops,mats+['Belt'])
    a.tube([vertex(0,h,.0) for h in (.0,.19,.5,.75,.98)],.014,'Gilt',6)
    x,y,z=vertex(2,.722)
    with a.bind((x,y-.006,z),Rz(s*.405)@Rx(.164)):
        if not king:
            brocade(a,0,0,0,.055,True,s)
        else:
            glint(a,(0,0,0),.047,'Edge')
            a.orb((0,.003,0),(.02,.012,.024),'Leaf',8,5)
    x,y,z=vertex(10,.726)
    with a.bind((x,y+.003,z),Rz(pi-s*.39)@Rx(.14)):
        brocade(a,0,0,0,.037,s=s)
    # A dark pleat under the opening covers the knee without fusing the two halves.
    a.lathe((0,0,0),[(.077,-.314,.079),(.105,-.276,.098),(.091,-.187,.09),(.084,-.057,.087)],inner,9)
    for i in range(1,11,2):
        x,y,z=vertex(i,.878)
        a.orb((x,y,z),(.006,.006,.009),'Gilt',6,4)


def king_head(b,fit):
    # A tapered parietal volume, cheek arches, dark recesses and a pivoting mandible.
    b.lathe((0,.026,0),[(.066,.015,.087),(.129,.057,.118),(.196,.135,.156),
        (.234,.235,.207),(.241,.326,.208),(.226,.389,.193),(.179,.465,.17),(.112,.492,.117)],
        'Gilt',14,phase=pi/14)
    b.orb((0,-.116,.145),(.134,.107,.081),'Joint',11,6,power_z=.77)
    b.lathe((0,-.119,0),[(.099,.14,.091),(.129,.17,.097),(.163,.192,.086),
        (.113,.26,.092),(.159,.345,.091),(.205,.404,.051,0,.042)],'Gilt',12)
    b.orb((0,-.113,.09),(.132,.093,.074),'Joint',11,7,power_z=.67)
    b.profile([(-.037,.161),(0,.217),(.036,.16),(.011,.155),(0,.167),(-.012,.155)],(0,-.216,0),.026,'Joint')
    for s,side in ((1,'L'),(-1,'R')):
        ax=[(.024,.251),(.046,.289),(.121,.328),(.17,.305),(.196,.26),(.175,.216),(.117,.193),(.051,.203)]
        if s>0:ax.reverse()
        rows=[]
        for scale,y in ((.88,-.124),(1.21,-.19),(1.05,-.229),(.92,-.236),(.84,-.227),(.58,-.217),(.13,-.213)):
            row=[]
            for x,z in ax:
                u=.11+scale*(x-.11)
                row.append((s*u,y+.048*(u/.219)**2,.25+(z-.25)*scale))
            rows.append(row)
        materials=['Gilt']
        for c in ('Gilt','Gilt','Edge','Burnish','Joint','Joint'):materials.extend([c]*8)
        b.loft(rows,materials+['Joint'])
        b.tube([(s*.017,-.231,.292),(s*.074,-.226,.327),(s*.149,-.185,.361),(s*.19,-.135,.338)],
               [.015,.027,.02,.005],'Edge',7)
        b.tube([(s*.078,-.196,.177),(s*.145,-.169,.174),(s*.213,-.131,.207),(s*.179,-.052,.204)],
               [.016,.032,.029,.013],'Gilt',7)
        with b.part('Eye'+side,(.094*s,-.223,.247)) as eye:
            eye.orb((0,0,0),(.026,.019,.029),'Leaf',9,6)
            eye.orb((-.004*s,-.015,.004),(.014,.008,.016),'GreenText',8,5)
            eye.orb((-.008*s,-.022,.009),.007,'Star',6,4)
        b.cyl((s*.128,-.053,.14),.036,.051,'Burnish',9,.004,Ry(pi/2))
    for i in range(-3,4):
        b.box((i*.031,-.216+.0032*i*i,.128+.002*i*i),(.029,.033,.039),'Gilt',.005,Rz(i*.152),edge='Edge')
    with b.part('Smile',(0,-.056,.144)) as j:
        j.orb((0,-.116,-.117),(.103,.057,.028),'Gilt',10,5,power_z=.68)
        j.orb((0,-.094,-.093),(.111,.07,.032),'Joint',10,5)
        for s in (-1,1):
            j.tube([(s*.141,0,0),(s*.144,-.005,-.054),(s*.117,-.048,-.091),
                (s*.052,-.128,-.123),(0,-.146,-.119)],[.024,.029,.026,.025,.023],'Gilt',7)
        for i in range(-3,4):
            j.box((i*.031,-.158+.0031*i*i,-.058+.002*i*i),(.029,.033,.039),'Gilt',.005,Rz(i*.15),edge='Edge')
    with b.bind((0,.006,.413),Ry(-.279)):
        b.lathe((0,0,0),[(.223,-.057),(.25,-.044),(.264,-.011),(.26,.021),
            (.235,.036),(.202,.027),(.195,-.031)],'Gilt',14,loop=True)
        b.cyl((0,0,-.013),.267,.034,'Gilt',14,.006,edge='Edge')
        b.cyl((0,0,.027),.245,.019,'Burnish',14,.004)
        b.orb((0,0,.078),(.207,.207,.087),'VelvetD',12,6)
        for i,q in enumerate(circle(6)):
            with b.bind(rot=Rz(q)):
                h=.233 if i==0 else .19
                r=.063 if i==0 else .044
                z=h*.47
                b.profile([(-.077,.009),(-.115,h*.53),(-.087,h*.57),(-.088,h*.704),(0,h),
                     (.088,h*.704),(.087,h*.57),(.115,h*.53),(.077,.009)],(0,-.22,.0),.053,'Gilt')
                b.tube([(-.096,-.246,h*.63),(0,-.247,h),(.096,-.246,h*.63)],.01,'Edge',6)
                b.hoop((0,-.247,z),r*.946,.009,'Burnish',8,5,ratio=1.094)
                b.hoop((0,-.255,z),r*.889,.006,'Edge',8,5,ratio=1.104)
                rings=[[(f*r*.9*cos(t),-depth-.247,z+f*r*1.024*sin(t)) for t in circle(8)] for f,depth in
                       ((.85,-.011),(.893,.009),(.582,fit['crownInset_m']))]
                b.loft(rings,['Jade']+['Teal']*8+['Leaf' if j in (1,2,7) else 'Jade' for j in range(8)]+['GreenText'])
                b.orb((.116,-.191,.062),.025,'Gilt',8,5)
                b.orb((.115,-.207,.065),.018,'Leaf',7,5)


def king_arm(root,s,side,hand,fit):
    with root.part('Arm'+side,(s*.164,-.009,1.214)) as b:
        b.orb((0,0,0),.068,'Burnish',9,5)
        b.tube([(0,0,0),(.05*s,0,0),(.121*s,-.005,-.003),(.19*s,0,0)],[.041,.039,.025,.038],'Gilt',8)
        b.orb((s*.055,.022,.021),(.113,.149,.092),'Velvet',11,6)
        b.lathe((s*.116,0,0),[(.083,-.044,.125),(.097,.0,.149),(.104,.025,.15),(.079,.029,.127)],
                'Velvet',11,Ry(s*pi/2))
        b.hoop((s*.14,.0,.0),.097,.024,'Ivory',12,7,Ry(pi/2),1.48)
        for t in circle(8):
            b.orb((s*.16,.144*sin(t),-.097*cos(t)),(.007,.012,.009),'Joint',7,4)
        b.cyl((s*.169,0,0),.045,.02,'Pine',9,.004,Ry(pi/2))
        b.orb((s*.19,0,0),.04,'Burnish',9,5)
    with root.part('Sleeve'+side,(s*.355,-.009,1.214)) as b:
        for i in (-1,1):
            b.orb((0,0,.021*i),(.037,.031,.023),'Gilt',9,5)
            b.tube([(0,0,.021*i),(s*.087,-.006*i,.019*i),(s*.18,.002*i,.014*i)],
                    [.02,.012,.024],'Gilt',7)
        b.cyl((s*.178,0,0),.044,.028,'Burnish',9,.004,Ry(pi/2))
    with root.part('Hand'+side,(s*.537,-.009,1.214)) as b:
        hand(b,4,s,fit['fingers_m'])


def king_costume(lookup):
    chest=Cut('Golden spine and collar')
    for j in range(4):
        chest.cyl((0,-.018,.341+j*.026),.071-j*.004,.032,'Gilt',9,.005,edge='Burnish')
        chest.orb((0,-.093,.055+j*.057),(.025,.013,.031),'Gilt',7,5)
    chest.tube([(.144,-.12,.301),(.059,-.151,.229),(-.129,-.165,.035),(-.154,-.148,-.016)],
               [.027,.028,.023,.021],'Hide',6)
    for i in range(6):
        chest.box((.055-.035*i,-.182,.215-.035*i),(.007,.012,.013),'Bronze',.001,Ry(.72))
    chest.lathe((0,.0,.35),[(.179,-.034,.166),(.199,-.011,.168),(.184,.022,.15),(.137,.024,.094)],
                'Ivory',12)
    for q in circle(12):
        chest.orb((.185*cos(q),.155*sin(q),.361),(.013,.012,.012),'Belt',6,4)
    chest.join(lookup('Chest'))
    ermine=Cut('Ermine')
    ermine.tube([(-.193,.012,.01),(-.124,.077,-.089),(.002,.088,-.109),(.118,.074,-.095),
                (.194,.015,-.03)],[.018,.032,.033,.029,.012],'VelvetD',7)
    for s in (-1,1):
        ermine.tube([(.229*s,.01,-.05),(.236*s,.054,-.138),(.193*s,.047,-.222),
                (.109*s,.061,-.21),(.015*s,.071,-.178)],[.018,.023,.028,.032,.022],'Ivory',8)
        for j in range(3):ermine.orb((s*(.035+.067*j),.085,-.184-.02*j),.012,'Joint',7,4)
    ermine.join(lookup('Chest.Cape'))
    money=Cut('Gathered purse')
    for q in circle(9):
        with money.bind(rot=Rz(q)):
            money.tube([(0,-.068,.011),(.006,-.077,-.014),(0,-.078,-.075),(0,-.037,-.131)],
                       [.009,.014,.013,.006],'Hide',6)
    money.tube([(-.021,-.077,.023),(-.048,-.084,.018),(-.054,-.082,.041),(-.015,-.078,.027),
        (.021,-.08,.044),(.025,-.091,.028),(.014,-.094,-.017)],.006,'Gilt',6)
    money.profile([(-.038,0),(-.05,.043),(-.021,.025),(0,.06),(.021,.025),(.05,.043),(.038,0)],
                 (0,-.111,-.093),.011,'Gilt')
    money.join(lookup('Hip.Pouch'))
    for s,side in ((1,'L'),(-1,'R')):
        k=Cut('Royal knee')
        k.orb((0,.0,-.051),(.078,.08,.113),'VelvetD',10,6)
        k.cyl((0,0,-.102),.074,.042,'Velvet',10,.005)
        k.orb((0,-.069,-.116),(.036,.019,.034),'Gilt',9,6)
        k.join(lookup('Shin'+side))
        shoe=Cut('Leather buckle')
        shoe.tube([(-.089,-.082,.035),(-.048,-.097,.065),(0,-.11,.079),
                  (.068,-.102,.064),(.092,-.088,.017)],.018,'Hide',6)
        shoe.box((0,-.113,.088),(.047,.031,.014),'Gilt',.004,Rx(.43))
        shoe.join(lookup('Boot'+side))


def wizard_costume(lookup):
    chest=Cut('Folds and stitched shoulder sling')
    chest.cyl((0,0,.341),.18,.025,'Gilt',12,.005)
    for s in (-1,1):
        chest.tube([(.162*s,-.061,.259),(.135*s,-.101,.19),(.114*s,-.099,.088),(.14*s,-.09,.033)],
                   [.005,.014,.009,.002],'Purple',6)
        for j in range(5):
            chest.box((s*.024+j*.027-.051,-.144,.069+.037*j),(.008,.009,.012),'Bronze',.001,Ry(.55))
    chest.join(lookup('Chest'))
    for s,side in ((1,'L'),(-1,'R')):
        bell=Cut('Sleeve facing')
        with bell.bind(rot=Ry(s*pi/2)):
            bell.lathe((0,0,0),[(.065,.024),(.076,.109),(.104,.163),(.108,.182),
                (.094,.191),(.087,.176),(.072,.129),(.052,.073)],'VioletWood',12,loop=True)
            bell.lathe((0,0,0),[(.094,.147),(.109,.169),(.112,.19),(.094,.193),
                (.089,.187),(.093,.17)],'Gilt',12,loop=True)
            bell.lathe((0,0,0),[(.067,.18),(.099,.191),(.092,.195),(.067,.197),(.042,.18)],'Teal',12,loop=True)
            for q in circle(6):
                with bell.bind(rot=Rz(q)):
                    glint(bell,(0,-.082,.118),.019,'Gilt')
        bell.join(lookup('Sleeve'+side))
        boots=Cut('Boot strap')
        boots.cyl((0,0,-.179),.115,.037,'Gilt',10,.005)
        boots.cyl((0,0,-.209),.107,.023,'VioletWood',10,.004)
        boots.bolt((.0,-.129,-.196),.012,'Gilt')
        boots.join(lookup('Shin'+side))
