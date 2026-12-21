"""Rolled steel stair and interchangeable gallery decks. Ascent is along Blender +X."""
from math import cos,sin,pi,atan2
from models.form import Rz,Ry,I
from loft11 import nut,pin,F,SIDE
from factory import stripe

def stair(a):
    pitch=5.9/16
    for i in range(16):
        x=-2.95+pitch*(i+.5)
        front=x-.5*pitch
        z=.16*(i+1)
        # A closed folded tread, a kicked riser, and a narrow, worn leading edge.
        a.box((x,0,z-.088),(pitch+.002,2.369,.143),'Oxide')
        a.box((x,0,z-.021),(pitch-.004,2.38,.042),'Rafter',.006,edge='Rust')
        a.box((front+.019,0,z-.025),(.047,2.383,.05),'Glaze',.006,edge='Rust')
        a.box((front+.023,0,z-.121),(.059,2.274,.053),'Rafter')
        for s in (-1,1):
            if (i%2==1 or i==0):
                a.box((front+.016,.895*s,z-.039),(.051,.344,.082),'Stripe')
            nut(a,(front-.008,s*1.024,z-.116),.021,'Rust',SIDE)
            # Raised strips for traction do not exceed the tread plane.
            a.box((x+.017,s*.593,z-.002),(.029,1.016,.005),'Oxide')
    for s in (-1,1):
        y=s*1.193
        # The triangular skirt closes a solid region of the floor plan.
        a.profile([(-2.906,.013),(2.928,.014),(2.933,2.482)],(0,y*.946,0),.058,'Rafter')
        for j in range(4):
            x=-.941+j*.984
            t=(2.95+x)*2.56/5.9-.243
            a.box((x,s*1.132,t*.5),(.101,.104,t),'Oxide',.007,edge='Rust')
        a.bar((-2.967,y,.049),(2.966,y,2.586),.124,.225,'Oxide',.013,edge='Rust')
        a.bar((-2.965,y+s*.049,.124),(2.966,y+s*.049,2.661),.06,.07,'Rust',.009,edge='Glaze')
        a.box((.008,y,.054),(5.898,.096,.108),'Oxide',.009)
        for i in (0,4,8,12,16):
            x=-2.95+i*pitch;z=i*.16
            a.box((x,y,z+.574),(.088,.09,1.175),'Rust',.011,edge='Glaze')
            a.box((x,y,z+.099),(.174,.144,.186),'Oxide',.011,edge='Rust')
            a.box((x,y,z+.606),(.116,.115,.118),'Oxide',.007,edge='Rust')
            for dz in (.088,.606):nut(a,(x,y+.071*s,z+dz),.028,'Glaze')
            if i==0:
                a.box((x,y,.152),(.217,.206,.304),'Oxide',.015,edge='Rust')
                a.box((x,y,.029),(.257,.231,.058),'Rust',.007,edge='Glaze')
                for t in (0,1):
                    nut(a,(x-.118,y,.103+.12*t),.031,'Rust',SIDE)
        rise=atan2(2.56,5.9)
        for z in (1.149,.606):
            a.bar((-2.95,y,z),(2.95,y,z+2.56),.104 if z>1 else .057,.095 if z>1 else .053,
                'Patina' if z>1 else 'Rust',.013,edge='Glaze')
        for i in range(8):
            x=-2.95+(2*i+1)*pitch
            z=(2*i+1)*.16
            nut(a,(x,s*1.259,z+.04),.038,'Glaze')
            if i%2:a.box((x,y,z+1.15),(.114,.129,.135),'Oxide',.009,Ry(-rise),edge='Rust')

def rail(a,left,right,y,n):
    span=right-left
    mid=(left+right)*.5
    for z,b,q in ((2.621,.083,.061),(3.166,.051,.056),(3.709,.112,.099)):
        a.box((mid,y,z),(span+.085,b,q),'Patina' if z>3.5 else 'Rust',.01,edge='Glaze')
    for k in range(n+1):
        x=left+k*span/n
        a.box((x,y,3.126),(.084,.082,1.154),'Oxide',.009,edge='Rust')
        a.box((x,y,2.625),(.174,.164,.129),'Rust',.012,edge='Glaze')
        a.box((x,y,3.707),(.134,.13,.116),'Rust',.012,edge='Glaze')
        for z in (2.628,3.167):nut(a,(x,y-(.083 if z<3 else .042),z),.023,'Glaze')

def landing(a,wrap):
    edge=6.31 if wrap else 2.83
    a.box((0,0,2.371),(2*edge,2.447,.257),'Rafter',.021,edge='Oxide')
    n=22 if wrap else 10
    for i in range(n):
        x=(i+.5)*(edge*2/n)-edge
        a.box((x,0,2.53),(edge*2/n-.008,2.442,.06),'Oxide',.008,edge='Rust')
        for y in (-1.005,1.005):nut(a,(x-.205,y,2.559),.021,'Glaze',I)
        if i%2==0:
            a.box((x,0,2.236),(.09,2.356,.136),'Oxide')
    for sign in (-1,1):
        y=sign*1.169
        a.box((0,y,2.368),(2*edge,.171,.282),'Oxide',.011,edge='Rust')
        a.box((0,y,2.481),(2*edge,.194,.036),'Glaze')
        a.box((0,y,2.245),(2*edge,.196,.059),'Rust')
        if wrap and sign==-1:
            rail(a,-3.884,3.884,y,8)
        else:
            rail(a,-edge+.042,edge-.042,y,12 if wrap else 5)
    for sign in ((-1,1) if wrap else (1,)):
        with a.bind((sign*(edge-.042),0,0),Rz(pi*.5)):
            rail(a,-1.163,1.163,0,2)
    if wrap:
        # Keep the 7.42 m stretch for the shelves completely clear.
        xs=[-6.144,-3.858,3.858,6.144]
        for x in (-5.08,5.08):
            a.box((x,0,1.118),(2.273,2.187,2.225),'Rafter')
            for sign in (-1,1):
                a.box((x+sign*1.138,0,1.115),(.05,2.173,2.218),'Patina',.021,edge='Rust')
                for z in (.173,1.571,2.101):
                    a.box((x+1.165*sign,0,z),(.032,2.179,.092),'Oxide')
        for x in (-1.225,1.225):
            a.box((x,0,1.119),(.084,2.098,2.231),'Rust')
    else:
        xs=[-2.702,0,2.702]
    for x in xs:
        for s in (-1,1):
            y=s*1.074
            a.box((x,y,1.181),(.174,.195,2.361),'Rafter',.021,edge='Oxide')
            a.box((x,y+.104*s,1.225),(.121,.068,2.28),'Rust',.009,edge='Glaze')
            for z in (.089,2.148,2.371):
                a.box((x,y+.035*s,z),(.275,.302,.178),'Oxide',.016,edge='Rust')
                for dx in (-.085,.085):nut(a,(x+dx,y+s*.196,z),.027,'Glaze')
            if s==-1 and not wrap:
                stripe(a,.17,.873,(x,y-.149,.173),.351)
                for k in (-1,1):
                    if abs(x)+.561>edge and k*x>0:continue
                    a.bar((x,y,1.493),(x+.713*k,y,2.234),.119,.143,'Rust',.013,edge='Glaze')
        if not wrap:
            for z in (.131,1.387,2.158):
                a.box((x,0,z),(.124,2.108,.118),'Oxide')
    if wrap:
        # Dark back wall behind the lower shelf, with steel braces.
        a.box((0,1.153,1.108),(7.653,.133,2.216),'Patina')
    else:
        a.box((0,1.106,1.126),(5.428,.173,2.252),'Patina')
