"""Wardrobe variants on the original contact pivots. Dimensions in metres, Blender Z up."""
import bpy
from math import cos,sin,pi
from models.form import collection, Part, Rx,Ry,Rz,circle
from models.ornament import glint
import skins
import vestments
from cut import Cut


def hand(a,k,sign,lengths):
    flesh=['','Jade','Iron','Sky','Gilt'][k]
    cover=['','Belt','Brew','VioletWood','Burnish'][k]
    joint=['','Teal','Chain','Magic','Burnish'][k]
    metal=k==2
    if k==4:
        # A palm with individual metacarpals and visible openings between them.
        a.orb((sign*.021,0,0),(.04,.04,.031),'Burnish',9,5)
        for i in range(4):
            y=(i-1.5)*.032
            a.tube([(sign*.012,y*.36,0),(sign*.06,y*.84,.007),(sign*.092,y,0)],
                [.013,.009,.014],flesh,7)
        a.cyl((sign*.019,0,0),.049,.023,'Gilt',9,.004,Ry(pi/2),edge='Edge')
    else:
        a.orb((sign*.046,0,0),(.063,.063,.035),cover if k==1 else flesh,10,5,power_z=.68)
        if metal:
            a.box((sign*.053,0,.023),(.078,.106,.039),cover,.009,edge='Bronze')
            a.cyl((sign*.054,0,.041),.026,.007,'Chain',10,.002)
            a.cyl((sign*.054,0,.046),.014,.006,'Pine',8,.001)
            for s in (-1,1):
                a.cyl((sign*.028,s*.038,.042),.006,.005,'Gilt',7)
        elif k==1:
            a.box((sign*.061,0,.029),(.05,.101,.015),'Belt',.006,edge='Hide')
            for j in range(3):
                a.bar((sign*.039,.023*(j-1),.039),(sign*.079,.023*(j-1),.039),.006,.004,'VioletWood')
            a.cyl((sign*.024,0,0),.059,.024,'Hide',10,.003,Ry(pi/2),edge='Belt')
            a.cyl((sign*.023,0,.058),.009,.008,'Gilt',8)
        else:
            a.cyl((sign*.018,0,0),.053,.04,cover,10,.006,Ry(pi/2))
            a.cyl((sign*.037,0,0),.053,.009,'Gilt',10,.002,Ry(pi/2))
            glint(a,(sign*.058,0,.036),.023,'Magic')
    for i,d in enumerate(lengths):
        thumb=i==4
        origin=(sign*.037,-.039,-.007) if thumb else (sign*.09,(i-1.5)*.032,.001-abs(i-1)*.001)
        length=d*.48
        width=.018 if thumb else .0142 if k==4 else .0156
        with a.part('Digit'+str(i),origin) as digit:
            end=(sign*length,-.024 if thumb else 0,-.013 if thumb else -.001)
            if metal:
                digit.cyl((0,0,0),width*1.14,.026,'Iron',8,.002,Rx(pi/2))
                digit.bar((0,0,0),end,.024,.026,'SteelBlue',.004,edge='Gunmetal')
            elif k==4:
                digit.orb((0,0,0),width*1.06,'Edge',7,4)
                digit.tube([(0,0,0),tuple(v*.5 for v in end),end],[width*.77,width*.58,width*.89],flesh,7)
            else:
                digit.orb((0,0,0),width*1.05,cover if k==1 else 'Sky',7,4)
                digit.tube([(0,0,0),end],[width*.99,width*.94],cover if k==1 else flesh,8)
            with digit.part('Fold',end) as tip:
                tip.orb((0,0,0),width*.97,joint if metal else flesh,8,4)
                if metal:
                    tip.box((sign*d*.26,-.003,-.003),(d*.52,.028,.03),'Brew',.006,edge='Burnish')
                    tip.box((sign*d*.34,-.003,-.018),(d*.32,.022,.006),'Chain',.002)
                elif k==4:
                    tip.tube([(0,0,0),(sign*d*.265,0,-.004),(sign*d*.46,0,-.011),(sign*d*.53,0,-.014)],
                             [.012,.009,.011,.006],'Gilt',7)
                else:
                    tip.tube([(0,0,0),(sign*d*.29,0,-.003),(sign*d*.44,0,-.006),(sign*d*.52,0,-.009)],
                             [width*.84,width*.99,width*.85,width*.39],flesh,8)
                    if k==1:
                        tip.box((sign*d*.355,0,.009),(.021,.017,.007),'Jade',.002,Ry(.17*sign))


def imp_ear(ear,sign,depth):
    # Multiple concentric loops form the outer shell and a recessed, angled pinna.
    border=[(-.053,.036),(.031,.133),(.146,.196),(.243,.199),(.354,.133),
            (.301,.066),(.255,-.071),(.141,-.121),(.038,-.102),(-.052,-.057)]
    if sign>0:border=border[::-1]
    loops=[]
    for scale,y in ((.22,.11),(.72,.087),(1,.015),(.96,-.052),(.81,-.079),(.72,-.057),(.51,-.079+.71*depth),(.16,-.079+depth)):
        row=[]
        for x,z in border:
            u=.123+(x-.123)*scale
            h=.036+(z-.036)*scale
            row.append((u*sign,y+.127*u-.18*h,h))
        loops.append(row)
    mats=['Teal']
    for m in ['Teal','Jade','Teal','Jade','Lilac','Gums','Purple']:mats.extend([m]*len(border))
    ear.loft(loops,mats+['Night'])
    ear.tube([(-.014*sign,-.04,-.064),(.049*sign,-.069,-.051),(.076*sign,-.062,-.023),(.048*sign,-.052,-.007)],
             [.029,.026,.019,.01],'Lilac',7)
    ear.orb((.023*sign,-.062,-.052),(.024,.024,.025),'Teal',8,5)


def imp_head(head,fit):
    head.lathe((0,0,0),[(.078,.005,.089),(.179,.046,.184),(.261,.116,.213),
        (.288,.204,.234),(.277,.313,.232),(.244,.408,.205),(.177,.476,.164),(.079,.509,.105)],'Jade',16,phase=.19635)
    d=fit['muzzle_m']
    head.orb((0,-.123,.162),(.239,d-.122,.138),'Jade',14,8,power_z=.76,power_x=.78)
    for s,side in ((1,'L'),(-1,'R')):
        with head.part('Ear'+side,(.231*s,.005,.298)) as ear:
            imp_ear(ear,s,fit['earCup_m'])
        horn=fit['hornHeight_m']
        base=(.128*s,.003,.452)
        with head.bind(base):
            head.orb((0,0,0),(.074,.067,.039),'Teal',10,5,Ry(.33*s))
            pieces=[(0,0,0),(.021,-.006,.2),(.074,-.005,.415),(.079,.009,.61),(.019,.013,.78),(-.006,.021,1)]
            path=[(s*x,y,horn*z) for x,y,z in pieces]
            head.tube(path,[.063,.055,.049,.043,.023,.002],'Gilt',7)
            for j in (1,2):
                head.cyl(path[j],.061-j*.004,.009,'Burnish',7,.001,Ry(.58*s))
            head.tube([(s*.05,-.049,horn*.41),(s*.058,-.031,horn*.605),(s*.008,-.012,horn*.8)],
                     [.008,.006,.001],'Edge',5)
        for j in range(3):
            start=.203-j*.035
            head.tube([(s*.211,-.113,start+.06),(s*.263,-.095,start+.01),(s*(.312-j*.009),-.084,start-.03)],
                       [.043,.034,.002],'Teal' if j==1 else 'Jade',6)
        head.orb((s*.123,-.193,.302),(.104,.068,.096),'Night',12,7,Ry(-s*.34),.78)
        head.tube([(s*.046,-.258,.357),(s*.114,-.244,.406),(s*.175,-.213,.429),(s*.208,-.174,.401)],
                 [.014,.026,.022,.001],'Night',7)
        for x,y,z,w in ((.209,-.203,.206,.014),(.181,-.224,.216,.009),(.211,-.192,.234,.008)):
            head.orb((s*x,y,z),(w,.009,w*.84),'Lilac',7,4)
        with head.part('Eye'+side,(s*.123,-.254,.302)) as eye:
            eye.orb((0,0,0),(.077,.024,.074),'Glow',11,7,Ry(s*.3),.82)
            eye.orb((-.014*s,-.022,0),(.013,.009,.047),'Night',8,5)
            eye.orb((-.005*s,-.029,.025),.009,'Star',6,4)
    for s,h in ((-1,.081),(0,.105),(1,.06)):
        head.tube([(.047*s,-.111,.427),(.065*s,-.126,.493),(.079*s-.032,-.089,.475+h)],
                 [.061,.046,.001],'Teal' if s else 'Jade',7)
    head.tube([(0,-.139,.488),(.025,-.191,.481),(.016,-.218,.428)],[.046,.044,.002],'Teal',7)
    head.orb((0,-d,.248),(.039,.024,.025),'Lilac',8,5,power_z=.67)
    for s in (-1,1):head.orb((s*.016,-d-.018,.24),(.011,.005,.008),'Night',7,4)
    # Mouth corners wrap around the muzzle instead of projecting as a flat card.
    outline=[(-.178,.188),(-.128,.175),(-.016,.181),(.111,.198),(.173,.218),(.16,.166),
             (.115,.112),(.061,.087),(-.026,.078),(-.107,.11),(-.151,.15)]
    def front(x,z):
        return -d-.006+.86*x*x+.79*(z-.165)**2
    rings=[]
    for f,offset in ((.94,.024),(1,-.002),(.58,-.012),(.13,-.014)):
        row=[]
        for x,z in reversed(outline):
            x*=f;z=.153+(z-.153)*f
            row.append((x,front(x,z)+offset,z))
        rings.append(row)
    head.loft(rings,'Night')
    for s in (-1,1):
        x=.093*s;z=.181+.011*s
        head.tube([(x,front(x,z)-.003,z),(x*.95,-d-.009,z-.025),(x*.91,-d-.008,z-.046)],
                  [.019,.013,.002],'Tooth',7)
    with head.part('Smile',(0,-d+.044,.087)) as jaw:
        jaw.orb((0,.026,-.019),(.127,.064,.043),'Jade',11,6,power_z=.8)
        jaw.orb((0,-.015,.022),(.117,.052,.044),'Night',11,6,power_z=.75)
        jaw.orb((0,-.026,-.013),(.108,.029,.022),'Teal',11,5)
        jaw.orb((-.009,-.047,.015),(.067,.017,.028),'Gums',11,5)
        jaw.orb((-.02,-.058,.014),(.048,.011,.019),'TonguePink',9,5)


def imp_suit(lookup,fit):
    bib=Cut('Folded scarf')
    for j in range(2):
        bib.tube([(-.162,-.082,.357+j*.039),(-.118,-.145,.331+j*.042),
                  (.013,-.179,.289+j*.057),(.135,-.143,.321+j*.049),(.177,-.078,.382+j*.017)],
                 [.017,.024,.027,.02,.012],'Brew' if not j else 'Squash',7)
    bib.box((.0,-.142,.092),(.187,.035,.126),'VioletWood',.016,edge='Belt')
    bib.box((.0,-.165,.142),(.181,.014,.026),'Belt',.004)
    for s in (-1,1):
        bib.bolt((.073*s,-.177,.142),.008,'Gilt')
        for j in range(4):
            bib.box((.079*s,-.159,.053+.019*j),(.006,.006,.011),'Bronze')
    bib.join(lookup('Chest'))
    scarf=Cut('Scarf • frayed edge')
    for s in (-1,1):
        z=fit['scarfDrop_m']
        scarf.tube([(.029*s,.034,-.025),(.023*s,.052,-.103),(.021*s,.061,-z*.72),(.025*s,.057,-z*(1.09 if s<0 else .92))],
                   [.021,.018,.014,.005],'Brew',6)
    scarf.join(lookup('Chest.Tie'))
    for side in ('L','R'):
        shin=Cut('Kneecap')
        shin.orb((0,-.057,-.027),(.046,.025,.048),'Jade',9,5,power_z=.8)
        shin.join(lookup('Shin'+side))
        shorts=Cut('Cuff')
        shorts.cyl((0,0,-.154),.125,.023,'Belt',12,.003)
        for j in range(4):
            shorts.box((-.039+j*.019,-.123,-.156),(.014,.007,.012),'Bronze',.001)
        shorts.join(lookup('Thigh'+side))


def tube_face(head):
    # Convex CRT. Mapping uses the full extent of the glass, including the chamfer.
    loops=[]
    for f,y in ((.9,-.226),(1,-.249),(.974,-.255),(.81,-.266),(.56,-.276),(.27,-.281),(.08,-.282)):
        ring=[]
        for t in circle(24):
            def arc(v):return (1 if v>=0 else -1)*abs(v)**.58
            ring.append((.19*f*arc(cos(t)),y,.244+.146*f*arc(sin(t))))
        loops.append(ring)
    with head.part('Panel') as panel:
        panel.loft(loops,'Void')
    screen=bpy.data.objects[panel.name+'.Geo'].data
    for i,loop in enumerate(screen.loops):
        x,y,z=screen.vertices[loop.vertex_index].co
        screen.uv_layers.active.uv[i].vector=(.5+x/.38,.5+(z-.244)/.292)
    # Raised glass glyphs serve as an editable preview, also a fallback on older builds.
    for s,side in ((1,'L'),(-1,'R')):
        with head.part('Eye'+side,(.071*s,-.279,.257)) as eye:
            eye.orb((0,0,0),(.031,.01,.036),'Sky',10,6,power_z=.68)
            eye.orb((-.005*s,-.008,.003),(.019,.007,.024),'Void',9,5)
            eye.orb((-.011,-.014,.016),.007,'Star',6,4)
            eye.tube([(-s*.041,-.001,.041),(-s*.019,.0,.046),(s*.02,.004,.067),(s*.04,.009,.057)],
                     [.006,.009,.008,.003],'Sky',6)
            for x,z,w,h in [(.063,-.052,.007,.042),(.063,-.052,.032,.006)]:
                eye.box((x*s,.011,z),(w,.009,h),'Sky')
    with head.part('Smile',(0,-.28,.181)) as jaw:
        jaw.profile([(-.066,.007),(-.046,-.024),(-.013,-.039),(.027,-.035),(.064,.006),(.05,-.001),(-.044,-.002)],
                  (0,0,0),.012,'Sky')
        jaw.tube([(-.077,.002,.017),(-.063,.0,.007),(.066,0,.007),(.076,.002,.021)],.006,'Sky',6)


def automaton(head):
    head.cyl((0,.036,.041),.108,.058,'Iron',12,.007,edge='Chain')
    head.orb((0,.036,-.006),.073,'Gunmetal',10,6)
    head.box((0,-.004,.243),(.469,.409,.4),'Brew',.075,edge='Burnish')
    head.box((0,-.158,.242),(.485,.157,.385),'Brew',.052,edge='Squash')
    head.box((0,-.212,.242),(.42,.067,.331),'Iron',.029,edge='Gunmetal')
    head.box((0,.193,.239),(.329,.059,.257),'Gunmetal',.02,edge='Iron')
    for j in range(4):
        head.box((0,.229,.204+j*.035),(.252,.021,.022),'Joint',.004)
        head.box((0,.241,.218+j*.035),(.242,.009,.01),'SteelBlue',.002,Rx(-.32))
    head.box((0,.221,.133),(.17,.032,.062),'Chain',.007,edge='Burnish')
    for i in range(-1,2):head.box((i*.036,.238,.134),(.021,.012,.029),'Pink',.003)
    for s in (-1,1):
        for z in (.094,.386):
            head.disc((s*.193,-.22,z),.018,.036,'Bronze',8,.002)
            head.bolt((s*.193,-.238,z),.012,'Edge')
            head.bolt((s*.137,.225,.238+(z-.24)*.73),.009,'Gilt')
        head.cyl((.237*s,0,.212),.101,.102,'Gunmetal',11,.018,Ry(pi/2),edge='Iron')
        head.cyl((.284*s,0,.212),.084,.061,'Brew',11,.014,Ry(pi/2),edge='Squash')
        head.cyl((.315*s,0,.212),.046,.021,'Iron',11,.009,Ry(pi/2))
        head.cyl((.327*s,0,.212),.023,.011,'Pine',10,.003,Ry(pi/2))
        for q in circle(6):
            head.cyl((s*.312,.062*sin(q),.212+.062*cos(q)),.006,.009,'Chain',6,rot=Ry(pi/2))
        for x,z,w in ((.139,.058,.031),(.021,.43,.021),(.165,.405,.019),(.148,.415,.012),(.109,.062,.007)):
            head.box((s*x,-.203,z), (w,.041,.006),'Bronze' if x>.145 else 'Gunmetal')
    head.cyl((.079,0,.442),.048,.025,'Iron',9,.003)
    with head.part('Whip',(.079,0,.442)) as w:
        w.cyl((0,0,.018),.036,.045,'Slate',9,.005)
        w.tube([(0,0,.028),(.027,.006,.116),(.052,0,.17)],[.021,.014,.01],'Gunmetal',8)
        for i in range(2):
            w.cyl((.007+i*.022,.002,.05+i*.064),.021-i*.004,.015,'Burnish',8,.002,Ry(.31))
        w.orb((.056,0,.174),.031,'Pink',9,6)
        w.orb((.064,-.022,.185),.014,'Star',7,4)
    tube_face(head)


def robot_suit(lookup,fit):
    chest=Cut('Gaiters and buckles')
    chest.cyl((0,0,.357),.078,.132,'Chain',12)
    chest.cyl((0,0,.008),.114,.092,'Gunmetal',12,.009)
    chest.hoop((0,-.17,.176),fit['dialRadius_m'],.005,'Bronze',16,5)
    for s in (-1,1):
        for z in (.066,.206):
            chest.box((s*.164,-.176,z),(.068,.022,.063),'Brassy',.006)
            chest.box((s*.164,-.19,z),(.047,.01,.036),'Belt',.003)
            chest.box((s*.164,-.196,z+.005),(.008,.01,.027),'Brassy',.003)
        chest.box((s*.164,-.165,.154),(.049,.032,.299),'Belt',.007,edge='Hide')
        chest.bolt((s*.095,.14,.145),.009,'Gilt')
    chest.join(lookup('Chest'))
    for s,side in ((1,'L'),(-1,'R')):
        elbow=Cut('Wrist')
        elbow.cyl((s*.156,0,0),fit['wristBand_m'],.027,'Brew',11,.005,Ry(pi/2),edge='Burnish')
        elbow.cyl((0,-.071,0),.032,.024,'Iron',8,.005,Rx(pi/2))
        elbow.bolt((0,-.087,0),.013,'Brassy')
        for z in (-.03,.03):elbow.bolt((s*.111,-.085,z),.006,'Gilt')
        for j in range(3):elbow.box((s*(.062+j*.021),0,.072),(.009,.051,.009),'Gunmetal',.002)
        elbow.join(lookup('Sleeve'+side))
        joint=Cut('Knee')
        joint.cyl((0,0,-.007),.061,.158,'Gunmetal',10,.009,Ry(pi/2))
        joint.cyl((s*.081,0,-.007),.043,.018,'Burnish',9,.004,Ry(pi/2))
        joint.cyl((s*.094,0,-.007),.026,.018,'Iron',7,.003,Ry(pi/2))
        joint.box((s*.091,0,-.144),(.035,.107,.099),'Brew',.014,edge='Squash')
        joint.box((0,.091,-.185),(.109,.021,.04),'Burnish',.005)
        for j in (-1,1):joint.bolt((j*.049,-.111,-.136),.009,'Gilt')
        joint.join(lookup('Shin'+side))
        boot=Cut('Heel buckle')
        boot.cyl((s*.096,0,.012),.039,.061,'Brew',9,.006,Ry(pi/2))
        boot.cyl((s*.13,0,.012),.018,.014,'Brassy',7,.002,Ry(pi/2))
        boot.tube([(s*.11,0,0),(s*.099,-.064,.049),(s*.055,-.081,.075),
            (0,-.084,.085),(-s*.073,-.079,.059),(-s*.101,-.067,.006)],.015,'Belt',7)
        boot.orb((0,-.179,.004),(.098,.053,.054),'Bronze',11,5,power_z=.65)
        boot.join(lookup('Boot'+side))


def refit(key,fit):
    k=int(key[-1])
    with Part(key,c=collection(key)) as root:
        skins.body(root,k)
        if k==1:
            with root.part('Head',(0,-.036,1.32)) as head:imp_head(head,fit)
        elif k==2:
            with root.part('Head',(0,-.036,1.32)) as head:automaton(head)
        elif k==3:
            with root.part('Head',(0,-.036,1.32)) as head:vestments.wizard_face(head,fit)
        elif k==4:
            with root.part('Head',(0,-.036,1.32)) as head:vestments.king_head(head,fit)
        else:raise KeyError(key)
        for sign,side in ((1,'L'),(-1,'R')):
            if k==4:vestments.king_arm(root,sign,side,hand,fit)
            else:skins.arms(root,k,sign,side,lambda a,k,s:hand(a,k,s,fit['fingers_m']))
            skins.legs(root,k,sign,side,lambda a,k,s:vestments.robe(a,k,s,fit))
        with root.part('Sole'):pass
    def lookup(name):
        return bpy.data.objects[key+'.'+name+'.Geo']
    if k==1:imp_suit(lookup,fit)
    if k==2:robot_suit(lookup,fit)
    if k==3:vestments.wizard_costume(lookup)
    if k==4:vestments.king_costume(lookup)
    return root.ob
