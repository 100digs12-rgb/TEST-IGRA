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
        if d<14:
            # Rounded cranium above the temples, bell-shaped hem below the band.
            wscale=1-clamp((.60-v)/.25)*.065
            u*=wscale
            y-=clamp(1-v/.32)*min(9,abs(u)*24)
        elif d>=16:
            y-=clamp((d-16)/3)*max(0,v-.91)*12
        if d<5:y+=2*sin(pi*v)*clamp((35-top)/9)
        depth=d+t*f-9*clamp((v-.82)/.17)*clamp((d-7)/9)
        if d<-38:depth+=clamp((-d-38)/30)*(9*max(0,.84-2*v)**2+5*max(0,v*2-1.2)**2)
        # Recess the crown and taper the lower nape to the rear panel.
        if d<-15:
            nape=clamp((-d-15)/53)
            depth+=nape*(5.2*clamp((.51-v)/.43)+13*clamp((v-.67)/.33)-2*clamp(1-abs(v-.67)/.19))
        out.append(pos(u*w,y,depth))
    return out
hoodw=between('Hood','Crown',lambda x,y,d:clamp((136-y)/64)*clamp((51-d)/65))
shellrows=[hoodrow(*p) for p in COWL]
strip('Shell • hood',shellrows[:8],['Amber','Canvas','Gold','Canvas','Amber','Canvas','Sun'],'Hood',False,hoodw,reverse=True)
strip('Hood trim • fold',shellrows[7:9],'Burnt','Hood',False,hoodw,reverse=True)
strip('Hood trim • ribbon',shellrows[8:10],'Canvas','Hood',False,hoodw,reverse=True)
strip('Hood trim • facing',shellrows[9:],['Sun','Amber'],'Hood',False,hoodw,reverse=True)
inside=[shellrows[-1]]+[hoodrow(w*.92,t+4,b-4,d+4,f) for w,t,b,d,f in COWL[:6][::-1]]
strip('Lining',inside,'Wine','Hood',False,hoodw,reverse=True)
# Build the rear panel in courses so the buckle follows the actual sloping nape.
courses=[tuple(dict.fromkeys((j,j+1,(-j-1)%24,(-j)%24))) for j in range(12)]
mesh('Nape',shellrows[0]+inside[-1],courses+[tuple(24+k for k in reversed(poly)) for poly in courses],['Amber']*12+['Wine']*12,'Hood',hoodw)
for k in (0,3,6,9,15,18,21):
    tube('Hood panel • seam '+str(k),[point(r[k]) for r in shellrows[:8]],[.16,.5,.5,.5,.5,.5,.47,.12],'Piping','Hood',7,hoodw)
for i in [-1,1]:
    # Keep the fold on the panel rather than crossing its silhouette.
    ridge=[point(shellrows[3][i*k]) for k in range(9,1,-1)]
    tube('Hood fold',ridge,[.12,.51,.68,.77,.71,.64,.41,.13],'Amber','Hood',6,hoodw)
section='Очки'
from mathutils.bvhtree import BVHTree
hat=[v for r in shellrows[:8] for v in r]
hat_faces=list(courses)
for k in range(7):
    for j in range(24):
        a,b=k*24+j,k*24+(j+1)%24
        hat_faces.append((a,b,b+24,a+24))
hat_bvh=BVHTree.FromPolygons(hat,hat_faces)
def fit_hat(v,direction):
    # Project towards the real dome from outside even on foreshortened side panels.
    n=direction.normalized()
    hit=hat_bvh.ray_cast(v+n*.46,-n)[0]
    if hit is None or (v-hit).length>.17:hit=hat_bvh.find_nearest(v)[0]
    return hit
bone('Goggles',(0,45,13),'Hood',category='Follow')
bone('Lift',(0,52,1),'Goggles',category='Equipment')
for i,s in SIDES:
    cx,cy,cd,slope,pitch=EYEWEAR
    outward=Vector((.33*i,-.80,.65)).normalized()
    def glass(u,v,d):
        x=cx+.956*u-.285*v
        return pos(i*x,cy+.281*u+.78*v,cd-slope*(x-cx)+pitch*v)+outward*d/PX
    def rim(k,d):return [glass(x*k,y*k,d) for x,y in RIM[::i]]
    edge=rim(.985,0)
    seat=[]
    for j,p in enumerate(edge):
        a=edge[j-1]
        for k in range(4):seat.append(a.lerp(p,k/4))
    bottom=[fit_hat(q,outward)-.0018*outward for q in seat]
    # The conforming foam returns under the entire frame, never a pair of pedestals.
    lip=[p+outward*.008 for p in seat]
    strip('Gasket.'+s,[bottom,[a.lerp(b,.55) for a,b in zip(bottom,lip)],lip],['Wine','Boot'],'Lift',False,reverse=True)
    strip('Frame.'+s,[rim(.99,1.8),rim(1,6.6),rim(.948,8.35),rim(.837,8.35),rim(.799,7.2)],['Sole','Pewter','Sole','Ink'],'Lift',reverse=True)
    strip('Lens.'+s,[rim(.804,7.41),rim(.732,8.4),rim(.64,9),rim(.46,9.3)],['Deep','Aqua','Tint'],'Lift',reverse=True)
    def glint(name,pts,mat,d):
        mesh(name,[glass(i*x,y+.1*(1-i)*x,d) for x,y in pts],[tuple(range(len(pts)))],mat,'Lift')
    glint('Glass • refraction',[(-12,10),(-7,4),(-4,4),(1,-2),(0,-5),(6,-11),(13,-10),(17,-5),(12,1),(14,3),(7,9)],'Team',9.55)
    glint('Glass • flash',[(-14,-4),(-14,-9),(-10,-9),(-10,-11),(-3,-11),(-3,-7),(-6,-7),(-6,-5),(-11,-5),(-11,0),(-14,0)],'Snow',9.86)
    glint('Glass • sparkle',[(11,5),(13,5),(13,3),(16,3),(16,7),(11,7)],'Pearl',9.78)
tube('Nose bridge',[(x,34-4*cos(x*.14),50) for x in [-12,-6,0,6,12]],5.8,'Sole','Lift',10)
tube('Bridge pad',[(x,38-4*cos(x*.12),49) for x in [-9,0,9]],3.6,'Leather','Lift',8)
# Arc length runs around the nape, the band rises towards either temple.
def web(u,h,z):
    a=u/63
    n=Vector((sin(a),cos(a),0))
    y=89-36*(1-cos(a))/1.27+h
    o=pos(0,y,-3)
    v=hat_bvh.ray_cast(o+n*.5,-n)[0]
    return v+z*n/PX
def loop_on_band(name,u,w,height,z,t,mat):
    rings=[]
    for j in range(9):
        x=u+w*(j/8-.5)
        rings.append([web(x,h,z+q) for h,q in [(-height/2,0),(-height/2,t),(height/2,t),(height/2,0)]])
    strip(name,rings,mat,'Lift')
rows=[]
for j in range(-60,61):
    u=j*1.98
    rows.append([web(u,h,z) for h,z in [(-8.6,-.38),(-8.6,1.7),(-7.3,2.52),(0,2.67),(7.3,2.52),(8.6,1.7),(8.6,-.38)]])
strip('Strap • woven',rows,'Leather','Lift')
def band_frame(title,u,w,h,z,mat):
    for sign in (-1,1):
        tube(title+' • crossbar',[point(web(u+w*j/8+(.12*h*sign*(1 if u>0 else -1) if abs(u)>1 else 0),sign*h/2,z)) for j in range(-4,5)],1.26,mat,'Lift',8)
        tube(title+' • rail',[point(web(u+sign*w/2+.24*h*j/4*(1 if u>0 else -1) if abs(u)>1 else u+sign*w/2,h*j/4,z)) for j in range(-2,3)],1.32,mat,'Lift',8)
    tube(title+' • tongue',[point(web(u+w*j/8,0,z+.02)) for j in range(-4,1)],.95,mat,'Lift',7)
loop_on_band('Buckle pad',0,24,20.5,2.48,1.12,'Ink')
band_frame('Goggle slide',0,22,18,4.52,'Steel')
for i,s in SIDES:
    # Both folded ends descend underneath the elastic and into the hood.
    profile=[(-9.45,-.58),(-9.58,2.8),(-8.76,4.15),(-7.3,4.48),(0,4.55),(7.3,4.48),(8.76,4.15),(9.58,2.8),(9.45,-.58)]
    turns=[]
    for h,z in profile:
        turns.append([web(33*i+u,h,z+rise) for u,rise in [(-3.35,-1.46),(-3.35,-.3),(-2.87,.13),(2.87,.13),(3.35,-.3),(3.35,-1.46)]])
    strip('Keeper.'+s,turns,['Piping','Amber','Gold','Canvas','Canvas','Amber','Amber','Piping'],'Lift')
    loop_on_band('Adjuster backing.'+s,62*i,25,17.4,2.4,.74,'Strap')
    band_frame('Adjuster.'+s,62*i,22,17.6,3.8,'Brass')
    loop_on_band('End loop.'+s,i*81,4.5,17.8,2.34,1.4,'Plum')
    # Short angled tab between strap and outer cheek of the frame.
    tip=glass(22,5,-4)
    start=web(111*i,0,1.3)
    hinge=[]
    for f in (0,.5,1):
        mid=start.lerp(tip,f)
        hinge.append([mid+Vector((i*q,0,-h))/PX for h,q in [(-8,-3),(-8,2),(8,2),(8,-3)]])
    strip('Hinge.'+s,hinge,'Sole','Lift')
    band_frame('Hinge buckle.'+s,109*i,11,15,3.7,'Pewter')
