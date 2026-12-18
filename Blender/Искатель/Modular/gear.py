def buckle(label,x,y,d,w,h,b):
    s=1 if d>0 else -1
    pad(label+' • keeper',(x,y,d),(w+3,h+3,4),'Ink',b)
    for k in (-1,1):
        pad(label+' • rail',(x+k*w/2,y,d+s*2.7),(2.6,h+2,3),'Steel',b)
        pad(label+' • crossbar',(x,y+k*h/2,d+s*2.7),(w,2.4,3),'Steel',b)
    pad(label+' • tongue',(x-w*.21,y,d+s*3.4),(w*.48,2,2.4),'Brass',b)
def ghost(label,x,y,d,scale,b):
    # Hand-built pixel motif on a separate raised, faceted badge.
    s=1 if d>0 else -1
    path=[(-6,8),(-4,3),(-7,1),(-9,-2),(-7,-3),(-6,0),(-4,0),(-4,-5),(-2,-8),(0,-9),(2,-8),(4,-4),(4,0),(6,0),(7,-3),(9,-2),(7,1),(4,3),(6,8),(2,6),(0,9),(-2,6)]
    def art(suffix,pts,depth,m):
        patch(label+suffix,[(x+u*scale,y+v*scale) for u,v in pts],d+s*depth,m,b,2.1)
    art(' • silhouette',path,1.3,'Team')
    for i in [-1,1]:
        art(' • eye',[(i,-3),(i*2,-5),(i*3,-3),(i*2,-4)],2.1,'Ink')
    art(' • grin',[(-3,-2),(0,-1),(3,-2),(2,1),(0,2),(-2,1)],2.1,'Ink')
section='Капюшон'
bone('Hood',(0,134,-13),'Head',category='Follow')
bone('Crown',(0,72,-31),'Hood',category='Equipment')
# Back -> face opening -> return inside. Ring edges describe the seam lines.
outline=[(0,55),(-26,62),(-48,70),(-59,91),(-70,110),(-55,125),(-36,135),(-18,139),(0,140),(18,139),(36,135),(55,125),(70,110),(59,91),(48,70),(26,62)]
def hoodrow(width,top,bottom,d,front):
    return [pos(x*width,top+(y-55)/85*(bottom-top),d+front*max(0,(1-abs(x/70)**1.4))*(1-.35*clamp((y-112)/27))) for x,y in outline]
profiles=[(.36,44,124,-68,0),(.69,30,133,-57,0),(.89,23,141,-38,0),(1.06,22,146,-9,4),(1.095,30,147,8,7),(1.06,47,146,14,32),(1.035,53,145,17,45),(1.015,54,143,18,47),(.95,58,140,17,47),(.91,60,139,14,45)]
hoodrows=[hoodrow(*r) for r in profiles]
hoodw=between('Hood','Crown',lambda x,y,d:clamp((127-y)/75)*clamp((54-d)/65))
strip('Shell • hood',hoodrows[:7],['Canvas','Canvas','Gold','Canvas','Gold','Sun'],'Hood',False,hoodw)
strip('Rim • edge',hoodrows[6:8],'Ochre','Hood',False,hoodw)
strip('Rim • team piping',hoodrows[7:9],'Team','Hood',False,hoodw)
strip('Rim • inner lip',hoodrows[8:],'Ochre','Hood',False,hoodw)
inner=[hoodrows[-1]]+[hoodrow(w*.92,t+3,bot-4,d+4,f) for w,t,bot,d,f in reversed(profiles[:5])]
strip('Lining • hood',inner,'Strap','Hood',False,hoodw)
mesh('Nape • closed back',hoodrows[0]+inner[-1],[tuple(range(15,-1,-1)),tuple(range(16,32))],['Canvas','Strap'],'Hood',hoodw)
for j in [0,2,4,6,10,12,14]:
    tube('Hood • seam '+str(j),[point(r[j]) for r in hoodrows[:7]],.64,'Piping','Hood',6,hoodw)
ghost('Hood ghost',0,107,-68.1,1.99,'Hood')
section='Очки'
bone('Goggles',(0,52,15),'Head',category='Follow')
bone('Lift',(0,55,0),'Goggles',category='Equipment')
for i,s in SIDES:
    outline=[(-26,-15),(-12,-22),(10,-21),(24,-14),(28,-4),(27,12),(18,21),(-11,21),(-24,14),(-28,0)]
    def lens(u,v,depth):
        x=31+u*.932-v*.331
        return (i*x,40+v*.93+u*.33,57-.35*(x-26)+.33*v+depth)
    def frame(a,depth):
        return [pos(*lens(u*a,v*a,depth)) for u,v in outline[::i]]
    strip('Goggle • frame.'+s,[frame(.88,-12),frame(1,-6),frame(1,5),frame(.93,9),frame(.8,10),frame(.75,7)],['Trim','Ink','Boot','Pewter','Ink'],'Lift',reverse=True)
    strip('Lens • glass.'+s,[frame(.76,7.15),frame(.73,8.75),frame(.5,9.5)],['Petrol','Team'],'Lift',reverse=True)
    for j,(u,v,w,h) in enumerate([(-9,-6,9,4),(-13,-3,4,4),(9,9,4,2)]):
        pad('Specular.'+s+str(j),lens(u,v,10.25),(w,h,1.1),'Snow','Lift',i*.36)
    pad('Clip.'+s,(i*58,57,27),(8,15,12),'Pewter','Lift')
tube('Bridge',[(i,35-4*cos(i/10),59) for i in [-12,-6,0,6,12]],5,'Ink','Lift',10)
# Strap follows the actual dome, obtained by ray casting the outer shell.
from mathutils.bvhtree import BVHTree
shell=next(o.data for o,b,w,p in objects if o.name=='Shell • hood')
tree=BVHTree.FromPolygons([v.co for v in shell.vertices],[list(f.vertices) for f in shell.polygons])
def strap(j,offset,dr):
    a=j*2*pi/72
    y=58-16*cos(a)+offset
    ray=Vector((sin(a),-cos(a),0))
    loc=tree.ray_cast(pos(0,y,0)+ray*.58,-ray)[0]
    r=loc.dot(ray)*PX if loc is not None else 58
    if cos(a)<-.85:r=max(r,68)
    return pos(0,y,0)+ray*((r+dr)/PX)
strip('Goggles • webbing',[[strap(j,z,d) for j in range(72)] for z,d in [(-8,2.7),(-6,3.8),(6,3.8),(8,2.7)]],['Ink','Team','Ink'],'Lift',False,reverse=True)
buckle('Goggles rear',0,74,-71,21,15,'Lift')
for i in [-1,1]:
    pad('Adjuster',(i*60,60,-10),(6,18,17),'Steel','Lift')
    pad('Slot',(i*63.3,60,-10),(1,12,12),'Strap','Lift')
