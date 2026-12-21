"""The little helpers share a floating rig. +/-X are the edges seen from the front."""
import bpy
from math import pi
from mathutils import Matrix
from models.form import collection,Part,Rx,Ry,Rz
from equipment import plus
import clockwork


def head(a,doctor):
    outer='Frost' if doctor else 'Mist'
    # The inward bubble obscures the face from behind, leaving a translucent rim.
    a.orb((0,0,.097),(.106,.092,.109),'Label' if doctor else 'Lilac',14,9)
    a.lathe((0,0,0),[(.072,-.021,.067),(.085,.012,.075),(.109,.049,.097),
        (.118,.092,.103),(.113,.132,.099),(.102,.161,.092),(.078,.187,.076),
        (.047,.204,.043),(.022,.209,.018)],outer,16)
    for s,k in ((-1,'L'),(1,'R')):
        with a.part('Eye'+k,(s*.043,-.092,.108)) as eye:
            eye.orb((0,0,0),(.016,.01,.031),'Night',10,7,Ry(-s*.114),.83)
            eye.box((-.003,-.009,.011),(.011,.005,.012),'Star',.0011)
            eye.orb((.003,-.009,-.012),.0025,'Frost',6,4)
        a.orb((s*.069,-.077,.074),(.015,.006,.007),'Mist',8,5,Rz(s*.585))
    with a.part('Smile',(0,-.099,.075)) as mouth:
        mouth.profile([(-.028,.002),(-.012,-.002),(.016,-.001),(.028,.004),(.024,-.013),
            (.013,-.025),(0,-.029),(-.013,-.026),(-.022,-.016)],(0,.002,0),.018,'Night')
        mouth.orb((0,-.007,-.021),(.015,.004,.008),'TonguePink',10,5)
    if not doctor:return
    with a.part('Cap',(0,.003,.157)) as cap:
        cap.lathe((0,0,0),[(.111,.004,.106),(.116,.018,.112),(.133,.064,.123),
            (.131,.075,.122),(.115,.087,.11),(.095,.083,.086)],'Linen',12,phase=pi/12)
        cap.lathe((0,0,0),[(.11,-.006,.103),(.119,.001,.108),(.119,.015,.11),
            (.117,.019,.109)],'Teal',14)
        cap.hoop((0,0,.014),.117,.0021,'Jade',14,5,rot=Rx(0),ratio=.923)
        for side in (0,pi):
            with cap.bind(rot=Rz(side)):
                cap.profile([(-.067,.014),(.067,.014),(.074,.073),(.041,.086),(0,.095),
                    (-.041,.086),(-.074,.073)],(0,-.102,.0),.019,'Linen',Rx(.172))
                plus(cap,(0,-.124,.053),.031,'Leaf',.009,Rx(.172))
        for s in (-1,1):
            cap.profile([(-.009,.018),(.032,.025),(.045,.054),(.008,.066)],
                        (s*.109,.008,0),.062,'Linen',Ry(-.14) if s>0 else Ry(-.14)@Rz(pi))
    plate=[(-.046,.028),(0,.043),(.046,.028),(.04,-.015),(.021,-.036),(0,-.049),(-.021,-.036),(-.04,-.015)]
    # Angle of the breastplate follows the lower curve of the chest.
    with a.bind((0,-.077,-.005),Rx(-.19)):
        a.profile(plate,(0,0,0),.026,'Gilt')
        a.profile([(x*.846,z*.839) for x,z in plate],(0,-.012,0),.007,'Teal')
        for s in (-1,1):
            a.bolt((s*.042,-.013,.024),.0024,'Edge')
            a.bolt((s*.037,-.013,-.014),.0024,'Edge')
        plus(a,(0,-.017,0),.024,'Leaf',.007)


def floating(a,doctor):
    mat='Frost' if doctor else 'Mist'
    for s,k in ((-1,'L'),(1,'R')):
        with a.part('Wing'+k,(s*.071,.003,.027)) as wing:
            wing.tube([(0,0,0),(s*.039,0,.004),(s*.066,-.004,.012),
                       (s*.085,-.013,.023)],[.017,.014,.013,.011],mat,9)
            with wing.part('Palm',(s*.085,-.013,.023)) as palm:
                palm.orb((s*.012,0,.006),(.021,.014,.019),mat,9,6)
                for x,y,z in [(.031,-.003,-.012),(.047,.001,.011),(.032,-.005,.034),(.003,-.013,.027)]:
                    p=(s*x,y,z)
                    palm.tube([(s*.012,0,.006),(s*(.008+x*.54),y*.4,.003+z*.51),p],
                              [.009,.007,.0065],mat,7)
                    palm.orb(p,.0067,mat,7,5)
    with a.part('Tail',(0,0,.002)) as tail:
        tail.tube([(0,0,.014),(-.006,.009,-.021),(-.026,.018,-.044),
            (-.072,.04,-.076),(-.098,.058,-.1)],[.08,.069,.056,.043,.033],
            'Phantom' if doctor else 'Mist',12)
        if doctor:
            for x,y,z,r in [(-.055,-.018,-.065,.014),(-.085,.002,-.092,.01)]:
                plus(tail,(x,y,z),r,'Leaf',.008,Ry(-.45))
        with tail.part('Tip',(-.088,.05,-.092)) as tip:
            tip.tube([(.014,-.008,.009),(-.012,.013,-.012),(-.028,.026,-.037),
                (-.024,.039,-.062),(-.006,.052,-.084),(.018,.056,-.099),(.047,.056,-.108)],
                [.036,.031,.023,.016,.009,.005,.0013],'Phantom' if doctor else 'Mist',10)
            if doctor:plus(tip,(-.025,.002,-.04),.008,'Leaf',.005,Ry(-.3))


def skin(a,scale):
    for o in list(a.col.all_objects):
        if o.type=='MESH':o.data.transform(Matrix.Scale(scale,4))
        elif o!=a.ob:
            o.location*=scale
            o.hide_render=True
    bpy.context.view_layer.update()
    clockwork.skeleton(a.name,a.ob,a.col)
    return a.ob


def refit(key,fit):
    with Part(key,c=collection(key)) as a:
        if key.startswith('hand'):
            rescue(a,fit['side'])
        else:
            head(a,fit['cap'])
            floating(a,fit['cap'])
    return skin(a,fit['size_m'])


def rescue(a,s):
    # A shallow cup narrows toward the wrist and the little finger.
    a.lathe((0,0,0),[(.066,-.03,.034),(.088,.016,.047),(.117,.088,.055),
            (.123,.149,.061),(.114,.205,.048),(.088,.236,.037),(.045,.246,.023)],'Phantom',12)
    a.orb((s*.062,-.023,.086),(.061,.047,.086),'SoulGlass',10,7,Ry(s*.346))
    a.orb((-s*.072,-.021,.096),(.046,.032,.069),'SoulGlass',10,6,Ry(-s*.27))
    for j in range(2):
        k=1 if j==0 else -1
        a.tube([(k*x,-.041,.121+k*z) for x,z in [(0,0),(.036,.015),(.042,.039),(.028,.062),
             (-.002,.065),(-.019,.051),(-.016,.031),(-.006,.028)]],
             [.008,.011,.014,.012,.01,.007,.004,.002],'Sky',7)
        a.orb((k*.022,.041,.134+k*.042),(.053,.018,.064),'SoulGlass',9,6)
    for j,(x,z,length,r) in enumerate([(.078,.209,.191,.032),(.025,.219,.213,.033),
            (-.033,.209,.196,.03),(-.083,.187,.158,.026)]):
        a.tube([(x*s*.45,.023,.019),(x*s*.86,.047,.117),(x*s,.022,z)],
               [.009,.013,.008],'Cobalt',7)
        a.orb((x*s,.006,z),(.031,.035,.038),'SoulGlass',8,5)
        with a.part('Finger'+str(j),(x*s,0,z)) as one:
            v=(s*x*.19,-.008,length*.434)
            one.tube([(0,0,-.013),(s*x*.103,-.003,length*.21),v],[r,r*.964,r*.869],'Phantom',9)
            one.tube([(0,.009,0),v],[r*.389,r*.287],'Cobalt',6)
            one.orb(v,r*.88,'SoulGlass',8,6)
            with one.part('B',v) as two:
                w=(s*x*.117,-.01,length*.309)
                two.tube([(0,0,-.007),w],[r*.891,r*.796],'Phantom',9)
                two.tube([(0,.003,0),w],[r*.36,r*.289],'Sky',6)
                two.orb(w,r*.792,'SoulGlass',8,5)
                with two.part('C',w) as last:
                    u=(s*x*.088,-.012,length*.257)
                    last.tube([(0,0,-.006),u],[r*.784,r*.624],'Phantom',9)
                    last.tube([(0,.003,0),u],[r*.287,r*.176],'Sky',6)
                    last.orb(u,r*.639,'Frost',9,5)
                    last.orb((u[0],u[1]+.014,u[2]-.01),(.012,.006,.02),'Frost',8,5,Rx(.19))
    with a.part('Thumb',(s*.071,-.016,.075)) as thumb:
        p=(s*.087,-.048,.069)
        thumb.tube([(0,0,0),(s*.047,-.021,.034),p],[.051,.045,.036],'Phantom',10)
        thumb.tube([(0,0,0),p],[.024,.012],'Cobalt',7)
        thumb.orb(p,.038,'SoulGlass',9,5)
        with thumb.part('B',p) as last:
            q=(s*.049,-.051,.068)
            last.tube([(0,0,0),(s*.024,-.024,.031),q],[.037,.033,.026],'Phantom',10)
            last.tube([(0,0,0),q],[.014,.011],'Sky',6)
            last.orb(q,.027,'Frost',9,5)
            last.orb((s*.048,-.028,.061),(.019,.007,.027),'Frost',9,5,Rx(.54))
    for j in range(3):
        x=j-1
        with a.part('Trail'+str(j),(x*.046,.003,.021)) as tail:
            v=(s*.031+x*.015,.039,-.184+.026*x)
            tail.tube([(0,0,0),(x*.011,.004,-.074),v],[.046,.042,.030],
                      'SoulGlass' if x else 'Phantom',9)
            tail.tube([(0,0,0),(x*.011,.009,-.071),v],[.017,.014,.012],
                      'Phantom' if x else 'Sky',7)
            with tail.part('Tip',v) as end:
                line=[(0,0,.01),(x*.022+s*.014,.024,-.085),(-s*.012,.029,-.141),
                      (-s*.063,.007,-.191),(-s*.074,-.021,-.233+.041*x)]
                end.tube(line,[.031,.023,.015,.008,.0018],'Phantom',8)
                end.tube(line[:3],[.012,.011,.004],'Sky',6)
