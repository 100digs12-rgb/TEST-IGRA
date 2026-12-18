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
    if label=='Overall • jacket':
        jacket_rings.extend(rings)
        faces=[];colors=[]
        for j in range(len(rings)-1):
            for k in range(n):
                if 1<=j<5 and (k+2)%12<4:continue
                a=j*n+k;c=j*n+(k+1)%n
                faces.append((a,c,c+n,a+n));colors.append(mats[j])
        faces.extend([tuple(reversed(range(n))),tuple(range((len(rings)-1)*n,len(rings)*n))])
        colors.extend([mats[0],mats[-1]])
        return mesh(label,[v for r in rings for v in r],faces,colors,b,w)
    return strip(label,rings,mats,b,weights=w)
jacket_rings=[]
cloth('Overall • jacket',[(y,0,d,w,r) for y,w,r,d in JACKET],
 ['Amber','Gold','Canvas','Gold','Canvas','Canvas','Worn','Amber','Ochre','Canvas','Worn','Canvas'],'Chest',waist,{6:2,7:3,8:3,9:4,10:3},.83,24)
loft('Overall • seat',[(243,0,0,40,32),(253,0,0,43,33),(269,0,1,51,36),(278,0,0,55,37),(290,0,1,51,34),(298,0,0,26,26),(300,0,0,12,17)],['Canvas','Canvas','Worn','Canvas','Amber','Ochre'],'Hip',24,.81,1)
# Split stand collar with a narrow V and turned facing at the neck.
loft('Lining • collar',[(144,0,1,21,21),(149,0,0,24,24),(162,0,1,23,26)],'Wine','Chest',24)
def collar(u):
    v=sin(u)
    points=[]
    for r,y in [(25,141),(28,140),(29,142),(28,153),(26,157),(24,156)]:
        points.append(pos(cos(u)*r,y+(6 if y<150 else 9)*v,sin(u)*(r+(.42*(y-139) if v>0 else 0))))
    return points
angles=[pi*.562+1.876*pi*j/36 for j in range(37)]
strip('Standing collar',[collar(a) for a in angles],'Canvas','Chest')
for k,m in [(1,'Sun'),(4,'Piping')]:
    tube('Collar piping',[point(collar(a)[k]) for a in angles],.62,m,'Chest')
for i,s in SIDES:
    pad('Collar snap.'+s,(i*10,153,31.5),(1.6,4.2,1.3),'Piping','Chest')
# Closely spaced interlocking teeth follow the centre seam and share jacket weights.
centre=[(145,23.5),(149,25.9),(154,28),(158,28.2)]+[(point(r[6])[1],point(r[6])[2]) for r in jacket_rings[2:-1]]+[(246,34),(255,35),(269,37.6),(277,37.7),(281,37.2)]
def tape(y):return curve(centre,y)[0]+.66
for i in [-1,1]:
    strip('Zip tape',[[pos(i*u,y,d+z) for u,z in [(.15,.16),(3.1,.16),(3.1,1.05),(.15,1.15)]] for y,d in centre],'Piping','Chest',weights=waist,reverse=i<0)
for j in range(68):
    y=164+j*1.72
    if 236<y<258:continue
    pad('Zip pin %02d'%j,((j%2-.5)*1.02,y,tape(y)+.76),(2.18,1.32,.81),'Brass','Chest',bevel=.22,n=8,weights=waist)
pad('End stop',(0,280,38.85),(6.1,3.8,1.55),'Strap','Hip')
bone('Zip',(0,165,34),'Chest',category='Follow')
loft('Zip carriage',[(159,0,30,3.4,1.8),(161,0,32,3.6,2.4),(165,0,33,2.6,2.3),(167,0,34,2,1.6)],'Steel','Chest',10,.58)
tube('Zip bail',[(x,y,d) for x,y,d in [(-1.6,161,33),(-1.6,163,36),(1.6,163,36),(1.6,161,33)]],.82,'Sole','Chest')
tube('Zip pull',[(x,y,36.2+.22*(y-164)) for x,y in [(-1.3,163),(-2.1,171),(-1.7,173),(1.7,173),(2.1,171),(1.3,163),(-1.3,163)]],.8,'Steel','Zip',6)
pad('Zip grip',(0,171,37.8),(4.1,2.3,1.5),'Steel','Zip')
for i,s in SIDES:
    x=i*32
    lw=legs(s)
    rows=[(y,x+i*a,d,w,r) for y,a,w,r,d in PANTS]
    cloth('Leg • thigh.'+s,rows[:10],['Amber','Canvas','Gold','Canvas','Canvas','Worn','Worn','Amber','Canvas'],'Thigh'+s,lw,{5:1,6:2,7:3,8:2},.84)
    cloth('Leg • calf.'+s,rows[9:],['Worn','Amber','Worn','Worn','Amber','Gold','Team','Canvas','Ochre','Amber'],'Shin'+s,lw,{1:2,2:3,3:3,4:2,5:1,8:2},.84)
    # A 16-point armhole is matched index-for-index to the jacket opening.
    # First ring is fixed to Chest. No inset ball or hard shoulder cap.
    cut=[(1,0),(1,1),(1,2),(2,2),(3,2),(4,2),(5,2),(5,1),(5,0),(5,-1),(5,-2),(4,-2),(3,-2),(2,-2),(1,-2),(1,-1)]
    start=[jacket_rings[j][k if i>0 else 12-k]-Vector((i*ARM_X,0,-ARM_Y))/PX for j,k in cut]
    rings=[start]
    for rx,ry,rz,y,c in [(14,-18,21,171,54),(20,-13,22,179,54),(21,0,21,192,52),(21,0,20.58,198,52),(20,0,19.6,211,52),(19,0,19,215,52),(21,0,21,221,52),(19,0,18.62,225,52)]:
        row=[]
        for j in range(16):
            u,v=ellipse(j,16,.92)
            row.append(pos(i*(c+u*rx),y+ry*u+(1.6*u*v if y==221 else 0),v*rz+(-1 if y>=221 else 0)))
        rings.append(row)
    weights={}
    for j,r in enumerate(rings):
        for v in r:
            key=tuple(round(q,3) for q in point(v+Vector((i*ARM_X,0,-ARM_Y))/PX))
            weights[key]=({'Chest':1.} if j==0 else {'Chest':.54,'Arm'+s:.46} if j==1 else {'Chest':.14,'Arm'+s:.86} if j==2 else None)
    def shoulder(x,y,d,wt=weights,aw=arms(s)):
        return wt.get(tuple(round(q,3) for q in (x,y,d))) or aw(x,y,d)
    strip('Sleeve • deltoid.'+s,rings,['Canvas','Canvas','Gold','Canvas','Team','Canvas','Worn','Amber'],'Arm'+s,False,shoulder,reverse=i<0)
    rows=[(y,52*i,d,w,w*.98) for y,w,d in ARM[9:]]
    cloth('Sleeve • forearm.'+s,rows,['Amber','Worn','Amber','Canvas','Gold','Worn','Canvas','Amber'],'Sleeve'+s,arms(s),{1:1,2:1,3:2,4:2,5:2},.92,16)
    # Embroidery shares the surface parameterisation and twist of the deltoid.
    pattern=['00000000000000000','00000011111000000','00000111111100000','00001101110110000','00101111111110100','00111101110111100','00011110001111000','00001111111110000','00000111111100000','00001111111110000','00011000100011000','00000000000000000','00000000000000000']
    grid_patch=[];panels=[];paint_patch=[];pw={}
    for v in range(14):
        for u in range(18):
            along=(u/17-.5)*3.02
            k=math.floor(along)
            down=1.46+v*1.41/13
            j=int(down)
            def sample(r):return rings[r][k].lerp(rings[r][k+1],along-k)
            co=sample(j).lerp(sample(j+1),down-j)+Vector((i*1.12,0,.42))/PX
            grid_patch.append(co)
            t=mix([0,.46,.86,1][j],[0,.46,.86,1][j+1],down-j)
            pw[tuple(round(q,2) for q in point(co+Vector((i*ARM_X,0,-ARM_Y))/PX))]=t
            if u and v:
                a=v*18+u
                if u in (1,17) and v in (1,13):continue
                panels.append((a-19,a-18,a,a-1)[::i])
                paint_patch.append('Brass' if u in (1,17) or v in (1,13) else 'Team' if pattern[v-1][u-1]=='1' else 'Leather')
    def emblem_weight(x,y,d,b=s,p=pw):
        t=p.get(tuple(round(q,2) for q in (x,y,d)),.88)
        return {'Chest':1-t,'Arm'+b:t}
    mesh('Sleeve patch.'+s,grid_patch,panels,paint_patch,'Arm'+s,emblem_weight)
