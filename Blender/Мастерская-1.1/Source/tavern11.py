"""Metrical corrections and secondary pivots on the original articulated furniture."""
import bpy
from math import sin,cos,pi
from cut import Cut
from models.form import node,I,Rx,Ry,Rz,circle


def pivot(parent,name,p):
    return node(parent.name+'.'+name,None,parent.users_collection[0],parent,at=p)


def kettle(root,fit):
    ladle=bpy.data.objects['Pot.Ladle']
    a=Cut('Scoop')
    for z in (.074,.091,.365,.54,.56):
        a.cyl((.081,0,z),.033,.015,'Burnish' if z in (.091,.54) else 'Gilt',9,.002)
    for n in range(6):
        a.cyl((.081,0,.388+.024*n),.031,.026,'Hide' if n%2 else 'Belt',8,.004,Ry(.061))
    a.hoop((0,0,.024),.101,.008,'Gilt',13,5,I)
    a.profile([(-.112,.018),(-.088,-.007),(-.084,.018),(-.115,.027)],(0,0,0),.046,'Burnish')
    a.join(bpy.data.objects['Pot.Ladle.Geo'])
    pivot(ladle,'Grip',fit['grip_m'])
    pivot(ladle,'Lip',fit['spout_m'])
    pivot(ladle,'End',(.081,0,.607))
    base=pivot(ladle,'Broth',(0,0,.011))
    soup=Cut('Pot.Ladle.Broth.Geo')
    soup.lathe((0,0,0),[(.039,-.042),(.077,-.019),(.089,.001),(.081,.005)],'Brew',12)
    soup.orb((-.026,.019,.005),(.023,.026,.014),'Wax',7,5)
    soup.box((.013,-.024,.007),(.034,.031,.023),'Squash',.005,Rz(.33))
    soup.orb((.018,.027,.009),(.01,.017,.007),'Pea',7,4)
    soup.attach(base)
    a=Cut('Pot')
    a.hoop((0,0,1.093),.468,.012,'Bronze',18,6,I)
    a.hoop((0,0,.999),.456,.009,'Brassy',18,6,I)
    for q in circle(12):
        with a.bind(rot=Rz(q)):
            a.orb((0,-.478,1.088),.014,'Gilt',7,4)
            a.tube([(.0,-.332,.583),(.0,-.416,.677),(.0,-.464,.758)],[.031,.017,.007],'Chain',6)
            a.orb((.0,-.394,.699),(.028,.014,.026),'Bronze',7,4,Rx(.687))
    for j in range(2):
        x=-.40+.071*j
        a.tube([(x,-.224,.33),(x,-.245,.343),(x,-.241,.396),(x,-.203,.401)],
               [.014,.013,.012,.008],'Bronze',6)
    for j in range(3):
        q=2*pi*j/3+.23
        with a.bind((.223*cos(q),.233*sin(q),1.073),Rz(q)):
            a.orb((0,0,.023),(.061,.039,.037),'Honey',9,5,Rx(.34))
            a.orb((0,-.023,.022),(.056,.026,.021),'Ivory',9,4,Rx(.34))
            a.orb((0,-.039,.02),(.043,.021,.015),'Bark',8,5,Rx(.34))
            a.cyl((0,-.045,.014),.018,.046,'Wax',8,.005,Rx(.94))
    a.join(bpy.data.objects['Pot.Geo'])


def refit(root,config):
    {'Pot':kettle,'Closet':closet,'Arcade':arcade,'soul0':soul}[root.name](root,config)


def closet(root,fit):
    body=bpy.data.objects['Closet.Carcass']
    a=Cut('Closet')
    for j in range(10):
        x=(j-4.5)*.167
        a.box((x,.543,1.332),(.161,.04,2.104),'VioletWood' if j%3 else 'Purple',.009)
    for z in (.432,1.354,2.242):
        a.box((0,.565,z),(1.72,.094,.112),'Purple',.016,edge='Burnish')
        for s in (-1,1):
            for x in (.184,.721):
                a.disc((s*x,.613,z),.029,.026,'Gilt',8,.004)
    for s,k in ((-1,'L'),(1,'R')):
        for j in range(3):
            x=s*(.129+j*.244)
            for z in (.377,2.211):
                a.orb((x,-.313,z),(.14,.143,.09),'Gums',9,6)
                a.orb((x,-.313,z),(.122,.118,.104),'TonguePink',9,6)
        for z in (.244,2.327):
            for j in range(5):
                x=s*(.104+.187*j)
                a.bolt((x,-.584 if z<1 else -.614,z+.071*(x**2)),.019,'Burnish')
        # Flush back plates and casings on both sides of the pins.
        d=Cut('Door')
        for z in fit['hingeHeight_m']:
            a.box((s*.833,-.609,z+.346),(.124,.077,.155),'Burnish',.016,edge='Edge')
            for j in (-1,1):
                a.bolt((s*.839,-.648,z+.346+j*.045),.016,'Gilt')
                d.cyl((-.004*s,-.141,z+j*.083),.048,.043,'Gilt',9,.006,edge='Brassy')
                d.cyl((-.004*s,-.141,z+j*.107),.018,.034,'Edge',8,.004)
            d.cyl((-.004*s,-.141,z),.044,.074,'Burnish',9,.003)
            d.box((-.06*s,.059,z),(.105,.026,.173),'Bronze',.009)
            for j in (-1,1):d.disc((-.058*s,.075,z+j*.04),.014,.016,'Gilt',8)
        d.box((-.378*s,.072,.089),(.632,.042,.063),'Burnish',.012)
        d.box((-.378*s,.072,1.774),(.632,.042,.063),'Burnish',.012)
        for x in (.097,.661):
            d.box((-x*s,.078,.933),(.064,.046,1.697),'Purple',.012,edge='Brassy')
        d.box((-.565*s,-.186,.749),(.069,.096,.107),'Gilt',.012,edge='Edge')
        d.cyl((-.565*s,-.194,.744),.036,.138,'Burnish',9,.004,Ry(pi/2))
        d.join(bpy.data.objects[body.name+'.Door'+k+'.Geo'])
        grip=Cut('Ring')
        for r in (.092,pi-.092):
            grip.orb((.125*cos(r),0,-.117+.125*sin(r)),(.032,.032,.039),'Burnish',8,6)
        grip.join(bpy.data.objects[body.name+'.Door'+k+'.Ring.Geo'])
        b=pivot(body,'Brow'+k,(s*fit['eyeX_m'],-.736,fit['eyeZ_m']+.062))
        brow=Cut(b.name+'.Geo')
        points=[(-.292,-.061),(-.224,-.064),(-.084,.034),(.086,.126),(.193,.143),
                (.277,.101),(.303,.039)]
        line=[(s*x,-.041,z) for x,z in points]
        brow.tube(line,[.016,.031,.042,.052,.044,.035,.01],'Purple',8)
        brow.tube([(x,y-.032,z) for x,y,z in line],[.013,.028,.032,.038,.033,.026,.008],'Gilt',8)
        brow.attach(b)
        pupil=Cut('Iris')
        pupil.orb((.01,-.035,-.028),(.009,.006,.012),'Star',6,4)
        pupil.join(bpy.data.objects[body.name+'.Eye'+k+'.Iris.Geo'])
    a.join(bpy.data.objects[body.name+'.Geo'])
    obj=bpy.data.objects[body.name+'.Tongue.Geo']
    # Preserve the stripe, add the fold between the two lobes and edge highlights.
    a=Cut('Tongue')
    for s in (-1,1):
        a.tube([(s*.059,-.425,.219),(s*.076,-.716,.276),(s*.097,-.932,.154),
            (s*.04,-1.15,-.013),(s*.028,-1.45,-.006),(s*.093,-1.605,.081),
            (s*.113,-1.694,.162)],[.016,.027,.019,.016,.026,.028,.017],'TonguePink',8)
    a.join(obj)
    obj.shape_key_add(name='Basis')
    for name in ('Roll','Flex','Curl'):
        key=obj.shape_key_add(name=name)
        for p in key.data:
            x,y,z=p.co
            u=min(1.,max(0.,-y/fit['tongue_m']))
            if name=='Roll':
                p.co.z+=.193*sin(pi*u)**2
                p.co.x-=.056*sin(2*pi*u)*u
            elif name=='Flex':
                p.co.z-=.128*sin(pi*u)
                p.co.x+=.057*sin(2*pi*u)*u
            else:
                p.co.z+=.242*u**4
                p.co.y+=.085*u**5


def arcade(root,fit):
    old=bpy.data.objects['Arcade.Geo']
    # Stop the luminous piping on the bottom edge at the floor plane.
    for v in old.data.vertices:
        if v.co.z<0:v.co.z=0.001
    a=Cut('Arcade')
    a.box((0,.501,1.127),(.801,.041,1.047),'Purple',.021,edge='Bronze')
    a.box((0,.525,1.127),(.741,.031,.992),'VioletWood',.013,edge='Brassy')
    for s in (-1,1):
        for z in (.699,1.126,1.555):
            a.disc((s*.322,.541,z),.023,.014,'Burnish',8,.004)
            a.box((s*.322,.549,z),(.031,.003,.006),'Void',0,Ry(.54))
        for x in (.064,.19,.316):
            a.box((x*s,.504,.426),(.058,.021,.235),'Chain',.009,edge='Iron')
            a.box((x*s,.515,.426),(.028,.011,.201),'Void',.004)
        for z in (.057,.235):
            a.disc((s*.518,.523,z),.025,.025,'Brassy',8,.003)
        for z in (.378,.718):
            a.bolt((s*.216,-.488,z),.016,'Burnish')
        a.box((.116+s*.039,-.503,.6),(.021,.027,.194),'Burnish',.005)
        a.box((.116,-.502,.6+s*.093),(.089,.021,.016),'Brassy',.003)
        a.tube([(s*.564,-.589,.891),(s*.514,-.593,.871),(s*.477,-.593,.835)],.011,'Gilt',7)
        for z in (.842,1.998):
            a.bolt((s*.502,-.554 if z<1 else -.395,z),.019,'Gilt')
        a.box((s*.435,-.211,2.095),(.064,.434,.049),'Burnish',.011)
    for j in range(3):
        a.box((0,.505,1.811+j*.078),(.667,.021,.05),'Iron',.009)
        a.box((0,.516,1.811+j*.078),(.618,.008,.027),'Void',.003)
    a.box((0,-.262,2.297),(1.115,.581,.146),'Purple',.039,edge='Brassy')
    a.hoop((-.135,-.507,.602),.057,.011,'Burnish',12,6)
    a.disc((-.135,-.502,.46),.026,.018,'Iron',10,.003)
    a.box((-.135,-.514,.46),(.008,.003,.031),'Void')
    a.box((-.25,-.467,1.096),(.257,.248,.055),'RedD',.021,edge='Gilt')
    a.cyl((-.25,-.467,1.133),.063,.017,'Burnish',12,.003)
    a.box((0,-.375,1.101),(.039,.44,.103),'Brassy',.016)
    a.join(old)
    needle=bpy.data.objects['Arcade.Needle']
    pivot(needle,'Contact',fit['needle_m'])
    a=Cut('Needle')
    a.lathe((0,0,.051),[(.023,.013),(.033,.021),(.031,.032),(.012,.115)],'Silver',9)
    a.cyl((0,0,.057),.027,.017,'Gilt',9,.003)
    a.join(bpy.data.objects[needle.name+'.Geo'])
    tray=bpy.data.objects['Arcade.Drawer']
    pivot(tray,'Seat',fit['socket_m'])
    a=Cut('Drawer')
    for s in (-1,1):
        a.box((s*.213,-.021,.001),(.028,.313,.068),'Brassy',.008,edge='Edge')
        for q in (-.127,.086):
            a.cyl((s*.224,q,.001),.016,.016,'Bronze',8,.003,Ry(pi/2))
        a.bolt((s*.177,-.234,.034),.014,'Gilt')
    a.hoop((0,0,.052),.09,.009,'Brassy',14,6,I)
    for q in circle(8):
        with a.bind(rot=Rz(q)):
            a.box((0,-.112,.047),(.017,.014,.006),'Star',.001)
    a.join(bpy.data.objects[tray.name+'.Geo'])
    for j,p in enumerate([(-.231,-.366,1.734),(.231,-.366,1.734),(0,-.39,1.496)]):
        node=pivot(root,'Pixel'+str(j),p)
        a=Cut(node.name+'.Geo')
        a.box((0,0,0),(.026,.019,.026),['LED','Sky','Glow'][j],.004)
        a.attach(node)


def soul(root,fit):
    # The twin curls are swept in depth, including the glints, to read at grazing angles.
    outer=Cut('Crystal')
    r=fit['radius_m']
    outer.orb((0,0,0),r,'SoulGlass',20,13)
    for s in (-1,1):
        for j in range(3):
            x=s*(.049+.017*j);z=s*(.092-.004*j)
            y=-(r*r-z*z-x*x)**.5
            w=(.012,.02,.008)[j]
            outer.box((x,y,z),(w,.004,w*.9),'Frost',.001,Rz(s*.486)@Rx(-s*.718))
    obj=bpy.data.objects['soul0.Geo']
    obj.data=outer.mesh_data()
    node=pivot(root,'Heart',(0,0,0))
    a=Cut(node.name+'.Geo')
    for s in (-1,1):
        knots=[];width=[]
        for j in range(fit['loops']+1):
            t=j/fit['loops']
            q=-pi/2+2.286*pi*t
            radius=.063*(1-.83*t)
            knots.append((s*.078*cos(q)*(1-.83*t),s*.041*sin(q*1.22+.34)*t,s*(.063+radius*sin(q))))
            width.append(.023*(1-t)**.81+.002)
        a.tube(knots,width,'Sky',9)
        a.tube([(x,y-w*.78,z) for (x,y,z),w in zip(knots,width)],[w*.355 for w in width],'Star',7)
        a.tube([(x,y+w*.574,z) for (x,y,z),w in zip(knots,width)],[w*.714 for w in width],'Cobalt',8)
        a.orb(knots[-1],.004,'Star',6,4)
        for j in range(3):
            t=.23+j*.458
            a.orb((s*.079*cos(t),-.081,s*.068*sin(t)),.009-j*.002,'Cobalt',7,4)
    a.attach(node)
