"""Original fourth coffer — indigo-lined rim, pinned lock and luminous ribbons."""
from math import sin,cos,pi
from models.form import I,Rx,Ry,Rz,circle


def inlay(a):
    for s in (-1,1):
        a.box((s*.519,0,.423),(.037,.734,.481),'Purple',.015,edge='Thread')
        a.box((0,s*.369,.423),(1.069,.043,.481),'Purple',.017,edge='Thread')
        a.box((.548*s,0,.671),(.073,.764,.032),'Bronze',.007,edge='Gilt')
        a.box((0,s*.367,.671),(1.09,.053,.032),'Bronze',.007,edge='Gilt')
        a.cyl((s*.354,.432,.714),.043,.292,'Tarnish',12,.006,Ry(pi/2),edge='Gilt')
        for q in (-1,1):
            a.cyl((s*.354+q*.079,.437,.714),.055,.019,'Bronze',12,.004,Ry(pi/2),edge='Gilt')
        a.cyl((.094*s,-.483,.69),.033,.049,'Tarnish',11,.005,Ry(pi/2),edge='Gilt')
        a.box((s*.094,-.463,.659),(.039,.042,.076),'Bronze',.008,edge='Gilt')
        for i in range(-2,3):
            a.cyl((i*.195,.365*s,.685),.008,.011,'Tarnish',7,.002)
        for j in (-1,1):
            a.box((.595*s,j*.424,.073),(.157,.162,.13),'Bronze',.014,edge='Gilt')
            for z in (.154,.411,.619):
                a.disc((s*(.556+.04*abs(z-.41)),j*.47,z),.015,.026,'Tarnish',8,.003,edge='Brassy')
    a.cyl((0,-.483,.69),.019,.282,'Tarnish',11,.004,Ry(pi/2),edge='Gilt')
    a.box((0,0,.192),(.995,.69,.041),'Purple',.014,edge='Thread')
    for j in (-1,1):
        a.box((j*.475,0,.216),(.023,.668,.021),'Burnish',.005)
        a.box((0,j*.317,.216),(.945,.024,.021),'Burnish',.005)


def clasp(a):
    for s in (-1,1):
        a.cyl((s*.053,0,0),.035,.037,'Brassy',11,.005,Ry(pi/2),edge='Gilt')
        a.box((s*.084,-.051,-.13),(.012,.009,.166),'Bronze',.003,edge='Gilt')
    a.hoop((0,-.058,-.12),.054,.006,'Tarnish',12,5)
    a.hoop((0,-.062,-.12),.046,.0036,'Gilt',12,5)
    a.disc((0,-.066,-.12),.026,.009,'Night',11,.002)
    a.profile([(-.009,-.13),(-.019,-.2),(.019,-.2),(.009,-.13)],(0,-.066,0),.009,'Night')
    a.disc((0,-.071,-.12),.008,.012,'Rim1',8,.002)


def lining(a):
    for s in (-1,1):
        a.box((s*.517,0,-.023),(.051,.712,.024),'Brassy',.009,edge='Gilt')
        a.box((0,s*.334,-.023),(1.05,.04,.026),'Brassy',.007,edge='Gilt')
        for k in (-1,1):
            a.cyl((.51*s,.333*k,-.036),.014,.016,'Tarnish',8,.003)
        a.orb((s*.275,-.478,.036),(.051,.039,.049),'Porcelain',9,6)
        a.cyl((s*.272,-.481,.034),.053,.026,'Brassy',10,.003,Ry(.11*s),edge='Gilt')
        for j in range(3):
            a.cyl((s*(.604-j*.068),-.458+j*.062,.156+j*.081),.017,.041,'Bronze',8,.004,Rx(pi/2),edge='Burnish')
    # One quilt, not a row of floating cushions. The major diamonds turn in towards the pins.
    pts=[];faces=[]
    for j in range(25):
        for i in range(33):
            x=(i-16)*.031
            y=(j-12)*.026
            fold=abs(sin((x/.248+y/.208)*pi)*sin((x/.248-y/.208)*pi))
            pts.append((x,y,-.021-.028*fold**.48))
            k=33*j+i
            if i and j:faces.append((k-1,k,k-33,k-34))
            if (i-16)%4==0 and (j-12)%4==0 and ((i-16)//4+(j-12)//4)%2==0 and abs(x)<.48 and abs(y)<.301:
                a.cyl((x,y,-.031),.014,.016,'Brassy',9,.004,edge='Gilt')
    a.mesh(pts,faces,'Jester')


def glow(a):
    for j in range(3):
        path=[]
        for k in range(28):
            q=j*2*pi/3+k*.138
            r=.281-k*.0058
            path.append((r*cos(q),.91*r*sin(q),-.173+k*.014))
        a.tube(path,[.005+.008*sin(pi*k/27)**2 for k in range(28)],'Rim1',5)
        a.orb(path[-1],.018,'Rim1',6,4)
    for i in range(8):
        x=(.092+.021*(i%3))*sin(2.4*i)
        y=.074*cos(2.4*i)
        a.lathe((x,y,.019*i-.013),[(.002,-.071),(.024,0),(.002,.064)],'Rim1',4)
