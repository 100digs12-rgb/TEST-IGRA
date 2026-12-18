section='Лицо'
bone('Face',(0,111,85),'Head',category='Expression')
bone('Jaw',(0,112,29),'Head',category='Expression')
bone('Tongue',(0,125,44),'Jaw',category='Expression')
verts=[];polys=[];paint=[];deltas=defaultdict(dict)
def vtx(x,y,d):
    verts.append(pos(x,y,d))
    return len(verts)-1
def polygon(loop,mat='Skin'):
    polys.append(tuple(loop));paint.append(mat)
def diff(key,index,x,y,d):
    deltas[key][index]=(x,y,d)
def connect(a,b,mat):
    for k in range(len(a)):
        polygon((a[k-1],b[k-1],b[k],a[k]),mat if isinstance(mat,str) else mat[k])
def front(x,y):
    width,ear,d,back=curve(CRANIUM,y)
    return ear+(d-ear)*max(0,1-(abs(x)/width)**3.1)**.46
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
def eye_xyz(i,u,v):
    # Slanted upper lid, wider towards the temples.
    x=18.45*i+11.8*u*(1-.235*abs(v)**4)
    top=91.4-1.75*i*u+.7*u*u
    bot=106.8-1.6*i*u-2.4*u*u
    y=mix(top,bot,(1+v)*.5)
    return x,y,59.4-1.6*i*u-1.4*u*u
for i,s in SIDES:
    outline=border(holes[int(i>0)])
    prev=[j for j,u,v in outline]
    for layer,(size,depth,weight,material) in enumerate([(1.29,-1,.27,'Skin'),(1.15,.12,.87,'Skin'),(1,0,1,'Skin'),(.978,-3.3,1,'Under')]):
        ring=[];col=[]
        for j,u,v in outline:
            x,y,d=eye_xyz(i,u,v)
            index=vtx(18.45*i+(x-18.45*i)*size,98+(y-98)*size,d+depth)
            ring.append(index)
            col.append('Ink' if v==-1 and layer in (2,3) else material)
            for key,fac in [('Blink'+s,1),('Squint',.4)]:
                diff(key,index,0,(101.1-1.4*u*u-y)*weight*fac,.75*fac*weight)
        connect(prev,ring,col);prev=ring
    bone('Eye'+s,(i*18.5,98,52),'Head',category='Expression')
    blob('Eyeball.'+s,(18.45*i,98,49.5),(16.4,14.4,6.6),'Pearl','Head',24,.66)
    cx=i*16.8
    for label,dx,y,d,w,h,r,mat in [('Iris',0,96.7,56.15,5.75,8,1.14,'Iris'),('Pupil',0,95.3,57,4.35,6.55,.65,'Ink'),('Reflection',-1.4,93.8,57.65,1.41,1.51,.35,'Snow')]:
        blob(label+'.'+s,(cx+dx,y,d),(w,h,r),mat,'Eye'+s,16,.68)
    bone('Brow'+s,(i*18,84,59),'Head',category='Expression')
    patch('Brow.'+s,[(i*x,y) for x,y in [(7,85),(25,75),(34,80),(26,79),(10,91)]],lambda x,y:63.2-.013*(abs(x)-12)**2,'Hair','Brow'+s,4)
    blob('Ear.'+s,(44*i,105,14),(7.7,12.5,5.2),'Skin','Head',14)
    blob('Concha.'+s,(45*i,106,18),(4,7,2.4),'Under','Head')
    tube('Helix.'+s,[(i*x,y,d) for x,y,d in [(45,110,20),(49,103,19),(46,98,18),(43,101,19)]],[.5,1.2,1.5,.4],'Rose','Head')
    for j,(x,y,r) in enumerate([(25,111,.97),(30,109,1.14),(33,112,1.12),(27,114,.77),(29,112,.51)]):
        blob('Freckles.'+s+str(j),(i*x,y,front(x,y)-.12),(r,r,1.1),'Freckle','Head',8)
# Nose bridges the inner orbital loops.
mesh('Nose',[pos(x,y,d) for x,y,d in [(0,99,56),(-7,110,59),(-4,114,60),(4,114,60),(7,110,59),(0,109,68),(-4,111,64),(4,111,64)]],
 [(0,1,6,5),(0,5,7,4),(1,2,6),(4,7,3),(6,2,3,7,5),(4,3,2,1,0)],['Nose','Rose','Under','Under','Lip','Skin'],'Head')
def mouth(u,v):
    x=1.5+17.5*u*(1-.026*v*v)
    line=123.25-2.45*u-2.7*u*u
    half=(3.3+.82*u)*max(.024,1-u*u)**.7
    return x,line+half*v,63.4-1.63*u*u
def shape_delta(u,v,key):
    mid=max(0,1-u*u)**.66
    f=(v+1)*.5
    return {'JawOpen':(0,(2+7.7*f)*mid+1.6,-1.7*f),'Wide':(3.55*u,-.51,0),
      'Round':(-9*u,2.4*u+2.55*u*u+1.42*v,1),'Pucker':(-2.2*u,1.25*u,3.8*mid),
      'Upper':(0,-4*(1-f)*mid,.55*(1-f)),'Lower':(0,3.6*f*mid,.55*f),'Sad':(0,8*u*u+2.6*u,-.7),
      'SmileL':(.55*clamp(u),-4.3*clamp(u),0),'SmileR':(-.65*clamp(-u),-5.3*clamp(-u),0)}[key]
oral=['JawOpen','Wide','Round','Pucker','Upper','Lower','Sad','SmileL','SmileR']
loop=border(holes[2])
prev=[j for j,u,v in loop]
for layer,(w,h,d,t,mat) in enumerate([(1.23,1.61,-2.7,.53,'Skin'),(1.09,1.35,-.84,.93,'Skin'),(1.04,1.23,.2,1,'Lip'),(1,1,0,1,'Smile'),(.98,1,-2.4,1,'Smile'),(1,1.3,-7,1,'Smile'),(1,1.8,-19,.75,'Smile')]):
    ring=[]
    for j,u,v in loop:
        x,y,z=mouth(u,v)
        ix=vtx((x-1.5)*w+1.5,123.2+(y-123.2)*h,z+d)
        # Occlude the oral cavity using the lip rims only. The teeth stay inside the mouth.
        contact=[.32,.67,.91,1,.95,0,0][layer]
        diff('Seal',ix,0,(mouth(u,0)[1]-y)*h*contact,.42*contact)
        ring.append(ix)
        for key in oral:
            diff(key,ix,*(q*t for q in shape_delta(u,v,key)))
    connect(prev,ring,mat);prev=ring
polygon(prev[::-1],'Smile')
def jaw_w(x,y,d):return clamp((y-124)/14)*.68
face=mesh('Face',verts,polys,paint,'Head',between('Head','Jaw',jaw_w))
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
for j in range(-3,4):
    u=.22*j+.045
    for lower in (0,1):
        v=2*lower-1
        x,y,d=mouth(u,v)
        ob=pad(('Lower' if lower else 'Upper')+' tooth '+str(j+4),(x,y+(-.22 if lower else .87),d-4.35-.32*lower-1.6*abs(u)),(3.72,2.84 if lower else 4.8,1.9),'Pearl','Head',-.13-.245*u,.13)
        for key in oral:
            def tooth(x,y,d):
                a,b,c=shape_delta(clamp((x-1.5)/17.5,-1,1),v,key)
                return x+a,y+b,d+c-{'Sad':3.3,'JawOpen':7.45*lower,'Round':2.5,'Pucker':4.3,'Lower':.22*lower,'Upper':.32}.get(key,0)
            sk=morph(ob,key,tooth,key)
            if key in ('Upper','Lower'):sk.slider_min=-1
blob('Tongue',(1,128,50),(8.2,2.7,8),'Tongue','Tongue',18)
