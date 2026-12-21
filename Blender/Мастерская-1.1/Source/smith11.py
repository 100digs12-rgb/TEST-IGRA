"""Basement craftwork. Coordinates follow the original metre drawing, front -Y."""
from math import sin,cos,pi,radians,sqrt
import bpy
from mathutils import Vector, Matrix
from models.form import circle,Rx,Ry,Rz,I
from cut import Cut
from publican11 import replace,set_uv
from hotel11 import ribbon
import walnut11

A='SmithBand'
G='SmithGold'
L='SmithGlow'
F='SmithDark'
S='SmithSteel'
M='SmithIron'
E='SmithEdge'
K='SmithCast'
P='SmithPlank'
D='SmithJoint'
B='SmithBead'
O='SmithOak'
W='SmithTusk'
N='SmithTile'
H='SmithHide'
BLUE='SmithInlay'
WELL='SmithPlasma'
RED='SmithRed'
RUBY='SmithRuby'
COAL='SmithCoal'
WINE='SmithWine'
SOFT='SmithOx'
LIGHT='SmithOxL'
DARK='SmithOxD'
ZERO=(0,0,0)
AXLE=Ry(pi/2)
FLAT=Rx(-pi/2)

def finish(name,a):
    obj=replace(name,a)
    set_uv(obj.data,{P,B,O,D,W,SOFT,LIGHT,DARK},lambda p,f:(
         (p.y if abs(f.normal.x)>.742 else p.x)*.69,(p.y if abs(f.normal.z)>.713 else p.z)*1.087))
    return obj

def peg(a,p,r,rot=I,metal=G,light=L,dark=A,n=10):
    with a.bind(p,rot):
        a.lathe(ZERO,[(1.128*r,-.14*r),(1.108*r,.127*r),(.94*r,.203*r),
                      (.89*r,.472*r),(.672*r,.762*r),(.29*r,.873*r)],
                [dark]+[dark]*n+[light]*n+[metal]*(n*2)+[light]*n+[metal],n,Rx(pi/2),.2)

def folded(outline,amt):
    poly=[Vector(p) for p in outline]
    if sum(u.x*v.y-v.x*u.y for u,v in zip(poly,poly[1:]+poly[:1]))<0:poly.reverse()
    if not amt:return poly
    ring=[]
    for i,v in enumerate(poly):
        u=(v-poly[i-1]).normalized()
        w=(poly[(i+1)%len(poly)]-v).normalized()
        p=u+w
        d=Vector((-p.y,p.x))*(amt/max(.49,1+u.dot(w)))
        ring.append(v+d)
    return ring

def plate(a,pos,poly,d,bevel,paint,edge,shadow=None,rot=I):
    # Stepped profiles and peened edges, with a bright lip on the outer face.
    back=folded(poly,0)
    inc=folded(poly,bevel)
    n=len(inc)
    a.loft([[(p.x,y,p.y) for p in shape] for shape,y in (
        (inc,d*.5),(back,d*.5-bevel),(back,-d*.5+bevel),(inc,-d*.5))],
        [paint]+[edge]*n+[shadow or paint]*n+[edge]*n+[paint],pos,rot)

def blade(a,r,blue=False):
    metal='SmithDeep' if blue else A
    lip=WELL if blue else L
    veneer='SmithSand' if blue else G
    # The central rib casts both metal planes in a different value.
    rows=[]
    for t,b,h in ((-.409,.137,.039),(.38,.132,.066),(.42,.18,.063),(.771,.003,.008)):
        rows.append([(x*r,y*r,t*r) for x,y in ((-b,0),(-b*.77,-h*.5),(0,-h),(b*.76,-h*.5),(b,0),(0,h))])
    a.loft(rows,[veneer]+[lip,metal,veneer,lip,metal,metal]*3+[lip])
    a.box((0,0,-.52*r),(.129*r,.085*r,.351*r),A,r*.023,edge=G)
    a.box((0,-.053*r,-.664*r),(.196*r,.116*r,.143*r),G,r*.03,edge=L)
    a.box((0,-.021*r,-.358*r),(.59*r,.154*r,.107*r),G,r*.024,edge=L)
    if blue:peg(a,(0,-.119*r,-.361*r),.075*r,metal=BLUE,light=WELL)

def badge(a,p,r,anvil=False):
    with a.bind(p):
        a.disc(ZERO,r,.152*r,A,28,.039*r,G)
        a.disc((0,-.08*r,0),r*.839,r*.063,'SmithAzure' if not anvil else N,28,.021*r,F)
        a.lathe(ZERO,[(r,.012*r),(.985*r,.114*r),(.96*r,.139*r),(.864*r,.139*r),(.81*r,.095*r),(.817*r,.017*r)],
                [A]*28+[L]*28+[G]*28+[A]*84,28,Rx(pi/2),0,True)
        for q in circle(8):
            peg(a,(.914*r*cos(q),-.15*r,.914*r*sin(q)),r*(.119 if abs(sin(2*q))>.35 else .068),n=8)
        with a.bind((0,-.142*r,0),Ry(-pi/4)):
            if anvil:
                a.box((0,0,-.076*r),(.166*r,.111*r,1.32*r),A,r*.023,edge=G)
                for z in (.376,-.653,.086):
                    a.box((0,0,z*r),(.193*r,.129*r,.094*r),G,r*.02,edge=L)
                a.box((0,0,.526*r),(.534*r,.181*r,.256*r),G,r*.033,edge=L)
                for x in (-.26,.26):a.box((x*r,0,.526*r),(.117*r,.194*r,.318*r),G,r*.028,edge=L)
            else:blade(a,r)
        with a.bind((0,-.267*r,0),Ry(pi/4)):blade(a,r,anvil)

def refit(root,fit):
    walnut11.register()
    key=root.name
    if key=='coin0':
        from ram11 import doubloon
        a=Cut('Дублон')
        doubloon(a)
        finish('coin0.Geo',a)
    elif key=='Chest':
        from strongbox11 import chest
        chest(root,fit)
    elif key=='Relics' or key.startswith('relic'):
        from trinket11 import relic
        relic(root,fit)
    else:
        from toolroom11 import station
        station(root,fit)
