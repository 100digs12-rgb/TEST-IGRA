"""Timber-framed tavern, stair and masonry. Local front -Y is the room side."""
from models.ornament import *
from game.space import HD,HW,RW,END,ARCH,SPRING,ARCH_H,ST,TOP,SY,RUN,SHORT,SW,LX,TURN,RX,FOOT,LAND,LIFT,ENTRY,CAB,DEPTH
from game.data import H
from random import Random
B='02 • Арсенал'
HEIGHT=L['height']
def sources():
    # Coordinates are near the glass, a little into the room to avoid clipping.
    for p,r,k in [
        ((-4.59,6.32,2.64),0,1.08),((-.99,6.32,2.37),0,1.12),((3.63,6.32,2.37),0,1.12),
        ((-8.62,-6.32,2.46),pi,1),((-5.1,-6.32,2.43),pi,1),((-.19,-6.32,2.45),pi,1),((5.68,-6.32,2.45),pi,1),
        *(( (s*(HW-.18),y,2.46),-s*pi/2,1.16) for s in (-1,1) for y in (-4.65,-1.31,2.42,5.48)),
        ((-3.98,-6.32,-.96),pi,1.2),((-1.69,-6.32,-1.86),pi,1),
        *(( (s*(HW-.18),y,H+2.55),-s*pi/2,1.16) for s in (-1,1) for y in (-4.46,-1.66,2.99,5.28)),
        *(( (s*(ARCH+.23),HD-.62,H+1.79),0,1.16) for s in (-1,1)),
        ((-8.74,HD-.28,H+2.32),0,1.15),((8.01,HD-.28,H+2.36),0,1.15),
        *(( (x,-HD+.24,H+2.42),pi,1.12) for x in (-7.15,.88,6.9)),
        *(( (s*(RW-.22),y,H+2.42),-s*pi/2,1.04) for s in (-1,1) for y in (8.97,13.07,16.0)),
    ]:yield p,r,k

def timber(a,x,y,h):
    with a.bind((x,y,0)):
        a.box((0,0,h/2),(.301,.304,h),'Beam',.027,edge='Elm')
        for s in [-1,1]:
            a.bar((s*.02,0,h-1.08),(s*.98,0,h-.13),.154,.20,'Elm',.014)
        for z in (.19,h-.56):
            a.box((0,0,z),(.346,.355,.247),'Bronze',.017,edge='Brassy')
            rivets(a,.111,-.18,[z-.064,z+.064],.021)

def boards(a,x1,x2,y1,y2,z,seed=12):
    rng=Random(seed)
    nx=ceil((x2-x1)/.265)
    dx=(x2-x1)/nx
    a.box(((x1+x2)/2,(y1+y2)/2,z-.129),(x2-x1,y2-y1,.13),'Pitch')
    for i in range(nx):
        y=y1
        while y<y2-.01:
            d=rng.uniform(2.07,3.98)
            if y==y1:d*=rng.uniform(.43,1.04)
            if y+d>y2-.58:d=y2-y
            m=rng.choice(['Plank','Plank','Plank2','Plank3'])
            x=x1+dx*(i+.5)
            a.box((x,y+d*.5,z-.046),(dx-.003,d-.004,.092),m,.006)
            if i%2==1:
                for s in (-1,1):
                    a.cyl((x+s*.065,y+.055,z+.0002),.0105,.003,'Iron',6)
            y+=d

def panels(a,length,h,posts):
    a.box((0,.079,h/2),(length,.20,h),'Wall')
    a.box((0,-.015,.555),(length,.095,1.12),'Pitch')
    n=ceil(length/.24)
    for i in range(n):
        a.box(((i+.5)*length/n-length*.5,-.076,.55),(length/n-.005,.048,1.03),'Beam' if i%3 else 'Elm',.005)
    for z,b,t in [(.09,.21,'Bark'),(1.09,.122,'Beam'),(1.185,.071,'Oak'),(h-.39,.29,'Beam'),(h-.565,.08,'Elm')]:
        a.box((0,-.091,z),(length,.134,b),t,.014)
    for pos in posts:timber(a,pos,-.141,h)

def hall():
    with model('Hall','Зал и колонны') as a:
        with a.part('Floor') as floor:
            boards(floor,-HW,HW,TURN,HD,0)
            boards(floor,-HW,TOP,-HD,TURN,0)
            boards(floor,RX,HW,-HD,TURN,0)
            floor.box((0,(HD+TURN)/2,-.223),(HW*2,HD-TURN,.148),'Beam')
            for x1,x2 in [(-HW,TOP),(RX,HW)]:
                floor.box(((x1+x2)/2,SY,-.222),(x2-x1,SW,.15),'Beam')
        for x1,x2 in [(-HW,LIFT-ENTRY),(LIFT+ENTRY,HW)]:
            xc=(x1+x2)/2
            with a.bind((xc,HD,0)):
                panels(a,x2-x1,HEIGHT,[x-xc for x in L['hall_posts'] if x1<=x<=x2])
        a.box((LIFT,HD+.058,HEIGHT-.65),(ENTRY*2+.05,.18,1.3),'Beam',.012)
        for s in (-1,1):
            with a.bind((s*HW,0,0),Rz(-s*pi/2)):
                panels(a,2*HD,HEIGHT,[-s*v for v in [-6.25,-3.15,.62,4.6,6.23]])
        with a.bind((0,-HD,0),Rz(pi)):panels(a,HW*2,HEIGHT,[-8.75,-4.05,1.06,5.74,9.12])
        with a.part('Roof') as t:
            for i in range(41):
                t.box((0,-HD+(i+.5)*2*HD/41,HEIGHT+.042),(HW*2,2*HD/41-.004,.12),'Beam' if i%3 else 'Elm',.007)
            for x in [-8.71,-4.47,-1.14,3.68,6.49,9.29]:
                t.box((x,0,HEIGHT-.23),(.36,HD*2,.47),'Beam',.034,edge='Elm')
                for y in [-5.64,.62,5.64]:
                    t.box((x,y,HEIGHT-.23),(.389,.286,.51),'Iron',.02)
                    for dx in [-.11,.11]:t.orb((x+dx,y,HEIGHT-.49),.034,'Bronze',7,4)
            for y in [-6.11,-3.15,.62,4.6,6.12]:
                t.box((0,y,HEIGHT-.123),(HW*2,.28,.246),'Elm',.024)
        for y in (4.65,-5.1):
            a.box((8.40,y,.525),(2.36,.134,1.05),'Beam',.034)
            a.box((8.40,y,1.06),(2.45,.235,.13),'Oak',.023)
            for x in [7.28,8.48,9.45]:
                a.box((x,y,.61),(.172,.21,1.22),'Elm',.017)
                a.box((x,y,1.205),(.209,.249,.075),'Brassy',.012)
        with a.part('Sconces') as s:
            for p,r,k in sources():
                if p[2]>0:lantern(s,p,k,Rz(r))

def post(a,x,y,z,emblem=False):
    with a.bind((x,y,z)):
        a.box((0,0,.54),(.182,.182,1.1),'Oak',.017)
        a.box((0,0,.13),(.237,.235,.258),'Elm',.02,edge='Honey')
        a.box((0,0,1.112),(.246,.25,.115),'Honey',.029)
        for sign in (-1,1):
            with a.bind((0,0,.685),Rz(0 if sign==1 else pi)):
                a.box((0,-.102,0),(.203,.047,.203),'Gunmetal',.011,Ry(pi/4),'Iron')
                for u,v in [(0,.106),(0,-.106),(.104,0),(-.104,0)]:a.bolt((u,-.13,v),.015)
                if emblem and sign==-1:ghost(a,(0,-.143,0),.102)

def rail(a,p,q,N,wide=.137):
    u,v=Vector(p),Vector(q)
    h=Z*.958
    a.bar(u+h,v+h,wide,.12,'Oak',.012,'Honey')
    a.bar(u+Z*.15,v+Z*.15,.083,.105,'Beam',.008)
    for j in range(1,N):
        pt=u.lerp(v,j/N)
        a.box(pt+Z*.552,(.078,.081,.838),'Elm',.009,edge='Oak')

def stairs():
    with model('Stairs','Два марша',B) as a:
        for i,n in enumerate(ST['steps']):
            r=(RUN if i==0 else SHORT)/n
            for j in range(n):
                xx,yy,z=(TOP+(j+.5)*r,SY,-(j+.5)*ST['rise']) if i==0 else ((LX+RX)/2,TURN+(j+.5)*r,LAND-(j+.5)*ST['rise'])
                with a.bind((xx,yy,z),Rz(0 if i==0 else pi/2)):
                    a.box((0,0,-.066),(r+.039,SW-.015,.129),'Oak',.014,edge='Honey')
                    a.box((r/2+.011,0,-.033),(.033,SW-.04,.058),'Honey',.01)
                    a.box((r/2-.022,0,-.18),(.063,SW-.05,.208),'Elm',.01)
            for s in [-1,1]:
                start,end=((TOP,SY+s*(SW/2-.102),0),(LX,SY+s*(SW/2-.102),LAND)) if not i else (((LX+RX)/2+s*(SW/2-.102),TURN,LAND),((LX+RX)/2+s*(SW/2-.102),FOOT,H))
                a.bar(Vector(start)-Z*.194,Vector(end)-Z*.194,.188,.225,'Beam',.016)
        cx=(LX+RX)/2
        for i in range(8):
            a.box((cx,TURN-(i+.5)*SW/8,LAND-.075),(SW,SW/8-.005,.15),'Oak',.009)
        # Closed panelling beneath flights keeps the structure anchored.
        for sign in [-1,1]:
            y=SY+sign*(SW/2-.062)
            a.profile([(TOP,H),(LX,H),(LX,LAND-.088),(TOP,-.15)],(0,y,0),.122,'Beam')
        a.box(((TOP+LX)/2,TURN-.068,H+.43),(RUN,.156,.86),'Elm',.012)
        a.box((cx,SY,H+(LAND-H)/2-.05),(SW,SW-.01,LAND-H-.1),'Beam',.02)
        a.box((TOP-.07,SY,H*.5),(.17,SW,-H),'Beam')
        for i in [-1,1]:
            x=cx+i*(SW/2-.11)
            post(a,x,TURN-.07,LAND)
            post(a,x,FOOT,H,i==1)
            rail(a,(x,TURN-.07,LAND),(x,FOOT,H),7)
        rail(a,(TOP+.06,-HD+.125,0),(LX,-HD+.125,LAND),16)
        rail(a,(TOP+.06,TURN-.097,0),(LX,TURN-.097,LAND),16)
        for x in [TOP+.062,(RX+TOP)/2,RX-.044]:
            post(a,x,TURN,0)
        rail(a,(TOP+.066,TURN,0),(RX-.044,TURN,0),22)
        rail(a,(RX-.044,TURN,0),(RX-.044,-HD+.117,0),8)
        post(a,RX-.044,-HD+.117,0)
        rail(a,(RX-.13,TURN,LAND),(RX-.13,-HD+.142,LAND),8)
        post(a,RX-.13,-HD+.142,LAND)
        # Panel closing the stair well on the short side of the upper floor.
        a.box((RX-.02,SY,LAND*.5),(.105,SW,-LAND),'Elm',.018)
        for q in range(8):
            a.box((RX+.047,TURN-SW*(q+.5)/8,LAND*.5),(.07,SW/8-.007,-LAND),'Beam' if q%2 else 'Elm',.007)
        with a.part('WallLights') as t:
            for p,r,k in sources():
                if H+2.6<p[2]<0:lantern(t,p,k,Rz(r))

def masonry(a,span,h,seed):
    rng=Random(seed)
    a.box((0,.091,h/2),(span,.174,h),'Joint')
    rows=round(h/.515)
    for j in range(rows):
        nx=ceil(span/1.26)
        step=span/nx
        x=-span/2
        for i in range(nx+(j%2)):
            d=step*.5 if j%2 and i in (0,nx) else step
            m=rng.choice(['Cellar','Cellar2','Cellar3'])
            a.box((x+d/2,.016,(j+.5)*h/rows),(d-.008,rng.uniform(.13,.177),h/rows-.009),m,rng.uniform(.012,.024))
            x+=d

def arch(a,x1,x2,z,rx,rz,thickness,d,y,n=15,colors=('Arch','Arch2')):
    mid=(x1+x2)/2
    for i in range(n):
        t,u=pi*i/n+.004,pi*(i+1)/n-.004
        points=[(mid+(rx+b)*cos(q),z+(rz+b)*sin(q)) for q,b in ((t,0),(t,thickness),(u,thickness),(u,0))]
        a.profile(points,(0,y,0),d+(.065 if i==n//2 else 0),colors[i%len(colors)])

def vault():
    h=-H-.28
    with model('Vault','Каменный зал',B) as a:
        rng=Random(311)
        with a.part('Flags') as floor:
            for w,y1,y2 in [(HW,-HD,HD),(RW,HD,END)]:
                floor.box((0,(y1+y2)/2,H-.119),(w*2,y2-y1,.156),'Joint')
                n=ceil(w*2/1.27);m=ceil((y2-y1)/1.27)
                dx,dy=w*2/n,(y2-y1)/m
                for i in range(n):
                    for j in range(m):
                        floor.box((-w+dx*(i+.5),y1+dy*(j+.5),H-.062),(dx-.006,dy-.006,.124),rng.choice(['Flag','Flag','Flag2']),.014)
        with a.part('Walls') as wall:
            for s in (-1,1):
                with wall.bind((s*HW,0,H),Rz(-s*pi/2)):masonry(wall,HD*2,h,33+s)
                with wall.bind((s*RW,(HD+END)/2,H),Rz(-s*pi/2)):masonry(wall,END-HD,h,54+s)
                with wall.bind((s*(HW+ARCH)*.5,HD-.085,H)):masonry(wall,HW-ARCH,h,64+s)
                with wall.bind((s*(RW+ARCH)*.5,HD+.099,H),Rz(pi)):masonry(wall,RW-ARCH,h,74+s)
            with wall.bind((0,-HD,H),Rz(pi)):masonry(wall,HW*2,h,11)
            with wall.bind((0,END,H)):masonry(wall,RW*2,h,22)
        with a.part('Arch') as gate:
            for s in [-1,1]:
                for j in range(5):
                    gate.box((s*(ARCH+.231),HD,H+(j+.5)*SPRING/5),(.498,.79,SPRING/5-.004),'Arch2' if j%2 else 'Arch',.023)
                for z in (.18,SPRING):
                    gate.box((s*(ARCH+.238),HD,H+z),(.693,.944,.268 if z<1 else .131),'Arch2',.024,edge='Arch')
            arch(gate,-ARCH,ARCH,H+SPRING,ARCH,ARCH_H,.46,.86,HD)
            for i in range(18):
                t,u=pi*i/18,pi*(i+1)/18
                p=[(ARCH*cos(q),H+SPRING+ARCH_H*sin(q)+.074) for q in (t,u)]
                gate.profile([*p,(p[1][0],-.272),(p[0][0],-.272)],(0,HD,0),.326,'Cellar2')
        with a.part('Trusses') as roof:
            # The cabin extends above the range. Leave its wooden finish exposed.
            roof.box((0,(END+HD)/2,-.24),(2*RW,END-HD,.37),'Cellar2')
            for w,ys in [(HW,[-6.23,-3.15,.62,4.6,6.21]),(RW,[7.0,10.96,14.18,17.07])]:
                for y in ys:
                    if y>TURN:
                        roof.box((0,y,-.398),(2*w,.24,.264),'Beam',.026,edge='Elm')
                    for s in (-1,1):
                        roof.box((s*(w-.144),y,H+h*.5),(.235,.296,h),'Beam',.02)
                        roof.bar((s*(w-.144),y,-1.34),(s*(w-1.11),y,-.413),.181,.217,'Elm',.014)
                        for z in [H+.169,-.684]:
                            roof.box((s*(w-.144),y,z),(.273,.319,.189),'Bronze',.013)
            for x in [-8.98,4.6,8.94]:
                roof.box((x,0,-.331),(.245,2*HD,.144),'Beam',.011)
            for x in [-4.3,1.58]:
                roof.box((x,(TURN+HD)/2,-.34),(.21,HD-TURN,.155),'Beam',.008)
        with a.part('Sconces') as t:
            for p,r,k in sources():
                if p[2]<=H+2.6:lantern(t,p,k,Rz(r))
