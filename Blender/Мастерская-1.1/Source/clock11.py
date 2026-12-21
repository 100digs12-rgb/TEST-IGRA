"""1.1 character detailing. The original builders still work without the optional tailoring."""
import bpy
import sys
from pathlib import Path
from math import cos,sin,pi
from mathutils import Vector
from models.form import collection,Part,I,Rx,Ry,Rz,circle
from models import surface
import coats
import clockwork
import monsters

def load_fabrics():
    # Keep the workshop and tavern palettes separate until a model uses both.
    base=surface.BASE
    surface.spec.update(coats.coats)
    try:
        surface.BASE=Path(coats.__file__).resolve().parents[1]
        for k in coats.coats:surface.material(k)
    finally:
        surface.BASE=base


def muzzle(b,s):
    b.orb((s*.039,-.266,.161),(.049,.039,.037),'ToyLight',11,6,Rz(s*.42))
    for j in range(4):
        x=s*(.036+j*.014)
        y=-.296+.008*j
        b.orb((x,y,.161+.004*j),.0032,'Thread',6,4)
        b.tube([(x,y+.004,.186+.006*j),(x,y,.196+.006*j),
                (x,y+.009,.199+.006*j)],.0019,'Teddy',5)
    b.tube([(s*.013,-.302,.143),(s*.047,-.297,.14),(s*.081,-.275,.154),
            (s*.095,-.244,.165)],[.002,.0028,.0029,.002],'Thread',6)
    b.box((s*.016,-.284,.118),(.032,.026,.057),'Ivory',.004,Ry(s*.11)@Rx(.147),edge='Tooth')
    with b.bind((s*.094,-.205,.218),Rz(s*.685)):
        b.hoop((0,.001,0),.029,.0037,'Thread',12,5)
        b.orb((-.009,-.014,.011),(.0038,.002,.0036),'Edge',6,4)
    for k in range(4):
        q=k*(pi/2)+.32
        with b.bind((.152*s,.077,.213),Rz(pi*.5*s)@Ry(-.38)):
            b.tube([(.04*cos(q),-.004,.033*sin(q)),(.047*cos(q),-.008,.04*sin(q)),
                    (.053*cos(q),-.002,.043*sin(q))],.0023,'ToyLight',5)


def mechanism(b):
    b.cyl((0,.042,.163),.047,.012,'Bronze',14,.002)
    b.hoop((0,.042,.17),.034,.003,'Gilt',16,5,I)
    for q in circle(8):
        b.cyl((.039*cos(q),.042+.039*sin(q),.169),.0034,.004,'Edge',7)
    for s,k in ((-1,0),(1,1)):
        with b.part('Wire'+str(k),(s*.057,-.28,-.007)) as whisker:
            whisker.tube([(0,0,0),(s*.045,-.012,-.01),(s*.107,-.031,-.04)],
                         [.0034,.0026,.0011],'Thread',6)
    with b.part('Chin',(0,-.224,-.048)) as chin:
        chin.orb((0,-.017,.002),(.065,.057,.024),'ToyLight',10,6)
        chin.orb((0,-.032,.014),(.055,.042,.016),'Thread',10,6)
        chin.orb((0,-.049,.016),(.042,.023,.013),'Scar',9,5)


def stem(w):
    w.lathe((0,0,0),[(.023,.0),(.026,.002),(.023,.011),(.021,.017),(.016,.02)],'Burnish',12)
    w.cyl((0,0,.048),.018,.027,'Brassy',9,.003)
    w.disc((0,-.014,.05),.013,.008,'Burnish',9,.002)
    w.disc((0,-.02,.05),.007,.004,'Gilt',7)
    for q in circle(9):
        with w.bind(rot=Rz(q)):
            w.box((.023,0,.006),(.008,.01,.009),'Gilt',.0014)
    for s in (-1,1):
        w.hoop((s*.045,.012,.056),.039,.0021,'Burnish',14,5)
        w.hoop((s*.045,-.011,.056),.027,.0014,'Gilt',14,5)


def shell(ear):
    # From the rear of the cup toward the rolled edge and back into the lining.
    points=[(.012,.029),(.05,.022),(.071,.011),(.079,-.009),(.075,-.022),
            (.067,-.024),(.058,-.014),(.038,.001),(.012,.01)]
    rings=[[(r*cos(q),y,1.219*r*sin(q)) for q in circle(16)] for r,y in points]
    ear.loft(rings,['Denim']+['Denim']*64+['Scar']*64+['Scar'])
    ear.hoop((0,-.024,0),.068,.0039,'Teddy',16,5,ratio=1.217)
    for q in circle(14):
        ear.tube([(.072*cos(q),.006,.09*sin(q)),(.078*cos(q),-.01,.095*sin(q)),
                  (.07*cos(q),-.029,.086*sin(q)),(.058*cos(q),-.013,.071*sin(q))],
                 .0028,'Ochre',5)


def sleeve(leg,s):
    leg.cyl((s*.021,0,0),.018,.017,'Bronze',9,.004,Ry(pi/2),edge='Gilt')
    leg.cyl((s*.031,0,0),.011,.006,'Burnish',8,.002,Ry(pi/2))
    leg.cyl((0,0,-.011),.023,.013,'Bronze',10,.003)
    leg.hoop((0,0,-.017),.02,.0024,'Edge',10,5,I)
    leg.bar((0,0,-.012),(.011*s,-.008,-.049),.011,.011,'Soot',.002)


def paw(foot):
    foot.cyl((0,0,.006),.022,.013,'Burnish',10,.003,edge='Bronze')
    for s in (-1,1):
        foot.tube([(s*.008,-.046,-.016),(s*.008,-.039,-.009),
                   (s*.008,-.027,-.004)],.0018,'Teddy',5)
    foot.orb((0,-.01,-.029),(.025,.023,.005),'Teddy',8,5)


def cable(tail):
    def braid(a,path,width):
        a.tube(path,width,'Circus',9)
        for i in range(len(path)-1):
            v=Vector(path[i+1])-Vector(path[i])
            p=Vector(path[i])+v*.66
            a.cyl(p,.0006+width[i]*.66+width[i+1]*.34,.0035,'Cherry',9,0,
                  v.to_track_quat('Z','Y').to_matrix())
    braid(tail,[(0,0,0),(.04,.053,-.017),(.097,.084,-.051),
                (.145,.099,-.078)],[.017,.014,.013,.012])
    tail.orb((.145,.099,-.078),.012,'Circus',8,5)
    with tail.part('B',(.145,.099,-.078)) as b:
        braid(b,[(0,0,0),(.048,-.002,-.026),(.082,-.034,-.047),
                 (.101,-.074,-.051)],[.012,.011,.011,.011])
        b.orb((.101,-.074,-.051),.011,'Circus',8,5)
        with b.part('C',(.101,-.074,-.051)) as c:
            braid(c,[(0,0,0),(.007,-.048,-.001),(-.003,-.095,-.001),
                     (-.029,-.141,-.001),(-.057,-.166,.001)],[.011,.011,.01,.01,.0096])
            axis=Rz(-.93)@Rx(pi/2)
            c.cyl((-.056,-.164,.001),.014,.036,'Brassy',10,.002,axis,edge='Gilt')
            c.cyl((-.066,-.172,.001),.015,.008,'Burnish',10,.002,axis,edge='Gilt')


def refit(key,fit):
    load_fabrics()
    folds=[]
    large=key in ('Bear','Hare','Elephant')
    little=key.startswith(('Toy','Calm'))
    if large or little:
        import cloth11,mascot11
        cloth11.register()
    with Part(key,c=collection(key)) as a:
        if key=='Mouse':monsters.mouse(a,sys.modules[__name__])
        elif key=='Drummer':
            import drum11
            monsters.drummer(a,drum11)
        elif key=='Jester':
            import jack11
            monsters.jester(a,jack11)
        elif key=='Prize':
            import casket11
            monsters.prize(a,casket11)
        elif large:folds=mascot11.beast(a,('Bear','Hare','Elephant').index(key))
        elif little:mascot11.doll(a,fit['species'],fit['calm'])
        else:raise KeyError(key)
    for o in list(a.col.all_objects):
        if o!=a.ob and o.type=='EMPTY':o.hide_render=True
    bpy.context.view_layer.update()
    if not little:clockwork.skeleton(key,a.ob,a.col,('.Foot',) if key=='Mouse' else ())
    if folds:mascot11.paint_folds(a.col,folds)
    if large:
        mascot11.flex_panels(a.col)
        mascot11.flex_arm(a.col)
    if large or little:
        for obj in a.col.all_objects:
            if obj.type=='MESH':cloth11.grain(obj,little)
    return a.ob
