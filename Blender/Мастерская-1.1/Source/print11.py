"""Manually drawn enamel paint shapes. No image projection or copied pixels."""
from loft11 import *

class Brush:
    def __init__(self,a):
        self.a=a

    def shape(self,layer,m,points):
        self.a.profile(points,(0,-layer*.0029,0),.0008,m)

    def oval(self,l,m,x,z,w,h,ang=0,sides=23):
        self.shape(l,m,[(x+w*cos(t)*cos(ang)-h*sin(t)*sin(ang),
                         z+w*cos(t)*sin(ang)+h*sin(t)*cos(ang)) for t in circle(sides)])

    def stroke(self,l,m,rows,rad):
        path=[Vector(v) for v in rows]
        width=[rad]*len(rows) if isinstance(rad,(float,int)) else rad
        one=[];other=[]
        for i,p in enumerate(path):
            q=path[min(len(path)-1,i+1)]-path[max(0,i-1)]
            d=Vector((-q.y,q.x)).normalized()*width[i]
            one.append(tuple(p+d));other.append(tuple(p-d))
        self.shape(l,m,one+other[::-1])

def happy(a):
    p=Brush(a)
    buff='ToyLight';pale='Porcelain';beet='Cherry';ink='Thread';pink='RosePatch';ochre='Stripe'
    # Worn ochre rays in alternate lengths, peeking out from behind the ears.
    for i in range(34):
        t=i*2*pi/34+.041
        def ray(s,k):return sin(t+s)*k,.19+cos(t+s)*k*.763
        hi=2.195+.118*sin(i*1.374)
        p.shape(0,ochre,[ray(-.026,.976),ray(-.061,hi-.152),ray(-.028,hi),ray(.064,hi-.049),ray(.041,1.016)])
        if i%3:p.shape(0,pale,[ray(-.016,hi+.033),ray(-.018,hi+.077),ray(.017,hi+.134),ray(.041,hi+.032)])
    for s in (-1,1):
        # Front paws turn up like the old logo painted above the assembly line.
        p.stroke(1,buff,[(s*.344,-.379),(s*.739,-.226),(s*1.157,.032)],[.124,.156,.178])
        p.oval(2,buff,s*1.231,.092,.183,.193,.18*s)
        for k in (-1,0,1):
            p.oval(3,buff,s*(1.316+k*.077),.201-k*.094,.071,.156,s*(-.473-.583*k),13)
        p.stroke(4,pink,[(s*1.238,.197),(s*1.198,.161),(s*1.207,.083),(s*1.266,.036)],.019)
        p.oval(2,buff,s*.542,-1.066,.171,.296,-s*.738)
        p.oval(3,pink,s*.591,-1.006,.095,.152,-s*.738)
        # Asymmetric folded tips and an inner rose lining.
        p.stroke(1,buff,[(s*.221,.743),(s*.297,1.083),(s*.423,1.436),(s*.596,1.681),(s*.781,1.789)],
                 [.097,.126,.166,.197,.133])
        p.stroke(2,pink,[(s*.237,.819),(s*.34,1.114),(s*.441,1.402),(s*.635,1.691)],
                 [.031,.066,.094,.084])
        p.oval(3,pale,s*.868,1.641,.193,.329,s*.665+(.15 if s<0 else 0))
        p.oval(4,buff,s*.847,1.699,.172,.309,s*.713+(.14 if s<0 else 0))
    p.oval(3,pale,0,-.644,.54,.641)
    p.oval(4,buff,-.009,-.615,.53,.602)
    p.oval(5,pale,-.008,-.729,.353,.406)
    p.stroke(6,ink,[(.003,-.113),(-.009,-.477),(.025,-.738),(.003,-1.183)],.012)
    for k in range(7):
        z=-.22-.149*k
        p.stroke(7,ink,[(-.065,z),(.028,z+.008*sin(k*2.7)),(.082,z+.013*cos(k*7.7))],.016)
    p.stroke(6,beet,[(-.343,-.732),(-.29,-.61),(-.148,-.507),(.041,-.467),(.193,-.516),
             (.291,-.593),(.341,-.695)],.014)
    for i in range(-3,4):
        t=i*.458
        p.stroke(7,ink,[((.347+.057*j)*sin(t),-.743+(.269+.056*j)*cos(t)) for j in (-1,1)],.014)
    # Cheeks, laugh, thread crosses at the ear roots and the centre dart.
    p.oval(7,pale,0,.341,.767,.605)
    p.oval(8,buff,0,.37,.756,.593)
    for s in (-1,1):
        p.oval(9,buff,s*.587,.252,.178,.192)
        p.oval(10,pink,s*.515,.214,.137,.098)
        p.stroke(10,ink,[(s*.195,.328),(s*.218,.408),(s*.257,.463),(s*.319,.481),
            (s*.393,.448),(s*.426,.391),(s*.439,.327)],[.021,.031,.034,.033,.031,.032,.018])
        for k in (-1,1):p.stroke(10,ink,[(s*.334+k*.056,.693),(s*.334-k*.059,.831)],.017)
        p.stroke(10,ink,[(s*.274,.245),(s*.242,.184),(s*.156,.149),(s*.092,.167),(0,.211)],.025)
    p.stroke(10,ink,[(0,.283),(.005,.184)],.019)
    p.oval(11,ink,.006,.285,.087,.048)
    p.oval(12,beet,.006,.298,.061,.027)
    p.shape(10,ink,[(-.197,.15),(-.149,.032),(-.101,-.019),(-.033,-.047),
        (.057,-.038),(.132,.009),(.194,.159),(0,.198)])
    p.oval(11,beet,.002,.033,.117,.063)
    p.oval(12,pink,-.029,.041,.065,.044)
    p.stroke(10,'Tarnish',[(0,.954),(.014,.813),(-.009,.584)],.01)
    for z in (.733,.843,.927):p.stroke(11,ink,[(-.031,z-.009),(.048,z+.004)],.012)
    # Blank stitched ribbon runs along the foot of the picture.
    def ribbon(t,h):return (-1.516+3.839*t,-1.386-.291*sin(1.34*pi*t+.566)+h)
    p.shape(10,pale,[ribbon(i/39,.212) for i in range(40)]+[ribbon(i/39,-.204) for i in reversed(range(40))])
    for s in (-1,1):
        for i in range(24):
            p.stroke(11,'Tarnish',[ribbon((i+u)/24,s*.147) for u in (.03,.43,.797)],.016)

def shadow(a):
    p=Brush(a)
    shape=[(.283,0),(.559,.008),(.707,.045),(.804,.174),(.782,.326),(.668,.419),(.521,.391),
        (.418,.31),(.362,.234),(.369,.38),(.473,.527),(.53,.44),(.598,.458),(.622,.573),
        (.597,.728),(.528,.869),(.397,1.019),(.251,1.069),(.406,1.19),(.477,1.354),
        (.488,1.553),(.441,1.69),(.334,1.829),(.194,1.914),(.04,1.949)]
    p.shape(1,'Soot',shape+[(-x,y) for x,y in reversed(shape)])
    for s in (-1,1):
        with a.part('Ear'+str(int(s>0)),(.187*s,0,1.811)) as b:
            Brush(b).shape(2,'Soot',[(s*x,z) for x,z in [(-.084,-.057),(-.066,.199),
                (-.024,.421),(.041,.676),(.128,.813),(.238,.883),(.341,.839),
                (.401,.73),(.361,.597),(.133,.194),(.064,-.037)]])
