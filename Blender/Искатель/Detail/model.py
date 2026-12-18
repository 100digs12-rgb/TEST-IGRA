import bpy, math, random
from math import sin,cos,pi
from mathutils import Vector,Euler,Matrix
from collections import defaultdict
palette=dict(sun='ffad13',lit='ffcf39',shade='cc670b',dirt='834622',trim='502b4b',strap='392342',
             dark='19152b',ink='130e20',cyan='15eceb',glass='00899e',white='fffbe1',skin='db7844',
             nose='a84025',hair='361722',metal='b19a89',sole='251a35',cloth='623556',
             floor='283045',tile='313951',wall='192134',line='596887',pink='fc5087')
rng=random.Random(137)
mats={}
for k,h in palette.items():
    m=bpy.data.materials.new(k)
    m.diffuse_color=tuple((int(h[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
    m.roughness=.78
    if k in ['cyan','pink','lit']:
        m.use_nodes=True
        bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
        bs.inputs['Emission Color'].default_value=m.diffuse_color
        bs.inputs['Emission Strength'].default_value=.65
    mats[k]=m
parts=defaultdict(lambda:[[],[],[]])
def rings(rows,m,n=10,rot=(0,0,0),origin=(0,0,0),square=False):
    v,f,c=parts[part]
    base=len(v)
    matrix=Euler(rot).to_matrix()
    for j,(x,y,z,w,d) in enumerate(rows):
        for i in range(n):
            angle=2*pi*(i+.5)/n
            a,b=cos(angle),sin(angle)
            scale=max(abs(a),abs(b)) if square else cos(pi/n)
            v.append(matrix@Vector((x+w*a/scale,y+d*b/scale,z))+Vector(origin))
            if j:
                u=base+n*(j-1)+i
                t=base+n*(j-1)+(i+1)%n
                f.append((u,t,t+n,u+n))
                c.append(m if isinstance(m,str) else m[j-1])
    end=len(v)-n
    f.extend([tuple(reversed(range(base,base+n))),tuple(range(end,end+n))])
    c.extend([m,m] if isinstance(m,str) else [m[0],m[-1]])
def box(x,y,z,w,d,h,m,r=(0,0,0),bevel=0):
    b=min(w,d,h)*bevel
    levels=[(-h/2,b),(h/2,b)] if not b else [(-h/2,b),(-h/2+b,0),(h/2-b,0),(h/2,b)]
    rings([(0,0,a,w/2-q,d/2-q) for a,q in levels],m,4,r,(x,y,z),True)
def badge(x,y,z,size,back=False):
    for j,row in enumerate(['  +++  ',' +++++ ',' +x+x+ ','+++++++',' +xxx+ ','  +++  ',' ++ ++ ']):
        for i,k in enumerate(row):
            if k!=' ': box(x+(i-3)*size,y,z+(3-j)*size,size,.007,size,'cyan' if k=='+' else 'dark')
def scuffs(x,y,z,count):
    for _ in range(count):
        q=rng.choice([.009,.013,.018])
        box(x+rng.randrange(-3,4)*.012,y,z+rng.randrange(-3,4)*.012,q,.008,q,rng.choice(['shade','dirt','lit']))
bones={}
def start(name,pos,parent=None):
    global part
    part=name
    bones[name]=(pos,parent)
start('Hip',(0,0,.8))
rings([(0,0,.73,.182,.13),(0,0,.82,.215,.149),(0,0,.91,.20,.14)],'sun',12)
rings([(0,0,.847,.223,.16),(0,0,.921,.219,.156)],'strap',12)
box(0,-.165,.884,.1,.036,.075,'metal',bevel=.18)
box(0,-.187,.884,.064,.012,.044,'dark')
box(.204,-.096,.826,.139,.108,.16,'trim',bevel=.18)
box(.204,-.157,.859,.15,.036,.075,'cloth',bevel=.18)
box(.204,-.18,.85,.029,.01,.025,'lit')
start('Chest',(0,0,.895),'Hip')
rings([(0,0,.889,.18,.13),(0,0,.98,.193,.147),(0,0,1.16,.241,.156),(0,0,1.213,.21,.128),(0,0,1.25,.126,.118)],'sun',12)
box(0,-.154,1.075,.019,.016,.306,'shade')
box(0,-.171,1.194,.024,.021,.038,'metal')
for i in [-1,1]:
    for j in [-1,1]:
        box(.158*i,j*.115,1.096,.048,.057,.313,'strap',(0,i*.17,0),.16)
    box(i*.105,-.161,1.072,.125,.034,.117,'trim' if i==-1 else 'shade',bevel=.15)
    if i==1: box(.105,-.181,1.105,.119,.012,.032,'lit')
    box(i*.175,-.15,1.173,.066,.028,.052,'metal',bevel=.15)
    box(i*.175,-.165,1.173,.04,.01,.031,'strap')
badge(-.105,-.184,1.07,.014)
scuffs(.075,-.15,.975,17)
rings([(0,0,1.204,.14,.133),(0,0,1.29,.155,.145)],'lit',12)
start('Head',(0,0,1.255),'Chest')
rings([(0,.018,1.254,.149,.143),(0,.018,1.31,.255,.218),(0,.018,1.414,.304,.255),(0,.018,1.65,.24,.221),(0,.018,1.766,.173,.178),(0,.018,1.806,.093,.106)],['shade','sun','sun','sun','lit'],12)
# Raised hood opening and faceted face
def oval(y,z,w,h,depth,m,x=0,tilt=0,n=12):
    rings([(0,0,-depth*.5,w*.88,h*.88),(0,0,0,w,h),(0,0,depth*.5,w*.91,h*.91)],m,n,(pi/2,tilt,0),(x,y,z))
oval(-.182,1.486,.262,.212,.123,'cyan')
oval(-.205,1.479,.245,.201,.116,'shade')
oval(-.234,1.473,.234,.192,.099,'hair')
oval(-.266,1.457,.183,.154,.105,'skin')
for i in [-1,1]:
    for j in range(3): oval(-.277,1.401+j*.057,.046,.048,.058,'hair',i*(.183+.008*(j%2)),0,7)
    box(.083*i,-.323,1.479,.098,.021,.076,'white',bevel=.32)
    box(.071*i,-.337,1.479,.044,.013,.063,'hair',bevel=.32)
    box(.07*i,-.346,1.492,.013,.005,.014,'white')
    box(.084*i,-.341,1.53,.122,.016,.025,'hair',(0,-i*.34,0))
    for j in range(3): box(i*(.104+.014*j),-.322,1.425+.009*(j%2),.009,.009,.009,'nose')
oval(-.311,1.585,.042,.055,.039,'hair',-.025,.46,7)
oval(-.33,1.434,.025,.02,.042,'nose',n=4)
box(.011,-.325,1.384,.119,.018,.032,'hair',(0,-.18,0),.3)
box(.022,-.336,1.389,.086,.009,.016,'white',(0,-.18,0))
rings([(0,.016,1.577,.28,.251),(0,.016,1.64,.261,.243)],'strap',12)
rings([(0,.016,1.596,.278,.254),(0,.016,1.619,.271,.251)],'cyan',12)
box(0,-.274,1.688,.118,.069,.056,'strap')
for i in [-1,1]:
    for y,w,h,m in [(-.236,.127,.091,'dark'),(-.266,.106,.073,'glass'),(-.274,.09,.059,'cyan')]:
        oval(y,1.705,w,h,.086,m,.126*i,.25*i,8)
    box(.126*i-.031,-.322,1.731,.041,.009,.018,'white',(0,-.3,0))
    box(.126*i-.05,-.322,1.712,.016,.009,.012,'white')
badge(0,.274,1.421,.024,True)
for i,s in [(1,'L'),(-1,'R')]:
    x=.115*i
    start('Thigh'+s,(x,0,.8),'Hip')
    rings([(x,0,z,w,d) for z,w,d in [(.401,.088,.097),(.493,.109,.115),(.71,.117,.127),(.801,.098,.101)]],'sun')
    box(x+i*.09,-.026,.615,.06,.146,.17,'shade',bevel=.2)
    box(x+i*.105,-.026,.668,.05,.15,.065,'lit',bevel=.24)
    box(x,-.098,.464,.111,.044,.106,'dirt',bevel=.24)
    scuffs(x,-.12,.47,18)
    start('Shin'+s,(x,0,.45),'Thigh'+s)
    rings([(x,0,z,w,w) for z,w in [(.114,.077),(.19,.084),(.238,.105),(.277,.11),(.34,.103),(.427,.091)]],['dark','shade','cyan','sun','sun'])
    scuffs(x,-.106,.324,10)
    start('Boot'+s,(x,0,.10),'Shin'+s)
    box(x,-.036,.039,.2,.308,.076,'sole',bevel=.14)
    box(x,-.048,.101,.188,.281,.123,'strap',bevel=.29)
    box(x,.002,.146,.179,.176,.111,'dark',bevel=.2)
    for j in range(4): box(x,-.161+j*.075,.019,.205,.045,.038,'ink')
    x=i*.28
    start('Arm'+s,(x,0,1.161),'Chest')
    rings([(x,0,z,w,w) for z,w in [(.857,.072),(.96,.091),(1.009,.094),(1.052,.096),(1.16,.107),(1.215,.066)]],['shade','sun','cyan','sun','sun'])
    scuffs(x,-.103,1.109,13)
    start('Sleeve'+s,(x,0,.879),'Arm'+s)
    rings([(x,0,z,w,w) for z,w in [(.611,.069),(.672,.076),(.7,.077),(.78,.087),(.893,.074)]],['dark','shade','sun','sun'])
    scuffs(x,-.086,.764,11)
    start('Hand'+s,(x,0,.625),'Sleeve'+s)
    box(x,0,.579,.117,.128,.124,'trim',bevel=.26)
    for j in range(4):
        box(x,-.048+j*.032,.513+.007*abs(j-1),.093,.031,.081,'strap',(.08,.27*i,0),.25)
    box(x-.056*i,-.045,.56,.056,.06,.097,'cloth',(.41,0,0),.22)
