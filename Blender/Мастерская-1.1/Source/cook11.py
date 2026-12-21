"""The innkeeper keeps Cook's arm spans and paths so existing actions remain editable."""
from math import sin,cos,pi
from mathutils import Vector
from models import chef
from models.form import Part,collection,Rx,Ry,Rz,I,circle
from view.cook import CookPose


def facial_rig(a,r,fit):
    r.joint('Toque',(0,0,1.94),(0,0,1.94+fit['capRise_m']),'Head')
    for s,k in chef.SIDES:
        r.joint('Whisker.'+k,(s*.06,-.232,1.65),(s*.249,-.223,1.627),'Head')
    swatch={v:m for m,face in zip(a.m,a.f) for v in face}
    # Split the upper cap and the curled ends of the moustache off the old head group,
    # leaving a soft join at the central lock and at the hat band.
    indices=r.groups['Head'][1]
    r.groups['Head'][1]=[]
    for i in indices:
        x,y,z=a.v[i]
        t=0
        if z>1.957:
            bone='Toque'
            t=min(1,(z-1.957)/.071)
            a.v[i]=(x-.032*t-.035*t*(z-2.02),y,z+.147*(z-1.957))
        elif swatch[i] in ('Moustache','Hide') and (z<1.666 or abs(x)>.205 and z<1.713 or y<-.232 and z<1.694):
            bone='Whisker.'+('L' if x>0 else 'R')
            t=max(0,min(1,(abs(x)-.046)/.115))
        t=round(t,3)
        if t!=1:r.groups['Head'].setdefault(1-t,[]).append(i)
        if t:r.groups.setdefault(bone,{}).setdefault(t,[]).append(i)
    with r.skin('Toque'):
        for j,q in enumerate(circle(12)):
            x,y=cos(q),sin(q)
            a.tube([(.223*x-.008,.193*y,1.993),(.249*x-.023,.218*y,2.043),
                    (.247*x-.044,.236*y,2.101),(.191*x-.067,.179*y,2.181+.019*y)],
                   [.014,.026,.038,.015],'Linen' if j%2==0 else 'Fabric',7)
        a.orb((-.055,-.121,2.155),(.144,.158,.135),'Linen',10,7,Ry(-.18),.78,.76)
        a.orb((.111,-.141,2.102),(.128,.133,.123),'Fabric',9,6,Ry(-.21),.8,.87)
    with r.skin('Head'):
        for z,radius in ((1.893,.226),(1.942,.238),(1.964,.237)):
            a.hoop((0,0,z),radius,.008,'Velvet' if z<1.95 else 'Fabric',16,5,I,.898)
        a.disc((0,-.224,1.923),.032,.014,'Bronze',10,.003)
        a.bolt((0,-.235,1.923),.019,'Edge')
        for s,k in chef.SIDES:
            # Bevelled ridges join the nasal bridge to deep sockets and cheek bones.
            def side(poly):return [(s*x,y,z) for x,y,z in poly]
            a.tube(side([(.012,-.207,1.746),(.027,-.224,1.8),(.069,-.221,1.838),
               (.127,-.205,1.846),(.169,-.188,1.823),(.196,-.162,1.769)]),
               [.013,.021,.031,.026,.024,.011],'Ivory',8)
            a.tube(side([(.014,-.223,1.733),(.039,-.225,1.693),(.041,-.23,1.661),
               (.015,-.234,1.659),(.0,-.23,1.674)]),[.007,.011,.01,.011,.004],'Skull',7)
            a.tube(side([(.039,-.211,1.717),(.068,-.219,1.691),(.128,-.216,1.688),
                   (.184,-.194,1.71),(.208,-.139,1.757)]),[.011,.023,.027,.022,.011],'Skull',8)
            a.orb((s*.208,-.014,1.712),(.043,.034,.052),'Skull',8,6)
            a.orb((s*.229,-.033,1.714),(.021,.016,.028),'Sand',8,5)
            a.tube(side([(.19,-.009,1.692),(.17,.067,1.684),(.131,.133,1.724)]),
                   [.02,.023,.011],'Ivory',6)
        a.tube([(-.093,-.17,1.843),(-.051,-.197,1.841),(-.036,-.203,1.866),
                (-.012,-.198,1.862),(-.009,-.198,1.894)],[.001,.004,.003,.004,.002],'Sand',5)
        a.box((.076,-.217,1.607),(.033,.035,.039),'Gilt',.006,Rz(.26))
    with r.skin('Jaw'):
        a.lathe((0,-.115,1.514),[(.081,-.062,.081),(.127,-.038,.117),
                 (.129,-.006,.127),(.092,.014,.101)],'Ivory',10,phase=.314)
        for s,k in chef.SIDES:
            a.orb((s*.169,-.076,1.603),(.029,.031,.042),'Skull',8,5)
            a.tube([(s*.025,-.235,1.502),(s*.072,-.217,1.497),(s*.113,-.19,1.51),
                    (s*.153,-.119,1.56)],[.007,.013,.018,.009],'Skull',7)
    for s,k in chef.SIDES:
        with r.skin('Whisker.'+k,'Head',lambda x,y,z:(.161-abs(x))/.114):
            a.tube([(s*x,y,z) for x,y,z in [(.062,-.25,1.662),(.105,-.258,1.65),(.16,-.254,1.624),
                (.208,-.25,1.611),(.258,-.243,1.63),(.272,-.232,1.671),(.25,-.234,1.701)]],
                [.015,.027,.024,.021,.012,.007,.002],'Moustache',7)
            for i in range(2):
                a.tube([(s*x,y,z-.013*i) for x,y,z in [(.08,-.274,1.663),(.136,-.279,1.646),
                        (.181,-.272,1.626),(.211,-.27,1.624),(.253,-.256,1.641)]],
                       [.001,.004,.003,.002,.001],'Hide',5)
        with r.skin('Look.'+k):
            a.hoop((s*.096,-.264,1.766),.03,.004,'Flame',10,5)
            a.orb((s*.085,-.282,1.782),.006,'Star',6,4)
        with r.skin('Brow.'+k):
            a.tube([(s*.036,-.224,1.845),(s*.072,-.229,1.872),
                    (s*.109,-.221,1.88),(s*.147,-.211,1.866)],
                    [.014,.019,.016,.002],'Moustache',7)


def tailoring(a,r,fit):
    r.joint('Bow',(0,.286,.9),(0,.311,.565),'Hip')
    with r.skin('Bow'):
        for s in (-1,1):
            a.orb((s*.083,.289,.89),(.094,.052,.059),'RedD',8,6,Ry(-s*.141),.74)
            a.tube([(s*.02,.334,.892),(s*.093,.346,.913),(s*.148,.308,.927)],
                   [.005,.011,.003],'Crimson',6)
            a.profile([(s*x,z) for x,z in [(0,0),(.04,.023),(.086,-.133),(.14,-.27),(.066,-.245),
                (.041,-.279),(.009,-.15)]],(0,.301,.897),.04,'Crimson')
            a.tube([(s*.026,.324,.873),(s*.05,.324,.753),(s*.092,.324,.654)],
                 [.003,.005,.002],'RedD',5)
        a.orb((0,.324,.891),(.047,.046,.078),'Crimson',8,5,power_z=.69)
    with r.skin('Hip','Chest',lambda x,y,z:(z-.947)/.217):
        for s in (-1,1):
            a.tube([(s*.094,-.311,.895),(s*.193,-.266,.894),(s*.281,-.179,.896),
               (s*.361,-.068,.9)],[.046,.048,.042,.032],'Hide',7)
            a.box((s*.189,-.289,.892),(.033,.044,.127),'Bronze',.005,Rz(.37*s),edge='Gilt')
            a.bolt((s*.137,-.335,.91),.015,'Gilt')
            a.bolt((s*.237,-.266,.907),.015,'Gilt')
            for j in range(4):
                z=1.003+j*.069
                a.box((s*.214,-.262+.007*j,z),(.011,.013,.028),'Burnish',.003,Ry(-s*.05))
            for j in range(5):
                a.box((s*(.026+.03*j),-.267,1.235),(.019,.007,.008),'Wax',.001)
        a.box((0,-.309,.896),(.227,.049,.112),'Belt',.009,edge='Hide')
    with r.skin('Kerchief','Chest',lambda x,y,z:(z-1.29)/.075):
        for s in (-1,1):
            a.profile([(0,.005),(s*.046,.017),(s*.111,-.054),(s*.153,-.163),
                       (s*.057,-.132),(s*.017,-.057)],(0,-.242,1.355),.044,'RedD')
            a.tube([(s*.024,-.259,1.354),(s*.055,-.29,1.292),(s*.092,-.286,1.241),
                  (s*.145,-.257,1.196)],[.008,.016,.009,.001],'Crimson',6)
        a.hoop((0,-.208,1.371),.055,.013,'RedD',11,5,Ry(pi/2))
    with r.skin('Apron','Hip',lambda x,y,z:(z-.737)/.12):
        for s in (-1,1):
            a.tube([(s*x,y,z) for x,y,z in [(.219,-.251,.841),(.287,-.233,.73),
                (.304,-.226,.62),(.309,-.222,.537)]],[.014,.016,.012,.009],'Crimson',7)
            for j in range(8):
                t=j/7.
                a.box((s*(.293-.027*t-.042*t*t),-.245-.015*t,.57+.249*t),
                      (.009,.008,.021),'Wax',0,Ry(-s*(.04+.38*t)))
    # The bottle necks have a transparent backing. A visible collar and strap secure each cork.
    with r.skin('Belt.L'):
        for i in range(2):
            x=.309+i*.109; y=-.219+i*.087
            a.tube([(.301,-.121,.897),(x-.008,-.118,.933),(x+.019*i,y+.006,.914)],
                   [.032,.022,.017],'Hide',7)
            with a.bind((x,y,.711),Ry(-.134+.246*i)):
                a.cyl((0,0,.155),.017,.064,'Gem'+str(i+1),9)
                a.hoop((0,0,.132),.032,.007,'Burnish',10,5,I)
                a.hoop((0,0,.181),.037,.006,'Gilt',10,5,I)
                a.cyl((0,0,.218),.03,.024,'Oak',8,.004)
                for side in (-1,1):
                    a.tube([(0,-.021,.001),(.05*side,-.037,.02),(.066*side,-.029,.064),
                       (.056*side,-.02,.108),(.027*side,-.014,.139),(.028*side,-.013,.177)],
                       .006,'Burnish',5)
                a.orb((-.022,-.067,.089),(.006,.004,.014),'Star',6,4,Ry(-.23))
    with r.skin('Belt.R'):
        a.tube([(-.251,-.203,.932),(-.311,-.227,.931),(-.373,-.201,.898)],.018,'Hide',6)
        for q in circle(8):
            a.tube([(-.346+.06*cos(q),-.149+.06*sin(q),.892),(-.346+.082*cos(q),-.149+.082*sin(q),.932),
                    (-.346+.082*cos(q),-.149+.082*sin(q),.952)],[.012,.013,.005],'Oak',6)
        for x,y,z in ((-.369,-.268,.816),(-.322,-.288,.784)):
            a.disc((x,y,z),.034,.009,'Gilt',9,.003)
            a.disc((x,y-.006,z),.019,.005,'Burnish',7,.001)
            for s in (-1,1):a.bolt((x+s*.007,y-.009,z),.004,'Honey')
    for s,k in chef.SIDES:
        h=fit['shoulder_m']
        with r.skin('Arm.'+k):
            a.orb((s*.377,0,h),(.139,.15,.152),'BlueCoat',10,6)
            a.cyl((s*.514,0,h),.141,.053,'Linen',11,.009,Ry(pi/2),edge='Fabric')
            a.cyl((s*.586,0,h),.134,.034,'Linen',12,.007,Ry(pi/2),edge='Fabric')
        with r.skin('Forearm.'+k):
            a.cyl((s*.77,0,h),.091,.161,'Ivory',10,.012,Ry(pi/2),edge='Sand')
            for j in (-1,1):
                a.tube([(s*.66,-.014,h+.034*j),(s*.73,-.081,h+.024*j),
                        (s*.827,-.067,h+.033*j),(s*.861,-.063,h+.026*j)],
                       [.033,.026,.021,.027],'Ivory',7)
                a.bolt((s*(.918+j*fit['bracerLength_m']*.31),-.094,h),.014,'Gilt')
            for q in circle(8):a.orb((s*.916,.096*cos(q),h+.096*sin(q)),.008,'Brassy',6,4)
        with r.skin('Hand.'+k):
            a.orb((s*1.044,.009,h),(.054,.029,.064),'Skull',8,6,power_z=.72)
            for i in range(4):
                a.orb((s*1.082,-.006,h+.033*(i-1.82)),(.029,.021,.016),'Ivory',7,4,Ry(s*(i-1)*.067))
        for digit in ('Index','Middle','Ring','Little','Thumb'):
            for j in range(2 if digit=='Thumb' else 3):
                bone=digit+'.'+k+str(j)
                start,end,_=r.bones[bone]
                with r.skin(bone):
                    origin=Vector(start);tip=Vector(end)
                    a.tube([origin,origin.lerp(tip,.29),origin.lerp(tip,.63),tip],
                     [.015,.0155-.001*j,.0135-.001*j,.014],'Ivory',6)
                    a.orb(origin,.016-.001*j,'Skull',7,4)
        with r.skin('Boot.'+k):
            x=.175*s
            a.orb((x,-.184,.176),(.147,.15,.101),'Hide',10,6,power_z=.68)
            a.box((x,-.197,.228),(.134,.048,.1),'Hide',.011,Rx(.37))
            for z in (.19,.281):
                a.box((x,-.241+.39*(z-.19),z),(.144,.021,.022),'Gilt',.004,Rx(-.34))
            for j in (-1,1):a.bar((x+.067*j,-.239,.19),(x+.067*j,-.206,.283),.022,.02,'Gilt',.003)
            for j in range(6):
                a.box((x,-.292+.07*j,.017),(.265,.051,.034),'Iron',.005)


def refit(key,fit):
    assert abs(fit['shoulder_m']-chef.ARM_Z)<.00001
    with Part(key,c=collection(key)) as a:
        r=chef.Skeleton(a)
        chef.clothes(a,r)
        chef.face(a,r)
        facial_rig(a,r,fit)
        tailoring(a,r,fit)
        arm=r.rig()
        CookPose(arm).apply(0)
        arm['controls']+=', Toque, Whisker.L/R, Bow'
        geo=next(o for o in arm.children if o.type=='MESH')
        assert all(abs(sum(g.weight for g in v.groups)-1)<.0001 for v in geo.data.vertices)
    return a.ob
