section='Волосы'
bone('Bangs',(0,57,43),'Head',category='Follow')
loft('Hair root',[(33,0,4,9,10),(40,0,5,31,24),(54,0,8,45,41),(68,0,5,51,43),(83,0,-1,50,37),(100,0,-12,44,28),(118,0,-12,36,23),(128,0,-11,25,20)],'Hair','Head',20)
for i,s in SIDES:
    bone('Curls'+s,(44*i,76,15),'Head',category='Follow')
    for j,(x,y,d,w) in enumerate([(14,60,44,8),(25,65,41,7),(34,69,37,8),(42,77,32,8),(46,90,30,7),(50,103,32,9),(47,112,33,9),(44,121,31,8),(38,127,26,7),(54,111,18,8),(48,118,15,9),(51,100,14,9)]):
        bk='Head' if j<2 else 'Curls'+s
        a=.57*j+i
        blob('Ringlet.'+s+str(j),(i*x,y,d),(w,w*1.1,w*.9),'Hair' if j%3 else 'Curl',bk,10,.88)
        tube('Lock.'+s+str(j),[(i*(x+cos(a+k*.75)*w*(.74-.074*k)),y+sin(a+k*.75)*w*(.74-.074*k),d+w*(.45+.076*k)) for k in range(8)],
             [1,2.4,3.8,4.36,3.3,2.7,2,.86],'Lock' if j%4==1 else 'Curl',bk,7)
tube('Forelock',[(-1,53,40),(4,61,44),(4,66,50),(-2,67,54),(-5,70,56),(-4,76,57),(-1,78,58),(2,76,58)],[7,9,9,8,6.8,6.1,4,1.8],'Hair','Bangs',10)
tube('Forelock • crest',[(10,65,51),(2,66,57),(-6,67,60),(-7,72,59),(-2,78,59)],[1,2.6,3.2,2.3,.55],'Curl','Bangs')
section='Капюшон'
bone('Hood',(0,138,-10),'Head',category='Follow')
bone('Crown',(0,65,-34),'Hood',category='Equipment')
# Angular, bell-shaped cross sections with a rolled opening and return lining.
def hoodrow(w,top,bottom,d,f):
    edge=[(0,0,1),(.245,.062,.95),(.478,.128,.81),(.681,.19,.68),(.775,.341,.41),(.866,.509,.25),(1,.652,0),(.906,.753,.02),(.79,.859,.1),(.62,.93,.14),(.412,.978,.21),(.21,.999,.29),(0,1,.32)]
    profile=edge+[(-x,y,t) for x,y,t in edge[-2:0:-1]]
    out=[]
    for u,v,t in profile:

        y=mix(top,bottom,v)
        if d<5:y+=2*sin(pi*v)*clamp((35-top)/9)
        depth=d+t*f
        if d<-38:depth+=clamp((-d-38)/30)*(9*max(0,.84-2*v)**2+5*max(0,v*2-1.2)**2)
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
    tube('Hood panel • seam '+str(k),[point(r[k]) for r in shellrows[:8]],[.16,.5,.5,.5,.5,.5,.47,.12],'Piping','Hood',7,hoodw)
for i in [-1,1]:
    # Keep the fold on the panel rather than crossing its silhouette.
    ridge=[point(shellrows[3][i*k]) for k in range(9,1,-1)]
    tube('Hood fold',ridge,[.12,.51,.68,.77,.71,.64,.41,.13],'Amber','Hood',6,hoodw)
section='Очки'
bone('Goggles',(0,45,13),'Head',category='Follow')
bone('Lift',(0,52,1),'Goggles',category='Equipment')
for i,s in SIDES:
    octagon=[(-26,-11),(-18,-18),(13,-18),(25,-10),(26,5),(21,14),(11,17),(-17,17),(-26,10),(-27,-3)]
    def glass(u,v,d):
        x=33+.912*u-.29*v
        return i*x,37.9+.3*u+.905*v-.3*d,53-.39*(x-26)+.56*v+d
    def rim(k,d):return [pos(*glass(x*k,y*k,d)) for x,y in octagon[::i]]
    strip('Gasket.'+s,[rim(1.04,-21),rim(1.07,-14),rim(1.065,-6),rim(1.035,-4)],['Wine','Boot','Ink'],'Lift',reverse=True)
    strip('Frame.'+s,[rim(1,-6),rim(1,4),rim(.952,7),rim(.837,7),rim(.799,5)],['Boot','Pewter','Sole','Ink'],'Lift',reverse=True)
    strip('Lens.'+s,[rim(.804,5.25),rim(.732,6.6),rim(.64,7.2),rim(.46,7.8)],['Deep','Aqua','Tint'],'Lift',reverse=True)
    def glint(name,pts,mat,d):
        mesh(name,[pos(*glass(i*x,y+.1*(1-i)*x,d)) for x,y in pts],[tuple(range(len(pts)))],mat,'Lift')
    glint('Glass • refraction',[(-12,10),(-7,4),(-4,4),(1,-2),(0,-5),(6,-11),(13,-10),(17,-5),(12,1),(14,3),(7,9)],'Team',8.18)
    glint('Glass • flash',[(-14,-4),(-14,-9),(-10,-9),(-10,-11),(-3,-11),(-3,-7),(-6,-7),(-6,-5),(-11,-5),(-11,0),(-14,0)],'Snow',9.62)
    glint('Glass • sparkle',[(11,5),(13,5),(13,3),(16,3),(16,7),(11,7)],'Pearl',9.2)
    pad('Hinge.'+s,(i*58,54,30),(10,14,14),'Leather','Lift',-.3*i)
    blob('Rivet.'+s,(i*62,54,33),(3,3,3),'Pewter','Lift')
tube('Nose bridge',[(x,34-5*cos(x*.14),54) for x in [-12,-6,0,6,12]],6,'Ink','Lift',10)
tube('Bridge pad',[(x,41-4*cos(x*.12),54) for x in [-9,0,9]],4,'Trim','Lift',8)
# Band and adjusters anchored to dome.
band=[(53,45,33),(51,49,21),(51,56,12),(53,59,2),(56,63,-12),(55,67,-27),(51,70,-40),(43,73,-53),(32,75,-62),(20,76,-67),(0,76,-69)]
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
