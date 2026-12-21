"""Toy factory 1.1. Built at floor height. Metres, Z up, the operator faces -Y."""
from math import sin,cos,pi,sqrt,atan2
from mathutils import Vector, Matrix
from models.form import collection,Part,I,Rx,Ry,Rz,circle
import clock11
from factory import stripe

F=Rx(pi/2)
SIDE=Ry(pi/2)

def nut(a,p,r=.021,m='Rust',rot=F):
    a.cyl(p,r,r*.79,m,6,0,rot)

def pin(a,p,r=.018):
    a.disc(p,r,r*.75,'Rafter',8)
    x,y,z=p
    nut(a,(x,y-.45*r,z),r*.63,'Glaze')

def sloping(a,p,q,r,m,n=10):
    a.tube([p,q],r,m,n)

def eaves(a):
    # Outside skin, inner lip and turned rain flange. A stepped roof line
    # remains distinct from the upper mullion even from the far door.
    a.box((0,0,2.724),(2.947,2.573,.144),'Patina',.021,edge='Rust')
    a.box((0,0,2.824),(3.086,2.718,.097),'Oxide',.024,edge='Glaze')
    a.box((0,0,2.878),(2.938,2.551,.063),'Rafter',.022,edge='Rust')
    for s in (-1,1):
        a.box((0,s*1.249,2.731),(2.921,.114,.048),'Rafter',.007,edge='Glaze')
        a.box((s*1.285,0,2.674),(.111,2.348,.104),'Rafter',.01,edge='Rust')
        a.box((s*.621,0,2.899),(.047,2.563,.049),'Oxide')
    for i in range(-4,5):
        pin(a,(i*.338,-1.357,2.824),.024)

def panels(a):
    # Front sill is short enough to look down over, with an open centre
    # and three transoms. Side apertures clear the width of the stairs.
    a.box((0,-1.161,.391),(2.746,.11,.774),'Patina',.016,edge='Rust')
    for i in (-1,0,1):
        x=i*.849
        a.box((x,-1.219,.409),(.826,.034,.452),'Workshop',.015,edge='Rust')
        for s in (-1,1):
            for k in (-1,1):
                pin(a,(x+.356*s,-1.244,.413+.172*k),.019)
    for z,h in ((.075,.149),(.722,.115),(2.528,.214)):
        a.box((0,-1.164,z),(2.791,.168,h),'Patina',.019,edge='Rust')
    a.box((0,-1.153,.789),(2.89,.242,.082),'Rust',.012,edge='Glaze')
    a.box((0,-1.187,2.108),(2.773,.073,.065),'Rafter',.007,edge='Rust')
    for s in (-1,1):
        a.box((.719*s,-1.169,1.629),(.063,.087,1.72),'Rafter',.008,edge='Glaze')
        a.box((.721*s,-1.216,1.628),(.027,.027,1.687),'Rust')
        for h in (.097,.722,2.518):
            for n in range(3):pin(a,(s*(1.231-.45*n),-1.249,h),.024)
        for corner in (-1,1):
            x=s*1.329;y=corner*1.159
            a.box((x,y,1.34),(.156,.173,2.683),'Patina',.018,edge='Glaze')
            for z,h in ((.14,.28),(2.48,.168)):
                a.box((x,y,z),(.188,.197,h),'Oxide',.018,edge='Rust')
                pin(a,(x,y-.104,z),.029)
            a.box((x,(.987 if corner>0 else -1.019),1.324),(.137,.355,2.626),'Patina',.014,edge='Rust')
            a.box((x,(.846 if corner>0 else -.876),1.32),(.157,.092,2.641),'Rust',.01,edge='Glaze')
            for z in (.19,.786,1.523,2.325):
                nut(a,(x+s*.065,y*.819,z),.025,'Rust',SIDE)
        a.box((s*1.329,0,2.659),(.185,2.267,.084),'Rust',.01,edge='Glaze')
    # Rear wall with two bands of sheet iron, access cover, pressed ribs.
    a.box((0,1.172,1.328),(2.649,.108,2.653),'WorkshopB',.011,edge='Rust')
    for i in (-2,-1,0,1,2):
        a.box((i*.502,1.227,1.321),(.474,.035,2.41),'Patina',.009,edge='Rust')
        a.box((i*.502,1.109,1.361),(.49,.042,2.277),'Patina',.012,edge='Oxide')
    for z in (.13,1.033,2.474):
        a.box((0,1.161,z),(2.61,.189,.125),'Oxide',.012,edge='Rust')
        for j in range(-3,4):pin(a,(.365*j,1.064,z),.022)
    for s in (-1,1):
        with a.bind((s*.742,1.083,1.898)):
            a.box((0,0,0),(.828,.052,.428),'Rafter',.017,edge='Rust')
            for i in range(-2,3):
                a.box((0,-.045,.066*i),(.721,.072,.036),'Patina',.006,Rx(.48),edge='Glaze')
            for i in (-1,1):
                pin(a,(i*.387,-.028,.168))
                pin(a,(i*.387,-.028,-.168))

def desk(a):
    # Desk is backed up to the rear wall, under the slotted vents.
    a.box((.197,.842,.775),(1.974,.52,.095),'Patina',.019,edge='Glaze')
    a.box((.197,.842,.823),(1.972,.521,.02),'Rust',.008,edge='Glaze')
    a.box((.19,.836,.677),(1.817,.411,.13),'Rafter',.009,edge='Glaze')
    for x in (-.728,1.102):
        for y in (.644,1.038):
            a.box((x,y,.357),(.086,.09,.714),'Oxide',.01,edge='Rust')
            a.box((x,y,.039),(.12,.112,.078),'Rafter',.009,edge='Rust')
            pin(a,(x,y-.048,.067),.019)
    for x in (-.564,.906):
        a.box((x,.87,.377),(.387,.385,.572),'Patina',.009,edge='Oxide')
        a.box((x,.87,.097),(.398,.392,.058),'Rafter',.006)
        for j in range(3):
            z=.206+.169*j
            a.box((x,.657,z),(.342,.047,.157),'Patina',.01,edge='Rust')
            a.tube([(x-.062,.64,z),(x-.062,.61,z+.021),(x+.062,.61,z+.021),(x+.062,.64,z)],.011,'Glaze',6)
        for z in (.124,.478):pin(a,(x,.628,z),.012)
    with a.bind((-1.033,.82,0),Rz(1.47)):
        a.box((0,0,.421),(.347,.346,.056),'Rust',.011,edge='Glaze')
        for x in (-.133,.133):
            for y in (-.138,.134):
                a.bar((1.18*x,y*1.18,0),(x,y,.417),.036,.039,'Rafter',.005,'Rust')
            a.bar((x,.144,.347),(x,.207,.96),.041,.039,'Oxide',.006,'Rust')
            a.bar((x,.144,.161),(x,-.143,.161),.026,.03,'Rust')
        a.box((0,.176,.902),(.373,.048,.215),'Oxide',.017,Rx(-.084),edge='Glaze')
        for x in (-.137,.137):
            pin(a,(x,.156,.97));pin(a,(x,.156,.841))
    with a.bind((.824,.811,.835),Rz(-.107)):
        a.box((0,0,.078),(.387,.264,.155),'Rust',.012,edge='Glaze')
        a.box((0,0,.178),(.411,.28,.058),'Glaze',.008,edge='Oxide')
        for s in (-1,1):
            a.box((s*.144,0,.111),(.019,.292,.219),'Oxide',.005)
            pin(a,(s*.144,-.149,.066),.012)
        a.box((0,-.146,.133),(.062,.019,.084),'Rafter',.004,edge='Rust')
        a.disc((0,-.16,.124),.013,.018,'Glaze',8)
    with a.bind((.426,.889,.833),Rz(-.27)):
        for i in range(4):
            a.box((0,0,.014+.027*i),(.201,.264,.027),'Porcelain',.004,Rz(i*.13),edge='Tarnish')
        a.box((0,0,.114),(.213,.284,.015),'Rust',.005,Rz(.356),edge='Glaze')
    # Folded cutting templates on the top and the wall.
    with a.bind((-.096,.79,.836),Rz(.171)):pattern(a)
    for j in range(3):
        with a.bind((.238*j-.181,1.082-j*.008,1.51-.132*j),Rx(pi/2)@Rz(.194*j-.16)):
            pattern(a)
            a.cyl((.081,.144,.007),.012,.013,'Scar',8)

def pattern(a):
    a.box((0,0,0),(.234,.324,.004),'Porcelain')
    # Flat chalk lines like a paper pattern. No writing or UI symbols.
    for i in (-1,1):
        a.box((i*.098,0,.0027),(.003,.277,.001),'Scar')
        a.box((0,i*.139,.0027),(.196,.002,.001),'Scar')
    for x,y,r,q in ((0,.034,.052,0),(-.029,.097,.012,.33),(.029,.097,.012,-.33),(0,-.063,.041,0)):
        with a.bind((x,y,.003),Rz(q)):
            a.hoop((0,0,0),r,.0018,'Tarnish',12,4,I,2.243 if r<.021 else 1.21 if y<0 else .957)

def task_lamp(a):
    x,y,z=-.577,.906,.833
    a.cyl((x,y,z+.024),.126,.048,'Rafter',18,.011,edge='Glaze')
    a.cyl((x,y,z+.056),.077,.033,'Rust',14,.006,edge='Glaze')
    loc=[Vector(v) for v in [(x,y,z+.092),(-.694,.906,1.292),(-.341,.807,1.463)]]
    for i,p in enumerate(loc):
        a.disc(p,.044,.091,'Rafter',14,.008,edge='Glaze')
        nut(a,p+Vector((0,-.048,0)),.023,'Glaze')
        if i:
            for s in (-1,1):
                d=Vector((0,.025*s,0))
                sloping(a,p+d,loc[i-1]+d,.015,'Rust',7)
    a.tube([(-.577,.904,.878),(-.642,.943,.934),(-.749,.948,1.278),(-.73,.939,1.355),
            (-.45,.818,1.482),(-.337,.798,1.486)],.007,'Soot',6)
    rot=Ry(-.38)@Rx(-.37)
    with a.bind(loc[-1],rot):
        a.cyl((0,0,-.053),.057,.112,'Rust',13,.006,edge='Glaze')
        a.lathe((0,0,0),[(.148,-.196),(.151,-.178),(.112,-.119),(.063,-.087),
            (.058,-.068),(.055,-.068),(.038,-.079),(.099,-.129),(.142,-.18),(.142,-.196)],'Patina',16,loop=True)
        a.hoop((0,0,-.186),.149,.009,'Glaze',16,5,I)
        a.cyl((0,0,-.182),.141,.012,'Filament',16)
        a.orb((0,0,-.184),(.059,.059,.058),'Filament',10,7)
    socket=loc[-1]+rot@Vector((0,0,-.273))
    with a.part('Bulb',socket):pass

def booth(a):
    panels(a)
    eaves(a)
    desk(a)
    task_lamp(a)

def refit(key,fit):
    clock11.load_fabrics()
    with Part(key,c=collection(key)) as source:
        if key=='ControlBooth':booth(source)
        elif key in ('MerryRabbit','RabbitShade'):
            import print11
            if key=='MerryRabbit':print11.happy(source)
            else:print11.shadow(source)
        elif key in ('WorkshopLamp','WorkshopLight','Archway','Girder','Truss','Window'):
            import vault11
            vault11.JOBS[key](source)
        elif key in ('IronSteps','UpperDeck','SortingLoft'):
            import steps11
            if key=='IronSteps':steps11.stair(source)
            else:steps11.landing(source,key=='SortingLoft')
        elif key in ('StockRack','BurlapRack','Crates'):
            import stock11
            if key=='Crates':stock11.crates(source)
            else:stock11.rack(source,key=='BurlapRack')
        elif key in ('Boiler','Tubes','Machine','SteamMain'):
            import steam11
            if key=='Boiler':steam11.boiler(source)
            elif key=='Tubes':steam11.tubes(source)
            elif key=='Machine':steam11.press(source)
            else:steam11.main(source)
        elif key=='Belt':
            import line11
            line11.build(source)
        elif key=='Sewing':
            import needle11
            needle11.build(source)
        else:raise KeyError(key)
    return source.ob

def pool(items):
    # The tiny bulb warms the samples under the needle locally. It never
    # creates an extra point light, and can't wash out the whole room.
    import numpy as np
    bulb=Vector((-.647,-.047,1.202))
    for o in items:
        if o.type!='MESH':continue
        me=o.data
        mask=[]
        for v in me.vertices:
            p=(o.matrix_world@v.co)-bulb
            r=sqrt(p.x*p.x*1.52+p.y*p.y+p.z*p.z*.744)
            k=max(0,1-r/.698)**2
            core=max(0,1-r/.321)**2
            cover=1 if p.z<.03 else max(0,1-(p.z-.03)*13)
            mask.append((-k*cover,-core*cover))
        uv=me.uv_layers.new(name='Needle pool',do_init=False)
        vi=np.empty(len(me.loops),dtype='i')
        me.loops.foreach_get('vertex_index',vi)
        uv.data.foreach_set('uv',np.asarray(mask,dtype='f')[vi].ravel())
        me.uv_layers.active_index=0
        me.uv_layers[0].active_render=True
        me.update()
