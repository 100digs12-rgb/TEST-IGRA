"""A dying ember, split staves and a riveted, fire-damaged ferrule."""
from math import sin,cos,pi,tau,sqrt
from random import Random
from mathutils import Vector as V, Matrix as M
from models.form import Rz,Ry,Rx,circle
from rods11 import paint as P
from heads11 import bands,stud,blade

def limb(a,path,seed):
    # Coupled irregular rings preserve individual fibres along the branches.
    rng=Random(seed)
    n=13
    rings=[]
    radius=[rng.uniform(.91,1.08) for t in range(n)]
    for j,(x,y,z,w) in enumerate(path):
        start=path[max(0,j-1)];end=path[min(len(path)-1,j+1)]
        axis=V(end[:3])-V(start[:3])
        axis.normalize()
        u=V((0,1,.0)).cross(axis).normalized();v=axis.cross(u)
        ring=[]
        for i,q in enumerate(circle(n)):
            t=q+.067*j
            rad=w*radius[i]*rng.uniform(.92,1.033)
            ring.append(V((x,y,z))+(cos(t)*u+sin(t)*v)*rad+axis*rng.uniform(-.11,.1)*w)
        rings.append(ring)
    paint=['Pitch','DarkElm','Pitch','Ashen','DarkElm','Split','Ashen','DarkElm','Pitch',
            'Pitch','Ashen','DarkElm','Split']
    mats=[P('Pitch')]
    for j in range(len(rings)-1):
        for i in range(n):
            col=paint[(i+seed)%n]
            if j==len(rings)-2 and rng.random()<.54:col='Split'
            if j==0 and rng.random()<.7:col='Pitch'
            mats.append(P(col))
    a.loft(rings,mats+[P('Split')])
    for i in range(0,n,3):
        q0=rng.randint(0,len(path)-4)
        line=[tuple(r[i]) for r in rings[q0:min(len(path),q0+4)]]
        a.tube(line,[.0007,.0034,.0022,.0005],P('Pitch' if rng.random()<.63 else 'Split'),5)

def band(a):
    # Flared steel band with a missing wedge; the smaller black iron liner
    # underneath is continuous and stops the split branch from slipping out.
    bands(a,[(.052,1.519),(.066,1.552),(.099,1.591),(.122,1.657),
            (.117,1.663),(.091,1.663)],['Sable','Ashen','Mail','Zinc','Pitch'])
    n=22
    rng=Random(311)
    for i in range(n):
        t=tau*(i+.54)/n-pi/2
        q=t+tau/n
        h=1.665+rng.uniform(-.012,.003)
        dr=.003*sin(t*4)
        gap=.048 if i in (0,15,21) else .002
        b=.012 if i==0 else .002
        rows=[]
        for r,z,skew in [(.106,1.582,.031),(.119,1.591,.008),(.132+dr,h-.014,-.017),
                         (.138+dr,h-.01,-.02),(.135+dr,h,-.024)]:
            p=t+gap*.5+skew
            e=q-gap*.5+skew
            rows.append([((r-w)*cos(u),(r-w)*sin(u),z-(b if w and i==0 else 0))
                         for u,w in [(p,0),(e,0),(e,.024),(p,.024)]])
        a.loft(rows,[P('Pitch')]+[P(m) for x in ('Zinc','DeadIron','Mail','Zinc')
            for m in (x,'Mail','Mail','Mail')]+[P('Edged')])
    for j,q in enumerate(circle(8)):
        with a.bind(rot=Rz(q+.419)):
            a.disc((0,-.126,1.622),.019,.011,P('Tarnished'),10,.002)
            a.orb((0,-.134,1.622),(.015,.01,.015),P('BrassRed'),9,6)
            a.box((0,-.144,1.623),(.014,.0024,.0032),P('Pitch'),.0006,Ry(q+1.1))
    # Irregular wrap at the lower junction
    a.hoop((0,0,1.575),.107,.011,P('SpentCloth'),20,6,Ry(-.084))
    a.hoop((0,0,1.587),.115,.008,P('Split'),20,6,Ry(.042))

def coal(a,z):
    h=1.753
    with a.bind((.002,.0,h),Ry(.194)):
        rng=Random(244)
        a.orb((0,0,0),(.085,.084,.093),P('Cinders'),12,8)
        # Sparse fault lines between plates reveal a pulsating core behind the crust.
        n=11
        def point(i,j):
            q=-pi/2+i*tau/n+.055*sin(j*4+i*3)
            t=(pi/2)*(.91*j/3)+.094*sin(i*3.436+j*4.4)
            r=.099+.006*cos(i*4.718-j*1.229)
            return V((r*cos(q)*cos(t),r*sin(q)*cos(t),1.057*r*sin(t)))
        for j in range(-3,3):
            for i in range(n):
                pts=[point(i%n,j),point((i+1)%n,j),point((i+1)%n,j+1),point(i%n,j+1)]
                mid=sum(pts,V())*.25
                border=.078 if j in (-1,0) or i in (0,10) else .017
                rows=[[mid.lerp(p,shrink)*rad for p in pts]
                      for rad,shrink in ((.77,.97),(1,1-border),(1.05,.736))]
                face=rng.choice(['Peat','Pitch','Wraith','Peat'])
                a.loft(rows,[P('Cinders')]+[P('Cinders')]*4+
                    [P('Wraith'),P('Peat'),P('DeadIron'),P('Pitch'),P(face)])
    with a.part('Ember',(.002,0,z+h)) as glow:
        glow.orb((0,0,0),(.092,.092,.098),P('EmberRind'),13,8)
        for t in (0,pi):
            with glow.bind(rot=Rz(t)@Ry(.21)):
                glow.orb((0,-.11,0),(.011,.005,.012),P('Thunder'),7,4)
                for q in circle(4):
                    glow.profile([(-.006,0),(.001,.052),(.005,.001)],
                        (0,-.108,0),.005,P('Inferno'),Ry(q))

def binding(a,z):
    with a.bind((-.094,-.074,1.574),Rz(-.662)):
        a.orb((0,0,0),(.042,.027,.039),P('Ashen'),9,5,Ry(.67))
        for i in (-1,0,1):
            a.hoop((.013*i,-.005,.0),.029,.01,P('SpentCloth' if i else 'Split'),12,5,Ry(pi/2+.496))
    with a.part('Tie',(-.099,-.078,z+1.563)) as tie:
        for i in range(3):
            length=(.217,.16,.118)[i]
            with tie.bind((.0,-.009*i,0),Rz(-.542+i*.524)@Ry((.303,.449,.868)[i])):
                field='SpentCloth' if i!=1 else 'Ashen'
                rings=[]
                for t,size in [(0,.019),(.27,.036),(.57,.027),(.81,.032),(1,.028)]:
                    x=sin(t*6)*.012
                    y=-.028*t-.021*sin(t*pi)
                    rings.append([(x+u*size,y+v*.009,-length*(t+(.097*sin(u*5) if t==1 else 0)))
                           for u,v in ((-1,-.60),(-1,.11),(-.28,.6),(.48,.16),(1,1.1),(1,.3),(.47,-.61),(-.29,-.25))])
                tie.loft(rings,[P(field)]+[P(m) for j in range(4) for m in ('Split',field,'Ashen',field,
                         'Split','Ashen',field,'Split')]+[P('Ashen')])
                for j in (-1,0,1):
                    end=-length*(1.17+.083*sin(3.83*j+i))
                    tie.profile([(-.012,-length*.88),(-.003,end),(.008,-length*.9)],
                        (j*.016-.004,-.031,0),.005,P(field if j else 'Split'))

def cursed(a,z,tier):
    assert tier==-1
    limb(a,[(.014,0,1.566,.044),(.082,.0,1.673,.056),(.132,.004,1.768,.059),
        (.149,.014,1.843,.052),(.127,.01,1.947,.044),(.091,.027,2.008,.022),(.048,.011,2.039,.002)],11)
    limb(a,[(.077,.02,1.651,.034),(.134,.01,1.703,.035),(.179,.0,1.731,.031),
        (.203,-.013,1.765,.023),(.226,-.012,1.829,.001)],37)
    limb(a,[(.136,-.014,1.783,.029),(.103,-.022,1.847,.029),(.078,-.023,1.861,.021),
        (.064,-.023,1.901,.002)],71)
    limb(a,[(-.037,.005,1.577,.063),(-.079,-.002,1.676,.049),(-.144,.003,1.767,.05),
        (-.145,.009,1.83,.038),(-.111,.007,1.882,.029),(-.067,-.016,1.921,.015),
        (-.036,-.018,1.939,.001)],8)
    limb(a,[(-.136,.0,1.765,.031),(-.128,-.017,1.829,.027),
        (-.088,-.03,1.877,.022),(-.057,-.039,1.898,.001)],19)
    limb(a,[(0,.0,1.616,.068),(.012,.075,1.674,.046),(-.022,.114,1.744,.029),
        (-.012,.133,1.831,.002)],49)
    band(a);coal(a,z);binding(a,z)
    return 1.872
