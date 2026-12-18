"""Reusable complete item meshes. No weapons. Origin is the support plane."""
from models.ornament import *
from random import Random
from itertools import combinations
from functools import lru_cache

def food(a,at,r,seed=10):
    with a.bind(at):
        rng=Random(seed)
        a.cyl((0,0,0),r,r*.092,'Brew',20,r*.014)
        for i in range(24):
            q=i*2.3999
            rr=r*sqrt((i+.5)/24)*.87
            x,y=rr*cos(q),rr*sin(q)
            if i%5==1:
                a.orb((x,y,r*.053),(r*.134,r*.145,r*.104),'Sand',9,4)
                a.cyl((x,y-.027*r,r*.107),.045*r,r*.089,'Ivory',7)
            elif i%3==0:
                a.box((x,y,r*.049),(.236*r,.149*r,.109*r),'Squash' if i%2 else 'Crimson',.013*r,Rz(q)@Rx(.193))
            else:
                a.orb((x,y,r*.059),(.07*r,.062*r,.053*r),'Herb' if i%2 else 'Wax',7,4)
        for q in circle(6):
            with a.bind((.043*r,-.026*r,.105*r),Rz(q)):
                a.orb((0,.128*r,.03*r),(.067*r,.187*r,.036*r),'Pea' if q>3 else 'Herb',6,4,Rx(.263))
def bowl(a,i,full=True):
    r=L['radii'][i]
    a.lathe((0,0,0),[(r*x,r*z) for x,z in [(.617,0),(.66,.079),(.66,.138),(.806,.317),(.924,.681),(.988,.727),(1,.863),(.954,.923),(.832,.923),(.802,.819),(.703,.429),(.565,.243)]],'Oak',16)
    a.lathe((0,0,0),[(.812*r,.327*r),(.914*r,.343*r),(.953*r,.552*r),(.866*r,.579*r)],'Brassy',16,loop=True)
    for q in circle(12):
        with a.bind((0,0,0),Rz(q)):
            a.bolt((0,-.934*r,.448*r),.045*r,'Gilt')
            a.tube([(.129*r,-.649*r,.182*r),(.166*r,-.793*r,.306*r)],.009*r,'Bark',4)
    shield(a,(0,-.961*r,.455*r),.235*r)
    if full:food(a,(0,0,.801*r),.812*r)

def bottle(a,i,cork=True,level=1):
    m='Liquid'+str(i)
    a.lathe((0,0,0),[(.056,0),(.075,.011),(.112,.049),(.127,.118),(.121,.174),(.098,.207),(.071,.23),(.037,.248),(.033,.339),(.047,.354),(.048,.383),(.031,.393),(.026,.378),(.026,.335),(.031,.249),(.08,.209),(.105,.18),(.116,.115),(.094,.052),(.04,.021)],'Glass',14)
    for z,r,h in [(.349,.042,.012),(.38,.048,.009),(.012,.068,.011)]:
        a.cyl((0,0,z),r,h,'Gilt' if z>.34 else 'Silver',14,h*.283)
    a.hoop((0,0,.186),.115,.003,'Frost',14,5,I)
    for s in [-1,1]:
        a.tube([(s*x,y,z) for x,y,z in [(.016,-.03,.333),(.021,-.031,.252),(.064,-.048,.226),(.085,-.067,.189)]],[.003,.003,.004,.002],'Frost',5)
        for q in [0,1.58,3.14159,4.71]:
            with a.bind((0,0,0),Rz(q)):
                a.tube([(s*x,y,z) for x,y,z in [(.093,-.061,.193),(.111,-.062,.155),(.11,-.06,.097),(.093,-.06,.044)]],[.004,.003,.002,.001],'Frost',4)
    if level:juice(a,i,level)
    if cork:stopper(a,(0,0,.389))
def juice(a,i,level=1.):
    m='Liquid'+str(i)
    a.lathe((0,0,.017),[(.046,0),(.095,.032*level),(.115,.093*level),(.111,.145*level),(.105,.166*level)],m,14)
    a.cyl((0,0,.183*level),.107,.005,m,16)
    for u,v,w in [(.029,.092,.012),(-.038,.133,.008),(-.014,.078,.007),(.015,.149,.006)]:
        if v<level*.18:a.hoop((u,-.112,v),w,.0018,'Frost',8,4)
def stopper(a,p):
    a.lathe(p,[(.023,-.026),(.034,.009),(.036,.029),(.029,.034)],'Honey',10)

def charm(a,i):
    a.lathe((0,0,0),[(.147,0),(.159,.019),(.148,.058),(.127,.073)],'Gunmetal',10)
    for z,r in [(.009,.151),(.059,.148)]:a.hoop((0,0,z),r,.009,'Gilt',10,5,I)
    for q in circle(8):
        a.orb((.153*cos(q),.153*sin(q),.033),.013,'Brassy',7,4)
    if i==0:
        t=[radians(142+j*256/16) for j in range(17)]
        a.tube([(.15*cos(q),0,.273+.154*sin(q)) for q in t],.037,'Gilt',8)
        for j in [0,-1]:
            q=t[j];a.box((.15*cos(q),0,.273+.154*sin(q)),(.068,.095,.07),'Edge',.009,Ry(pi*.5-q))
        for q in t[1::2]:a.bolt((.152*cos(q),-.038,.274+.153*sin(q)),.013,'Burnish')
        for q in circle(4):
            with a.bind((0,-.006,.266),Ry(q)):
                for s in (-1,1):a.orb((s*.019,-.034,.046),(.029,.022,.053),'Leaf' if s>0 else 'Pea',8,6,Ry(s*.381))
        a.tube([(0,-.016,.26),(.027,-.022,.19),(.007,-.023,.133)],.008,'Herb')
    elif i==1:
        skull(a,(0,-.004,.231),.147,'Ruby','LED')
        for s in (-1,1):
            a.tube([(s*x,0,z) for x,z in [(.078,.279),(.148,.336),(.157,.379),(.133,.418),(.089,.464)]],[.048,.047,.034,.023,.003],'Blood',7)
            a.tube([(s*.043,-.102,.241),(s*.13,-.079,.282)],[.016,.024],'Blood')
        a.tube([(x,y,z) for x,y,z in [(.035,-.044,.383),(-.021,-.084,.336),(.019,-.092,.324),(-.018,-.092,.288),(.003,-.101,.246)]],.006,'Glow',5)
    else:
        for scale,m,y in [(1,'Gilt',0),(.854,'Gunmetal',-.034)]:
            a.profile([(x*scale,z*scale) for x,z in [(0,.211),(.175,.145),(.15,-.06),(.081,-.144),(0,-.202),(-.081,-.144),(-.15,-.06),(-.175,.145)]],(0,y,.264),.062,m)
        for s in [-1,1]:
            a.bolt((s*.132,-.047,.357),.018)
            a.cyl((0,-.074,.253+s*.106),.079,.023,'Edge',10)
        a.lathe((0,-.079,.254),[(.056,-.096),(.052,-.057),(.009,-.005),(.009,.009),(.052,.059),(.056,.097)],'Sky',9)
        a.tube([(-.019,-.135,.306),(.014,-.092,.255),(0,-.121,.199)],.005,'Star')

@lru_cache(None)
def solid():
    # 20 vertices on a sphere. Equal outward normals select the twelve supporting pentagons.
    g=(1+sqrt(5))/2
    pts=[Vector((x,y,z)) for x in (-1,1) for y in (-1,1) for z in (-1,1)]
    for i in range(3):
        for x in (-1,1):
            for y in (-1,1):
                xyz=[0,x/g,y*g];pts.append(Vector(xyz[i:]+xyz[:i]))
    faces={}
    for i,j,k in combinations(range(20),3):
        n=(pts[j]-pts[i]).cross(pts[k]-pts[i]).normalized()
        if n.dot(pts[i])<0:n=-n
        indices=[v for v in range(20) if abs(n.dot(pts[v]-pts[i]))<1e-5]
        if len(indices)==5 and all(n.dot(p-pts[i])<1e-5 for p in pts):
            u=(pts[i]-n*n.dot(pts[i])).normalized()
            v=n.cross(u)
            faces[tuple(indices)]=sorted(indices,key=lambda x:atan2(pts[x].dot(v),pts[x].dot(u)))
    assert len(faces)==12
    return [p*.072 for p in pts],list(faces.values())
def gem(a,i):
    pts,fs=solid()
    a.mesh(pts,fs,'Gem'+str(i))
    for f in fs:
        for u,v in zip(f,f[1:]+f[:1]):
            if u<v:a.tube([pts[u],pts[v]],.0022,'Rim'+str(i),5)
        ctr=sum((pts[j] for j in f),Vector())/5
        a.orb(ctr*1.013+(pts[f[1]]-ctr)*.41,.006,'Star',6,4)
def blank(a,i):
    m='Gem'+str(i)
    a.box((0,0,.062),(1.18,.181,.124),'SteelBlue',.022,edge='Silver')
    for s in (-1,1):
        a.box((s*.481,0,.066),(.077,.19,.143),'Iron',.009,edge='Brassy')
        a.box((s*.4,0,.066),(.018,.19,.139),m,.004)
        a.box((s*.232,0,.063),(.245,.185,.126),'Gunmetal',.007)
    for y in [-.097,.097]:a.box((0,y,.069),(.115,.016,.078),m,.008)
    a.box((0,0,.1265),(.109,.119,.022),m,.005,Rz(.785))
def soul(a):
    a.orb((0,0,0),.143,'SoulGlass',18,12)
    pts=[(-.034,0,-.092),(-.066,-.009,-.079),(-.08,-.013,-.052),(-.059,-.012,-.023),(-.012,-.009,-.004),(.041,.0,.011),(.068,.0,.042),(.053,.01,.078),(.021,.015,.096),(-.019,.011,.091),(-.04,.008,.062),(-.031,0,.051)]
    a.tube(pts,[.004,.011,.018,.019,.016,.023,.018,.014,.013,.012,.008,.004],'Sky',8)
    a.tube([(x,y-.014,z) for x,y,z in pts[1:-1]],.006,'Star',6)
    a.tube([(.051,-.087,.105),(.081,-.08,.089),(.101,-.071,.074)],.008,'Frost')
def coin(a):
    a.cyl((0,0,0),.045,.012,'Gilt',12,.003,edge='Edge')
    for s in [-1,1]:
        a.hoop((0,0,s*.006),.033,.002,'Burnish',12,4,I)
        a.box((0,0,s*.007),(.019,.019,.003),'Edge',0,Rz(pi*.25))
def spectral(a,i):
    # Palm local -Y, fingertips +Z. Positive X is the thumb of the first hand.
    s=1 if i==0 else -1
    a.orb((0,0,.124),(.134,.069,.168),'Phantom',12,7,power_z=.75,power_x=.78)
    a.orb((0,.0,.133),(.068,.028,.091),'Cobalt',8,5)
    for j in range(4):
        x=s*(.088-.058*j)
        t=.172-(.038 if j==3 else .018 if j!=1 else 0)
        pts=[(x,0,.21),(x*1.17,-.018,.228+t*.45),(x*1.21,-.062,.224+t*.79),(x*1.29,-.107,.208+t)]
        a.tube(pts,[.037,.033,.027,.02],'Phantom',8)
        a.orb(pts[-1],.021,'Frost',8,4)
        a.tube([(u,v,z) for u,v,z in pts],.009,'Sky',5)
    a.tube([(s*x,y,z) for x,y,z in [(.067,0,.077),(.15,-.037,.128),(.197,-.112,.21),(.192,-.16,.237)]],[.067,.052,.044,.026],'Phantom',9)
    for j in range(3):
        a.tube([((j-1)*.056,0,.041),((j-1)*.061,.024,-.115),((j-1)*.086,.072,-.231),((j-1)*.044,.033,-.357-j*.036)],[.049,.037,.021,.002],'Phantom' if j!=1 else 'Sky',7)

def templates():
    for key,count,func in [('soup',3,bowl),('bowl',3,lambda a,i:bowl(a,i,False)),('potion',5,bottle),('relic',3,charm),('blank',4,blank),('gem',4,gem),('soul',1,lambda a,i:soul(a)),('coin',1,lambda a,i:coin(a)),('empty',1,lambda a,i:bottle(a,0,False,0)),('cork',1,lambda a,i:stopper(a,(0,0,0)))]:
        for i in range(count):
            name=key+str(i)
            with model(name,'Образец','06 • Образцы') as a:func(a,i)
    extras=[('spirit',1,lambda a,i:ghost(a,(0,0,0),.114,'Mist')),('hand',2,spectral),
            ('juice',5,juice),('meal',3,lambda a,i:food(a,(0,0,0),L['radii'][i]*.812))]
    for key,count,func in extras:
        for i in range(count):
            with model(key+str(i),'Привязка эффекта','06 • Образцы') as a:func(a,i)
    c=CTX['groups']['06 • Образцы']
    # Preserve these standalone, local-origin assets in the scene without drawing them.
    c.hide_viewport=c.hide_render=True
def instance(name,kind,i,target,position,angle=0):
    mesh=next(o.data for o in CTX['modules'][kind+str(i)].objects if o.type=='MESH')
    ob=node(name,mesh,target.col,target.ob,position,angle)
    ob['template']=kind+str(i)
    return ob
