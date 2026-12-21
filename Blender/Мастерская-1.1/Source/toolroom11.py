"""Solid oak worktops, wrought steel anvil and hydraulic press. Common bed and fasteners."""
from smith11 import *

def timber(a,w,d,h,large):
    # The long bench has a pair of closely spaced king posts at centre.
    ends=w/2-.224
    for side in (-1,1):
        for y in (-1,1):
            x=ends*side
            z=(h-.112)*.5
            for k in (x,side*.174) if large else (x,):
                p=y*(d/2-.17)
                a.box((k,p,z+.013),(.24,.254,2*z),W,.017,edge=D)
                a.box((k,p,.111),(.296,.321,.222),G,.014,edge=L)
                a.box((k,p,.211),(.285,.309,.031),A,.004,edge=G)
                if k==x:
                    a.box((k,p,h-.139),(.248,.282,.12),D,.008)
        # Steel straps wrap the outer ends of the top.
        a.box((x,0,h-.091),(.156,d+.033,.194),S,.012,edge=M)
        for y in (-1,1):
            with a.bind((x,y*(d/2+.011),h-.092),Rz(pi if y==1 else 0)):
                a.box(ZERO,(.221,.084,.187),G,.011,edge=L)
                peg(a,(0,-.044,0),.057)
                for s in (-1,1):
                    for z in (-.067,.067):peg(a,(.087*s,-.043,z),.008,n=6)
        for z in (.133 if large else .269,h-.168):
            a.box((0,side*(d/2-.17),z),(w-.336,.137,.111),D,.01,edge=P)
        a.box((x,0,.204),(.14,d-.271,.126),D,.009,edge=P)
    for k in range(8):
        y=d*((k+.5)/8-.5)
        a.box((0,y,h-.074),(w,d/8-.002,.148),P if k%3 else O,.009,edge=B)
    a.box((0,-d/2+.161,h-.191),(w-.504,.151,.143),P,.012,edge=D)
    for col in range(29 if not large else 0):
        x=(col-14)*.139
        a.box((x,-d/2+.153,.531),(.139,.102,.492),D if col%3 else W,.005,edge=O)
    if large:
        for y in (-1,1):
            with a.bind((0,y*(d/2-.016),h-.159),Rz(pi if y==1 else 0)):
                a.disc(ZERO,.131,.054,A,16,.014,G)
                peg(a,(0,-.029,0),.102)
    else:
        a.box((0,-d*.5+.093,.731),(3.998,.043,.071),S,.007,edge=M)
        a.box((0,-d*.5+.067,.726),(3.994,.021,.051),BLUE,.006)
        a.box((0,-d*.5+.064,.719),(3.981,.022,.013),WELL,.002)
        a.box((0,-d*.5+.121,.263),(3.961,.11,.128),P,.014,edge=B)
        badge(a,(0,-d*.5+.025,.493),.339,True)
        for s in (-1,1):
            ribbon(a,[(s*x,z,c) for x,z,c in (
                (.34,.558,.5),(.372,.474,.93),(.491,.458,1),(.678,.583,1.044),(.811,.608,.963),
                (.905,.553,.91),(.911,.456,.865),(.83,.394,.791),(.74,.417,.774),
                (.742,.494,.682),(.79,.508,.612),(.812,.472,.399))],-d*.5+.021,.081,.069,G,L,A,3)

def smithy(a):
    # The entire working face is a single polygon at 345 mm. The hardie end
    # terminates 32 mm beyond the centre of the gem. A wide vessel hangs free.
    skin='SmithFace'
    def row(left,right,w,corner,z):
        return [(left+corner,-w,z),(right-corner,-w,z),(right,-w+corner,z),(right,w-corner,z),
                (right-corner,w,z),(left+corner,w,z),(left,w-corner,z),(left,-w+corner,z)]
    def cast(rows,shades,cap):
        colors=[F]+[m for shade in shades for m in [shade]*8]+[cap]
        a.loft([row(*v) for v in rows],colors)
    cast([(-.326,.31,.215,.059,.000),(-.342,.326,.228,.069,.012),
          (-.342,.326,.228,.069,.064),(-.328,.312,.221,.067,.078),
          (-.219,.208,.165,.053,.106),(-.188,.181,.143,.044,.137),
          (-.185,.179,.141,.04,.176),(-.214,.196,.165,.036,.201),
          (-.236,.221,.176,.041,.219)],(M,S,E,M,S,F,S,M),S)
    cast([(-.211,.205,.168,.042,.183),(-.232,.244,.191,.037,.199),
          (-.246,.398,.194,.033,.266),(-.248,.417,.194,.023,.278),
          (-.248,.417,.194,.023,.336),(-.237,.406,.183,.017,.345)],
          (S,S,M,skin,E),skin)
    # A tapered horn spills down to the left, below the flat working face.
    horn=[]
    for x,w,base,top in ((-.202,.172,.181,.329),(-.267,.161,.204,.328),
                         (-.397,.103,.257,.324),(-.558,.037,.298,.318),(-.57,.026,.302,.315)):
        # Orientation follows -X.
        horn.append([(x,v,u) for u,v,_ in row(base,top,w,min(.008,(top-base)*.28),0)])
    a.loft(horn,[S]+[shade for i in range(len(horn)-1)
        for shade in (skin,E,skin,E,M,M,S,F)]+[M])
    # Small side notches below the bevel. Leave the entire top plane clear.
    for x,z,d in ((-.128,.063,.026),(.073,.064,.021),(.131,.333,.032),
                  (.282,.335,.043),(.32,.33,.019),(-.187,.334,.036),(-.151,.321,.022)):
        y=-.228 if z<.1 else -.194
        for offset,m in ((0,F),(.003,E)):
            a.tube([(x+offset,y,z),(x-d*.33+offset,y-.001,z-d*.44),
                    (x-d*.79+offset,y-.001,z-d)],[.0007,.00165,.00025],m,4)

def mallet():
    a=Cut('Молот кузнеца')
    # Centre of the head, not of its handle, is the rotary reference.
    def row(w,d,z):
        r=.022 if w>.076 else .015
        return [(-w+r,-d,z),(w-r,-d,z),(w,-d+r,z),(w,d-r,z),(w-r,d,z),(-w+r,d,z),(-w,d-r,z),(-w,-d+r,z)]
    a.loft([row(w,d,z) for w,d,z in ((.032,.032,-.147),(.036,.036,-.142),(.058,.059,-.087),
             (.073,.076,-.073),(.082,.074,-.057),(.084,.076,.057),(.075,.074,.081),
             (.068,.072,.126),(.058,.062,.141))],
             [M]+[E]*8+[M]*8+[S]*8+[E]*8+[K]*8+[E]*8+[M]*8+[E]*8+[M])
    a.cyl((0,-.084,0),.068,.06,A,12,.006,Rx(pi/2),G)
    a.cyl((0,.079,0),.046,.026,D,10,.004,Rx(pi/2),A)
    for sign in (-1,1):
        peg(a,(.083*sign,0,0),.024,Rz(pi*.5*sign))
    a.lathe(ZERO,[(.039,.091),(.043,.123),(.03,.194),(.032,.306),(.041,.413),(.043,.431),
           (.032,.456)],W,12,Rx(pi/2))
    for j in range(9):
        y=-.195-j*.023
        a.cyl((0,y,0),.035+.001*abs(3-j),.024,H if j%3 else D,12,.002,Rx(pi/2))
    for z,r,w in ((.126,.049,.026),(.176,.039,.013),(.401,.043,.021),(.432,.047,.017)):
        a.cyl((0,-z,0),r,w,A,12,.004,Rx(pi/2),G)
    a.cyl((0,-.451,0),.034,.022,O,12,.005,Rx(pi/2),B)
    finish('Forge.Hammer.Geo',a)
    t=bpy.data.objects['Forge.Hammer']
    t.location=(.931,-.436,.871)
    t.rotation_euler=(Rz(-.632)@Rx(.106)@Ry(-pi*.5)).to_euler()
    # Export an exact gripping axis and striking plane alongside the head.
    for key,p in (('Knuckle',(0,-.281,0)),('Heel',(0,0,-.147))):
        node=bpy.data.objects.new('Forge.Hammer.'+key,None)
        t.users_collection[0].objects.link(node)
        node.parent=t
        node.location=p

def signboard():
    a=Cut('Шансы • дуб и латунь')
    outline=[(-1.019,-.281),(-.911,-.394),(-.124,-.394),(-.077,-.441),(.077,-.441),(.124,-.394),
           (.894,-.394),(1.019,-.281),(1.019,.267),(.91,.387),(.14,.387),(.074,.438),
           (-.074,.438),(-.14,.387),(-.917,.387),(-1.019,.267)]
    plate(a,ZERO,outline,.133,.008,A,L,D)
    plate(a,(0,-.059,0),[(p.x,p.y) for p in folded(outline,.037)],.046,.006,O,G)
    for s in (-1,1):
        peg(a,(0,-.086,s*.365),.049)
        a.box((s*.773,.181,0),(.171,.287,.495),D,.02)
        for k in (-1,1):peg(a,(s*.953,-.087,k*.265),.038)
    obj=bpy.data.objects['Forge.Odds']
    obj.location=(1.34,.392,2.185)
    finish('Forge.Odds.Geo',a)

def station(root,fit):
    key=root.name
    if key=='Large':
        from ram11 import compactor
        compactor(root,fit)
        return
    a=Cut('Сдвоенный верстак' if key=='Bench' else 'Наковальня и столешница')
    w,d,h=fit['size_m']
    timber(a,w,d,h if key=='Bench' else 1.04,key=='Bench')
    if key=='Forge':
        # Reuse the old separate node for the metal, clearing the former bath entirely.
        tool=bpy.data.objects['Forge.Bath']
        tool.location=(-.194,-.371,h)
        tool.scale=(1,1,1)
        tool.rotation_euler=ZERO
        b=Cut('Сталь наковальни')
        smithy(b)
        # The marker is a zero-size coordinate on the unbroken metal surface.
        assert abs(max(z for x,y,z in b.v)-.345)<.00001
        anvil=finish('Forge.Bath.Geo',b)
        set_uv(anvil.data,{'SmithFace'},lambda p,f:((p.x+.66)*.902,(p.y+.287)*1.817)
               if f.normal.z>.665 else (p.x*.931,p.z*2.7))
        marker=bpy.data.objects.new('Forge.Anvil.Face',None)
        tool.users_collection[0].objects.link(marker)
        marker.parent=tool
        marker.location=(.385,0,.345)
        anvil.name='Forge.Anvil.Geo'
        tool.name='Forge.Anvil'
        mallet()
        signboard()
    if key=='Forge':
        a.v=[(x,y,z*h/1.04) for x,y,z in a.v]
    obj=finish(key+'.Geo',a)
    # Long grain crosses the board, short end grain follows the timber posts.
    set_uv(obj.data,{D,W},lambda p,f:((p.y if abs(f.normal.x)>.642 else p.x)*1.21,p.z*.727))
