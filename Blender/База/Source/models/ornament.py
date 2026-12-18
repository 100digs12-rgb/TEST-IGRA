from models.form import *

def rivets(a,w,y,zs,rad=.032,m='Gilt'):
    for sign in (-1,1):
        for z in zs:a.bolt((sign*w,y,z),rad,m)

def glint(a,at,size,m='Edge'):
    a.profile([(x*size,z*size) for x,z in [(0,1),(.23,.22),(.72,0),(.23,-.22),(0,-1),(-.23,-.22),(-.72,0),(-.23,.22)]],at,.09*size,m)

def skull(a,at,r,mat='Gilt',eyes='Sky',rot=I):
    with a.bind(at,rot):
        a.orb((0,0,r*.24),(r,r*.61,r*.89),mat,12,7,power_z=.82)
        a.orb((0,-.19*r,-.38*r),(.62*r,.37*r,.54*r),mat,10,6,power_x=.67)
        for i in (-1,1):
            a.orb((i*.68*r,-.21*r,-.17*r),(.22*r,.31*r,.21*r),mat,8,4)
            a.orb((i*.378*r,-.531*r,.118*r),(.307*r,.146*r,.307*r),'Void',10,5,Ry(i*.24),.83,.77)
            a.tube([(i*x*r,-r*.64,z*r) for x,z in [(.09,.31),(.26,.4),(.50,.525),(.76,.49)]],[r*j for j in (.075,.106,.1,.036)],mat)
            a.orb((i*.36*r,-.677*r,.11*r),(.114*r,.057*r,.126*r),eyes,8,4)
        a.profile([(0,.089*r),(.142*r,-.19*r),(0,-.14*r),(-.142*r,-.19*r)],(0,-.593*r,-.07*r),r*.095,'Void')
        a.orb((0,-.53*r,-.53*r),(.55*r,.068*r,.21*r),'Void',10,4)
        for i in range(-2,3):
            a.box((i*.19*r,-.604*r,r*(-.43+.03*abs(i))),(.155*r,.12*r,.22*r),mat,r*.027,Ry(-i*.1))
            a.box((i*.177*r,-.551*r,r*(-.7+.04*abs(i))),(.142*r,.12*r,.16*r),mat,r*.025)

def ghost(a,at,r,m='Sky',rot=I):
    with a.bind(at,rot):
        a.orb((0,0,.32*r),(.47*r,.115*r,.54*r),m,12,7)
        a.tube([(x*r,0,z*r) for x,z in [(0,.25),(0,0),(-.11,-.22),(-.28,-.38),(-.29,-.55),(-.18,-.67),(.19,-.75),(.28,-.84),(.17,-.94)]],[r*q for q in (.36,.347,.26,.18,.112,.077,.067,.046,.017)],m,8)
        for s in (-1,1):
            a.tube([(s*x*r,0,z*r) for x,z in [(.22,.02),(.5,.11),(.65,.31),(.8,.4)]],[r*q for q in (.16,.105,.087,.08)],m)
            for x,z in [(.89,.38),(.91,.53),(.8,.6),(.67,.54)]:
                a.tube([(s*.76*r,0,.39*r),(s*x*r,0,z*r)],r*.039,m,5)
            a.orb((s*.19*r,-.102*r,.5*r),(.071*r,.034*r,.11*r),'Night',7,4,Ry(-s*.27))
        a.profile([(x*r,z*r) for x,z in [(-.30,.316),(-.13,.237),(.07,.238),(.294,.333),(.202,.112),(.09,.02),(-.04,-.006),(-.18,.06)]],(0,-.172*r,0),.09*r,'Night')

def medallion(a,at,r,symbol):
    with a.bind(at):
        a.disc((0,0,0),r,.19*r,'Burnish',20,.043*r)
        a.disc((0,-r*.102,0),r*.87,.036*r,'Night',20)
        a.hoop((0,-r*.117,0),.927*r,.087*r,'Gilt',20)
        for q in circle(8):
            a.bolt((.941*r*cos(q),-.18*r,.941*r*sin(q)),.059*r,'Edge')
        if symbol=='soup':
            ghost(a,(0,-.18*r,.158*r),r*.657)
            a.profile([(r*x,r*z) for x,z in [(-.48,0),(-.3,-.24),(-.15,-.31),(.14,-.31),(.29,-.245),(.48,0)]],(0,-r*.26,-r*.42),.095*r,'Gilt')
        elif symbol=='potion':
            a.orb((0,-.179*r,-.221*r),(.432*r,.105*r,.425*r),'Cobalt',12)
            a.hoop((0,-.24*r,-.22*r),.406*r,.035*r,'Sky')
            a.box((0,-.189*r,.308*r),(.24*r,.115*r,.43*r),'Sky',.025*r)
            a.box((0,-.175*r,.55*r),(.376*r,.17*r,.116*r),'Gilt',.027*r)
            for x,z in [(.15,-.25),(-.14,-.12),(-.12,-.4)]:
                a.orb((x*r,-.28*r,z*r),r*.081,'Sky',7,4)
        elif symbol in ('swords','forge'):
            for s in (-1,1):
                with a.bind((0,-(.2+s*.1)*r,0),Ry(s*.789)):
                    a.box((0,0,-.472*r),(.115*r,.108*r,.57*r),'Brassy',.028*r)
                    a.box((0,0,-.29*r),(.498*r,.122*r,.103*r),'Gilt',.028*r)
                    if symbol=='forge' and s<0:
                        a.box((0,0,.03*r),(.127*r,.123*r,1.08*r),'Gilt',.032*r)
                        a.box((0,0,.462*r),(.55*r,.19*r,.29*r),'Gilt',.04*r)
                    else:
                        a.profile([(-.09*r,-.28*r),(-.106*r,.49*r),(0,.75*r),(.11*r,.49*r),(.08*r,-.28*r)],(0,0,0),.138*r,'Sky' if symbol=='forge' else 'Edge')
        else:skull(a,(0,-r*.19,0),.64*r)
        if symbol in ('soup','potion'):
            for i in (-1,1):glint(a,(i*r*.58,-r*.23,.26*r),r*.125)

def shield(a,at,r):
    pts=[(-1,.74),(.0,1),(1,.74),(.88,-.36),(.48,-.89),(0,-1.23),(-.48,-.89),(-.88,-.36)]
    with a.bind(at):
        for s,k,m in [(1,0,'Gilt'),(.832,-.135,'Chain')]:
            a.profile([(s*r*x,s*r*z) for x,z in pts],(0,k*r,0),r*.16,m)
        a.box((0,-.257*r,0),(.34*r,.114*r,1.186*r),'Leaf')
        a.box((0,-.254*r,0),(1.128*r,.11*r,.33*r),'Leaf')

def gear(a,p,r,n=12,rot=I):
    with a.bind(p,rot):
        for t in circle(n):
            with a.bind((0,0,0),Ry(t)):
                a.box((0,0,r*.954),(r*.32,r*.44,r*.33),'Gunmetal',.039*r,edge='Bronze')
        a.hoop((0,0,0),.741*r,.205*r,'Gunmetal',n*2,8)
        a.hoop((0,-.176*r,0),.778*r,.047*r,'Bronze',n*2)
        for t in circle(5):
            with a.bind((0,0,0),Ry(t)):a.box((0,0,r*.414),(r*.129,r*.196,r*.606),'Iron',r*.023)
        a.disc((0,-.014*r,0),r*.48,r*.404,'Iron',14,.052*r,'Brassy')

def lantern(a,at,s=1,rot=I):
    with a.bind(at,rot):
        a.box((0,.185*s,.28*s),(.183*s,.07*s,.24*s),'Iron',.015*s)
        a.tube([(0,.18*s,.28*s),(0,0,.37*s),(0,-.145*s,.34*s),(0,-.15*s,.253*s)],.022*s,'Bronze')
        with a.bind((0,-.15*s,0)):
            a.cyl((0,0,0),.121*s,.28*s,'Glow',6)
            a.lathe((0,0,0),[(.168*s,.125*s),(.175*s,.165*s),(.065*s,.26*s),(.046*s,.29*s)],'Bronze',6)
            a.lathe((0,0,0),[(.045*s,-.23*s),(.147*s,-.167*s),(.158*s,-.124*s)],'Bronze',6)
            for t in circle(6):a.cyl((.124*s*cos(t),.124*s*sin(t),0),.014*s,.285*s,'Burnish',6)
            for z in [-.14,.14]:a.cyl((0,0,z*s),.16*s,.026*s,'Gilt',6)
            a.orb((0,0,-.25*s),.047*s,'Brassy',8,5)
