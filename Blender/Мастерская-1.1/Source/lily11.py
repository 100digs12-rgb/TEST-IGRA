"""Jade cross cut from one solid. Fan of leaves or layers of pearl feathers."""
from math import cos,sin,pi
from mathutils import Vector as V, Matrix as M
from models.form import Rx,Ry,Rz,circle
from rods11 import paint as P
from heads11 import side,bands,stud,jewel,blade,mount,prism

def cross(a):
    # Four equal arms. The inner corner of the outline and ridge of each
    # arm gradually converge into a four-pointed star, on both sides.
    def ring(r,w,d,t):
        out=[]
        for j in range(4):
            q=-pi*j/2
            for x,h in [(w,w),(w,r-t),(w-t,r),(t-w,r),(-w,r-t)]:
                out.append((x*cos(q)+h*sin(q),d,h*cos(q)-x*sin(q)))
        return out
    def solid(rows,paints):
        palette=[P(paints[0])]
        for shades in paints[1:-1]:
            if isinstance(shades,str):shades=(shades,)*5
            palette.extend(P(k) for i in range(4) for k in shades)
        a.loft([ring(*values) for values in rows],palette+[P(paints[-1])])
    cut=('Bronzed','Inlay','Straw','Inlay','Bronzed')
    solid([(.155,.063,.05,.016),(.17,.078,.037,.023),(.17,.078,-.037,.023),
            (.164,.072,-.046,.021),(.155,.065,-.05,.016)],
        ['Inlay',cut,'Tarnished',('Inlay','Straw','Inlay','Straw','Inlay'),cut,'Inlay'])
    for s in (-1,1):
        with a.bind(rot=Rz(0 if s==1 else pi)):
            solid([(.154,.063,-.045,.016),(.148,.06,-.054,.015),(.14,.052,-.066,.015),
                (.116,.034,-.075,.012),(.073,.012,-.082,.004)],
                ['TealInlay','Grove',('SeaFoam','Julep','Julep','PureMint','SeaFoam'),
                 ('Grove','Emerald','Beryl','Julep','Beryl'),
                 ('TealInlay','Emerald','Beryl','Julep','Emerald'),'Beryl'])
            a.orb((0,-.081,0),(.049,.011,.049),P('Emerald'),8,4,Ry(pi/8))
            for q in circle(4):
                with a.bind(rot=Ry(q)):
                    a.mesh([(-.028,-.078,.089),(.029,-.078,.089),(.0,-.097,.0),(.001,-.088,.118)],
                        [(0,2,1),(0,1,3)], [P('Emerald'),P('Julep')])
            a.profile([(-.045,.116),(-.035,.13),(.006,.131),(-.022,.114)],
                (0,-.076,0),.002,P('PureMint'))
            a.profile([(.103,.016),(.126,.04),(.119,.007)],
                (0,-.077,0),.002,P('PureMint'))

def leaf(a,x,y,h,size,angle,style='leaf'):
    with a.bind((x,y,h),Ry(angle)@M.Diagonal(V((size,size,size)))):
        blade(a,[(0,0,.002),(.016,.043,.033),(.019,.087,.036),
            (.009,.119,.022),(-.02,.16,.001)],0,.019,style)
        # Recessed central vein and two sloping side veins.
        for f in (-1,1):
            with a.bind(rot=M.Diagonal(V((1,f,1)))):
                a.tube([(0,-.001,0),(.014,-.019,.044),(.018,-.019,.081),(.007,-.014,.117),(-.017,0,.156)],
                    [.003,.004,.003,.002,.001],P('Inlay' if style!='leaf' else 'SeaFoam'),5)
                for k in range(2):
                    a.tube([(.015,-.019,.045+.022*k),(-.011,-.014,.077+.019*k)],
                        [.002,.0008],P('SeaFoam' if style=='leaf' else 'Straw'),5)

def bough(a,s):
    line=[(.038,1.609,.011),(.097,1.654,.019),(.146,1.69,.019),
        (.197,1.743,.015),(.224,1.809,.014),(.219,1.859,.014),
        (.195,1.902,.013),(.162,1.913,.011),(.14,1.898,.01),
        (.149,1.881,.006),(.165,1.884,.001)]
    blade(a,line,.0,.024,'brass')
    blade(a,[(.076,1.637,.008),(.132,1.675,.018),(.189,1.678,.013),(.216,1.65,.011),
        (.208,1.617,.009),(.185,1.615,.007),(.18,1.634,.001)],-.003,.016,'brass')
    leaf(a,.203,-.002,1.884,.779,(-.317 if s<0 else .498))
    leaf(a,.208,-.0,1.776,.75,1.036)
    leaf(a,.161,-.001,1.674,.753,2.139)
    if s>0:
        leaf(a,.197,.018,1.886,.52,-.72)
        leaf(a,.206,.014,1.783,.54,.483)

def wing(a,tier):
    # Long outer vanes wrap upward at their tips. The inner fan is a little
    # short of the hard edge so it stays readable under foreshortening.
    noble=tier==3
    for i in range(5):
        f=i*.25
        if noble:
            path=[(.079,1.6,.01),(.119,1.669-.043*f,.023),(.193,1.706-.12*f,.041),
                (.255-.047*f,1.729-.173*f,.036),(.306-.098*f,1.771-.231*f,.025),
                (.341-.134*f,1.846-.34*f,.001)]
        else:
            path=[(.08,1.609,.019),(.103+.022*f,1.68-.078*f,.022),
                (.198,1.766-.123*f,.039),(.227+.036*sin(f*pi),1.847-.199*f,.033),
                (.234+.07*sin(f*pi),1.929-.27*f,.023),(.19+.142*sin(f*pi*.9),2.011-.344*f,.001)]
        blade(a,path,.044-i*.023,.034,'giltFeather' if noble else 'feather')
    for s in (-1,1):
        with a.bind(rot=M.Diagonal(V((1,s,1)))):
            for j in range(3):
                g=j/2
                blade(a,[(.078,1.609,.01),(.116,1.667-.036*g,.021),
                    (.171,1.701-.064*g,.027),(.216-.006*g,1.714-.067*g,.017),
                    (.264-.015*g,1.763-.085*g,.001)],-.073-j*.009,.019,'brass' if noble else 'feather')
            blade(a,[(.034,1.581,.008),(.09,1.645,.021),(.113,1.71,.017),
                (.156,1.744,.016),(.202,1.806,.001)],-.095,.029,'brass')
            a.disc((.113,-.111,1.638),.041,.022,P('Bronzed'),14,.008,P('Inlay'))
            a.orb((.113,-.126,1.638),(.031,.017,.031),P('Julep' if noble else 'Royal'),12,6)
            a.orb((.126,-.142,1.651),.006,P('PureMint'),7,4)

def wreath(a,z,center):
    for i in range(2):
        a.hoop((0,.042,center),.207+i*.023,.009+i*.006,P('Inlay' if not i else 'Bronzed'),40,7,ratio=1.008)
    a.hoop((0,.021,center),.229,.005,P('Straw'),40,6)
    for t in circle(12):
        with a.bind((0,.042,center),Ry(t)):
            a.box((0,0,.217),(.026,.015,.029),P('Bronzed'),.003,edge=P('Inlay'))
            if cos(t)>.996 or abs(cos(t))<.015:
                for s in (-1,1):
                    with a.bind(rot=M.Diagonal(V((1,s,1)))):
                        jewel(a,0,-.013,.231,.038,.06,.028,'Emerald','Straw','Inlay')
    for s in (-1,1):
        with side(a,s):
            for i in range(4):
                t=.43+i*.205
                with a.bind((.237*sin(t),.042,center+.237*cos(t)),Ry(t)):
                    leaf(a,0,0,0,.449,1.06,'brass')
            # The earrings hook to the side bezel of the orange spiral core.
            a.tube([(.102,0,1.49),(.137,0,1.486),(.147,0,1.472)],.007,P('Bronzed'),8)
            a.hoop((.147,0,1.474),.011,.0031,P('Inlay'),9,5,Ry(pi/2))
        with a.part('Pendant'+str(int(s>0)),(.147*s,0,z+1.462)) as d:
            for j in range(3):
                d.hoop((0,0,-j*.014),.009,.0026,P('Inlay'),10,5,Ry(pi/2) if j==1 else Rx(0))
            d.orb((0,0,-.043),(.016,.016,.018),P('Straw'),10,6)
            with d.bind((0,0,-.043),Rx(pi)):
                prism(d,.09,.024,.021,True,'mint')
                d.hoop((0,0,.049),.024,.0025,P('Straw'),11,5,Rx(0))

def heal(a,z,tier):
    mount(a,tier)
    center=1.783
    with a.bind((0,0,center)):cross(a)
    for s in (-1,1):
        with side(a,s):
            if tier==0:
                a.tube([(.032,0,1.608),(.093,0,1.638),(.132,0,1.67)],.008,P('Inlay'),9)
                leaf(a,.086,0,1.634,1.04,.924,'leaf')
            if tier==1:
                bough(a,s)
                leaf(a,.03,-.007,.16,.51,.61 if s>0 else .293)
            if tier>=2:wing(a,tier)
    if tier==3:wreath(a,z,center)
    return 2.071 if tier==3 else 1.958
