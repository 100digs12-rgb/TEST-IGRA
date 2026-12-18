from models.ornament import *
from models.building import arch
from random import Random

def pillow(a,p,r,buttons,mat='Velour',rot=I):
    """Quilted continuous padded face stitched to a rolled edging."""
    w,d,h=r
    with a.bind(p,rot):
        grid=16
        verts=[];fs=[];ms=[]
        for j in range(grid+1):
            t=2*j/grid-1
            for i in range(grid+1):
                u=2*i/grid-1
                x=w*u*(1-.109*t**6);z=h*t*(1-.113*u**6)
                y=-d*(.66+.303*(1-u**6)*(1-t**6))
                for bx,bz in buttons:
                    dx,dz=(u-bx)*w,(t-bz)*h
                    q=hypot(dx,dz)
                    y+=d*(.29*exp(-(q/.075)**2)+.115*exp(-abs(abs(dx)-abs(dz))/.024)*exp(-(q/.26)**2))
                verts.append((x,y,z))
                if i*j:
                    at=len(verts)-1
                    face=(at-grid-2,at-grid-1,at,at-1)
                    inner=any(abs((abs(u-1/grid-bx)*w)-abs((t-1/grid-bz)*h))<.021 and hypot((u-bx)*w,(t-bz)*h)<.216 for bx,bz in buttons)
                    fs.append(face)
                    ms.append('VelvetD' if inner else 'Velvet' if min(i,j,grid-i+1,grid-j+1)==1 and (i+j)%3!=0 else mat)
        side=grid+1
        edge=[*range(grid)]+[grid+side*j for j in range(grid)]+[side*side-1-j for j in range(grid)]+[side*(grid-j) for j in range(grid)]
        points=[verts[k] for k in edge]
        a.tube([(x*.996,y-.002,z*.996) for x,y,z in points[::2]],.006,'Cord',5,True)
        for sy,scale,m in [(-.36,1.015,'Velvet'),(.67,.987,'Velour'),(.93,.88,'VelvetD')]:
            new=[]
            for x,y,z in points:
                new.append(len(verts));verts.append((x*scale,d*sy,z*scale))
            for idx,k in enumerate(edge):
                fs.append((edge[idx-1],new[idx-1],new[idx],k));ms.append(m)
            edge=new
        fs.append(tuple(reversed(edge)));ms.append('VelvetD')
        a.mesh(verts,fs,ms)
        for bx,bz in buttons:
            a.orb((bx*w,-.627*d,bz*h),(.029,.029,.029),'Brassy',9,5)

def seat_unit(key,count):
    single=count==1
    w,d,h=SIZES[key]
    title='Диван' if not single else ('Кресло • L' if key.endswith('L') else 'Кресло • R')
    with model(key,title) as a:
        for i in [-1,1]:
            for j in [-1,1]:
                a.box((i*(w/2-.155),j*.415,.082),(.172,.171,.16),'Elm',.014)
                a.box((i*(w/2-.155),j*.415,.144),(.178,.174,.035),'Bronze',.008)
            sx=i*(w/2-.146)
            a.box((sx,.005,.442),(.276,1.08,.61),'Velour',.042,edge='Velvet')
            a.orb((sx,-.012,.817),(.181,.181,.587),'Velour',16,10,Rx(pi/2),.36,.94)
            # Round end caps and concentric piping at both ends of a rolled arm.
            for j in [-1,1]:
                with a.bind((sx,j*.54,0),Rz(pi if j==1 else 0)):
                    a.box((0,-.013,.456),(.178,.061,.551),'VelvetD',.027)
                    a.disc((0,-.02,.811),.146,.089,'VelvetD',18,.021,'Velvet')
                    a.hoop((0,-.066,.811),.136,.008,'Cord',18)
                    for z in [.272,.437,.602,.812]:
                        a.disc((0,-.052,z),.066,.047,'Burnish',10,.008)
                        a.bolt((0,-.081,z),.05)
                    for k in range(10):
                        a.box((i*.078,-.047,.204+k*.047),(.005,.007,.023),'Cord')
            a.tube([(sx+i*.162,j,.748) for j in [-.468,-.38,0,.359,.443]],.008,'Seam',5)
        a.box((0,0,.291),(w-.39,1.034,.318),'VelvetD',.047,edge='Velour')
        a.box((0,-.515,.292),(w-.48,.076,.226),'Velour',.027)
        a.box((0,.407,.575),(w-.197,.29,.862),'Velour',.068,edge='VelvetD')
        a.tube([(-w/2+.116,.556,.936),(w/2-.116,.556,.936)],.012,'Cord')
        for n in range(count):
            x=0 if single else (n-1)*L['seat_pitch']
            pad=.43 if single else .4
            i=n if not single else 3 if key.endswith('L') else 4
            with a.part('Seat'+str(i),(x,0,0)) as s:
                pillow(s,(0,-.132,.454),(pad,.117,.434),[],'Velour',Rx(-pi/2))
                buttons=[(-.41,.295),(.41,.295),(0,-.243)] if single else [(0,.124)]
                pillow(s,(0,.316,.895),(pad,.202,.374 if single else .399),buttons,'Velour',Rx(-.127))

def furniture():
    for k in ['ChairL','ChairR','Sofa']:seat_unit(k,3 if k=='Sofa' else 1)
    with model('Table','Круглый столик') as a:
        for q in circle(4):
            with a.bind((0,0,0),Rz(q+pi/4)):
                a.box((.406,0,.236),(.151,.178,.453),'Oak',.016,Ry(-.286),'Honey')
                a.box((.35,0,.423),(.181,.201,.057),'Bronze',.009)
        a.cyl((0,0,.444),.66,.136,'Gunmetal',28,.011,edge='Burnish')
        a.cyl((0,0,.513),.653,.022,'Beam',28)
        for q in circle(12):a.orb((.656*cos(q),.656*sin(q),.44),.038,'Gilt',8,5)
        for i,m in enumerate(['Plank3','Oak','Honey','Oak','Plank3','Elm','Oak']):
            l,r=[-0.654+(i+j)*1.308/7 for j in (0,1)]
            l+=.002;r-=.002
            xs=[l+(r-l)*k/5 for k in range(6)]
            a.profile([(x,-sqrt(.654**2-x*x)) for x in xs]+[(x,sqrt(.654**2-x*x)) for x in xs[::-1]],(0,0,.523),.021,m,Rx(-pi/2))
    with model('Carpet','Ковёр') as a:
        w,d,h=SIZES['Carpet']
        a.box((0,0,.009),(w,d,.018),'VelvetD',.006)
        a.box((0,0,.018),(w-.06,d-.06,.004),'RedD')
        for i in range(4):
            r,l=(w,d) if i%2==0 else (d,w)
            with a.bind((0,0,0),Rz(i*pi/2)):
                for j in [.065,.098,.376]:
                    a.box((0,l/2-j,.021),(r-2*j+.01,.013,.003),'Brassy')
                n=round((r-.45)/.45)
                for k in range(n):
                    x=-r/2+.225+k*(r-.45)/n
                    y=l/2-.224
                    size=.146 if k==0 else .109
                    for j in range(-4,5):
                        f=size/4.5
                        a.box((x,y+f*j,.022),(f*(9-2*abs(j)),f+.0001,.003),'Honey')
                    a.box((x,y,.024),(size*.59,.034,.002),'VelvetD')
                    a.box((x,y,.0243),(.034,size*.59,.002),'VelvetD')
                    a.box((x+.227,y,.023),(.053,.053,.003),'Brassy',0,Rz(.785))

def log(a,at,r,l,rot,hot=False):
    with a.bind(at,rot):
        a.cyl((0,0,0),r,l,'Pitch' if hot else 'Bark',9,.009,edge='Bronze')
        for s in [-1,1]:
            a.cyl((0,0,l*.5*s),r*.865,.008,'Ember' if hot else 'Honey',9)
            a.hoop((0,0,l*.505*s),r*.48,r*.044,'Burnish',9,4,I)
        for t in circle(7):
            with a.bind((0,0,0),Rz(t)):
                a.tube([(r*.96,0,-.389*l),(r*.964,-r*.222,-.167*l),(r*.959,.04*r,.087*l),(r*.959,.18*r,.24*l)],r*.038,'Flame' if hot else 'Elm',4)

def blaze(a,w,h,m):
    a.lathe((0,0,0),[(w*.35,0,w*.51),(w,.18*h,w*.58),(.65*w,.42*h,w*.43,-.14*w,0),(.46*w,.63*h,w*.37,.27*w,0),(.24*w,.79*h,w*.17,.14*w,0),(.012*w,h,w*.028,-.22*w,0)],m,7)

def hearth():
    with model('Hearth','Камин') as a:
        rng=Random(5)
        for i in range(-2,3):
            a.box((i*.806,-.073,.114),(.805,1.44,.224),'Slate' if i%2 else 'Stone',.034)
        a.box((0,.455,1.1),(3.68,.342,1.96),'Joint',.033)
        for j in range(6):
            for i in range(-3,4):
                a.box((i*.407+.20*(j%2),.272,.345+j*.255),(.399,.168,.247),'Pitch' if rng.random()<.54 else 'Iron',.017)
        for i in [-1,1]:
            for j in range(3):
                a.box((i*(1.46-.02*j),-.014,.397+j*.343),(.827-j*.047,1.117-.053*j,.342),'Stone' if (i+j)%3 else 'Slate',.042,Ry(i*.024))
            a.box((i*1.50,.057,1.6),(.55,1,.75),'Slate',.021)
            a.box((i*1.53,-.431,1.77),(.337,.335,.455),'Beam',.027,Rx(-.14),'Elm')
            a.bolt((i*1.53,-.626,1.76),.074)
            for x in [-.11,.105]:a.box((i*1.53+x,-.623,1.85),(.044,.018,.221),'Oak',.006)
        arch(a,-1.09,1.09,1.207,1.09,.587,.357,1.088,-.005,11,('Stone','Slate'))
        for i in [-1,1]:
            a.profile([(x*i,z) for x,z in [(0,2.214),(.58,1.71),(1.1,1.25),(1.5,1.248),(1.73,2.25)]],(0,.098,0),.902,'Slate')
        a.box((0,-.018,2.17),(4.03,1.291,.353),'Elm',.04,edge='Oak')
        for i in [-1,1]:
            a.box((1.884*i,0,2.169),(.14,1.339,.392),'Iron',.017,edge='Bronze')
            for z in [2.08,2.253]:a.bolt((i*1.887,-.676,z),.048)
            for j in range(6):
                a.box((i*rng.uniform(.39,1.71),-.669,rng.uniform(2.07,2.296)),(rng.uniform(.06,.3),.007,.014),'Honey')
        skull(a,(0,-.687,2.152),.175)
        for j in range(6):
            w=max(.618,1.58-.18*j)
            off=.27*w*(1 if j%2 else -1)
            for i in [-1,1]:a.box((i*(w/2+.004)+off/2,.062,2.516+.405*j),(w-i*off,.979,.408),'Slate' if (j+i)%3 else 'Stone',.041,Ry(-i*.012))
        for i in [-1,1]:
            a.cyl((i*1.592,-.35,2.365),.172,.043,'Iron',12,.013)
            a.cyl((i*1.592,-.35,2.507),.109,.26,'Wax',10,.011)
            for j in range(6):
                q=pi+j*.59
                a.orb((i*1.592+.09*cos(q),-.35+.09*sin(q),2.591),(.032,.026,.057+.024*(j%2)),'Ivory',7,4)
            with a.part('Wick'+str(i),(i*1.592,-.35,2.629)) as candle:blaze(candle,.047,.18,'Hot')
        for x,y,z in [(i*.271,-.21,.346) for i in [-1,0,1]]+[(-.135,-.21,.569),(.14,-.2,.569),(0,-.19,.794)]:
            log(a,(-2.246+x,y,z-.21),.139,1.02,Rx(pi*.5)@Ry(.043))
        for j in range(25):
            a.orb((rng.uniform(-.857,.857),rng.uniform(-.57,.087),.264),(.093,.066,.048),rng.choice(['Ember','Iron','Flame','Chain']),7,4)
        for j in [-1,1]:
            log(a,(j*.19,-.123,.463+j*.09),.136,1.35,Ry(pi*.5+j*.33)@Rx(j*.198),True)
        for z in [.292,.555]:a.box((0,-.685,z),(1.97,.071,.071),'Chain',.008,edge='Bronze')
        for j in range(-4,5):a.box((j*.221,-.685,.41),(.041,.045,.33),'Iron',.008)
        for i in [-1,1]:
            a.box((i*.893,-.542,.327),(.086,.38,.219),'Iron',.015)
            a.tube([(i*x,-.67,z) for x,z in [(.937,.232),(.945,.61),(.819,.758),(.798,.878),(.879,.959),(.989,.938),(1.01,.836),(.936,.786),(.896,.83)]],.045,'Iron',7)
        for j in range(11):
            with a.part('Fire'+str(j),((j%6-2.5)*.298 if j<6 else (j-8)*.262,-.143 if j<6 else -.41,.35)) as fire:
                k=1-abs(j%6-2.5)/4
                blaze(fire,.172+rng.random()*.079,(1.292 if j<6 else .98)*k+rng.random()*.22,'Flame' if j<6 else 'Glow')
                with fire.bind((.018,-.063,0)):blaze(fire,.162,.683*k,'Glow' if j<6 else 'Hot')

def create():
    furniture()
    hearth()
