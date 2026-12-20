"""Bosses for the factory, in metres. Mirrored arms are intentionally different.
The model faces -Y in Blender. On the front drawing the conical right arm is on the left.
"""
from math import *
from models.form import *

cloth=['BearNap','RoseNap','MossNap']
patches=['Ochre','RosePatch','ToyLight']
pad=['Teddy','Bunny','ToyLight']

def seam(a,points,width=.067,r=.012,col='Cord',across=(1,0,0),n=2):
    a.tube(points,.82*r,'Thread',6)
    d=Vector(across)*width
    for j in range(1,len(points)-1,n):
        point=Vector(points[j])
        lean=(Vector(points[j+1])-Vector(points[j-1])).normalized()*sin(j*3.856)*.012
        a.tube([point-d-lean,point+d+lean],r,col,7)
        for s in (-1,1):
            a.orb(point+(d+lean)*s,.98*r,col,6,3)

def patch(a,project,u,v,du,dv,tilt,mat,thread='Cord',w=.011):
    # The patch follows the curvature of its part, including the edge of the rump and cheek.
    cs,sn=cos(tilt),sin(tilt)
    def pt(x,y,h):
        return project(u+du*x*cs+dv*y*sn,v-du*x*sn+dv*y*cs,h)
    n=6
    verts=[]
    for i in range(n+1):
        for j in range(n+1):
            x=2*j/n-1;y=2*i/n-1
            q=1-.071*(abs(x*y)**3)
            verts.append(pt(x*q,y*q,.012))
    faces=[]
    for i in range(n):
        for j in range(n):
            k=i*(n+1)+j
            faces.append((k,k+1,k+n+2,k+n+1))
    a.mesh(verts,faces,mat)
    for sign in (-1,1):
        for side in range(2):
            def turn(x,y,z):return pt(x,y,z) if side else pt(y,x,z)
            for i in range(3):
                x=(i-1)*.683
                path=[turn(x+.05,.78*sign,.011),turn(x,sign*.984,.027),turn(x-.06,1.176*sign,.007)]
                a.tube(path,w,thread,6)
                a.orb(path[0],.94*w,thread,6,3)
            path=[turn(x,sign*(1-.056*abs(x)**2.4),.013) for x in (-.96,-.66,-.32,0,.32,.66,.96)]
            a.tube(path,w*.566,thread,4)

def sphere(center,scale,rot=I):
    def pt(u,v,add=0):
        x,y,z=scale
        return Vector(center)+rot@Vector(((x+add)*cos(v)*sin(u),-(y+add)*cos(v)*cos(u),(z+add)*sin(v)))
    return pt

def scar(a,project,p,q,n,bright):
    x,y=p;u,v=q
    path=[project(x+(u-x)*i/n,y+(v-y)*i/n,.022) for i in range(n+1)]
    a.tube(path,.025,'Scar' if bright else 'Thread',6)
    a.tube([project(x+(u-x)*i/n,y+(v-y)*i/n,.039) for i in range(n+1)],.014,'RedHot' if bright else 'Tarnish',6)
    for i in range(1,n,2):
        t=i/n
        def at(delta,h):
            return project(x+(u-x)*t+(v-y)*delta,y+(v-y)*t-(u-x)*delta,h)
        a.tube([at(-.108,.016),at(0,.049),at(.108,.016)],.0155,'Hex' if bright else 'Cord',6)
        for k in (-1,1):a.orb(at(.108*k,.012),.021,'Thread',6,4)

def legs(a,kind):
    m=cloth[kind];ink=pad[kind]
    for i,s in enumerate((-1,1)):
        with a.part("Thigh"+str(i),(.451*s,.033,1.866)) as u:
            mid=(s*.151,-.067,-.293)
            scale=(.392,.437,.674)
            rot=Ry(-s*.419)@Rx(-.118)
            u.orb(mid,scale,m,16,10,rot)
            proj=sphere(mid,scale,rot)
            if i==0:patch(u,proj,-.26,.012,.696,.466,.32,patches[kind],w=.014)
            else:scar(u,proj,(-.22,.43),(.51,-.71),10,False)
            with u.part('Knee',(.268*s,-.138,-.625)) as low:
                low.orb((0,0,0),(.349,.35,.323),m,12,8)
                low.orb((s*.092,.097,-.553),(.447,.478,.648),m,16,10,Ry(-s*.12)@Rx(.121),power_z=.884)
                low.tube([(0,0,-.076),(.084*s,.054,-.498),(.13*s,.1,-.923)],[.33,.432,.36],m,12)
                if i==0:scar(low,sphere((0,0,0),(.349,.35,.323)),(2.85,.61),(3.69,-.55),6,True)
                with low.part('Foot',(.141*s,.145,-.882)) as b:
                    start=len(b.v)
                    b.orb((.023*s,-.132,-.037),(.535,.767,.409),m,18,10,Rz(s*.131),power_z=.796,power_x=.91)
                    b.orb((.098*s,-.699,-.12),(.451,.25,.331),ink,14,9,Rz(s*.128))
                    b.v[start:]=[(x,y,max(-.359,z)) for x,y,z in b.v[start:]]
                    path=[(s*.103+.415*sin(t),-.786-.058*cos(t),-.18+.238*cos(t)) for t in (l*.253 for l in range(-7,8))]
                    b.tube(path,.015,'Thread',6)
                    for j in (-1,0,1):
                        b.tube([(.099*s+j*.169,-.951+.02*j*j,-.31),(.099*s+j*.159,-.968+.022*j*j,-.179),
                                (.099*s+j*.152,-.937+.021*j*j,.006)],.008,'Tarnish',5)

def core(a):
    # A pulsing, asymmetric stuffed heart with hooked vessels and the red spiral of the Abyss.
    a.orb((0,0,-.036),(.313,.237,.297),'Scar',14,8)
    a.tube([(-.051,0,-.12),(.025,0,-.25),(.123,.038,-.415)],[.226,.155,.029],'Cherry',10)
    for sign in (-1,1):
        a.orb((.162*sign,-.033,.114),(.213,.193,.198),'Cherry',12,8)
        a.tube([(.11*sign,.056,.186),(.16*sign,.014,.3),(.28*sign,.014,.372),(.301*sign,.082,.438)],
               [.111,.087,.047,.021],'Cinder',8)
        a.tube([(.14*sign,-.171,.21),(.268*sign,-.188,.113),(.179*sign,-.198,.013),(.234*sign,-.14,-.17)],
               [.02,.015,.022,.005],'Blaze',6)
    points=[]
    for j in range(32):
        angle=j*.398
        r=.205-j*.0052
        points.append((r*sin(angle),-.243-.022*j/31,r*cos(angle)-.022))
    a.tube(points,.024,'Hex',6)
    a.orb((0,-.26,-.026),.043,'Filament',8,5)

def body(b,kind):
    m=cloth[kind];patchMat=patches[kind]
    # Elevation relative to the hips, transverse radius, depth and front-to-back offset.
    rows=[(-.481,.101,.121,.011),(-.406,.373,.414,.057),(-.272,.593,.584,.054),
        (-.08,.734,.685,.065),(.1,.761,.778,.037),(.281,.771,.877,.02),
        (.481,.813,.91,.002),(.675,.907,.943,0),(.86,.997,.954,.02),
        (1.087,1.055,.928,.035),(1.296,1.074,.909,.087),
        (1.461,1.017,.818,.092),(1.594,.916,.742,.13),(1.716,.694,.565,.163),
        (1.815,.483,.367,.135),(1.861,.21,.17,.117)]
    def at(u,z,h=0):
        for r,q in zip(rows,rows[1:]):
            if r[0]-.0002<=z<=q[0]+.0002:
                t=(z-r[0])/(q[0]-r[0])
                x,y,d=[a+(b-a)*t for a,b in zip(r[1:],q[1:])]
                return Vector(((x+h)*sin(u),d-(y+h)*cos(u),z))
        raise ValueError(z)
    def flank(a,start,stop,offset,n):
        vs=[]
        for z,*_ in rows:
            vs.extend([at(start+(stop-start)*j/n,z)-offset for j in range(n+1)])
        fs=[]
        for j in range(len(rows)-1):
            for i in range(n):
                k=j*(n+1)+i
                fs.append((k,k+1,k+n+2,k+n+1))
        a.mesh(vs,fs,m)
    flank(b,pi/4,7*pi/4,Vector((0,0,0)),24)
    for z,x,y,d in (rows[0],rows[-1]):b.orb((0,d,z),(x*1.07,y*1.09,.046),m,12,4)
    b.orb((0,-.153,.598),(.68,.492,.944),'Thread',14,10)
    for s in (-1,1):
        pivot=Vector((s*.641,-.667,.675))
        with b.part('Flap'+str(int(s>0)),pivot) as flap:
            flank(flap,min(0,s*pi/4),max(0,s*pi/4),pivot,4)
            def on(u,z,h):return at(u,z,h)-pivot
            if s==1:
                seam(flap,[on(0,z,.011) for z,*_ in rows[1:-1]],.073,.016)
                patch(flap,on,.477,.631,.237,.305,.505,patchMat,w=.014)
                scar(flap,on,(.009,.524),(.205,.344),4,True)
            else:scar(flap,on,(-.642,1.102),(-.002,.527),10,True)
            for k in range(8):
                pt=on(s*.015,.181+.155*k,-.045)
                flap.orb(pt,(.048,.038,.06),'Thread',7,4)
            # Lining on the reverse side of the opening.
            for j in range(8):
                z=.05+j*.153
                p=[on(s*.013,z,.007),on(s*.013,z+.153,.007),on(s*.029,z+.153,-.142),on(s*.029,z,-.147)]
                flap.mesh(p,[(0,1,2,3) if s>0 else (3,2,1,0)],'Scar')
    seam(b,[at(pi,z,.013) for z,*_ in rows[1:]],.085,.018)
    patch(b,at,pi+.561,1.183,.293,.276,-.375,patchMat,w=.016)
    patch(b,at,pi-.626,-.063,.365,.216,-.708,patchMat,w=.014)
    with b.part('Heart',(0,-.513,.675)) as heart:core(heart)

def drill(a):
    axis=Vector((-.802,-.463,-2.613))
    n=14
    w=axis.normalized()
    u=w.cross(Vector((1,0,0))).normalized()
    v=w.cross(u)
    rings=[]
    profile=[(.009,.384),(.056,.482),(.127,.5),(.213,.47),(.235,.48),(.256,.431),
        (.287,.453),(.384,.398),(.403,.361),(.441,.395),(.533,.331),(.564,.284),
        (.586,.312),(.684,.232),(.708,.21),(.725,.218),(.82,.148),(.946,.047),(1,.006)]
    for j,(t,r) in enumerate(profile):
        ring=[]
        for i,q in enumerate(circle(n)):
            x=q+.083*j
            z=t+.019*sin(x*3+.4*j)*min(1,r*6)
            rr=r*(1+.045*cos(x*4+.81*j))
            ring.append(axis*z+rr*(cos(x)*u+sin(x)*v))
        rings.append(ring)
    mats=['Cinder']
    for j in range(len(rings)-1):
        for i in range(n):
            line=j in (4,7,10,13)
            ink='Cinder' if i in (0,1,8) else 'Horn'
            if line:ink='RedHot' if (i+j)%5!=1 else 'Blaze'
            if j>14:ink='Cinder' if j==15 else 'RedHot'
            mats.append(ink)
    a.loft(rings,mats+['Blaze'])
    for j in (3,10):
        pts=[rings[k][j] for k in range(4,len(rings),2)]+[rings[-1][j]]
        a.tube(pts,[.014,.011,.014,.019,.013,.011,.009,.006,.003][:len(pts)],'Blaze',5)
    a.tube(rings[1],.031,'Hex',5,loop=True)
    for j in range(n):
        d=(rings[2][j]-axis*.127).normalized()
        a.tube([rings[0][j]+d*.013,rings[1][j]+d*.042,rings[2][j]+d*.007],.016,'Scar',6)

def arms(b,kind):
    m=cloth[kind]
    with b.part('Spike',(-1.026,-.036,1.41)) as a:
        a.orb((0,0,.011),(.502,.507,.495),m,16,10)
        with a.part('Needle',(-.096,-.026,-.064)) as needle:drill(needle)
    with b.part('Arm',(1.014,.007,1.42)) as a:
        a.orb((0,0,0),(.449,.491,.455),m,14,9)
        a.orb((.193,0,-.321),(.358,.393,.582),m,14,9,Ry(-.471))
        with a.part('Elbow',(.334,0,-.641)) as low:
            mid=(.101,-.008,-.207)
            low.orb(mid,(.409,.42,.577),m,14,9,Ry(-.369))
            with low.part('Paw',(.204,-.065,-.552)) as paw:
                paw.orb((0,0,0),(.518,.513,.559),m,16,10)
                paw.orb((.055,-.364,-.189),(.365,.203,.326),pad[kind],14,9,Ry(-.321))
                patch(paw,sphere((0,0,0),(.518,.513,.559)),.15,.627,.591,.329,-.386,patches[kind],w=.014)
                patch(paw,sphere((0,0,0),(.518,.513,.559)),pi-.62,.107,.547,.515,.337,patches[kind],w=.013)
                for k in (-1,0,1):
                    paw.tube([(.009+k*.123,-.566+.029*k*k,-.207),(.05+k*.13,-.558+.019*k*k,-.293),
                              (.065+k*.126,-.494+.024*k*k,-.41)],.008,'Tarnish',5)

def button(a):
    a.disc((0,0,0),.166,.066,'Thread',14,.013,'Scar')
    a.disc((0,-.045,0),.141,.053,'Cinder',16,.016,'Scar')
    a.hoop((0,-.068,0),.128,.014,'RedHot',16,6)
    for k in (-1,1):
        for j in (-1,1):
            a.orb((k*.066,-.075,j*.066),(.023,.011,.022),'Horn',6,4)
        a.tube([(-.063,-.08,-.063*k),(0,-.104,0),(.063,-.08,.063*k)],.012,'Hex',6)

def horns(a,s):
    pts=[(.32*s,-.106,.439),(.404*s,-.138,.577),(.416*s,-.173,.693),
         (.401*s,-.218,.812),(.339*s,-.258,.923),(.247*s,-.296,1.02)]
    a.orb(pts[0],(.186,.181,.122),'Scar',11,5,Ry(.436*s))
    a.tube(pts,[.147,.151,.117,.091,.053,.005],'Horn',11)
    a.tube(pts[3:],[.093,.055,.003],'Cinder',10)
    a.tube(pts[4:],[.052,.001],'RedHot',10)
    a.tube([(.415*s,-.288,.702),(.404*s,-.309,.815),(.339*s,-.311,.925),pts[-1]],
           [.004,.013,.01,.004],'Blaze',5)
    for i in range(1,4):
        a.hoop(pts[i],[.147,.148,.118,.089][i],.008,'Cinder',10,4,
               Ry(.17*s-i*i*.064*s)@Rx(.34))

def ear(b,k,s):
    m=cloth[k]
    if k==1:
        # One erect and one hanging ear, each built along curved transverse sections.
        rows=[(0,0,0,.148,.121),(.07,0,.277,.189,.116),(.148,.024,.591,.258,.139),
              (.162,.054,.92,.31,.141),(.128,.093,1.162,.258,.127),
              (.084,.126,1.283,.174,.098),(.068,.135,1.353,.076,.065)]
        if s>0:
            rows=[(0,0,0,.147,.116),(.145,.065,.258,.168,.104),(.337,.086,.416,.226,.139),
                  (.601,.027,.384,.254,.146),(.871,-.132,.218,.221,.148), (1.012,-.208,.113,.167,.117),
                  (1.086,-.27,.064,.082,.086)]
        hoops=[]
        for i,(x,y,z,rx,ry) in enumerate(rows):
            old=rows[max(0,i-1)];nxt=rows[min(len(rows)-1,i+1)]
            tilt=atan2((nxt[0]-old[0])*s,nxt[2]-old[2])
            hoop=[]
            for j,t in enumerate(circle(16)):
                v=Ry(tilt)@Vector((rx*cos(t),ry*sin(t),0))
                if j in (11,12,13):v.y+=.043
                hoop.append(Vector((s*x,y,z))+v)
            hoops.append(hoop)
        mats=[m]
        for j in range(len(hoops)-1):mats.extend(['Scar' if 10<=i<14 and j>0 and j<5 else m for i in range(16)])
        b.loft(hoops,mats+[m])
        for k in (10,14):
            b.tube([hoop[k] for hoop in hoops[1:]],.018,'RosePatch',6)
        b.orb((rows[-1][0]*s,rows[-1][1],rows[-1][2]),.081,m,10,5)
    else:
        wide=k==2
        w=.676 if wide else .319
        z=.708 if wide else .334
        with b.bind((0,0,0),Rz(s*(.384 if wide else .322))@Ry(s*.232)):
            loops=[]
            mat=[m]
            n=16
            rows=[(.146,.29,m),(.096,.73,m),(-.003,1,m),(-.114,.998,m),(-.175,.881,m),
                  (-.134,.744,'Teddy' if wide else 'Thread'),(-.091,.63,'Teddy'),(-.056,.29,pad[k])]
            for j,(y,r,c) in enumerate(rows):
                loops.append([(w*cos(t)*r-.161*s*z*r*sin(t),y*(1.14 if wide else .61),z*sin(t)*r) for t in circle(n)])
                if j>0:mat.extend([c]*n)
            b.loft(loops,mat+[pad[k]])

def trunk(a):
    pts=[(0,0,0),(0,-.171,-.046),(.047,-.348,-.119),(.142,-.513,-.217),(.227,-.625,-.359),
        (.263,-.673,-.49),(.251,-.7,-.621),(.212,-.75,-.684),(.116,-.854,-.68),(.061,-.936,-.62)]
    rs=[.211,.218,.183,.156,.132,.122,.114,.111,.114,.126]
    a.tube(pts,rs,'Teddy',12)
    for j in range(1,len(pts)-1):
        tangent=Vector(pts[j+1])-Vector(pts[j-1])
        a.hoop(pts[j],rs[j],.009,'Thread',12,5,tangent.to_track_quat('Z','Y').to_matrix())
    tangent=(Vector(pts[-1])-Vector(pts[-2])).normalized()
    rot=tangent.to_track_quat('Z','Y').to_matrix()
    a.hoop(pts[-1],.106,.023,'Elephant',12,6,rot)
    a.cyl(Vector(pts[-1])+.007*tangent,.087,.024,'Tarnish',12,.011,rot)
    for s in (-1,1):a.orb(Vector(pts[-1])+rot@Vector((s*.039,0,.018)),.029,'Thread',8,5)

def mask(a,kind):
    m=cloth[kind];scale=(.674,.632,.612)
    a.orb((0,0,0),scale,m,24,16)
    proj=sphere((0,0,0),scale)
    seam(a,[proj(0,q*.144,.007) for q in range(-3,19)],.069,.013)
    if kind==0:patch(a,proj,.463,.696,.326,.323,-.478,'Ochre',w=.011)
    for i,s in enumerate((-1,1)):
        origin=(s*.614,.102,.365) if kind==0 else (s*.349,.143,.407) if kind==1 else (s*.907,.17,.148)
        with a.part("Ear"+str(i),origin) as part:ear(part,kind,s)
        with a.part("Horn"+str(i)) as horn:horns(horn,s)
        with a.bind((s*.283,-.564,.002),Rz(s*.392)):button(a)
    if kind==2:
        with a.part("Trunk",(0,-.56,-.106)) as p:trunk(p)
    with a.part("Maw",(0,-.418,-.194)) as g:
        g.orb((0,-.037,-.064),(.454,.256,.242),pad[kind] if kind!=2 else m,16,10)
        if kind!=2:
            g.profile([(-.113,.037),(-.094,.083),(.092,.083),(.115,.033),(.029,-.05),(-.026,-.05)],
                      (0,-.286,.046),.091,'Scar' if kind==1 else 'Thread')
            g.tube([(0,-.307,.043),(0,-.311,-.093)],.013,'Horn',6)
        def position(i,z=0):
            x=i/5*.381
            h=-.13+.095*(i/5)**2+z
            y=-.037-.261*sqrt(max(.02,1-(x/.454)**2-((h+.064)/.242)**2))
            return x,y-.012,h
        g.tube([position(i) for i in range(-5,6)],.02,'Horn',6)
        for j in range(-5,5):
            k=.041 if j%2==0 else .056
            p=[position(j,k),position(j+.34,-.009),position(j+.77,-.057),position(j+1,.023)]
            g.tube(p,.018,'Horn',6)
            if j%2==0:g.tube([position(j-.107,-.034),position(j,.013),position(j+.03,.086)],.014,'Horn',5)

def beast(a,kind):
    legs(a,kind)
    with a.part("Spine",(0,0,1.675)) as b:
        body(b,kind)
        arms(b,kind)
        with b.part("Head",(0,-.347,1.958)) as h:mask(h,kind)

def build(make):
    for i,(key,name,detail) in enumerate([
        ('Bear','медведь','Тёмная обивка, охристые заплаты, маленькие круглые уши и заплата над глазом.'),
        ('Hare','заяц','Розовое полотно, одно длинное ухо поднято, второе свешивается к плечу.'),
        ('Elephant','слон','Потёртый оливковый плюш, широкие уши и загнутый хобот.')]):
        make(key,'Босс фабрики — '+name,'Фабрика-игрушек/'+str(i+23)+'-Босс-'+name,
            detail+' Оторванную лапу сменило остриё правой руки, целая левая лапа стала тяжелее. На груди два края шва, под ними отдельное сердце.',
            'Превращение из игрушки, тяжёлая походка, взмах, выпад, рывок по прямой, оглушение с открытием сердца, падение на колени и обратное превращение.',
            'Проверить опору стоп, крайние положения рук, линию сердца после удара о стену, доступность головы и вид с обратной стороны.',
            beast,i)
