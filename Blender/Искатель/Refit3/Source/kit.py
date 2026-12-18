def clasp(title,x,y,d,w,h,b):
    v=1 if d>0 else -1
    first=len(objects)
    tilt=0 if x==0 else .30*v*(1 if x>0 else -1)
    def local(u,t,z):return x+u,y+t,d+v*z-tilt*u
    pad(title+' • backing',(x,y,d),(w+1.6,h+1.6,1.35),'Strap',b,0)
    for k in (-1,1):
        pad(title+' • rail',local(k*w/2,0,1.45),(2.05,h+1.5,2.1),'Steel',b)
        pad(title+' • bar',local(0,k*h/2,1.45),(w*1.06,2.05,2.1),'Steel',b,0)
    pad(title+' • latch',local(-w*.26,0,1.65),(w*.56,1.4,1.4),'Brass',b,0)
    for ob,_,_,_ in objects[first:]:
        for q in ob.data.vertices:
            if 'rail' not in ob.name and 'latch' not in ob.name:q.co.y+=tilt*(q.co.x-x/PX)
        ob.data.update()
def emblem(title,x,y,d,r,b):
    sign=1 if d>0 else -1
    def add(pts,mat,z):
        patch(title+' '+mat,[(x+u*r,y+v*r) for u,v in pts],d+sign*z,mat,b,1.35)
    add([(0,-10),(3,-9),(5,-6),(5,-1),(7,-2),(8,-5),(10,-4),(9,-1),(6,2),(4,2),(5,5),(8,8),(3,7),(0,10),(-3,7),(-8,8),(-5,5),(-4,2),(-6,2),(-9,-1),(-10,-4),(-8,-5),(-7,-2),(-5,-1),(-5,-6),(-3,-9)],'Team',1)
    for i in [-1,1]:add([(i,-5),(i*2,-7),(i*3,-5),(i*2,-5.7)],'Ink',2)
    add([(-3,-3),(0,-2.5),(3,-3),(2,0),(0,1.3),(-2,0)],'Ink',2)
# The rear panel of the primary concept carries a centre seam.
section='Капюшон'
tube('Hood • backstitch',[point((shellrows[0][j]+shellrows[0][-j])*.5+Vector((0,.24/PX,0))) for j in range(13)],.58,'Piping','Hood',7,hoodw)
section='Разгрузка'
for i,s in SIDES:
    bone('Strap'+s,(32*i,165,1),'Chest',category='Follow')
    path=[(42.6,215.4,14.4),(41.1,213.8,20.8),(39,211,25.2),(35,200,29.3),(32,184,31),(32,169,28.6),(33,161,24),(34,156,18),(35,155,9),(35,154,-9),(34,156,-18),(33,161,-24),(31,174,-29.3),(28,184,-31.6),(29,194,-31),(36,209,-26.8),(38.4,212,-23.4),(40,215,-18),(44.6,217,-5),(42.6,215.4,14.4)]
    rows=[]
    for j,(x,y,d) in enumerate(path):
        a=path[j-1 if j else -2];c=path[j+1 if j<len(path)-1 else 1]
        normal=Vector((c[1]-a[1],c[2]-a[2])).normalized()
        turn=clamp((y-205)/12)*1.48
        def web_point(u,q):
            width=u*cos(turn)+q*sin(turn)
            rise=q*cos(turn)-u*sin(turn)
            return pos(i*(x+width),y+rise*normal.y,d-rise*normal.x-width*.25*clamp(abs(d)/26)*(-1 if d<0 else 1))
        rows.append([web_point(u,q) for u,q in [(-6.3,-1),(-6.3,1),(-5.65,1.64),(5.65,1.64),(6.3,1),(6.3,-1)]])
    bind=between('Chest','Strap'+s,lambda a,y,d:clamp((y-154)/20)*clamp((224-y)/20))
    strip('Shoulder sling.'+s,rows,'Trim','Strap'+s,False,bind,reverse=i<0)
    for k in (2,3):
        tube('Binding.'+s,[point(r[k]) for r in rows],.47,'Wine','Strap'+s,7,bind)
    clasp('Harness.'+s,i*32,181,33.44,12,12,'Strap'+s)
    clasp('Rear hook.'+s,i*28,185,-33,12,11,'Strap'+s)
pad('Back strap',(0,185,-36),(55,11,3),'Trim','Chest')
pad('Back saddle',(0,185,-38),(22,14,2),'Plum','Chest')
for k in [-1,1]:blob('Stud',(k*6,185,-39),(1.6,1.6,1.1),'Brass','Chest')
section='Пояс'
# The two edges of the belt turn inwards into the garment. Interpolate the
# 24 actual waist facets so the curved band and keepers share a contact surface.
def waist_point(index,y,t):
    dims=[(232,44,35,1),(238,41,34,0),*SEAT]
    w,r,off=curve(dims,y)
    j=math.floor(index)
    u,v=ellipse(j,24,.83)
    a,c=ellipse(j+1,24,.83)
    dx=mix(u,a,index-j);dz=mix(v,c,index-j)
    return pos((w+t)*dx,y,off+(r+t)*dz)
edge=[(236.6,-.62),(236.6,1.56),(237.7,2.4),(240,2.48),(248,2.48),(256,2.45),(257.4,1.7),(257.4,-.54)]
band=[[waist_point(k,y,t) for y,t in edge] for k in range(25)]
strip('Web belt',band,'Trim','Hip',False,reverse=True)
for j in (.14,2.28,4.05,7.95,9.72,11.86,14.4,16.7,19.3,21.6):
    wraps=[(235.4,-.62),(235.35,2.65),(236.65,3.98),(239,4.12),(248,4.09),(256,4.15),(258.35,3.83),(259.2,2.53),(259.2,-.48)]
    rows=[]
    for y,t in wraps:
        rows.append([waist_point(j+a,y,t+q) for a,q in [(-.28,-1.25),(-.28,-.35),(-.24,.15),(.24,.15),(.28,-.35),(.28,-1.25)]])
    strip('Loop',rows,'Plum','Hip')
clasp('Belt',0,247,37.44,22,17,'Hip')
section='Карманы'
def pouch(label,ctrl,parent,x,y,d,w,h,r,angle,mat,lid):
    def local(a,z,t):return (x+a*cos(angle)+t*sin(angle),y+z,d+t*cos(angle)-a*sin(angle))
    if ctrl=='Bag':
        for index,q in [(3.88,30),(2.93,40)]:
            # Sew the anchor to a belt facet. The free end moves with the pouch.
            rows=[[waist_point(index+a,y,t) for a,t in [(.29,.8),(.29,4.2),(-.29,4.2),(-.29,.8)]] for y in (239,243,250)]
            strip('Sling mount',rows,'Trim','Hip')
            ax,ay,ad=point(waist_point(index,241,3.48))
            dest=39-(q-38)*.33
            loft('Sling mount • webbing',[(240,ax,ad,3,1.8),(242,ax,ad+1.5,3.15,2),(245,(ax+q)/2,(ad+dest)/2,3.5,2.1),(248,q,dest,3.55,2)],
                'Trim','Hip',8,.55,weights=between('Hip','Bag',lambda a,v,c:clamp((v-242)/6)))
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
        flap.append([pos(*local(a*q*w,h*v+abs(a)*.95,t*r+dd)) for a,dd in [(-1,-.77),(-1,.77),(1,.77),(1,-.77)]])
    strip(label+' • cover',flap,lid,hinge)
    tube('Pocket tab',[local(0,h*u,v*r) for u,v in [(-.31,.68),(-.13,.77),(-.07,.69)]],[1.87,2,1.83],'Wine' if mat=='Trim' else 'Burnt',hinge,8)
    blob('Pocket lock',local(0,-h*.16,.76*r+1.4),(1.62,1.73,1),'Brass',hinge,10)
pouch('Pouch • chest','Breast','Chest',17,196.5,35,19,24.5,5,.18,'Amber','Canvas')
pouch('Pouch • utility','Bag','Hip',38,262,42.4,29,35,10,.32,'Trim','Plum')
for i,s in SIDES:
    pouch('Pouch • cargo.'+s,'Pocket'+s,'Thigh'+s,i*56,322,13,32,46,11,i*1.04,'Amber','Canvas')
    # Use the same facet columns as the seat. The edge rolls into the fabric,
    # leaving a shallow lip at the opening instead of a suspended flat plate.
    verts=[];panels=[];paint=[]
    columns=[.57,.63,.75,1,1.5,2,2.39,2.51,2.57]
    for j,y in enumerate([261,261.8,263.3,265,270,274,279,280.6,281.4]):
        for k,q in enumerate(columns):
            roll=min(k,8-k,j,8-j)
            yy=y+max(0,y-275)*.24*(1-abs(q-1.57))
            verts.append(waist_point(18+i*q,yy,[-.34,.73,1.42,1.52,1.63][roll]))
            if k and j:
                p=j*9+k
                panels.append((p-10,p-9,p,p-1)[::i])
                paint.append('Ochre' if j in (1,8) or k in (1,8) else 'Gold' if j==2 else 'Canvas')
    mesh('Back pocket.'+s,verts,panels,paint,'Hip',trouser_weights)
section='Разгрузка'
pad('Ghost • edging',(-15,197.5,35.75),(26,32,2.24),'Wine','Chest',weights=waist)
pad('Ghost • patch',(-15,197.5,37),(25,30,1.3),'Trim','Chest',weights=waist)
emblem('Ghost',-15,197.5,37.45,1.13,'Chest')
