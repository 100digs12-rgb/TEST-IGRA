section='Комбинезон'
# Each panel has its own bias and diagonal fold ridges. Keep high contrast edges at compression points.
def cloth(label,rows,mats,b,w,crease,p=.83,n=20):
    rings=[]
    for j,(y,x,d,rx,rz) in enumerate(rows):
        line=[]
        for k in range(n):
            u,v=ellipse(k,n,p)
            a=2*pi*k/n
            amp=crease.get(j,0)
            irr=amp*(.74*sin(a*2.0+j*.75)+.26*sin(a*5+j*.33))
            lift=amp*(.47*u+.53*sin(3*a+j*.24))
            line.append(pos(x+(rx+irr)*u,y+lift,d+(rz+.71*irr)*v))
        rings.append(line)
    return strip(label,rings,mats,b,weights=w)
cloth('Overall • jacket',[(y,0,d,w,r) for y,w,r,d in JACKET],
 ['Amber','Gold','Canvas','Gold','Canvas','Canvas','Worn','Amber','Ochre','Canvas','Worn','Canvas'],'Chest',waist,{6:2,7:3,8:3,9:4,10:3},.83,24)
loft('Overall • seat',[(243,0,0,40,32),(253,0,0,43,33),(269,0,1,51,36),(278,0,0,55,37),(290,0,1,51,34),(298,0,0,26,26),(300,0,0,12,17)],['Canvas','Canvas','Worn','Canvas','Amber','Ochre'],'Hip',24,.81,1)
loft('Lining • collar',[(143,0,1,26,25),(151,0,0,27,26),(164,0,0,25,26)],'Wine','Chest',20)
def collar(u):
    v=sin(u)
    return [pos(cos(u)*r,y+3*v,sin(u)*r) for r,y in [(27,140),(30,139),(31,141),(29,154),(26,160),(23,159)]]
angles=[pi*.57+1.86*pi*j/30 for j in range(31)]
strip('Standing collar',[collar(a) for a in angles],'Canvas','Chest')
for y,r,m in [(140,30.5,'Sun'),(157,27.5,'Piping')]:
    tube('Collar piping',[(cos(a)*r,y+3*sin(a),sin(a)*r) for a in angles],.78,m,'Chest')
for i,s in SIDES:
    pad('Collar snap.'+s,(i*12,151,28.5),(2,6,2),'Piping','Chest')
zipline=[(150,28),(162,33),(180,36),(195,39),(208,37),(221,38),(228,36),(235,39),(247,37),(263,38),(278,40),(289,37),(296,27)]
for k in [-1,1]:
    tube('Zip tape',[(k*1.5,y,d) for y,d in zipline],2,'Piping','Chest',7,waist)
for j in range(44):
    y=154+j*3.2
    pad('Zip pin %02d'%j,((j%2-.5)*1.6,y,curve(zipline,y)[0]+1.86),(2.6,1.52,1.3),'Brass','Chest',weights=waist)
bone('Zip',(0,166,35),'Chest',category='Follow')
pad('Zip carriage',(0,164,35),(6,7,5),'Steel','Chest')
tube('Zip pull',[(x,y,39) for x,y in [(-1,166),(-2.6,174),(-2,176),(2,176),(2.6,174),(1,166),(-1,166)]],1,'Steel','Zip')
for i,s in SIDES:
    x=i*32
    lw=legs(s)
    rows=[(y,x+i*a,d,w,r) for y,a,w,r,d in PANTS]
    cloth('Leg • thigh.'+s,rows[:11],['Amber','Canvas','Gold','Canvas','Canvas','Worn','Worn','Amber','Canvas','Worn'],'Thigh'+s,lw,{5:1,6:2,7:3,8:4,9:3,10:1},.84)
    cloth('Leg • calf.'+s,rows[9:],['Worn','Amber','Worn','Worn','Amber','Gold','Team','Canvas','Ochre','Amber'],'Shin'+s,lw,{1:2,2:4,3:5,4:2,5:1,8:2})
    for j in (0,1):
        tube('Leg • knee dart.'+s,[(x+i*a,y+j*17,d) for a,y,d in [(-21,353,17),(-10,356,28),(5,355,32),(17,351,26),(25,349,17)]],[0.25,1.1,1.1,.9,.26],'Amber','Thigh'+s,6,lw)
    tube('Leg • seam.'+s,[(x+i*(dx+w-1),y,-4) for y,dx,w,r,z in PANTS[2:-2]],.49,'Piping','Thigh'+s,7,lw)
    # Stains use the leg UVs so the trouser contours deform without a decal layer.
    for k in (0,1):
        tube('Fly crease',[(i*a,y+k*4,d-k*1.7) for a,y,d in [(4,291,36),(17,285,38),(32,283,36),(47,277,25)]],[.3,1.7,1.3,.24],'Amber','Hip',7,lw)
    x=52*i
    aw=arms(s)
    rows=[(y,x,d,w,w*.98) for y,w,d in ARM]
    cloth('Sleeve • deltoid.'+s,rows[:11],['Gold','Sun','Canvas','Gold','Canvas','Team','Canvas','Worn','Amber','Ochre'],'Arm'+s,aw,{3:2,4:2,7:3,8:4,9:3},.93,16)
    cloth('Sleeve • forearm.'+s,rows[9:],['Amber','Team','Amber','Canvas','Gold','Worn','Canvas','Amber'],'Sleeve'+s,aw,{1:1,2:1,3:3,4:2,5:2,6:2},.92,16)
    for j,h in enumerate([216,236,255]):
        tube('Sleeve • tuck',[(x+i*a,h+z,d) for a,z,d in [(-15,-4,12),(-7,1,18),(3,3,20),(11,4,16),(18,1,10)]],[.2,1.6,2,1.28,.25],'Amber','Sleeve'+s,7,aw)

    pad('Rank patch.'+s,(i*74,179,0),(4,20,26),'Leather','Arm'+s)
    for j in range(3):pad('Insignia.'+s,(i*76,175+j*4,1),(2,2,15-j*2),'Brass','Arm'+s)
    for k in range(2):
        tube('Jacket • dart',[(i*a,y+k*9,d) for a,y,d in [(2,228,37),(15,225,35),(28,221,31),(40,211,15)]],[.25,1.15,1.33,.25],'Amber','Chest',7,waist)
