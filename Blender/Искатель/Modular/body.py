section='Тело'
bone('Hip',(0,280,0))
bone('Chest',(0,247,0),'Hip')
bone('Head',(0,150,0),'Chest')
blob('Pelvis',(0,267,0),(44,27,30),'Under','Hip')
blob('Torso',(0,201,0),(37,57,28),'Skin','Chest',16)
loft('Neck',[(126,0,0,20,20),(152,0,0,21,21),(174,0,0,24,22)],'Skin','Chest',weights=between('Head','Chest',lambda x,y,d:(y-139)/19))
for i,s in SIDES:
    for label,x,y,end,parent in [('Thigh',32,280,368,'Hip'),('Shin',32,368,457,'Thigh'+s),('Boot',32,457,475,'Shin'+s),('Arm',49,176,230,'Chest'),('Sleeve',49,230,276,'Arm'+s),('Hand',49,276,311,'Sleeve'+s)]:
        bone(label+s,(i*x,y,0),parent,(i*x,end,0))
    bone('Toe'+s,(i*36,470,27),'Boot'+s,category='Digits')
    for name,x,y,z,w,h,b in [('Upper arm',49,202,0,14,32,'Arm'),('Forearm',49,251,0,13,28,'Sleeve'),('Thigh',32,325,0,17,47,'Thigh'),('Calf',32,405,0,14,47,'Shin'),('Knee',32,368,0,20,20,'Shin'),('Elbow',49,230,0,14,14,'Sleeve'),('Foot',36,460,12,17,15,'Boot')]:
        blob('Anatomy • '+name+'.'+s,(i*x,y,z),(w,h,31 if name=='Foot' else w),'Skin',b+s)
section='Комбинезон'
waist=between('Chest','Hip',lambda x,y,d:(y-214)/36)
loft('Coverall • upper',[(155,0,0,26,26),(160,0,0,39,29),(169,0,0,51,32),(181,0,0,53,35),(201,0,0,45,38),(217,0,0,39,33),(224,0,0,42,36),(229,0,0,37,32),(234,0,0,41,34),(241,0,0,38,33),(252,0,0,36,32)],
 ['Sun','Canvas','Gold','Canvas','Canvas','Worn','Ochre','Worn','Worn','Canvas'],'Chest',20,.79,1.8,waist)
loft('Stand collar',[(142,0,0,31,29),(145,0,0,32,31),(159,0,0,27,29),(165,0,0,23,26)],['Sun','Canvas','Ochre'],'Chest',18)
loft('Coverall • seat',[(236,0,0,37,32),(258,0,0,43,35),(270,0,0,49,39),(282,0,0,54,38),(293,0,0,39,30),(300,0,0,19,21)],['Canvas','Worn','Canvas','Canvas','Ochre'],'Hip',20,.76,1)
zipline=[(143,33),(161,31),(179,37),(201,40),(220,36),(235,36),(248,37),(271,41),(284,40),(294,32)]
tube('Zipper • tape',[(0,y,d) for y,d in zipline],2.65,'Piping','Chest',8,waist)
for j in range(37):
    y=145+j*4
    pad('Zipper • tooth %02d'%j,((j%2-.5)*1.3,y,curve(zipline,y)[0]+2.5),(2.7,1.59,1.15),'Brass','Chest',weights=waist)
bone('Zip',(0,165,36),'Chest',category='Follow')
pad('Zip • slider',(0,164,37),(6,6,6),'Steel','Chest')
buckle('Zip • pull',0,170,39,3,7,'Zip')
for i,s in SIDES:
    for j in range(3):
        tube('Waist crease',[(i*7,231-j*5,35),(i*24,228-j*4,31),(i*36,218-j*6,18)],[.3,1.74,.35],'Ochre','Chest',weights=waist)
    x=32*i
    knee=between('Thigh'+s,'Shin'+s,lambda a,y,d:(y-349)/39)
    hip=between('Hip','Thigh'+s,lambda a,y,d:(y-268)/36)
    def legweights(a,y,d):
        return hip(a,y,d) if y<342 else knee(a,y,d)
    def leg(y,dx,w,r,z=0):return y,x+dx*i,z,w,r
    loft('Trouser • upper.'+s,[leg(*v) for v in [(267,-9,21,29),(282,-5,27,37),(293,-4,29,34),(310,-2,29,32),(338,1,29,32),(350,2,27,28),(357,2,25,26),(367,2,26,28),(376,2,23,25)]],
     ['Worn','Canvas','Gold','Canvas','Canvas','Worn','Ochre','Worn'],'Thigh'+s,16,.85,1.85,legweights)
    loft('Trouser • lower.'+s,[leg(*v) for v in [(356,2,22,23),(365,2,25,26),(376,3,28,30),(386,4,32,31),(393,4,29,29),(398,4,28,28),(412,4,27,27),(419,4,21,22),(427,4,18,19)]],
     ['Canvas','Worn','Worn','Worn','Ochre','Canvas','Worn','Ochre'],'Shin'+s,16,.88,2,knee)
    loft('Stripe • calf.'+s,[leg(397,4,29,29),leg(410,4,28,28)],'Team','Shin'+s,16,.88,cap=False)
    tube('Trouser • seam.'+s,[(x+i*(w-1),y,-4) for w,y in [(17,291),(26,319),(28,342),(24,360)]],.64,'Piping','Thigh'+s)
    # Knee stain is modelled on a curved patch with its own mottled material.
    blob('Knee • wear.'+s,(x+3*i,369,26),(14.6,14,3.8),'Grime','Shin'+s,11,.83,knee)
    for k in [-1,1]:
        tube('Seat stitch',[(x*.35,269,-38),(x*.4,281,-37),(x*.72,284,-36),(x*.94,280,-33),(x*.99,267,-32)],.63,'Piping','Hip')
        break
    x=i*49
    elbow=between('Arm'+s,'Sleeve'+s,lambda a,y,d:(y-212)/34)
    shoulder=between('Chest','Arm'+s,lambda a,y,d:clamp((abs(a)-28)/20)+clamp((y-176)/18))
    def sleeveweights(a,y,d,sh=shoulder,el=elbow):return sh(a,y,d) if y<210 else el(a,y,d)
    loft('Sleeve • upper.'+s,[(y,x,d,w,w) for y,w,d in [(160,9,0),(166,17,0),(176,21,0),(190,22,0),(205,20,0),(216,19,0),(222,21,0),(227,18,0),(236,16,0)]],
      ['Sun','Gold','Canvas','Canvas','Canvas','Worn','Ochre','Canvas'],'Arm'+s,16,.91,1.65,sleeveweights)
    loft('Stripe • bicep.'+s,[(198,x,0,21.8,21.8),(212,x,0,20.8,20.8)],'Team','Arm'+s,16,.91,cap=False)
    loft('Sleeve • lower.'+s,[(y,x,0,w,w) for y,w in [(216,15),(224,18),(228,21),(234,19),(238,17),(245,20),(258,20),(268,17),(276,14)]],
     ['Canvas','Sun','Worn','Ochre','Canvas','Worn','Worn','Ochre'],'Sleeve'+s,16,.91,1.7,elbow)
    loft('Elbow trim.'+s,[(227,x,0,22,22),(233,x,0,21,21)],'Team','Sleeve'+s,16,weights=elbow,cap=False)
    pad('Sleeve patch.'+s,(x+i*20,181,0),(4,18,23),'Trim','Arm'+s)
    for j in range(3):
        pad('Sleeve patch • bar',(x+i*22,177+j*4,0),(1.2,1.7,13-j*2),'Brass','Arm'+s)
section='Разгрузка'
for i,s in SIDES:
    bone('Strap'+s,(i*31,163,0),'Chest',category='Follow')
    path=[(38,225,12),(34,201,27),(32,182,32),(32,166,28),(35,157,12),(36,156,-8),(35,163,-26),(29,181,-32),(28,199,-35),(39,221,-15)]
    rows=[]
    for j,(x,y,d) in enumerate(path):
        a=path[max(j-1,0)];c=path[min(j+1,len(path)-1)]
        nr=Vector((c[1]-a[1],c[2]-a[2])).normalized()
        rows.append([pos(i*x+w,y+q*nr.y,d-q*nr.x) for w,q in [(-7,-3),(-7,3),(7,3),(7,-3)]])
    strapw=between('Chest','Strap'+s,lambda x,y,d:clamp((y-157)/20)*clamp((224-y)/25))
    strip('Harness.'+s,rows,'Trim','Strap'+s,weights=strapw)
    for k in [0,2]:
        tube('Bound edge.'+s,[point(r[k]) for r in rows],.9,'Violet','Strap'+s,weights=strapw)
    buckle('Chest buckle.'+s,i*32,182,36,13,12,'Strap'+s)
    buckle('Back buckle.'+s,i*29,183,-36,12,11,'Strap'+s)
pad('Back strap',(0,183,-37),(57,11,5),'Strap','Chest')
pad('Back plate',(0,183,-41),(21,15,4),'Plum','Chest')
pad('Nameplate',(-9,200,40),(34,37,6),'Ink','Chest')
pad('Ghost patch',(-9,200,44),(31,34,2),'Trim','Chest')
ghost('Badge',-9,200,45,1.55,'Chest')
section='Пояс'
loft('Utility belt',[(237,0,0,44,38),(239,0,0,45,39),(256,0,0,46,39),(258,0,0,45,38)],['Ink','Trim','Ink'],'Hip',24,.74,cap=False)
for a in [.5,.94,1.51,2.1,2.62,3.69,4.3,4.84,5.35,5.8]:
    x,d=46*sp(cos(a),.74),40*sp(sin(a),.74)
    pad('Belt loop',(x,247,d),(7,24,6),'Plum','Hip')
buckle('Belt',0,247,41,24,18,'Hip')
section='Карманы'
def pocket(title,b,parent,center,w,h,t,color,turn=0):
    x,y,d=center
    bone(b,(x,y-h*.45,d),parent,category='Follow')
    bone('Flap'+b,(x,y-h*.5,d+t*.4),b,category='Equipment')
    # Hollow pouch: outer back, rolled upper edge and inner lining down to a raised bottom.
    rings=[]
    for height,width,dep in [(.49,.39,.33),(.42,.49,.5),(-.49,.5,.5),(-.51,.49,.47),(-.5,.43,.38),(.39,.42,.37)]:
        row=[]
        for k in range(12):
            u,v=ellipse(k,12,.43)
            row.append(pos(x+u*w*width,y+height*h,d+v*t*dep))
        rings.append(row)
    strip(title+' • pouch',rings,[color,color,'Brass','Strap','Trim'],b,reverse=True)
    flap='Flap'+b
    pad(title+' • flap',(x,y-h*.35,d+t*.54),(w+1,h*.39,4),'Plum' if color=='Trim' else 'Canvas',flap,0,.24)
    pad(title+' • tab',(x,y-h*.18,d+t*.63),(6,h*.22,3),'Strap' if color=='Trim' else 'Ochre',flap)
    blob(title+' • snap',(x,y-h*.18,d+t*.65+1),(2,2,1.2),'Brass',flap,8)
    for i in [-1,1]:
        tube(title+' • welt',[(x+i*w*.38,y-h*.12,d+t*.484),(x+i*w*.38,y+h*.38,d+t*.484)],.65,'Piping',b)
    if turn:
        origin=pos(x,y,d)
        rot=Matrix.Rotation(turn,3,'Z')
        for ob,j,_,_ in objects:
            if j in (flap,b):
                for v in ob.data.vertices:v.co=origin+rot@(v.co-origin)
        a,e,pr,ct=bones[flap]
        bones[flap]=(origin+rot@(a-origin),origin+rot@(e-origin),pr,ct)
pocket('Chest pocket','Breast','Chest',(19,201,35),19,30,9,'Ochre')
pocket('Belt bag','Bag','Hip',(43,267,29),31,42,23,'Trim',.29)
for i,s in SIDES:pocket('Cargo.'+s,'Pocket'+s,'Thigh'+s,(i*55,322,14),34,50,16,'Ochre',i*.80)
