def clasp(title,x,y,d,w,h,b):
    v=1 if d>0 else -1
    pad(title+' • backing',(x,y,d),(w+5,h+5,4),'Ink',b)
    for k in (-1,1):
        pad(title+' • rail',(x+k*(w/2),y,d+v*3),(2.8,h+1.5,3.8),'Steel',b)
        pad(title+' • bar',(x,y+k*h/2,d+v*3),(w+1.4,2.7,3.8),'Steel',b)
    pad(title+' • latch',(x-w*.25,y,d+v*4),(w*.56,2,2),'Brass',b)
def emblem(title,x,y,d,r,b):
    sign=1 if d>0 else -1
    def add(pts,mat,z):
        patch(title+' '+mat,[(x+u*r,y+v*r) for u,v in pts],d+sign*z,mat,b,1.35)
    add([(0,-10),(3,-9),(5,-6),(5,-1),(7,-2),(8,-5),(10,-4),(9,-1),(6,2),(4,2),(5,5),(8,8),(3,7),(0,10),(-3,7),(-8,8),(-5,5),(-4,2),(-6,2),(-9,-1),(-10,-4),(-8,-5),(-7,-2),(-5,-1),(-5,-6),(-3,-9)],'Team',1)
    for i in [-1,1]:add([(i,-5),(i*2,-7),(i*3,-5),(i*2,-5.7)],'Ink',2)
    add([(-3,-3),(0,-2.5),(3,-3),(2,0),(0,1.3),(-2,0)],'Ink',2)
section='Очки'
clasp('Goggle slide',0,76,-73,22,17,'Lift')
section='Капюшон'
# Sample the surface of the nape for a curved embroidered back badge.
from mathutils.bvhtree import BVHTree
hat=[v for r in shellrows[:8] for v in r]
hat_faces=[tuple(range(24))]
for k in range(7):
    for j in range(24):
        a,b=k*24+j,k*24+(j+1)%24
        hat_faces.append((a,b,b+24,a+24))
hat_bvh=BVHTree.FromPolygons(hat,hat_faces)
def nape(u,v):
    p=hat_bvh.ray_cast(pos(u,v,-95),Vector((0,-1,0)))[0]
    return point(p)[2] if p else -59
emblem('Phantom',0,110,-70,1.93,'Hood')
for obj,j,w,p in objects:
    if obj.name.startswith('Phantom'):
        for vt in obj.data.vertices:
            u,v,d=point(vt.co)
            vt.co=pos(u,v,nape(u,v)+d+70-.31-(.52 if 'Ink' in obj.name else 0))
        obj.data.update()
section='Разгрузка'
for i,s in SIDES:
    bone('Strap'+s,(32*i,165,1),'Chest',category='Follow')
    path=[(40,222,11),(37,211,24),(34,200,30),(32,184,33),(32,169,30),(35,157,19),(37,154,6),(37,155,-8),(35,160,-22),(31,174,-31),(28,184,-33),(29,194,-33),(35,209,-27),(40,219,-17),(41,222,-5),(40,222,11)]
    rows=[]
    for j,(x,y,d) in enumerate(path):
        a=path[j-1 if j else -2];c=path[j+1 if j<len(path)-1 else 1]
        normal=Vector((c[1]-a[1],c[2]-a[2])).normalized()
        rows.append([pos(i*(x+u),y+q*normal.y,d-q*normal.x-u*.25*clamp(abs(d)/26)*(-1 if d<0 else 1)) for u,q in [(-8,-2),(-8,2),(-7,3),(7,3),(8,2),(8,-2)]])
    bind=between('Chest','Strap'+s,lambda a,y,d:clamp((y-154)/20)*clamp((224-y)/20))
    strip('Shoulder sling.'+s,rows,'Trim','Strap'+s,False,bind,reverse=i<0)
    for k in (2,3):
        tube('Binding.'+s,[point(r[k]) for r in rows],.85,'Wine','Strap'+s,7,bind)
    clasp('Harness.'+s,i*32,182,37,14,13,'Strap'+s)
    clasp('Rear hook.'+s,i*27,185,-37,13,12,'Strap'+s)
pad('Back strap',(0,185,-36),(55,12,6),'Trim','Chest')
pad('Back saddle',(0,185,-40),(22,15,3),'Plum','Chest')
for k in [-1,1]:blob('Stud',(k*6,185,-42),(1.6,1.6,1.1),'Brass','Chest')
section='Пояс'
loft('Web belt',[(236,0,0,45,38),(238,0,0,46,39),(255,0,0,48,40),(258,0,0,47,38)],['Ink','Trim','Ink'],'Hip',28,.76,cap=False)
for a in [.05,.58,1.05,2.09,2.57,3.09,3.77,4.35,5.08,5.68]:
    xx=47*sp(cos(a),.76);d=40*sp(sin(a),.76)
    pad('Loop',(xx,247,d),(9,23,7),'Plum','Hip')
clasp('Belt',0,247,42,25,18,'Hip')
section='Карманы'
def pouch(label,ctrl,parent,x,y,d,w,h,r,angle,mat,lid):
    def local(a,z,t):return (x+a*cos(angle)+t*sin(angle),y+z,d+t*cos(angle)-a*sin(angle))
    if ctrl=='Bag':
        for q in (35,46):
            pad('Sling mount',(q,243,33),(6,15,12),'Trim','Hip')
            # Flexible loop between the belt and pouch hinge, including at a full crouch.
            loft('Sling mount • webbing',[(238,q,31,3.8,2),(239,q,33,3.8,2),(241,q,37,3.8,2.4),(245,q,40,4,3)],
                'Trim','Hip',8,.55,weights=between('Hip','Bag',lambda a,v,c:clamp((c-31)/8)))
    bone(ctrl,local(0,-h*.47,-r*.32),parent,category='Follow')
    hinge='Flap'+ctrl
    bone(hinge,local(0,-.52*h,.32*r),ctrl,category='Equipment')
    rows=[]
    for v,width,depth in [(.5,.4,.32),(.44,.49,.5),(.27,.5,.5),(-.31,.47,.45),(-.49,.47,.47),(-.51,.44,.44),(-.49,.4,.37),(.4,.4,.37)]:
        rows.append([pos(*local(w*width*sp(cos(a*pi/8),.44),h*v,r*depth*sp(sin(a*pi/8),.44))) for a in range(16)])
    strip(label,rows,[mat,mat,mat,mat,lid,'Piping','Strap'],ctrl,reverse=True)
    for k in (-1,1):
        tube('Pouch piping',[local(k*xx*w,h*z,r*t) for xx,z,t in [(.39,-.45,.32),(.415,.21,.4),(.4,.39,.45),(.32,.44,.45),(0,.44,.51)]],.67,'Piping' if mat!='Trim' else 'Wine',ctrl)
    flap=[]
    for v,t,q in [(-.54,-.48,.46),(-.55,.47,.5),(-.47,.56,.52),(-.23,.66,.54),(-.17,.65,.49)]:
        flap.append([pos(*local(a*q*w,h*v+abs(a)*.95,t*r+dd)) for a,dd in [(-1,-1.7),(-1,1.7),(1,1.7),(1,-1.7)]])
    strip(label+' • cover',flap,lid,hinge)
    tube('Pocket tab',[local(0,h*u,v*r) for u,v in [(-.31,.68),(-.13,.77),(-.07,.69)]],[2.9,3,2.7],'Wine' if mat=='Trim' else 'Burnt',hinge,8)
    blob('Pocket lock',local(0,-h*.16,.78*r+1.8),(2.1,2.2,2),'Brass',hinge,10)
pouch('Pouch • chest','Breast','Chest',19,201,35,20,30,10,.21,'Amber','Canvas')
pouch('Pouch • utility','Bag','Hip',39,260,46,31,39,18,.31,'Trim','Plum')
for i,s in SIDES:
    pouch('Pouch • cargo.'+s,'Pocket'+s,'Thigh'+s,i*54,322,14,31,48,16,i*.9,'Amber','Canvas')
    patch('Back pocket.'+s,[(i*a,y) for a,y in [(10,266),(36,264),(38,282),(25,286),(11,281)]],lambda a,y:-39+abs(a)*.105,'Amber','Hip',-2)
section='Разгрузка'
pad('Ghost • edging',(-13,201,38),(34,36,5),'Wine','Chest')
pad('Ghost • patch',(-13,201,41),(30,32,3),'Trim','Chest')
emblem('Ghost',-13,201,43,1.38,'Chest')
