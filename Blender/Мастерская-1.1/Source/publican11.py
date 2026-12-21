"""A hanging inn lantern, slate voussoirs and static shooting dummies.
Refit in the unscaled coordinates of the existing hall. All dimensions in metres.
"""
from pathlib import Path
import math,json
from math import sin,cos,pi,radians,sqrt
import bpy
from mathutils import Vector
from models.form import circle,Rx,Ry,Rz,I
from models import surface
from cut import Cut
import walnut11

def replace(part,shape):
    obj=bpy.data.objects[part]
    obj.data=shape.mesh_data()
    return obj

def set_uv(me,names,formula):
    uv=me.uv_layers[0]
    slots={i for i,m in enumerate(me.materials) if m.name[5:] in names}
    for face in me.polygons:
        if face.material_index not in slots:continue
        for k in face.loop_indices:
            p=me.vertices[me.loops[k].vertex_index].co
            uv.data[k].uv=formula(p,face)

def stave(a,q,h,profile,key,width=.004,edge='InnHoney'):
    sections=[]
    for r,z in profile:
        inset=min(.47,h*.94,width/max(r,.012))
        row=[]
        for t,d in [(-h+inset,r*.79),(-h+inset*.56,r-.006),(-h+inset*1.52,r),
                    (h-inset*1.52,r),(h-inset*.56,r-.006),(h-inset,r*.79)]:
            row.append((d*sin(q+t),-d*cos(q+t),z))
        sections.append(row)
    coats=['InnEnd']
    for i in range(len(profile)-1):
        coats.extend(['InnSplit',edge,key,edge,'InnSplit','InnSplit'])
    a.loft(sections,coats+['InnEnd'])

def training(root,fit):
    key=root.name
    index=int(key[-1])
    a=Cut(key+'.Roundel')
    # Octagonal foot, central tenon and head of a slightly lighter species.
    a.cyl((0,0,.142),.35,.266,'InnLintel',8,.012,edge='InnHoney')
    for j,q in enumerate(circle(8)):
        stave(a,q,pi/8,[(.379,.001),(.398,.023),(.398,.242),(.368,.272)],
            'InnStave' if (j+index)%3 else 'InnCask',.0036)
    a.cyl((0,0,.268),.293,.01,'InnEnd',16,.002)
    a.cyl((0,0,.479),.149,.458,'InnLintel',12,.016)
    a.cyl((0,0,.276),.175,.017,'InnSplit',12,.005)
    a.cyl((0,0,.298),.166,.026,'InnBand',12,.005,edge='InnStrap')
    for j,q in enumerate(circle(12)):
        with a.bind((0,0,0),Rz(q)):
            if j%3==index:a.box((0,-.146,.453),(.004,.006,.267),'InnSplit')
    a.cyl((0,0,1.108),.279,.743,'InnLintel',20,.022)
    for j,q in enumerate(circle(20)):
        painted=cos(q)>.23
        stave(a,q,pi/20,[(.313,.706),(.327,.741),(.327,1.481),(.311,1.508)],
            'InnRings' if painted else 'InnCask' if (j+index)%3 else 'InnStave',.00123,
            'InnRings' if painted else 'InnHoney')
    # Iron hoops capture the staves. Raised brass caps sit in dark washers.
    for z in (.753,1.467):
        a.cyl((0,0,z),.354,.112,'InnBand',20,.011,edge='InnStrap')
        for side in (-1,1):
            a.cyl((0,0,z+.045*side),.357,.009,'InnStrap',20,.002,edge='InnLatten')
        for q in circle(12):
            with a.bind((0,0,0),Rz(q+pi/12)):
                a.disc((0,-.352,z),.036,.01,'InnSplit',8,.004)
                a.orb((0,-.358,z),(.028,.021,.028),'InnLatten',8,5)
    a.cyl((0,0,1.722),.211,.447,'InnStave',14,.025,edge='InnHoney')
    for j,q in enumerate(circle(14)):
        stave(a,q,pi/14,[(.238,1.513),(.243,1.54),(.243,1.925),(.208,1.951)],
            'InnStave' if (j+index)%4!=1 else 'InnCask',.00178)
    a.cyl((0,0,1.948),.174,.009,'InnEnd',14,.002)
    for s in (-1,1):
        with a.bind((s*.293,0,1.338),Ry(s*(pi/2-.055))):
            a.cyl((0,0,.065),.097,.143,'InnStave',10,.012)
            a.cyl((0,0,.059),.111,.05,'InnBand',10,.011,edge='InnStrap')
            a.lathe((0,0,0),[(.082,.071),(.084,.141),(.121,.302),(.112,.318)],'InnCask',10,phase=pi/10)
            for q in circle(10):
                with a.bind((0,0,0),Rz(q)):
                    a.bar((0,-.08,.129),(0,-.116,.302),.0027,.004,'InnSplit')
            a.cyl((0,0,.316),.11,.009,'InnEnd',10,.002)
            a.cyl((0,0,.321),.027,.007,'InnStave',7,.003)
    obj=replace(key+'.Geo',a);me=obj.data
    set_uv(me,['InnRings'],lambda p,f:(.5+p.x/.642,.5+(p.z-fit['bullseye_m'])/.697))
    set_uv(me,['InnEnd'],lambda p,f:(.5+p.x/.825,.5+p.y/.825))
    set_uv(me,['InnStave','InnCask'],lambda p,f:
        ((p.x+.41*p.y)/.526,p.z/.934) if abs(f.normal.y)>.3 else ((p.y-.2*p.x)/.6,p.z/.871))
    set_uv(me,['InnLintel'],lambda p,f:(p.z/.92,(p.x*.82+p.y*.7493)/.651))
    return root

def refit(root,fit):
    walnut11.register()
    if root.name.startswith('Target'):return training(root,fit)
    return interior(root,fit)


# The pivot of each fixture is the centre of its glass. Each cap, panel and hook
# belongs to this mesh. The visual pass uses the same centres to wash the wall.
def lantern(a,record,panes):
    x,h,z=record['at']
    size=record['scale']
    q=radians(record['yaw'])
    top=record.get('ceiling_m')
    base=Vector((x,z,h))
    with a.bind(base,Rz(q)):
        # Folded metal and alternating edge facets in the bell shade.
        a.lathe((0,0,0),[(.034,-.289),(.059,-.261),(.134,-.204),(.185,-.184),(.189,-.147)],
                'InnStrap',8,phase=pi/8)
        a.lathe((0,0,0),[(.188,.141),(.21,.159),(.211,.184),(.081,.28),(.055,.303)],
                'InnStrap',8,phase=pi/8)
        for t in circle(8):
            with a.bind((0,0,0),Rz(t+pi/8)):
                a.box((0,-.157,0),(.026,.028,.329),'InnBand',.004,edge='InnStrap')
                a.bar((0,-.211,.181),(0,-.075,.288),.011,.012,'InnLatten',.002)
        for side in (-1,1):
            a.cyl((0,0,side*.164),.19,.043,'InnStrap',8,.006,edge='InnLatten')
            a.cyl((0,0,side*.146),.181,.009,'InnLatten',8)
        a.cyl((0,0,.295),.061,.049,'InnLatten',8,.007,edge='InnStrap')
        a.orb((0,0,-.269),(.051,.051,.056),'InnLatten',8,4)
        # One UV island per pane. The in-game flame bends within those borders.
        first=len(a.v)
        a.cyl((0,0,0),.158,.315,'InnPane',8)
        panes.append((first,len(a.v),base,size))
        a.hoop((0,0,.356),.048,.013,'InnLatten',12,5,ratio=1.095)
        if top is None:
            wall=record.get('bracket',.362)/size
            a.box((0,wall,.297),(.233,.074,.341),'InnStrap',.023,edge='InnLatten')
            a.box((0,wall-.038,.293),(.191,.035,.291),'InnBand',.016,edge='InnStrap')
            for i in (-1,1):
                for j in (-1,1):
                    a.bolt((.073*i,wall-.061,.293+.114*j),.018,'InnLatten')
            for k in (.214,.366):a.disc((0,wall-.065,k),.055,.046,'InnStrap',8,.008,'InnLatten')
            a.tube([(0,wall-.073,.365),(0,wall-.169,.365),(0,.066,.451),(0,0,.44),
                    (0,-.041,.409),(0,-.037,.38),(0,0,.376),(0,.026,.394)],.022,'InnLatten',6)
            a.tube([(0,wall-.071,.211),(0,wall-.153,.214),(0,wall-.162,.251),
                    (0,wall-.137,.293),(0,wall-.121,.363)],.023,'InnStrap',6)
        else:
            anchor=(top-h)/size
            assert anchor>.485,record
            a.cyl((0,0,anchor-.027),.103,.064,'InnStrap',8,.011,edge='InnLatten')
            a.cyl((0,0,anchor-.066),.042,.057,'InnLatten',8,.007)
            end=anchor-.08
            start=.382
            count=max(1,round((end-start)/.084))
            for j in range(count):
                y=start+(j+.5)*(end-start)/count
                radius=(end-start)/count*.5+.011
                a.hoop((0,0,y),.033,.0105,'InnLatten' if j%2==0 else 'InnBand',
                    10,5,Rz(pi*.5 if j%2==0 else 0)@Rx(pi/2),radius/.033)
    return base

def lanterns(root):
    key=root.name
    shape=key+('.WallLights.Geo' if key=='Stairs' else '.Sconces.Geo')
    a=Cut(key+'.Brass')
    panes=[]
    with (walnut11.ROOT/'Config'/'Lanterns.json').open(encoding='utf8') as file:
        sites=json.load(file)['sconces']
    for info in sites:
        if info['zone']!=key:continue
        start=len(a.v)
        origin=lantern(a,info,panes)
        for j in range(start,len(a.v)):
            a.v[j]=tuple(origin+(Vector(a.v[j])-origin)*info['scale'])
    obj=replace(shape,a)
    me=obj.data
    # The folded caps hide the horizontal ends. Atlas each upright panel separately.
    lamp=me.materials.find('Base.InnPane')
    for f in me.polygons:
        if f.material_index!=lamp or len(f.vertices)!=4:continue
        for k,uv in zip(f.loop_indices,((0,0),(1,0),(1,1),(0,1))):
            me.uv_layers[0].data[k].uv=uv

def mapped(key):
    return {'Flag':'InnPaver','Flag2':'InnBasalt','Joint':'InnMortar',
            'Bark':'InnSplit','Pitch':'InnSplit','Elm':'InnElm','Oak':'InnTread',
            'Beam':'InnLintel','Wall':'InnPlaster','Plank':'InnBoard','Plank2':'InnSeat','Plank3':'InnWax',
            'Honey':'InnHoney','Cellar':'InnAshlar','Cellar2':'InnGrout','Cellar3':'InnPaver',
            'Arch':'InnArch','Arch2':'InnBasalt','Iron':'InnBand','Bronze':'InnStrap',
            'Brassy':'InnLatten','Gilt':'InnLatten'}.get(key)


def archway():
    from random import Random
    rng=Random(31129)
    a=Cut('Vault.Surround')
    # The opening agrees with ARCH, SPRING and ARCH_H in the collision profile.
    rx,rz,dz=2.5,1.42,.46
    spring=-2.27
    for side in (-1,1):
        cx=side*2.731
        for j in range(5):
            w=.495+rng.uniform(-.011,.011)
            a.box((cx,6.50,-4.40+(j+.5)*.426),(w,.79,.422),
                'InnArch' if j in (1,3,4) else 'InnBasalt',rng.uniform(.016,.033),edge='InnArch')
        for s in (-1,1):
            a.box((cx+s*.172,6.50,-4.273),(.339,.939,.252),'InnArch',.023)
        a.box((cx,6.50,-4.086),(.556,.856,.123),'InnBasalt',.014,edge='InnArch')
        a.box((cx,6.50,spring),(.531,.832,.079),'InnArch',.014)
    for i in range(15):
        t,u=pi*i/15+.0019,pi*(i+1)/15-.0019
        half=.437+rng.uniform(-.012,.011)+(.034 if i==7 else 0)
        # Individually mitred faces and broken corners on both arrises. The smaller
        # rear and front outlines leave a narrow sloping surface for grazing light.
        def ring(b,y):
            inner=b*.38-(.041 if i==7 else 0)
            outer=dz-b*.67
            low=(t+b*.21);high=u-b*.21
            points=[(low+.008,inner),(low,inner+.023),(low,outer-.023),
                    (low+.011,outer),(high-.009,outer),(high,outer-.021),
                    (high,inner+.027),(high-.013,inner)]
            return [((rx+r)*cos(q),6.50+y,spring+(rz+r)*sin(q)) for q,r in points]
        b=rng.uniform(.012,.029)
        colour='InnArch' if i in (0,1,3,5,7,9,10,12,14) else 'InnBasalt'
        a.loft([ring(b,half),ring(0,half-b),ring(0,-half+b),ring(b,-half)],
                [colour]+['InnArch']*8+['InnBasalt']*8+['InnArch']*8+[colour])
        # Mortar behind the clearance, never across the actual opening.
        t,u=pi*i/15,pi*(i+1)/15
        p=[(rx*cos(q),spring+rz*sin(q)+.026) for q in (t,u)]
        a.profile([*p,(p[1][0],-.272),(p[0][0],-.272)],(0,6.50,0),.326,'InnGrout')
    replace('Vault.Arch.Geo',a)
    # Move the first crossbeam and its posts as a unit. The lantern belongs
    # in front of the target so that the painted score catches the light.
    truss=bpy.data.objects['Vault.Trusses.Geo'].data
    for v in truss.vertices:
        if abs(v.co.y-10.96)<.204:v.co.y-=1.304
    truss.update()
    b=Cut('Vault.CrossBraces')
    for s in (-1,1):
        # The iron strip and dowels terminate against the old joist.
        for side in (-1,1):
            z=6.50+side*.289
            b.box((s*3.179,z,-1.101),(.232,.211,1.492),'InnLintel',.021,edge='InnElm')
            b.bar((s*3.179,z,-1.342),(s*2.123,z,-.429),.172,.163,'InnElm',.014,'InnHoney')
            for h in (-1.735,-.646):
                b.box((s*3.179,z,h),(.261,.239,.149),'InnBand',.013,edge='InnStrap')
                for t in (-1,1):b.bolt((s*3.179+t*.073,z+side*.124,h),.025,'InnLatten')
    b.join(bpy.data.objects['Vault.Trusses.Geo'])

def stair_trim():
    a=Cut('Stairs.Newels')
    posts=[(-7.488,-4.3,0),(-4.05,-4.3,0),(-.594,-4.3,0),(-.594,-6.383,0),(-.68,-6.358,-3.2)]
    for x in (-2.64,-.66):posts.extend([(x,-4.37,-3.2),(x,-2.38,-4.4)])
    for p in posts:
        with a.bind(p):
            a.box((0,0,.319),(.192,.193,.037),'InnStrap',.006,edge='InnLatten')
            a.box((0,0,1.062),(.214,.216,.047),'InnStrap',.008,edge='InnLatten')
            a.box((0,0,1.167),(.209,.21,.019),'InnBand',.005,edge='InnStrap')
            a.lathe((0,0,0),[(.142,1.174),(.141,1.182),(.041,1.238),(.037,1.244)],'InnTread',4,phase=pi/4)
            a.cyl((0,0,1.241),.043,.021,'InnLatten',4,.005,edge='InnStrap')
    for i,n,r in [(0,16,.3),(1,6,.32)]:
        for j in range(n):
            pos=(-7.55+(j+.5)*r,-5.4,-(j+.5)*.2) if i==0 else (-1.65,-4.3+(j+.5)*r,-3.2-(j+.5)*.2)
            with a.bind(pos,Rz(i*pi/2)):
                for s in (-1,1):
                    a.box((r*.5+.019,.927*s,-.033),(.038,.222,.061),'InnStrap',.008,edge='InnLatten')
                    for t in (-1,1):
                        a.cyl((r*.5-.031,.921*s+t*.05,.0002),.013,.0034,'InnBand',7)
    a.join(bpy.data.objects['Stairs.Geo'])

def hall_trim():
    a=Cut('Hall.Corbels')
    # Carved cleats secure the two large hanging chandlers to the joists.
    for x in (-1.14,6.49):
        a.box((x,.62,4.209),(.411,.314,.065),'InnStrap',.009,edge='InnLatten')
        for s in (-1,1):
            a.bar((x+.161*s,.62,4.211),(x+s*.664,.62,4.466),.116,.134,'InnElm',.011,'InnHoney')
            a.disc((x+s*.131,.451,4.213),.026,.028,'InnLatten',8,.004)
    for x in (-4.47,-1.12,3.67,6.42):
        for s in (-1,1):
            for h in (1.173,3.641):
                a.disc((x+.085*s,6.201,h),.028,.018,'InnBand',8,.004)
                a.bolt((x+.085*s,6.192,h),.017,'InnLatten')
    a.join(bpy.data.objects['Hall.Geo'])

def interior(root,fit):
    for ob in root.children_recursive:
        if ob.type!='MESH' or '.Sconces.' in ob.name or '.WallLights.' in ob.name:continue
        me=ob.data
        # Preserve UVs along boards. Collapse duplicate slots when two old metals
        # now share a single finish.
        names=[]
        slots=[]
        for m in me.materials:
            key=mapped(m.name[5:])
            mat=surface.material(key) if key else m
            if mat not in names:names.append(mat)
            slots.append(names.index(mat))
        order=[slots[p.material_index] for p in me.polygons]
        me.materials.clear()
        for mat in names:me.materials.append(mat)
        for p,index in zip(me.polygons,order):p.material_index=index
    if root.name=='Vault':archway()
    elif root.name=='Stairs':stair_trim()
    else:hall_trim()
    lanterns(root)
    return root
