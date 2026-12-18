"""Original skeleton chef. T-rest, facial joints and weighted apron. Dimensions in m."""
from contextlib import contextmanager
from models.items import *
from game.data import L, R
SIDES=[(1,'L'),(-1,'R')]
SHOULDER=.313
UPPER=.354
LOWER=.345
WRIST=SHOULDER+UPPER+LOWER
ARM_Z=1.365

class Skeleton:
    def __init__(self,a):
        self.a=a;self.bones={};self.groups={}
    def joint(self,k,head,tail,parent=None):
        self.bones[k]=(head,tail,parent)
    @contextmanager
    def skin(self,bone,other=None,blend=None):
        start=len(self.a.v)
        yield
        for i in range(start,len(self.a.v)):
            t=round(cap(blend(*self.a.v[i])),3) if other else 0
            if t<1:self.groups.setdefault(bone,{}).setdefault(1-t,[]).append(i)
            if t>0:self.groups.setdefault(other,{}).setdefault(t,[]).append(i)
    def rig(self):
        a=self.a
        a.finish()
        mesh=next(o for o in a.ob.children if o.type=='MESH')
        data=bpy.data.armatures.new('Cook.Skeleton')
        rig=node('Cook',data,a.col,a.ob)
        data.display_type='OCTAHEDRAL'
        bpy.context.window.scene=CTX['scene']
        bpy.context.view_layer.update()
        bpy.context.view_layer.objects.active=rig
        rig.select_set(True)
        bpy.ops.object.mode_set(mode='EDIT')
        for k,(head,tail,parent) in self.bones.items():
            b=data.edit_bones.new(k)
            b.head=head;b.tail=tail
            if parent:b.parent=data.edit_bones[parent]
        bpy.ops.object.mode_set(mode='OBJECT')
        rig.select_set(False)
        for k,values in self.groups.items():
            group=mesh.vertex_groups.new(name=k)
            for w,indices in values.items():group.add(indices,w,'REPLACE')
        mesh.parent=rig
        mod=mesh.modifiers.new('Cook • normalized skin','ARMATURE')
        mod.object=rig;mod.use_deform_preserve_volume=True
        for b in rig.pose.bones:b.rotation_mode='QUATERNION'
        rig['fingers']=10
        rig['controls']='Head, Look.L/R, Jaw, Brow.L/R, Apron, Kerchief, Belt.L/R'
        return rig

def face(a,r):
    r.joint('Head',(0,0,1.48),(0,0,1.891),'Chest')
    r.joint('Jaw',(0,-.074,1.629),(0,-.188,1.52),'Head')
    with r.skin('Head'):
        # Skull tapers at temples and takes a broad cheek shelf.
        a.lathe((0,0,0),[(.112,1.577,.137,0,-.051),(.159,1.635,.174,0,-.016),(.211,1.689,.171,0,-.016),(.229,1.744,.198),(.229,1.827,.189),(.2,1.89,.165),(.174,1.915,.146)],'Skull',16,phase=pi/16)
        a.orb((0,-.137,1.571),(.155,.076,.057),'Void',14,7,power_z=.61)
        for s,k in SIDES:
            a.orb((s*.145,-.143,1.671),(.078,.05,.058),'Ivory',9,5,Ry(-s*.293),.71,.66)
            a.orb((s*.098,-.18,1.766),(.091,.054,.091),'Moustache',13,7,Ry(-s*.093),.77,.78)
            a.orb((s*.097,-.186,1.765),(.081,.061,.079),'Void',12,7,Ry(-s*.147),.81,.77)
            a.orb((s*.143,-.198,1.667),(.048,.019,.018),'Sand',9,4)
            # Deep recesses and a port-wine moustache with two swept tips.
            pts=[(.004,-.227,1.638),(.047,-.242,1.658),(.097,-.251,1.641),(.156,-.24,1.615),(.204,-.228,1.607),(.249,-.223,1.627),(.273,-.23,1.66),(.268,-.237,1.696),(.251,-.248,1.708),(.231,-.255,1.698)]
            a.tube([(s*x,y,z) for x,y,z in pts],[.014,.033,.031,.027,.023,.02,.016,.012,.008,.003],'Moustache',9)
            a.tube([(s*x,y-.024,z+.009) for x,y,z in pts[:6]],[.004,.005,.006,.003,.002,.001],'Hide',5)
            a.orb((s*.221,.003,1.689),(.035,.035,.042),'Ivory',9,5)
            a.hoop((s*.228,-.013,1.646),.031,.006,'Gilt',10,5,Ry(.337*s)@Rx(1.63),1.52)
        a.profile([(-.044,-.018),(-.012,.041),(.0,.046),(.044,-.018),(.027,-.033),(.0,-.019),(-.022,-.033)],(0,-.216,1.69),.035,'Void')
        for j in range(-3,4):
            a.box((j*.0381,-.217+.003*j*j,1.594+.0037*j*j),(.0355,.048,.045),'Tooth',.006,Rz(.132*j))
        for j in range(3):a.cyl((0,0,1.474+j*.043),.093,.037,'Ivory',11,.006)
        # Pleated toque. Overlapping lobes have intentionally irregular heights.
        a.lathe((0,.003,1.876),[(.211,0,.183),(.236,.118,.217),(.209,.155,.197)],'Fabric',15)
        a.lathe((0,0,1.889),[(.222,0,.201),(.237,.066,.213)],'VelvetD',15)
        a.disc((0,-.219,1.923),.026,.018,'Gilt',9,.003)
        for j in range(10):
            q=TAU*j/10
            a.orb((.185*cos(q)-.027,.158*sin(q),2.077+.034*cos(q*3-.4)),(.115,.121,.121+.019*sin(2*q+1)),'Linen' if j%3 else 'Fabric',9,6,Ry(-.17))
        a.orb((-.035,.008,2.104),(.204,.191,.132),'Linen',10,6)
    with r.skin('Jaw'):
        a.orb((0,-.109,1.51),(.156,.124,.057),'Skull',12,7,power_z=.78,power_x=.7)
        for s,k in SIDES:
            a.tube([(s*.118,-.108,1.506),(s*.155,-.078,1.549),(s*.179,-.069,1.647)],[.044,.034,.027],'Ivory',7)
        for j in range(-3,4):
            a.box((j*.0361,-.212+.003*j*j,1.55+.0037*j*j),(.033,.044,.035),'Tooth',.006,Rz(.132*j))
    for sign,key in SIDES:
        r.joint('Look.'+key,(sign*.096,-.246,1.768),(sign*.096,-.282,1.768),'Head')
        r.joint('Brow.'+key,(sign*.101,-.203,1.846),(sign*.171,-.221,1.855),'Head')
        with r.skin('Look.'+key):
            a.orb((sign*.096,-.247,1.767),(.043,.024,.044),'Glow',12)
            a.orb((sign*.096,-.268,1.767),(.017,.011,.029),'Void',9,5)
            a.orb((sign*.086,-.281,1.784),.008,'Hot',7,4)
        with r.skin('Brow.'+key):
            a.tube([(sign*x,y,z) for x,y,z in [(.022,-.219,1.857),(.063,-.231,1.878),(.112,-.218,1.884),(.151,-.204,1.869),(.188,-.178,1.843)]],[.017,.02,.016,.012,.004],'Moustache',8)

def hands(a,r,s,k):
    upper='Arm.'+k
    lower='Forearm.'+k
    wrist='Hand.'+k
    r.joint(upper,(s*SHOULDER,0,ARM_Z),(s*(SHOULDER+UPPER),0,ARM_Z),'Chest')
    r.joint(lower,(s*(SHOULDER+UPPER),0,ARM_Z),(s*WRIST,0,ARM_Z),upper)
    r.joint(wrist,(s*WRIST,0,ARM_Z),(s*(WRIST+.105),0,ARM_Z),lower)
    with r.skin(upper,'Chest',lambda x,y,z:cap((.365-abs(x))/.154)):
        with a.bind((s*SHOULDER,0,ARM_Z),Ry(s*pi/2)):
            a.lathe((0,0,0),[(.112,-.107),(.142,-.03),(.156,.057),(.122,.142),(.133,.195),(.112,.26)],'BlueCoat',12)
            for x,d in [(.059,.151),(.133,.13),(.197,.134)]:
                a.cyl((0,0,x),d,.018,'Jade',12,.005)
    with r.skin(upper,lower,lambda x,y,z:cap((abs(x)-.621)/.103)):
        a.orb((s*.649,0,ARM_Z),(.135,.093,.092),'Fabric',11,6)
    with r.skin(upper):
        a.cyl((s*.575,0,ARM_Z),.125,.129,'Linen',12,.017,Ry(pi/2),'Fabric')
        a.cyl((s*.609,0,ARM_Z),.13,.027,'Fabric',12,.007,Ry(pi/2))
    with r.skin(lower):
        a.orb((s*.785,0,ARM_Z),(.167,.081,.087),'Fabric',11,6)
        for j in range(3):a.cyl((s*(.746+.046*j),0,ARM_Z),.09-j*.002,.05,'Linen',11,.009,Ry(pi/2))
        a.cyl((s*.927,0,ARM_Z),.098,.177,'Belt',12,.014,Ry(pi/2))
        for x in [.859,.987]:
            a.cyl((s*x,0,ARM_Z),.104,.028,'Bronze',12,.008,Ry(pi/2),edge='Gilt')
        a.bolt((s*.921,-.102,ARM_Z),.031)
    with r.skin(wrist):
        a.orb((s*1.024,0,ARM_Z),(.046,.036,.059),'Ivory',8,5)
    for idx,(title,height,length) in enumerate([('Thumb',.061,.107),('Index',.039,.137),('Middle',.007,.149),('Ring',-.026,.142),('Little',-.055,.111)]):
        j=0 if idx==0 else 1
        base=Vector((s*(1.053 if idx==0 else 1.109),-.01,ARM_Z+height))
        with r.skin(wrist):
            o=Vector((s*1.021,-.014,ARM_Z+height*.48))
            a.tube([o,base],[.016,.014],'Ivory')
            a.orb(base,.017,'Skull',7,4)
        parent=wrist
        for ix,w in enumerate([.57,.43] if not j else [.413,.33,.257]):
            key=title+'.'+k+str(ix)
            end=base+Vector((s*length*w*(1 if j else .682),-.006 if j else -.026,height*.115 if j else .018))
            r.joint(key,base,end,parent)
            with r.skin(key):
                a.tube([base,base.lerp(end,.39),end],[.014,.011,.013],'Ivory',7)
                a.orb(end,.015,'Skull',7,4)
            base=end;parent=key

def feet(a,r,s,k):
    x=s*.175
    thigh='Thigh.'+k
    shin='Shin.'+k
    boot='Boot.'+k
    r.joint(thigh,(x,0,.81),(x,-.021,.441),'Hip')
    r.joint(shin,(x,-.021,.441),(x,0,.149),thigh)
    r.joint(boot,(x,0,.149),(x,-.231,.081),shin)
    with r.skin(thigh,'Hip',lambda x,y,z:cap((z-.73)/.109)):
        a.lathe((x,0,0),[(.128,.391),(.156,.475),(.148,.51),(.164,.598),(.171,.799),(.139,.859)],'CoatD',12)
    with r.skin(shin):
        a.cyl((x,0,.337),.127,.279,'Belt',12,.019)
        a.cyl((x,0,.408),.14,.11,'Hide',12,.014)
        a.cyl((x,0,.358),.136,.032,'Bronze',12,.006)
    with r.skin(boot):
        a.orb((x,-.089,.158),(.154,.235,.133),'Hide',14,7,power_z=.77,power_x=.74)
        a.orb((x,-.201,.129),(.15,.146,.119),'Belt',14,7,power_z=.86,power_x=.83)
        a.box((x,-.107,.046),(.321,.503,.088),'Chain',.036,edge='Bronze')
        a.box((x,-.123,.235),(.268,.091,.069),'Belt',.014,Rx(.253))
        for z in [.21,.288]:
            a.box((x,-.194,z),(.14,.021,.022),'Gilt',.005)
        for j in [-1,1]:
            a.box((x+j*.067,-.193,.247),(.018,.021,.078),'Gilt',.004)
        for j in range(5):a.bolt((x+(j-2)*.049,-.34,.087),.008)

def clothes(a,r):
    r.joint('Hip',(0,0,.794),(0,0,.964))
    r.joint('Chest',(0,0,.964),(0,0,1.467),'Hip')
    r.joint('Apron',(0,-.268,.938),(0,-.268,.504),'Hip')
    r.joint('Kerchief',(0,-.19,1.367),(0,-.245,1.19),'Chest')
    with r.skin('Hip','Chest',lambda x,y,z:cap((z-.947)/.217)):
        a.lathe((0,0,0),[(.395,.577,.269),(.384,.736,.274),(.343,.857,.235),(.333,.94,.237),(.382,1.093,.261),(.384,1.189,.251),(.347,1.334,.209),(.267,1.415,.173),(.196,1.452,.144)],'BlueCoat',18)
        for s in [-1,1]:
            a.tube([(s*x,y,z) for x,y,z in [(.196,-.19,.949),(.247,-.194,1.134),(.228,-.159,1.29),(.216,-.123,1.398),(.224,.018,1.439),(.214,.162,1.362),(.121,.243,1.243),(0,.265,1.139),(-.132,.249,1.038),(-.231,.192,.922)]],.043,'Belt',8)
            for x,y,z in [(.211,-.201,.997),(.234,-.204,1.124),(.232,-.199,1.243),(.203,-.161,1.356)]:
                a.bolt((s*x,y-.031,z),.041,'Gilt')
        a.orb((0,.307,1.141),.043,'Gilt',9,5)
        a.lathe((0,0,0),[(.351,.822,.258),(.371,.846,.279),(.376,.94,.284),(.355,.957,.263)],'Belt',18)
        for j in [-1,1]:
            a.box((0,-.333,.891+.064*j),(.201,.043,.027),'Gilt',.006)
            a.box((.092*j,-.333,.89),(.022,.044,.131),'Gilt',.006)
        a.box((.047,-.342,.892),(.099,.039,.022),'Gilt',.005)
        a.orb((0,-.223,1.076),(.232,.055,.188),'RedD',16,9,power_z=.528,power_x=.56)
        ghost(a,(0,-.286,1.084),.115,'Sky')
        for s in [-1,1]:glint(a,(s*.117,-.275,1.069),.02,'Gilt')
    with r.skin('Chest'):
        for z,y,w in [(1.394,0,.211),(1.432,-.019,.202),(1.458,-.06,.171)]:
            a.hoop((0,y,z),w,.04,'RedD' if z<1.4 else 'Crimson',16,7,I,.816)
        a.orb((0,-.201,1.371),(.068,.063,.071),'Crimson',10,6)
    with r.skin('Kerchief','Chest',lambda x,y,z:cap((z-1.29)/.075)):
        for s in [-1,1]:
            a.tube([(s*x,y,z) for x,y,z in [(.003,-.209,1.358),(.064,-.237,1.314),(.093,-.259,1.235),(.134,-.24,1.201)]],[.033,.043,.03,.004],'Crimson',8)
    with r.skin('Apron','Hip',lambda x,y,z:cap((z-.737)/.12)):
        # Curved apron shell with a folded hem, stitched edge and weighted waist.
        a.loft([[(x*w,y+d*x*x,z+rise*x*x) for x,y in [(-1,-.314),(-.75,-.318),(-.5,-.313),(-.25,-.317),(0,-.313),(.25,-.319),(.5,-.315),(.75,-.318),(1,-.313),(1,-.291),(.5,-.291),(0,-.291),(-.5,-.291),(-1,-.291)]] for z,w,d,rise in [(.503,.31,.093,.028),(.583,.304,.092,.032),(.727,.288,.084,.013),(.916,.221,.067,0)]],'RedD')
        for j in range(22):
            x=(j-10.5)*.0262
            a.box((x,-.319+.093*(x/.31)**2,.534+.028*(x/.31)**2),(.016,.006,.007),'Wax',0,Rz(x*1.83))
    for s,k in SIDES:
        r.joint('Belt.'+k,(s*.343,-.123,.932),(s*.36,-.122,.725),'Hip')
        with r.skin('Belt.'+k):
            if s==-1:
                a.lathe((-.348,-.149,.734),[(.043,-.021),(.103,.024),(.115,.111),(.06,.172),(.086,.219)],'Honey',10)
                a.hoop((-.35,-.145,.891),.077,.014,'Belt',11,5,I)
                a.disc((-.351,-.261,.803),.051,.023,'Gilt',10)
                a.disc((-.337,-.278,.789),.036,.022,'Edge',10)
            else:
                for i in range(2):
                    with a.bind((.309+i*.109,-.219+i*.087,.711),Ry(-.134+.246*i)):
                        a.orb((0,0,.061),(.07,.071,.074),'Gem'+str(i+1),10,6)
                        a.cyl((0,0,.154),.026,.091,'Glass',9)
                        a.cyl((0,0,.191),.034,.037,'Brassy',9)
                        a.cyl((0,0,.213),.026,.032,'Honey',8)
        feet(a,r,s,k)
        hands(a,r,s,k)

def create():
    with model('Chef','Повар-скелет') as a:
        r=Skeleton(a)
        clothes(a,r)
        face(a,r)
        arm=r.rig()
        from view.cook import CookPose
        CookPose(arm).apply(0)
