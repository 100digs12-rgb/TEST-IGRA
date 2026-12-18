"""Wardrobe with independent brass rings, doors, eyes, pupils, fangs and tongue."""
from models.ornament import *

def doors(root,s,side):
    pivot=s*.755
    with root.part('Door'+side,(pivot,-.532,.346)) as door:
        with door.bind((-pivot/2,0,0)):
            door.box((0,0,.936),(.746,.117,1.88),'VioletWood',.036,edge='Burnish')
            for j in range(3):
                door.box(((j-1)*.201,-.066,.935),(.193,.041,1.73),'VioletWood' if j!=1 else 'Purple',.009)
            for i in [-1,1]:
                door.box((i*.34,-.065,.938),(.057,.082,1.832),'Purple',.012,edge='Brassy')
                door.box((0,-.076,.938+i*.89),(.712,.063,.078),'Purple',.008,edge='Burnish')
            for z in [.296,1.557]:
                door.box((s*.301,-.121,z),(.136,.071,.165),'Brassy',.012,edge='Edge')
                for t in [-.042,.042]:door.bolt((s*.29,-.159,z+t),.017)
                door.cyl((s*.373,-.141,z),.041,.195,'Gilt',9,.009)
            for z,q in [(.144,1),(1.72,-1)]:
                door.curl((s*.026,-.129,z),.206,'Gilt',s*q,0 if q==1 else pi,.125)
            # Relief on the reverse becomes visible in the open pose.
            door.tube([(s*x,.092,z) for x,z in [(-.013,.167),(-.143,.21),(-.19,.318),(-.182,.472),(.154,.933),(.171,1.14),(.066,1.36),(-.052,1.44),(-.115,1.406),(-.122,1.31)]],.039,'Brassy',7)
        door.tube([(s*(x-.755),-.153,z) for x,z in [(.005,1.312),(.537,.991),(.537,.936),(.004,.936)]],.036,'Gilt',8)
        if s==1:
            door.tube([(x-.755,-.16,z) for x,z in [(0,1.3),(0,1.369),(.088,1.414),(.122,1.477),(.098,1.56),(.035,1.602),(-.064,1.588),(-.11,1.512)]],.032,'Gilt',8)
        for j in range(3):
            u=.39+j*.68
            door.tube([(s*(.237+q*cos(u)-.755),-.146,1.317+q*sin(u)) for q in [.088,.204]],.015,'Glow',5)
        door.box((s*(.19-.755),-.146,.747),(.133,.087,.134),'Burnish',.016,edge='Gilt')
        door.bolt((s*(.19-.755),-.19,.747),.045)
        with door.part('Ring',(s*(.19-.755),-.193,.74)) as handle:
            handle.hoop((0,0,-.117),.125,.027,'Gilt',18,7)

def create():
    with model('Closet','Живой гардероб') as a:
        with a.part('Carcass') as b:
            b.box((0,.477,1.364),(1.77,.122,2.38),'VioletWood',.04)
            b.box((0,.33,1.34),(1.61,.14,2.22),'Night',.03)
            b.box((0,-.014,.266),(1.948,1.144,.173),'Purple',.04,edge='Burnish')
            b.box((0,-.01,.336),(1.952,1.146,.053),'Brassy',.012,edge='Gilt')
            # Flared crown and angled cross rail.
            b.profile([(-1.065,2.226),(-1.077,2.382),(-.93,2.576),(-.806,2.83),(-.563,2.935),(0,2.823),(.566,2.935),(.811,2.835),(.937,2.58),(1.076,2.384),(1.061,2.226)],(0,-.02,0),1.142,'VioletWood')
            b.tube([(x,-.614,z) for x,z in [(-1.063,2.396),(-.801,2.438),(-.4,2.339),(0,2.323),(.4,2.339),(.8,2.438),(1.062,2.396)]],.065,'Gilt',8)
            b.tube([(x,-.605,z) for x,z in [(-.905,2.612),(-.696,2.922),(-.467,2.98),(0,2.88),(.467,2.98),(.696,2.922),(.905,2.612)]],.067,'Purple',7)
            for s,k in [(-1,'L'),(1,'R')]:
                for j in [-1,1]:
                    b.box((s*.715,j*.403,.13),(.278,.259,.26),'Purple',.055,edge='Burnish')
                    if j<0:b.curl((s*.798,-.534,.133),.137,'Brassy',-s,.47*s,.231)
                sections=[(.309,.944),(.587,.899),(1.03,.853),(1.51,.849),(1.91,.891),(2.32,1.044)]
                b.profile([(s*x,z) for z,x in sections]+[(s*.727,2.35),(s*.725,.28)],(0,-.024,0),1.092,'VioletWood')
                for y in [-.56,.489]:
                    b.tube([(s*x,y,z) for z,x in sections],.044,'Brassy',7)
                ghost(b,(s*.888,-.012,1.456),.403,'Sky',Rz(s*pi/2))
                with b.bind((s*.925,0,0),Rz(s*pi/2)):
                    for x,z in [(.361,.61),(-.312,1.01),(.294,1.884),(-.224,2.038)]:glint(b,(x,0,z),.087)
                    b.curl((0,.02,.768),.28,'Gilt',1,1.28)
                b.orb((s*.399,-.59,2.592),(.347,.142,.258),'Night',14,8,Ry(-s*.27))
                with b.part('Eye'+k,(s*.395,-.642,2.56)) as e:
                    e.orb((0,0,0),(.248,.119,.182),'Glow',14,7,Ry(-s*.297))
                    with e.part('Iris',(0,-.115,0)) as pupil:
                        pupil.orb((0,0,.018),(.064,.036,.112),'Void',10,6)
                        pupil.orb((-.017,-.032,.071),(.024,.012,.024),'Hot',8,4)
                pts=[(.062,2.592),(.154,2.567),(.27,2.668),(.441,2.857),(.626,2.981),(.783,2.992),(.927,2.924),(.974,2.788),(.915,2.681),(.778,2.642),(.71,2.716),(.754,2.798),(.823,2.801)]
                for dy,rad,col in [(-.66,.102,'Purple'),(-.751,.061,'Gilt')]:
                    b.tube([(s*x,dy,z) for x,z in pts],[rad*u for u in [.391,.679,.926,1.134,1.21,1.31,1.36,1.27,1.19,1.074,.89,.73,.282]],col,8)
                for j in range(3):
                    x=s*(.129+j*.244)
                    r=.116
                    for t,z in [(1,.358),(-1,2.188)]:
                        h=.206+.072*j
                        b.lathe((x,-.316,z),[(r,0),(r,.064),(r*.759,.675*h,r*.613,-s*.041,-.015),(.012,h,.016,-s*.052,-.026)],'Tooth',8,Rx(pi if t<0 else 0))
                b.lathe((s*.342,-.601,2.294),[(.012,-.168),(.078,-.091),(.083,0)],'Ivory',9)
                doors(b,s,k)
            with b.part('Funnel',(0,.112,1.319)) as well:
                well.disc((0,.05,0),.809,.103,'Night',32)
                for i in range(3):
                    path=[]
                    for j in range(31):
                        q=TAU*i/3+j*.208
                        r=.077+j*.022
                        path.append((r*cos(q),.028-j*.006,r*sin(q)))
                    well.tube(path,[.005+j*.00113 for j in range(31)],['Magic','Purple','Lilac'][i],6)
                    for j in [5,17,28]:glint(well,path[j],.047,'Star')
            with b.part('Tongue',(0,-.14,.696)) as tongue:
                rings=[];stripe=[]
                for x,y,z,w,h in [(0,0,0,.15,.085),(0,-.134,.05,.222,.109),(.04,-.442,.119,.252,.117),(.052,-.731,.142,.26,.139),(.014,-.93,.034,.268,.127),(-.045,-1.15,-.108,.272,.106),(-.047,-1.45,-.121,.285,.122),(.01,-1.61,-.04,.245,.126),(.052,-1.704,.089,.148,.086),(.054,-1.72,.128,.045,.052)]:
                    rings.append([(x+w*cos(t),y,z+h*sin(t)) for t in circle(12)])
                    stripe.append((x,y,z+h))
                tongue.loft(rings,'TonguePink')
                tongue.tube(stripe[1:-1],.011,'Gums')
                tongue.ob.scale.y=.068
