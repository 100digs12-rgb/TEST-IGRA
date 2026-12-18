section='Лицо'
bone('Face',(0,111,85),'Head',category='Expression')
bone('Jaw',(0,112,29),'Head',category='Expression')
bone('Tongue',(0,125,44),'Jaw',category='Expression')
verts=[];polys=[];paint=[];deltas=defaultdict(dict)
def vtx(x,y,d):
    verts.append(pos(x,y,d))
    return len(verts)-1
def polygon(loop,mat='Complexion'):
    polys.append(tuple(loop));paint.append(mat)
def diff(key,index,x,y,d):
    deltas[key][index]=(x,y,d)
def connect(a,b,mat):
    for k in range(len(a)):
        polygon((a[k-1],b[k-1],b[k],a[k]),mat if isinstance(mat,str) else mat[k])
def front(x,y):
    width,ear,d,back=curve(CRANIUM,y)
    return ear+(d-ear)*max(0,1-(abs(x)/width)**2.8)**.46-5.9*clamp((abs(x)-9)/16)*clamp(1-abs(y-120)/14)
cols=[-1,-.93,-.82,-.68,-.54,-.4,-.23,-.09,0,.09,.23,.4,.54,.68,.82,.93,1]
holes=[(1,7,3,8),(9,15,3,8),(3,13,8,12)]
grid={}
for j,(y,w,side,fw,bk) in enumerate(CRANIUM):
    for k,u in enumerate(cols):
        if any(l<k<r and a<j<b for l,r,a,b in holes):continue
        x=u*w
        grid[k,j]=vtx(x,y,front(x,y))
    for k in range(1,16):
        a=k*pi/16
        grid[16+k,j]=vtx(w*cos(a),y,side+(bk-side)*sin(a))
    if j:
        for k in range(32):
            if any(l<=k<r and a<j<=b for l,r,a,b in holes):continue
            u=(k+1)%32
            polygon([grid[k,j-1],grid[k,j],grid[u,j],grid[u,j-1]])
polygon([grid[i,0] for i in range(32)])
polygon([grid[i,len(CRANIUM)-1] for i in reversed(range(32))])
def border(hole):
    l,r,a,b=hole
    return ([(grid[k,a],2*(k-l)/(r-l)-1,-1) for k in range(l,r)]+
            [(grid[r,j],1,2*(j-a)/(b-a)-1) for j in range(a,b)]+
            [(grid[k,b],2*(k-l)/(r-l)-1,1) for k in range(r,l,-1)]+
            [(grid[l,j],-1,2*(j-a)/(b-a)-1) for j in range(b,a,-1)])
def eye_depth(x):
    return 57.65-.029*(abs(x)-12)**2
def eye_xyz(i,u,v):
    a=i*u
    x=i*(ORBIT+10.81*a*(1-(.046 if a<0 else .13)*abs(v)**5))
    top,bot=curve(LID,a)
    y=mix(top,bot,(1+v)*.5)
    return x,y,eye_depth(x)+2.25
for i,s in SIDES:
    outline=border(holes[int(i>0)])
    prev=[j for j,u,v in outline]
    # The upper row forms the black lash. Its outside corner is heavier and slightly lifted.
    for layer,(size,depth,weight,material) in enumerate([(1.35,-1.23,.29,'Complexion'),(1.155,.53,.9,'Complexion'),(1,0,1,'Complexion'),(.985,-3.65,1,'Under')]):
        ring=[];col=[]
        for k,(j,u,v) in enumerate(outline):
            x,y,d=eye_xyz(i,u,v)
            xx=ORBIT*i+(x-ORBIT*i)*size
            yy=99+(y-99)*size
            if layer==1 and v==-1:yy-=1.72+1.62*max(0,i*u)
            if layer==1 and i*u==1:xx+=i*1.17*(1-v)
            if layer==0 and v==-1:yy-=2
            # The outer corner is recessed into the temple, well behind the pupil.
            index=vtx(xx,yy,eye_depth(xx)+2.25+depth)
            ring.append(index)
            _,a,h=outline[k-1]
            lash=(v==-1 and h==-1) or (i*a==1 and i*u==1 and (h+v)<-1.1)
            col.append('Ink' if lash and layer in (2,3) else material)
            for key,fac in [('Blink'+s,1),('Squint',.4)]:
                goal=101.2-1.68*u*u-i*.35*u
                diff(key,index,0,(goal-y)*weight*fac,.36*fac*weight)
        connect(prev,ring,col);prev=ring
    bone('Eye'+s,(i*IRIS,98,51),'Head',category='Expression')
    # A bent corneal shell with a rounded back keeps the white and iris readable in profile.
    rings=[]
    for y,half,reach in [(87,5,-4),(88,10,-1),(91,12.5,-.4),(96,12.65,0),(101,12.6,0),(106,12.35,-.18),(109,11,-.45),(111,7,-2)]:
        row=[]
        for j in range(32):
            a,c=ellipse(j,32,.58)
            xx=i*ORBIT+half*a
            row.append(pos(xx,y,eye_depth(xx)+reach-6.2*(1-c)))
        rings.append(row)
    strip('Eyeball.'+s,rings,'Pearl','Head')
    cx=IRIS*i
    for label,dx,y,z,w,h,r,mat in [('Iris',0,98.45,.26,5.69,7.88,.48,'Iris'),('Pupil',0,96.9,.74,4.1,5.15,.42,'Ink'),('Reflection',-.99,95.52,1.21,1.33,1.27,.21,'Snow')]:
        ob=blob(label+'.'+s,(cx+dx,y,z),(w,h,r),mat,'Eye'+s,16,.54 if label!='Reflection' else .3)
        for q in ob.data.vertices:q.co.y-=eye_depth(q.co.x*PX)/PX
        ob.data.update()
    bone('Brow'+s,(i*18,84,59),'Head',category='Expression')
    def brow_surface(x,y):return 61.2-.027*(abs(x)-11)**2
    patch('Brow.'+s,[(i*x,y) for x,y in BROW],brow_surface,'Raven','Brow'+s,3)
    tube('Brow shadow.'+s,[(i*x,y,brow_surface(x,y)-.12) for x,y in BROW[4:]+[BROW[0]]],[.25,.78,.85,.85,.39],'Ink','Brow'+s,7)
    blob('Ear.'+s,(44*i,105,14),(7.7,12.5,5.2),'Skin','Head',14)
    blob('Concha.'+s,(45*i,106,18),(4,7,2.4),'Under','Head')
    tube('Helix.'+s,[(i*x,y,d) for x,y,d in [(45,110,20),(49,103,19),(46,98,18),(43,101,19)]],[.5,1.2,1.5,.4],'Rose','Head')


# A warm triangular tip with a dark underside between the alae.
mesh('Nose',[pos(x,y,d) for x,y,d in [(0,101,57.3),(-7.54,111.1,60),(-5,113.8,60),(0,115.26,63.6),(5,113.8,60),(7.54,111.1,60),(0,109.6,69.8),(-5.4,111.9,65.6),(5.4,111.9,65.6)]],
 [(0,1,7,6),(0,6,8,5),(1,2,7),(5,8,4),(7,2,3),(8,3,4),(7,3,8,6),(5,4,3,2,1,0)],['Nose','Nose','Under','Under','Lip','Lip','WarmShadow','Skin'],'Head')
def mouth(u,v):
    x=4.1+17.52*u*(1-.013*v*v)
    a,c=curve(MOUTH,u)
    # A shallow arch at the incisors and a gradual return into the cheeks.
    depth=61.35-(.032 if x>=0 else .070)*x*x
    return x,mix(a,c,(v+1)*.5)+.35,depth-.55*v
def shape_delta(u,v,key):
    mid=max(0,1-u*u)**.66
    f=(v+1)*.5
    return {'JawOpen':(0,(1.75+6.84*f)*mid+1.6,-1.7*f),'Wide':(3.55*u,-.51,0),
      'Round':(-9*u,4.25*u+2.55*u*u+1.64*v,1),'Pucker':(-2.2*u,1.25*u,3.8*mid),
      'Upper':(0,-4*(1-f)*mid,.55*(1-f)),'Lower':(0,3.6*f*mid,.55*f),'Sad':(0,10.48*u*u+4.95*u-2.36,-.5),
      'SmileL':(.55*clamp(u),-4.3*clamp(u),0),'SmileR':(-.65*clamp(-u),-5.3*clamp(-u),0)}[key]
oral=['JawOpen','Wide','Round','Pucker','Upper','Lower','Sad','SmileL','SmileR']
loop=border(holes[2])
prev=[j for j,u,v in loop]
for layer,(w,h,d,t,mat) in enumerate([(1.19,1.53,-.42,.89,'Complexion'),(1.113,1.17,-.13,.99,'Complexion'),(1.045,1.025,.04,1,'Ink'),(1,1,0,1,'Smile'),(.98,1,-2.4,1,'Smile'),(1,1.3,-7,1,'Smile'),(1,1.8,-19,.75,'Smile')]):
    ring=[]
    for j,u,v in loop:
        x,y,z=mouth(u,v)
        outer=[1.62,1.04,.76,0,0,0,0][layer]
        uy=mouth(u,0)[1]
        ix=vtx((x-4.1)*w+4.1,uy+(y-uy)*h+outer*v*clamp(1.2+.67*u,.45,1.0),z+d)
        # Occlude the oral cavity using the lip rims only. The teeth stay inside the mouth.
        contact=[.32,.67,.91,1,.95,0,0][layer]
        diff('Seal',ix,0,(mouth(u,0)[1]-y)*h*contact,.42*contact)
        ring.append(ix)
        for key in oral:
            diff(key,ix,*(q*t for q in shape_delta(u,v,key)))
    connect(prev,ring,mat);prev=ring
polygon(prev[::-1],'Smile')
# Give the chin room to descend beneath the lower lip in broad vowels.
for j,(y,w,side,fw,bk) in enumerate(CRANIUM):
    if j<9:continue
    for k in range(17):
        if (k,j) not in grid:continue
        support=clamp((y-117)/12)*clamp((1.06-abs(cols[k]))/.5)
        diff('JawOpen',grid[k,j],.16*cols[k],6.1*support,-1.15*support)
        diff('Lower',grid[k,j],0,1.6*support,0)
        diff('Sad',grid[k,j],0,6.85*support,0)
        diff('Round',grid[k,j],0,1.1*support,0)
def jaw_w(x,y,d):return clamp((y-123)/15)*.64
face=mesh('Face',verts,polys,paint,'Head',between('Head','Jaw',jaw_w))
# Fit each freckle to the final cheek, including the corners of the eyelid.
from mathutils.bvhtree import BVHTree
face.data.calc_loop_triangles()
skin_bvh=BVHTree.FromPolygons(verts,[tuple(t.vertices) for t in face.data.loop_triangles],all_triangles=True)
for i,s in SIDES:
    for j,(x,y,r) in enumerate([(25.35,112.05,1.22),(30.55,111.56,1.07),(34.34,113.18,1.11),(30.4,114.85,1.07)]):
        freckle=blob('Freckles.'+s+str(j),(i*x,y,0),(r,r,.53),'Freckle','Head',10)
        for q in freckle.data.vertices:
            u,v,d=point(q.co)
            hit=skin_bvh.ray_cast(pos(u,v,80),Vector((0,1,0)))[0]
            q.co=pos(u,v,point(hit)[2]+d+.44)
        freckle.data.update()
for key,values in deltas.items():
    shape=morph(face,key,lambda *v:v,key)
    for idx,(x,y,d) in values.items():shape.data[idx].co+=Vector((x,-d,-y))/PX
    if key in ['Upper','Lower']:shape.slider_min=-1
for i,s in SIDES:
    def cheek(x,y,d):
        a=clamp(1-abs(y-111)/12)*clamp(i*x/24)*clamp((d-13)/30)
        return x+i*1.6*a,y-1.75*a,d+1.4*a
    morph(face,'Cheek'+s,cheek,'Cheek'+s)
    for o,b,_,_ in objects:
        if o.name.startswith('Freckles.'+s):morph(o,'Cheek'+s,cheek,'Cheek'+s)
# The two incisors stay broad. The last teeth taper into the high corner of the smile.
for j,(lo,hi) in enumerate([(-.856,-.445),(-.421,-.048),(-.016,.366),(.401,.695),(.73,.888)]):
    for lower in (0,1):
        v=2*lower-1
        def tooth_row(u):
            x,y,d=mouth(u,v)
            d-=3.89+.83*abs(u)+1.36*lower
            gap=curve(MOUTH,u)
            edge=y+(-1.37 if lower else min(4.85,gap[1]-gap[0]-.43))
            root_y=y+(1.02 if lower else -.61)
            if lower:return [pos(x,yt,d+zt) for yt,zt in [(root_y,-1.7),(root_y,0),(edge-.095*v,.62),(edge,0),(edge,-1.45)]]
            prominence=clamp(1-(x/9)**2)
            return [pos(x,yt,d+zt+rise*prominence) for yt,zt,rise in [
                (root_y,-1.7,0),(y+.15,-.35,0),(mix(y,edge,.24),.32,2.95),
                (mix(y,edge,.58),.48,2.82),(edge-.36,.52,2.36),(edge,.14,1.98),(edge,-1.45,0)]]
        ob=strip(('Lower' if lower else 'Upper')+' tooth '+str(j+1),[tooth_row(mix(lo,hi,q/4)) for q in range(5)],'Pearl','Head',reverse=not lower)
        morph(ob,'Seal',lambda x,y,d:(x,y,d-7.5),'Seal')
        for key in oral:
            def tooth(x,y,d):
                a,b,c=shape_delta(clamp((x-4.1)/17.52,-1,1),v,key)
                return x+a-(6.3*clamp((x-10)/9) if key=='Sad' and lower else 0),y+b,d+c-{'Sad':5.3-1.6*lower,'JawOpen':7.45*lower+1.25+3*(1-lower),'Round':2.5,'Pucker':4.3,'Lower':.22*lower-3*(1-lower),'Upper':3.25-1.99*lower,'SmileR':1.9*(1-lower),'SmileL':1.2*(1-lower)}.get(key,0)
            sk=morph(ob,key,tooth,key)
            if key in ('Upper','Lower'):sk.slider_min=-1
tongue=blob('Tongue',(1,131.35,49),(8.2,2.7,8),'Tongue','Tongue',18)
morph(tongue,'JawOpen',lambda x,y,d:(x,y-2.55,d),'JawOpen')
morph(tongue,'TongueOut',lambda x,y,d:(x,y-1.6,d),'TongueOut')
