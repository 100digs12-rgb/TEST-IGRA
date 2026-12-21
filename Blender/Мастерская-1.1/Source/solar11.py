"""Solar Phoenix. Authored in Z-up, flight down -Y, body origin at the heart.
One editable armature, distinct feathers, overlapping FK and weighted tail
ribbons. Export is a compact animation palette rather than a mesh per frame.
"""
from pathlib import Path
import math,sys,struct,gzip
from math import sin,cos,tau,pi,radians,sqrt
import bpy
from mathutils import Vector as V,Matrix as M,Quaternion as Q
sys.path.insert(0,str(Path(__file__).parent))
from studio import read_guides,STUDIO,ROOT,TASK
OUT=STUDIO/'Motion'
OUT.mkdir(exist_ok=True)
BLOCK=TASK=='flock'
X=V((1,0,0));Y=V((0,1,0));Z=V((0,0,1))
I=M.Identity(4)
FPS=60
# Dark wine to candied orange, then gold and a pinpoint of near white.
P=['210f22','470e21','750e19','a91811','db230b','f8420a','fe6805','ff8c09','ffb510','ffd43a','ffed72','fff7b5','fffde5','df1f36','d91163','822440']
INK,BASE,SMOKE,RED,RUST,FIRE,ORANGE,MANGO,SUN,HONEY,GOLD,PEARL,LIGHT,CHERRY,ROSE,VIOLET=range(len(P))
TINT=[]
def linear(v):return (v/255)/12.92 if v<=10 else ((v/255+.055)/1.055)**2.4
def mix(a,b,x):return a+(b-a)*x
def sat(x):return min(1,max(0,x))
def smooth(x):
    x=sat(x);return x*x*(3-2*x)
def bez(a,b,c,d,t):
    u=1-t;return u**3*a+3*u*u*t*b+3*t*t*u*c+t**3*d
def lerp(table,f):
    if f<=table[0][0]:return table[0][1]
    for (a,x),(b,y) in zip(table,table[1:]):
        if f<=b:return mix(x,y,smooth((f-a)/(b-a)))
    return table[-1][1]
def rgb():
    for k,color in enumerate(P):
        m=bpy.data.materials.new(name='Phoenix %02d • '%k+color)
        m.diffuse_color=(*[linear(c) for c in bytes.fromhex(color)],1)
        TINT.append(m)

class Skin:
    def __init__(self):
        self.bones={};self.vertices=[];self.weights=[];self.faces=[];self.keys=[]
        self.ids={};self.arm=None;self.objects=[];self.tips=[]
    def bone(self,key,at,parent=None,role=None,seed=0):
        assert key not in self.bones and (parent in self.bones or parent is None)
        self.ids[key]=len(self.ids)
        self.bones[key]=(V(at),parent,role or key,seed)
        return key
    def p(self,where,bone):
        self.vertices.append(V(where));self.weights.append(bone)
        return len(self.vertices)-1
    def face(self,ids,ink):
        self.faces.append(ids);self.keys.append(ink)
    def finish(self,name):
        if not self.faces:return
        me=bpy.data.meshes.new(name)
        me.from_pydata(self.vertices,[],self.faces)
        for m in TINT:me.materials.append(m)
        for poly,k in zip(me.polygons,self.keys):poly.material_index=k
        me.update()
        assert not me.validate(verbose=True),name
        obj=bpy.data.objects.new(name,me)
        bpy.context.scene.collection.objects.link(obj)
        self.objects.append(obj)
        groups={}
        for i,link in enumerate(self.weights):
            if isinstance(link,str):link=(link,link,0)
            for part,w in [(link[0],1-link[2]),(link[1],link[2])]:
                if w<.0001:continue
                if part not in groups:groups[part]=obj.vertex_groups.new(name=part)
                groups[part].add([i],w,'REPLACE')
        self.vertices=[];self.weights=[];self.faces=[];self.keys=[]

    def rig(self):
        data=bpy.data.armatures.new('Опоры')
        arm=self.arm=bpy.data.objects.new('Solar Phoenix',data)
        bpy.context.scene.collection.objects.link(arm)
        bpy.context.view_layer.objects.active=arm
        arm.select_set(True);data.display_type='STICK'
        bpy.ops.object.mode_set(mode='EDIT')
        for label,(at,parent,role,seed) in self.bones.items():
            b=data.edit_bones.new(label)
            b.head=at;b.tail=at+Y*.066
            if parent:
                b.parent=data.edit_bones[parent]
                b.use_connect=False
        bpy.ops.object.mode_set(mode='OBJECT')
        for obj in self.objects:
            obj.parent=arm
            m=obj.modifiers.new(name='Солнечная птица',type='ARMATURE');m.object=arm
        bpy.context.view_layer.update()
        return arm

def mantle(a,bone,sections,n=12,root=V((0,0,0)),rot=None):
    """Oval rings from tail to beak. Per-sector palette varies with the height."""
    last=None
    for y,z,w,h,coat in sections:
        if isinstance(coat,int):coat=[coat]*4
        ring=[]
        for i in range(n):
            angle=tau*i/n
            p=V((w*cos(angle),y,z+h*sin(angle)))
            if rot is not None:p=rot@p
            link=bone(y) if callable(bone) else bone
            ring.append(a.p(root+p,link))
        if last:
            for i,l in enumerate(last):
                j=(i+1)%n
                k=int(sat(.501+.499*sin((i+.5)*tau/n))*3.99)
                a.face([last[i],ring[i],ring[j],last[j]],coat[k])
        else:a.face(ring[::-1],coat[0])
        last=ring
    a.face(last,coat[-1])

def pebble(a,bone,p,r,hue,rot=None):
    w,d,h=r
    s=[(d*u,0,w*sqrt(1-u*u),h*sqrt(1-u*u),hue) for u in [.991,.68,.05,-.67,-.991]]
    mantle(a,bone,s,8,V(p),rot)

def pinion(a,bone,path,breadth,depth,style='main',axis=Z,steps=9,twist=0,shift=0):
    """A convex vane on a cubic spine, with a folded keel on both sides.
    The asymmetry and off-centre bands are visible even when the bird folds.
    """
    palette={
        'main':   ([3,5,7,7,6,5,4,3,13,14],[7,10,11,10,9,8,7,6,4,13]),
        'cover':  ([1,2,3,4,4,5,5,6,8,8],[4,5,7,8,9,9,10,10,10,9]),
        'dark':   ([1,2,3,3,4,4,5,6,6,5],[2,3,4,4,5,6,7,8,8,7]),
        'sun':    ([4,5,7,8,9,9,8,6,5,4],[8,9,10,11,11,11,11,10,8,6]),
        'tip':    ([7,9,10,9,8,6,5,4,13,14],[9,11,11,10,10,8,6,5,4,13]),
        'sash':   ([1,2,3,3,4,5,6,7,9,8],[2,3,4,5,5,7,9,10,10,9]),
        'brow':   ([2,2,2,3,4,4,5,6,7,9],[3,4,5,5,6,6,7,7,9,10]),
        'claw':   ([2,3,6,5,4,2,1,1,0,0],[4,6,7,7,6,4,3,2,1,0]),
        'hot':    ([9,11,11,10,9,8,8,7,6,5],[11,12,12,11,10,10,8,8,7,6])
    }
    strip,ridge=palette[style]
    points=[V(q) for q in path]
    long=style in ['tip','main','sun','hot'] and steps>=8
    ring0=None
    for j in range(steps+1):
        t=j/steps
        p=bez(*points,t)
        direction=(bez(*points,t+.001)-bez(*points,t-.001)).normalized()
        normal=Q(direction,twist*(t-.21))@axis
        side=normal.cross(direction).normalized()
        above=direction.cross(side).normalized()
        w=breadth*(.009+.79*sin(pi*t)**.699+.36*(1-t))
        d=depth*(.016+.81*sin(pi*t)**.56+.234*(1-t))
        m=side*w*shift*.17*sin(pi*t)
        b=bone(t) if callable(bone) else bone
        # The two faces of the feather carry a narrow bevel and a raised shaft.
        coords=[(-1,-.04),(-.579,.561),(-.109,.974),(.012,1.103),(.761,.351),(1,0),(.054,-.714),(-.51,-.47)]
        if not long:coords=[(-1,0),(-.13,.97),(.79,.42),(1,0),(0,-.766)]
        ring=[a.p(p+m+side*(w*x)+above*(d*y),b) for x,y in coords]
        if ring0 is None:a.face(ring[::-1],strip[0])
        else:
            k=min(9,int(t*9.999))
            c=strip[k];hot=ridge[k]
            shade=c if c>=13 else min(12,max(1,c-1))
            dim=shade if c>=13 else max(1,c-2)
            band=[shade,c,hot,min(12,c+1) if c<12 else c,hot,c,shade,dim] if long else [shade,c,hot,shade,dim]
            if style=='main' and t>.9:band[0]=band[6]=ROSE
            for i,col in enumerate(band):
                v=(i+1)%len(ring)
                ids=[ring0[i],ring[i],ring[v],ring0[v]]
                if long and i in (0,1,3,5) and j not in (1,steps):
                    if (i+j)%2==0:ids=ids[1:]+ids[:1]
                    a.face(ids[:3],col)
                    a.face([ids[0],ids[2],ids[3]],min(11,col+1) if col<12 else col)
                else:a.face(ids,col)
        ring0=ring
    a.face(ring0,strip[-1])


def body(a):
    a.bone('Heart',(0,0,0))
    a.bone('Throat',(0,-.17,.094),'Heart')
    a.bone('Crown',(0,-.448,.195),'Throat')
    def neck(y):
        if y>-.37:return ('Heart','Throat',smooth((-.15-y)/.217))
        return ('Throat','Crown',smooth((-.37-y)/.183))
    mantle(a,neck,[
        (.538,-.009,.026,.034,[2,3,4,5]),
        (.345,-.035,.112,.117,[3,4,5,4]),
        (.136,-.016,.181,.183,[4,5,7,5]),
        (-.031,.003,.218,.221,[6,8,7,5]),
        (-.152,.027,.221,.243,[8,9,7,6]),
        (-.267,.067,.196,.222,[10,11,8,7]),
        (-.338,.106,.157,.181,[9,10,7,6]),
        (-.419,.152,.122,.138,[8,8,5,4]),
        (-.518,.189,.127,.121,[6,5,4,4]),
        (-.601,.207,.06,.062,[6,5,5,6])],18)
    mantle(a,'Crown',[
        (-.37,.19,.021,.022,2),(-.425,.19,.128,.116,[3,5,6,7]),
        (-.496,.201,.166,.144,[4,3,5,7]),(-.568,.201,.165,.161,[4,2,4,8]),
        (-.631,.208,.152,.141,[4,2,3,9]),(-.679,.211,.12,.099,[5,3,4,10]),
        (-.712,.209,.071,.061,[4,5,7,10]),(-.719,.21,.019,.016,8)],14)
    # Hooked, warm upper mandible with a dark seam to the lower beak.
    mantle(a,'Crown',[
        (-.636,.187,.055,.034,3),(-.674,.179,.086,.07,[1,5,8,10]),
        (-.732,.169,.073,.064,[2,5,8,10]),(-.793,.152,.047,.05,[3,6,8,9]),
        (-.833,.126,.024,.035,[3,6,8,9]),(-.851,.092,.012,.021,[3,5,7,8]),
        (-.858,.058,.002,.003,[2,4,5,7])],10)
    mantle(a,'Crown',[
        (-.641,.126,.061,.031,3),(-.692,.113,.064,.023,[3,6,5,1]),
        (-.765,.11,.035,.017,[4,7,3,1]),(-.823,.103,.003,.007,[5,5,3,2])],8)
    for s in [-1,1]:
        turn=Q(Z,s*.774)@Q(Y,-s*.397)@Q(X,-.089)
        p=V((s*.106,-.654,.238))
        pebble(a,'Crown',p,(.098,.033,.062),[1,0,0,1],turn)
        v=turn@(-Y)
        pebble(a,'Crown',p+v*.025,(.059,.016,.028),[6,10,10,7],turn)
        pebble(a,'Crown',p+v*.038,(.042,.009,.021),[10,12,12,11],turn)
        pebble(a,'Crown',p+v*.047-X*s*.004,(.009,.003,.016),LIGHT,turn)
        pebble(a,'Crown',V((s*.069,-.734,.185)),(.018,.006,.008),SMOKE,Q(Z,s*1.155)@Q(Y,-s*.28))
        pinion(a,'Crown',[(s*.028,-.713,.249),(s*.076,-.714,.304),(s*.146,-.638,.316),(s*.219,-.473,.357)],
               .036,.028,'brow',V((s*.51,-.881,.5)),7)
        pinion(a,'Crown',[(s*.068,-.689,.165),(s*.118,-.678,.14),(s*.159,-.614,.165),(s*.242,-.48,.208)],
               .041,.022,'dark',V((s*.74,-.792,0)),7)
        pinion(a,'Crown',[(s*.087,-.661,.141),(s*.11,-.618,.121),(s*.146,-.511,.129),(s*.206,-.387,.093)],
               .037,.022,'cover',V((s*.849,-.513,0)),7)
    a.finish('01 • Маска, клюв и грудка')
    # A central flame and two flaring rows of side crests.
    for i in range(-2,3):
        q=abs(i);s=-1 if i<0 else 1
        root=V((i*.053,-.653+.045*q,.287-.027*q))
        plume=a.bone('Crest.'+str(i+3),root,'Crown','crest',i)
        path=[root,root+V((i*.022,.119,.335-.069*q)),
              (i*.172,-.361+.023*q,.417-.087*q),(i*.138,-.061-.093*q,.635-.076*q)]
        pinion(a,plume,path,.074-.009*q,.052-.004*q,'tip' if q else 'sun',
               V((i*.31,0,1)),11,(-.59 if i<0 else .59),i)
        if q<2:
            later=[V(t)+V((s*.039,.019,-.046)) for t in path]
            later[-1].x+=s*.042;later[-1].z-=.113
            pinion(a,plume,later,.05,.053,'main',V((s*.4,0,1)),8,.31*s)
    a.finish('02 • Пять языков венца')
    for s in [-1,1]:
        # Scapulars sweep back over the shoulders, small plates protect the crop.
        for j in range(5):
            root=V((s*.064,-.386+j*.126,.157-j*.015))
            end=V((s*(.146+.027*cos(j*1.1)),root.y+.317,root.z+.065-.014*j))
            pinion(a,'Heart' if j>0 else 'Throat',[root,root+Y*.077+Z*.156,
                end-Y*.094+Z*.021,end],.079,.044,'cover' if j%2==0 else 'sash',Z,7,.25*s)
        for j in range(4):
            root=V((s*(.093+j*.025),-.394+j*.061,.141-j*.047))
            end=root+V((s*(.187-.029*j),.264,-.087-.028*j))
            pinion(a,'Heart' if j>0 else 'Throat',[root,root+V((s*.091,.02,-.053)),
                end-Y*.141,end],.069,.035,'cover' if j<2 else 'sun',V((s,0,-.3)),7,.32*s)
    for i in range(-2,3):
        root=V((i*.049,-.34,.097-.01*abs(i)))
        end=V((i*.067,-.01,-.275+.019*i*i))
        pinion(a,'Heart',[root,(i*.074,-.39,-.059),(i*.086,-.207,-.265),end],
               .056,.031,'hot' if i==0 else 'sun',V((0,-1,-1)),7)
    for i in range(5):
        y=-.388+.139*i
        pinion(a,'Heart' if i>0 else 'Throat',[(0,y,.169-.011*i),
               (0,y+.045,.314-.022*i),(0,y+.171,.246-.026*i),(0,y+.293,.277-.034*i)],
               .084,.049,'sun' if i in (0,1) else 'cover',Z,7)
    a.finish('03 • Чешуйки на спине и зобе')
    for s in [-1,1]:
        hip=V((s*.101,.123,-.115))
        shin=a.bone('Leg.'+('L' if s<0 else 'R'),hip,'Heart','leg',s)
        pinion(a,shin,[hip,(s*.123,.178,-.203),(s*.161,.29,-.213),(s*.196,.39,-.221)],
               .058,.06,'dark',Z,6)
        for j in range(3):
            loc=V((s*(.16+.014*j),.279+.048*j,-.207-.007*j))
            pebble(a,shin,loc,(.028,.051,.024),[2,4,6,7])
        for i in range(-1,2):
            at=V((s*.194,.369,-.218))
            pinion(a,shin,[at,(s*.212+i*.061,.454,-.247),
                (s*.19+i*.069,.589-.03*abs(i),-.223),(s*.202+i*.041,.536,-.322+.027*abs(i))],
                .019,.022,'claw',X,8)
    a.finish('04 • Подобранные лапы и когти')


def wing(a,s):
    id='L' if s<0 else 'R'
    def v(x,y,z):return V((s*x,y,z))
    p=v(.139,-.143,.107)
    elbow=v(.512,-.186,.155)
    wrist=v(.926,-.212,.271)
    shoulder=a.bone('Shoulder.'+id,p,'Heart','shoulder',s)
    forearm=a.bone('Elbow.'+id,elbow,shoulder,'elbow',s)
    hand=a.bone('Carpal.'+id,wrist,forearm,'hand',s)
    pinion(a,shoulder,[p-v(.031,0,0),v(.236,-.189,.109),v(.465,-.208,.19),elbow+v(.16,0,.026)],
        .154,.097,'cover',Z,9)
    pinion(a,forearm,[elbow-v(.16,0,.026),v(.644,-.211,.219),v(.85,-.278,.206),wrist+v(.157,0,.027)],
        .123,.071,'cover',Z,9)
    pinion(a,hand,[wrist-v(.117,-.01,.026),v(1.038,-.32,.37),v(1.221,-.241,.351),v(1.343,-.208,.384)],
        .102,.064,'sun',Z,8)
    # Support the fan through the full bend of the elbow and wrist. Feather
    # roots stay buried in this flexible inner surface even on the upstroke.
    last=None
    for j in range(13):
        u=j/12
        x=.144+.962*u
        base=.078+.186*u
        root=-.188-.071*u
        end=.257+.151*sin(pi*u)-.116*u
        link=(shoulder,forearm,smooth((x-.298)/.339)) if x<.663 else (forearm,hand,smooth((x-.663)/.38))
        ring=[]
        for t,h in [(0,0),(.21,.059),(.56,.037),(.96,-.035),(.84,-.081),(.36,-.091),(.074,-.041)]:
            p=v(x,mix(root,end,t),base+h)
            ring.append(a.p(p,link))
        if last:
            for k,ink in enumerate([RUST,RED,RUST,FIRE,RUST,RED,ORANGE]):
                nxt=(k+1)%len(ring)
                a.face([last[k],ring[k],ring[nxt],last[nxt]],ink)
        else:a.face(ring[::-1],RED)
        last=ring
    a.face(last,RED)
    # The elbow membrane follows two bones. Short, split coverts on both sides
    # keep the quills nested inside it right through reversal of the downstroke.
    for side in (1,-1):
        for j in range(12):
            u=(j+.21)/11.48
            x=.143+.932*u
            link=(shoulder,forearm,smooth((x-.298)/.339)) if x<.663 else (forearm,hand,smooth((x-.663)/.38))
            start=v(x,-.123-.071*u,.082+.186*u+.055*side)
            reach=.531+.162*sin(u*pi)-.121*u
            end=start+v(.072+.064*u,reach,.014+side*.031-.051*u)
            c1=start+v(.013,.218,side*.091)
            c2=end+v(-.013,-.118,side*.072)
            pinion(a,link,[start,c1,c2,end],.103,.04,'cover' if j%3 else 'sun',
                Z*side,7,side*s*.081,s*(1 if j%2==0 else .19))
    # Downward fan and forward crescent. Each free tip has its own delay.
    points=[(1.824,-.423,.693),(1.924,-.078,.527),(1.925,.219,.372),
            (1.842,.528,.248),(1.683,.728,.144),(1.501,.893,.062),
            (1.316,1.015,-.016),(1.097,1.058,-.082),(.885,1.057,-.126)]
    for j,end in enumerate(points):
        u=j/8
        root=v(.971-.303*u,-.223+.118*u,.298-.09*u)
        bind=hand if j<6 else forearm
        b=a.bone('Primary.%s.%02d'%(id,j+1),root,bind,'primary',s*(j+1))
        goal=v(*end)
        if j in (0,3,6):a.tips.append((b,goal))
        axis=goal-root
        curve=v(-.037+.134*u,.121-.27*u,-.191+.012*j)
        c1=root+axis*.41+v(.118,-.119,-.005)
        c2=root+axis*.774+curve
        pinion(a,b,[root,c1,c2,goal],.128-.029*u,.035+.013*(1-u),'main',Z,12,s*(u*.61-.361),s)
        # One protruding slip splits the tip rather than forming a sawtooth texture.
        if j<7:
            t=bez(root,c1,c2,goal,.45)
            end2=bez(root,c1,c2,goal,.861)+v(.039,-.041,-.047)
            pinion(a,b,[t,t+axis*.17,c2-v(.013,.029,0),end2],.062,.026,'tip',Z,7,.21*s)
    for j in range(7):
        u=j/6
        root=v(.631-.464*u,-.191+.126*u,.212-.122*u)
        b=a.bone('Secondary.%s.%02d'%(id,j+1),root,forearm if j<2 else shoulder,'secondary',s*(j+1))
        end=v(.826-.636*u,.978-.297*u,-.164-.061*sin(pi*u))
        c1=root+v(.114,.351,.135)
        c2=end+v(.089,-.238,-.043)
        pinion(a,b,[root,c1,c2,end],.126-.041*u,.046,'main' if j<5 else 'cover',Z,10,.261*s,s)
    a.finish('05 • Маховые '+id)
    for row in range(3):
        n=[12,10,9][row]
        for j in range(n):
            u=j/(n-1)
            x=.169+.846*u
            root=v(x,-.143-.077*u,.146+.16*u)
            owner=shoulder if x<.437 else forearm if x<.752 else hand
            b=a.bone('Covert.%s.%d.%02d'%(id,row+1,j+1),root,owner,'covert',s*(u+1+row*.2))
            arc=.67*u**1.79
            reach=(.381+.394*sin(u*1.987))*(1-row*.253)
            y=mix(1,.217,arc*1.4)
            end=root+v((.13+arc)*reach,y*reach,
                -.087+.143*u+row*.07-.091*cos(u*2.39))
            curv=v(.043+.035*u,-.018,.126+.034*row)
            c1=root.lerp(end,.332)+curv
            c2=root.lerp(end,.77)+curv*.45
            pinion(a,b,[root,c1,c2,end],(.101+.035*u)*(1-.075*row),.056 if row==1 else .043,
                ['sun','dark','cover'][row],Z,7,.47*s,s)
            if row==1:
                under=root-v(0,0,.074)
                pinion(a,b,[under,c1-v(0,0,.234),c2-v(0,0,.174),end-v(0,.044,.059)],
                    .111,.042,'sash' if j%3!=0 else 'sun',-Z,6,.138*s,s)
    a.finish('06 • Кроющие '+id)
    for j in range(9):
        u=j/8
        x=.164+.907*u
        root=v(x,-.187-.093*u,.141+.158*u)
        b=shoulder if x<.465 else forearm if x<.809 else hand
        end=root+v(.219+.049*u,-.079,.138+.078*u)
        pinion(a,b,[root,root+v(.053,-.131,.047),end+v(-.039,.021,-.077),end],
            .072,.04,'sun' if j%3 else 'cover',V((0,-1,.3)),7,.136*s)
    a.finish('07 • Золотая кромка '+id)

def tail(a):
    for i in [-2,-1,0,1,2]:
        d=abs(i);s=-1 if i<0 else 1
        root=V((.042*i,.282,-.014))
        end=V((i*.386,2.526-.495*d,.138-.184*d))
        if i==0:end.x=-.096
        bend1=V((i*.081,.861,-.271+.031*d))
        bend2=V((.229+.238*i,1.551-.155*d,.35-.064*d))
        if i<0:bend2.x=-.451
        ids=[]
        for j in range(7):
            p=bez(root,bend1,bend2,end,j/7)
            parent='Heart' if j==0 else ids[-1]
            ids.append(a.bone('Train.%02d.%02d'%(i+3,j+1),p,parent,'tail',(i,j)))
        def bind(u):
            slot=min(5,int(u*7))
            return (ids[slot],ids[slot+1],smooth(u*7-slot))
        pinion(a,bind,[root,bend1,bend2,end],.16-.037*d,.063-.012*d,
            'sun' if i==0 else 'tip',Z,23,.50*s,s)
        # Slender, twisting outer tongue follows the same weighted spine.
        if d<2:
            q=end+V((s*.18,-.106,-.163))
            pinion(a,bind,[root+X*s*.041,bend1+X*s*.12-Z*.117,bend2+X*s*.081,q],
                .069,.041,'main',Z,19,-.71*s)
            pinion(a,ids[-1],[end-Y*.374+V((-.156*s,0,.019)),end-Y*.147,
                end+V((.113*s,.19,.012)),end+V((.206*s,.228,.201))],
                .069,.034,'tip',Z,8,-.72*s)
    a.finish('08 • Длинный огненный шлейф')


# Flight score. Anticipation, contact and recovery are held in seconds by
# the game, only the number of frames between launch and contact changes.
SCORE={
 'body':[(12,-8),(20,-23),(27,-16),(30,-7),(35,5),(42,-5),(48,6),(52,8),(54,3),(58,-29),(63,-46),(70,-56)],
 'rise':[(12,0),(21,.017),(28,.091),(31,.061),(36,-.036),(41,.084),(48,-.042),(54,.021),(59,.188),(64,.356),(71,.424)],
 'shoulder':[(12,-24),(19,5),(25,33),(29,44),(31,31),(36,-23),(42,34),(48,-19),(53,18),(57,37),(62,8),(69,-21)],
 'elbow':[(12,52),(18,35),(22,7),(28,12),(30,14),(34,-30),(39,-6),(43,16),(49,-21),(55,6),(58,-14),(62,14)],
 'hand':[(12,-67),(19,-23),(25,-11),(29,-31),(34,21),(37,-29),(41,-26),(45,27),(50,-25),(54,-21),(58,-8),(61,15)],
 'fold':[(12,69),(21,31),(27,14),(30,3),(36,-6),(42,9),(47,-6),(53,5),(57,-9),(63,-21)],
 'gaze':[(12,19),(23,-11),(31,4),(36,9),(42,-7),(49,7),(54,11),(60,-6),(65,-17)]
}
def q(a,x):return Q(a,radians(x))
def act(key,role,seed,f):
    angle=lambda x,lag=0:lerp(SCORE[x],f-lag)
    s=-1 if isinstance(seed,(int,float)) and seed<0 else 1
    pulse=smooth((f-12)/9)
    wave=0 if BLOCK else sin((f-22)*tau/12)
    z=V((0,0,0))
    if role=='Heart':
        z.z=angle('rise')
        return z,q(Y,wave*4.144)@q(X,angle('body'))
    if role=='Throat':return z,q(X,angle('gaze')*.43-.47*angle('body'))
    if role=='Crown':return z,q(X,angle('gaze')*.37-.31*angle('body'))@q(Z,3*wave)
    if role=='crest':
        t=0 if BLOCK else sin((f-2*seed)*.472)
        return z,q(X,t*8)@q(Y,t*6)
    if role=='leg':return z,q(X,14+angle('body')*.421-wave*8)
    if role=='shoulder':
        return z,q(Z,s*angle('fold')*.36)@q(Y,-s*angle('shoulder'))@q(X,angle('shoulder')*.21)
    if role=='elbow':
        return z,q(Z,-s*angle('fold')*.42)@q(Y,-s*angle('elbow'))@q(X,angle('elbow')*.31)
    if role=='hand':
        return z,q(Z,s*angle('fold')*.86)@q(Y,-s*angle('hand'))@q(X,angle('hand')*.27)
    if role in ('primary','secondary','covert'):
        delay=abs(seed)*.23
        weight=.38 if role=='covert' else .48 if role=='secondary' else 1
        t=0 if BLOCK else sin((f-1.42-delay)*.52)
        return z,q(X,weight*(t*12-3))@q(Y,s*weight*(t*8+4))@q(Z,s*.047*angle('fold')*delay)
    if role=='tail':
        index,j=seed
        if BLOCK:return z,q(X,-angle('body')*.104)
        phi=f*.416-j*.84+.72*index
        back=-angle('body')*(.376 if j==0 else .058)
        return z,q(X,back+(9.1+j*.74)*sin(phi))@q(Z,6.11*cos(phi*.851+index))
    return z,Q()

def poses(a,f):
    result={}
    for key,(p,parent,role,seed) in a.bones.items():
        z,rot=act(key,role,seed,f)
        d=M.Translation(p+z)@rot.to_matrix().to_4x4()@M.Translation(-p)
        result[key]=result[parent]@d if parent else d
    return result

def scatter(a,f,impact):
    pose=poses(a,f)
    for i,(key,(p,parent,role,seed)) in enumerate(a.bones.items()):
        detached=role in ('primary','secondary','covert')
        if not detached:
            k=1-.999*smooth((f-60)/13)
            pose[key]=M.Translation((0,.026,.29))@M.Scale(k,4)@M.Translation((0,-.026,-.29))@pose[key]
            continue
        age=f-59
        s=-1 if seed<0 else 1
        t=sat(age/(19+14*abs(cos(i*34.167))))
        origin=impact[key]@p
        scale=1-.997*smooth(t)
        fly=V((s*(.343+1.184*abs(sin(i*12.761))),.37+.769*sin(43.044*i),.39+1.279*cos(i*67.261)))
        delta=fly*(1.691*t-.691*t*t)+V((0,.646*t,.751*t-1.913*t*t))
        turn=q(Z,s*176*t)@q(X,263*t*cos(i*8.179))@q(Y,s*162*t)
        pose[key]=M.Translation(origin+delta)@turn.to_matrix().to_4x4()@M.Scale(scale,4)@M.Translation(-origin)@impact[key]
    return pose

def frames(a):
    arm=a.arm
    scene=bpy.context.scene
    scene.frame_start=0;scene.frame_end=93;scene.render.fps=60
    for i,title in [(0,'Чаша'),(12,'Сборка'),(23,'Крылья'),(30,'Выпуск'),(36,'Мах'),(42,'Подхват'),
                    (48,'Ускорение'),(54,'Столкновение'),(59,'Веер'),(68,'Отрыв пера'),(87,'Угли')]:
        scene.timeline_markers.new(title,frame=i)
    impact=poses(a,59)
    keyframes=[0,12,19,24,29,30,36,42,48,54,59,68,76,93] if BLOCK else [0]+list(range(12,94))
    binding={key:b.bone.matrix_local.copy() for key,b in arm.pose.bones.items()}
    for f in keyframes:
        layer=poses(a,f) if f<=59 else scatter(a,f,impact)
        for key,(p,parent,role,seed) in a.bones.items():
            b=arm.pose.bones[key]
            local=binding[key].inverted()@(layer[parent].inverted() if parent else I)@layer[key]@binding[key]
            b.matrix_basis=local
            for attr in ['rotation_quaternion','location','scale']:
                b.keyframe_insert(data_path=attr,frame=f,group=key)
    action=arm.animation_data.action
    for layer in action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                for curve in bag.fcurves:
                    for p in curve.keyframe_points:p.interpolation='CONSTANT' if BLOCK else 'LINEAR'
    # Size belongs to the stage (distance and camera scale), not the deforming rig.
    for f,s in [(0,.001),(12,.014),(22,.092),(30,.165),(37,.856),(41,1),(54,1),(93,1)]:
        arm.scale=(s,s,s);arm.keyframe_insert(data_path='scale',frame=f,group='Аппарат')
    scene.frame_set(53)
    return action


C=M(((1,0,0,0),(0,0,1,0),(0,-1,0,0),(0,0,0,1)))
def publish(a):
    flat=bytearray()
    indices=[];seen={}
    for obj in a.objects:
        me=obj.data
        links=[]
        for v in me.vertices:
            groups=[(a.ids[obj.vertex_groups[g.group].name],g.weight) for g in v.groups if g.weight>.00001]
            if len(groups)==1:groups.append((0,0.0))
            assert len(groups)==2 and abs(sum(g[1] for g in groups)-1)<.0002
            links.append((groups[0][0],groups[1][0],int(.5+groups[1][1]*255)))
        me.calc_loop_triangles()
        for t in me.loop_triangles:
            for v in t.vertices:
                index=t.material_index
                key=(obj.name,v,index)
                if key not in seen:
                    seen[key]=len(seen)
                    pos=(C@me.vertices[v].co)
                    flat.extend(struct.pack('<3f3sBBB',*pos,bytes.fromhex(P[index]),*links[v]))
                indices.append(seen[key])
    assert len(seen)<65535 and len(a.ids)<=168 and len(indices)%3==0
    data=bytearray(struct.pack('<6I',0x124e5553,len(seen),len(indices),len(a.ids),12,93))
    data.extend(flat);data.extend(struct.pack('<'+'H'*len(indices),*indices))
    scene=bpy.context.scene
    invs={b.name:b.matrix_local.inverted() for b in a.arm.data.bones}
    for f in range(12,94):
        scene.frame_set(f)
        for label in a.ids:
            mat=C@a.arm.pose.bones[label].matrix@invs[label]@C.inverted()
            p,r,s=mat.decompose()
            assert s.x>0 and max(s)-min(s)<.0017 and p.length<11,(f,label,p,s)
            data.extend(struct.pack('<8f',*p,r.x,r.y,r.z,r.w,s.x))
    assert len(a.tips)==6
    for name,p in a.tips:data.extend(struct.pack('<I3f',a.ids[name],*(C@p)))
    destination=ROOT/'Unity'/'Assets'/'Resources'/'Fire'/'Solar.bytes'
    destination.write_bytes(gzip.compress(data,compresslevel=7,mtime=0))
    print('WORKSHOP SOLAR',len(a.ids),'joints',len(seen),'points',len(indices)//3,'triangles',len(data),'bytes',flush=True)

def gallery(a):
    scene=bpy.context.scene
    presentation=bpy.data.scenes.new('Контроль силуэта')
    cam=bpy.data.cameras.new('Лист')
    eye=bpy.data.objects.new('Вид',cam)
    cam.type='ORTHO';cam.ortho_scale=8.86
    presentation.collection.objects.link(eye)
    presentation.camera=eye
    eye.location=(0,-12,0)
    eye.rotation_euler=Q(X,pi/2).to_euler()
    presentation.world=bpy.data.worlds.new('Глубокая синева')
    presentation.world.color=(.0037,.0086,.0251)
    presentation.render.engine='BLENDER_WORKBENCH'
    presentation.display.shading.color_type='MATERIAL'
    presentation.display.shading.light='FLAT'
    presentation.display.shading.show_specular_highlight=False
    presentation.display.shading.background_type='WORLD'
    presentation.view_settings.view_transform='Standard'
    presentation.render.resolution_x=1760;presentation.render.resolution_y=1180
    presentation.render.resolution_percentage=100
    presentation.render.image_settings.file_format='PNG'
    ideas=[
        (53,-2.16,1.36,0,-12,1.07),
        (42,2.13,1.124,-36,23,.899),
        (48,-2.19,-1.62,87,-6,1.088),
        (41,2.14,-1.726,180,44,.986)]
    if BLOCK:ideas=[(30,-2.18,1.139,23,-25,1.018),(36,2.16,1.631,-17,-15,1),(54,-2.174,-1.476,0,-12,1),(59,2.18,-1.6,179,-23,.941)]
    for f,x,z,yaw,pitch,size in ideas:
        scene.frame_set(f)
        dg=bpy.context.evaluated_depsgraph_get()
        base=M.Translation((x,0,z))@M.Rotation(radians(pitch),4,'X')@M.Rotation(radians(yaw),4,'Z')@M.Scale(size,4)
        gallery_objects=[]
        for piece in a.objects:
            evald=piece.evaluated_get(dg)
            geom=bpy.data.meshes.new_from_object(evald)
            obj=bpy.data.objects.new(piece.name+str(f),geom)
            presentation.collection.objects.link(obj)
            gallery_objects.append(obj)
        views=[base@p.co for obj in gallery_objects for p in obj.data.vertices]
        x0=min(p.x for p in views);x1=max(p.x for p in views)
        z0=min(p.z for p in views);z1=max(p.z for p in views)
        k=min(4.14/(x1-x0),2.741/(z1-z0),1.167)
        frame=M.Translation((2.179*(1 if x>0 else -1),0,1.468*(1 if z>0 else -1)))
        center=M.Translation((-(x0+x1)/2,0,-(z0+z1)/2))
        for obj in gallery_objects:obj.matrix_world=frame@M.Scale(k,4)@center@base
    presentation.render.filepath=str(OUT/('Flock.png' if BLOCK else 'Solar.png'))
    bpy.ops.render.render(scene=presentation.name,write_still=True)

def main():
    read_guides()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version=0
    bpy.context.preferences.filepaths.file_preview_type='NONE'
    rgb();a=Skin()
    body(a);wing(a,-1);wing(a,1);tail(a)
    arm=a.rig()
    action=frames(a)
    action.name='Феникс • Ключевые позы' if BLOCK else 'Феникс • Дыхание и удар'
    print('WORKSHOP Phoenix',len(a.ids),'joints',len(a.objects),'groups',flush=True)
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            space=area.spaces.active
            space.overlay.show_overlays=False
            space.shading.light='FLAT';space.shading.color_type='MATERIAL'
            region=space.region_3d
            region.view_distance=4.8;region.view_perspective='ORTHO'
            region.view_location=(0,.317,.011)
            region.view_rotation=q(Z,-33)@q(X,61)
    bpy.context.scene.view_settings.view_transform='Standard'
    bpy.context.scene.world=bpy.data.worlds.new('Сумерки')
    bpy.context.scene.world.color=(.0037,.0086,.0251)
    if not BLOCK:publish(a)
    bpy.context.scene.frame_set(54)
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT/('Flock.blend' if BLOCK else 'Solar.blend')),compress=True)
    gallery(a)

if __name__=='__main__':main()
