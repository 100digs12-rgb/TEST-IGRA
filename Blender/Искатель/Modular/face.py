section='Лицо'
bone('Face',(0,106,82),'Head',category='Expression')
bone('Jaw',(0,111,42),'Head',category='Expression')
bone('Tongue',(0,126,56),'Jaw',category='Expression')
skull=loft('Face • cheeks and chin',[(53,0,20,13,16),(62,0,19,32,28),(77,0,20,42,33),
 (91,0,21,44,34),(101,0,23,44,33),(110,0,24,43,33),(117,0,26,40,32),
 (124,0,27,36,31),(132,0,26,29,29),(139,0,25,19,24),(141,0,26,10,19)],'Skin','Head',32,.75,
 weights=between('Head','Jaw',lambda x,y,d: (y-121)/18*.48))
for i,s in SIDES:
    morph(skull,'Cheek.'+s,lambda x,y,d:(x+i*2*max(0,1-abs(y-110)/15)*clamp(i*x/18),y-1.6*clamp(i*x/22)*max(0,1-abs(y-111)/12),d+1.25*clamp(i*x/25)*max(0,1-abs(y-110)/13)),'Cheek'+s)
    blob('Ear.'+s,(42*i,105,14),(7,12,6),'Skin','Head')
    blob('Ear inner.'+s,(44*i,105,19),(4,7,2),'Under','Head')
    x=18.6*i
    bone('Eye'+s,(x,97,54),'Head',category='Expression')
    blob('Sclera.'+s,(x,97,54),(11.9,10.8,4.7),'Pearl','Head',20,.68)
    blob('Iris.'+s,(x-i*2.7,96.8,58.4),(5.85,8.35,1.35),'Iris','Eye'+s,16,.68)
    blob('Pupil.'+s,(x-i*2.7,95.3,59.7),(4.5,6.8,.72),'Ink','Eye'+s,14,.68)
    pad('Glint.'+s,(x-i*2.7-1.48,92.6,60.6),(3.1,3.2,.51),'Snow','Eye'+s)
    # Eyelid surfaces roll over the eyeball. The leading edge carries the lash.
    def lid_v(u,t):
        roof=85-1.4*(1-u*u)
        edge=91-3*i*u+1.8*abs(u)**5
        return (x+u*12.6,mix(roof,edge,t),61.3+1.12*(1-u*u)-2.4*(1-t))
    striprows=[[pos(*lid_v(u/6,t)) for u in range(-6,7)] for t in (0,.25,.5,.75,1)]
    def lid_mesh():
        verts=[p for r in striprows for p in r];faces=[]
        for k in range(4):
            for j in range(12):
                a=k*13+j
                faces.append((a,a+13,a+14,a+1))
        ob=mesh('Upper lid.'+s,verts,faces,'Skin','Head')
        mod=ob.modifiers.new('Thickness','SOLIDIFY');mod.thickness=.008
        return ob
    lid=lid_mesh()
    lash=tube('Lash.'+s,[lid_v(q/6,1) for q in range(-6,7)],1.13,'Hair','Head')
    for ob in [lid,lash]:
        for cn,mul in [('Blink'+s,1),('Squint',.3)]:
            def shut(a,y,d):
                u=clamp((a-x)/12.6,-1,1)
                end=108.5-2*u*u
                start=lid_v(u,1)[1]
                fraction=1 if ob==lash else clamp((y-lid_v(u,0)[1])/(start-lid_v(u,0)[1]))
                return a,y+mul*fraction*(end-start),d+fraction*.6
            morph(ob,cn,shut,cn)
    brow='Brow'+s
    bone(brow,(i*18,84,59),'Head',category='Expression')
    patch('Brow.'+s,[(i*a,y) for a,y in [(5,87),(25,76),(33,81),(25,80),(9,93)]],64,'Hair',brow,4)
    for j,(a,y,r) in enumerate([(26,112,1.25),(30,110,.97),(32,114,1.16),(24,115,.78)]):
        depth=24+33*(1-(a/43)**(2/.75))**(.75/2)
        blob('Freckle.'+s+str(j),(i*a,y,depth-.5),(r,r,1.35),'Freckle','Head',8)
# Faceted nose
mesh('Nose',[pos(x,y,d) for x,y,d in [(0,102,57),(-6,110,57),(-3,113,57),(3,113,57),(6,110,57),(0,110,66)]],
 [(0,1,5),(1,2,5),(2,3,5),(3,4,5),(4,0,5),(4,3,2,1,0)],['Nose','Under','Lip','Lip','Nose','Skin'],'Head')
# Lip lines share a common parametric curve. Shape keys produce width, vowels and unilateral smiles.
def lip(u,lower):
    line=123.6-3.1*u*u-2.2*u
    spread=3.0*max(0,1-u*u)**.7*(1+.28*u)
    return 17.9*u+2,line+(spread if lower else -spread),61-2.8*u*u
def mouth_shapes(obj,level):
    for k in ['JawOpen','Wide','Round','Pucker','Upper','Lower','Sad','SmileL','SmileR']:
        def moved(x,y,d):
            u=clamp((x-2)/18,-1,1); center=max(0,1-u*u)**.6
            f=level if level!=None else clamp((y-lip(u,False)[1])/(.01+lip(u,True)[1]-lip(u,False)[1]))
            if k=='JawOpen':y+=12*f*center+2*(1-center);d-=1.1*f
            if k=='Wide':x+=u*5
            if k=='Round':x-=u*8;y+=(f-.5)*3*center+2*u
            if k=='Pucker':d+=4*center;x-=u*3
            if k=='Upper':y-=3.9*(1-f)*center
            if k=='Lower':y+=4.2*f*center
            if k=='Sad':y+=9*u*u+2.2*u
            if k=='SmileL':y-=clamp(u)*5
            if k=='SmileR':y-=clamp(-u)*5
            return x,y,d
        shape=morph(obj,k,moved,k)
        if k in ('Upper','Lower'):shape.slider_min=-1
coords=[j/12 for j in range(-12,13)]
for lower in [False,True]:
    lipobj=tube('Lip.lower' if lower else 'Lip.upper',[lip(u,lower) for u in coords],1.08,'Lip' if lower else 'Smile','Head')
    mouth_shapes(lipobj,int(lower))
cav=mesh('Oral cavity',[pos(x,y,d-1.88) for low in (0,1) for x,y,d in [lip(u,low) for u in coords]],
 [(j,j+25,j+26,j+1) for j in range(24)],'Smile','Head')
mouth_shapes(cav,None)
for j in range(7):
    u=-.55+.21*j
    x,y,d=lip(u,False)
    tooth=pad('Upper tooth '+str(j),(x,y+1.95,d-.95),(3.72,3.95,.88),'Pearl','Head',-.13-.23*u,.23)
    mouth_shapes(tooth,0)
    x,y,d=lip(u,True)
    tooth=pad('Lower tooth '+str(j),(x,y-.85,d-1.3),(3.62,1.76,.81),'Pearl','Head',-.1-.39*u,.22)
    mouth_shapes(tooth,1)
blob('Tongue',(1,127,52),(8,2.1,5.25),'Tongue','Tongue',16)
# Entire scalp stays present beneath the removable cowl.
section='Волосы'
blob('Hair • cap',(0,82,6),(48,42,42),'Hair','Head',18)
bone('Bangs',(1,65,46),'Head',category='Follow')
for i,s in SIDES:
    bone('Curls'+s,(41*i,75,27),'Head',category='Follow')
    for j,(x,y,d,r) in enumerate([(14,68,46,9),(24,71,41,9),(35,77,34,10),(40,85,32,9),
        (44,94,30,9),(46,103,30,10),(45,111,30,9),(39,119,30,8),(33,126,27,6)]):
        joint='Curls'+s if j>=2 else 'Head'
        blob('Curl.'+s+str(j),(x*i,y,d),(r,r*1.16,r*.98),'Hair' if j%2 else 'Curl',joint,9)
        tube('Wave.'+s+str(j),[(i*(x+3),y+5,d+r*.72),(i*(x+5),y,d+r*.9),(i*x,y-4,d+r*.86),(i*(x-3),y,d+r)], [.45,1.7,2.5,.4],'Lock' if j%2 else 'Hair',joint)
for j,(x,y,d) in enumerate([(5,68,53),(-2,70,55),(2,74,56)]):
    tube('Fringe '+str(j),[(x+6,y-9,d-7),(x-3,y-3,d),(x-6,y+1,d+2),(x-2,y+5,d+4),(x+3,y+4,d+3)],[6,7,5.4,3.5,.5],'Curl' if j!=1 else 'Hair','Bangs',10)
