section='Волосы'
bone('Bangs',(0,57,43),'Head',category='Follow')
loft('Hair root',[(33,0,4,9,10),(40,0,5,31,24),(54,0,8,45,41),(68,0,5,51,43),(83,0,-1,50,37),(100,0,-12,44,28),(118,0,-12,36,23),(128,0,-11,25,20)],'Hair','Head',20)
for i,s in SIDES:
    bone('Curls'+s,(44*i,76,15),'Head',category='Follow')
    for j,(x,y,d,w) in enumerate([(14,65,45,10),(26,69,41,9),(35,73,36,9),(40,80,30,9),(43,91,26,10),(47,103,23,11),(41,112,26,10),(38,122,23,8),(33,127,19,7),(54,111,12,8),(48,118,12,9),(47,91,9,9)]):
        bk='Head' if j<2 else 'Curls'+s
        a=.37*j+i
        blob('Ringlet.'+s+str(j),(i*x,y,d),(w,w*1.1,w*.9),'Hair' if j%3 else 'Curl',bk,10,.88)
        tube('Lock.'+s+str(j),[(i*(x+cos(a+k*.75)*w*(.74-.074*k)),y+sin(a+k*.75)*w*(.74-.074*k),d+w*(.45+.076*k)) for k in range(8)],
             [1,2.4,3.8,4.36,3.3,2.7,2,.86],'Curl' if j%2 else 'Hair',bk,7)
tube('Forelock',[(-1,53,43),(6,60,49),(7,66,54),(1,67,57),(-3,71,58),(-3,76,59),(1,77,59),(4,74,60)],[7,10,9,8,6,5,3,1],'Hair','Bangs',10)
tube('Forelock • crest',[(8,62,55),(2,64,62),(-4,68,63),(-6,73,62),(-3,78,62)],[1,2.2,2.7,1.8,.34],'Curl','Bangs')
section='Капюшон'
bone('Hood',(0,138,-10),'Head',category='Follow')
bone('Crown',(0,65,-34),'Hood',category='Equipment')
# Angular, bell-shaped cross sections with a rolled opening and return lining.
def hoodrow(w,top,bottom,d,f):
    edge=[(0,0,1),(.26,.044,.96),(.48,.118,.78),(.66,.177,.58),(.743,.33,.41),(.84,.5,.21),(1,.666,0),(.93,.755,.035),(.793,.861,.14),(.62,.943,.22),(.407,.984,.28),(.21,.998,.34),(0,1,.37)]
    profile=edge+[(-x,y,t) for x,y,t in edge[-2:0:-1]]
    out=[]
    for u,v,t in profile:

        y=mix(top,bottom,v)
        if d<5:y-=5.8*sin(pi*v)*clamp((20-top)/4)
        depth=d+t*f
        if d<-38:depth+=clamp((-d-38)/30)*(12*(2*v-1)**2)
        out.append(pos(u*w,y,depth))
    return out
hoodw=between('Hood','Crown',lambda x,y,d:clamp((136-y)/64)*clamp((51-d)/65))
shellrows=[hoodrow(*p) for p in COWL]
strip('Shell • hood',shellrows[:8],['Amber','Canvas','Gold','Canvas','Amber','Canvas','Sun'],'Hood',False,hoodw,reverse=True)
strip('Hood trim • fold',shellrows[7:9],'Burnt','Hood',False,hoodw,reverse=True)
strip('Hood trim • ribbon',shellrows[8:10],'Team','Hood',False,hoodw,reverse=True)
strip('Hood trim • facing',shellrows[9:],['Sun','Amber'],'Hood',False,hoodw,reverse=True)
inside=[shellrows[-1]]+[hoodrow(w*.92,t+4,b-4,d+4,f) for w,t,b,d,f in COWL[:6][::-1]]
strip('Lining',inside,'Wine','Hood',False,hoodw,reverse=True)
mesh('Nape',shellrows[0]+inside[-1],[tuple(range(24)),tuple(range(47,23,-1))],['Amber','Wine'],'Hood',hoodw)
for k in (0,3,6,9,15,18,21):
    tube('Hood panel • seam '+str(k),[point(r[k]) for r in shellrows[:8]],.68,'Piping','Hood',7,hoodw)
for i in [-1,1]:
    tube('Hood fold',[(i*x,y,d) for x,y,d in [(45,134,-24),(59,124,-20),(72,108,-16),(62,86,-10),(52,59,-6),(37,33,-7),(22,24,-10)]],[.54,1.2,1.3,1.5,1.3,.8,.41],'Amber','Hood',6,hoodw)
section='Очки'
bone('Goggles',(0,45,13),'Head',category='Follow')
bone('Lift',(0,52,1),'Goggles',category='Equipment')
for i,s in SIDES:
    octagon=[(-26,-13),(-17,-21),(12,-21),(25,-13),(28,5),(21,15),(10,18),(-17,18),(-26,12),(-28,-1)]
    def glass(u,v,d):
        x=32+.96*u-.31*v
        return i*x,38+.33*u+.94*v,57-.42*(x-26)+.53*v+d
    def rim(k,d):return [pos(*glass(x*k,y*k,d)) for x,y in octagon[::i]]
    strip('Gasket.'+s,[rim(.96,-17),rim(1.05,-11),rim(1.065,-6),rim(1.035,-4)],['Wine','Trim','Ink'],'Lift',reverse=True)
    strip('Frame.'+s,[rim(1,-6),rim(1,4),rim(.948,7),rim(.796,7),rim(.77,5)],['Boot','Pewter','Sole','Ink'],'Lift',reverse=True)
    strip('Lens.'+s,[rim(.784,5.25),rim(.7,6.6),rim(.51,7.2),rim(.32,7.8)],['Deep','Aqua','Tint'],'Lift',reverse=True)
    def glint(name,pts,mat,d):
        mesh(name,[pos(*glass(x,y,d)) for x,y in pts],[tuple(range(len(pts)))],mat,'Lift')
    glint('Glass • refraction',[(-12,10),(-7,4),(-4,4),(1,-2),(0,-5),(6,-11),(13,-10),(17,-5),(12,1),(14,3),(7,9)],'Team',8.04)
    glint('Glass • flash',[(-14,-4),(-14,-9),(-10,-9),(-10,-11),(-3,-11),(-3,-7),(-6,-7),(-6,-5),(-11,-5),(-11,0),(-14,0)],'Snow',8.23)
    glint('Glass • sparkle',[(11,5),(13,5),(13,3),(16,3),(16,7),(11,7)],'Pearl',8.2)
    pad('Hinge.'+s,(i*58,54,30),(10,14,14),'Leather','Lift',-.3*i)
    blob('Rivet.'+s,(i*62,54,33),(3,3,3),'Pewter','Lift')
tube('Nose bridge',[(x,34-4*cos(x*.14),56) for x in [-12,-6,0,6,12]],6,'Ink','Lift',10)
tube('Bridge pad',[(x,41-4*cos(x*.12),55) for x in [-9,0,9]],4,'Trim','Lift',8)
# Band and adjusters anchored to dome.
band=[(55,51,34),(52,53,22),(51,56,12),(53,59,2),(56,63,-12),(55,67,-27),(51,70,-40),(43,73,-53),(32,75,-62),(20,76,-67),(0,76,-69)]
path=band+[(-x,y,d) for x,y,d in reversed(band[:-1])]
def straprow(h,q):
    return [pos(x+(q+2.25+h*.22)*x/60,y+h,d+q*d/66) for x,y,d in path]
for j,(h1,h2,q,m) in enumerate([(-9,9,2.1,'Ink'),(-7,7,3.2,'Team')]):
    strip('Strap • '+str(j),list(zip(straprow(h1,-4),straprow(h1,q),straprow(h2,q),straprow(h2,-4))),m,'Lift',reverse=True)
for i in (-1,1):
    for k in [-1,1]:
        pad('Side keeper',(i*61,64+k*8,-16),(5,2.4,20),'Steel','Lift')
        pad('Side rail',(i*61,64,-16+k*9),(5,17,2.4),'Brass','Lift')
    pad('Slide',(i*62,64,-16),(4,16,3),'Steel','Lift')
