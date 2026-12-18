for i,s in SIDES:
    section='Тело'
    x=i*52;hand='Hand'+s
    # The palm widens towards the metacarpals and narrows again at the web.
    def palm(size):
        return [(y,x+i*u,d,r*size,t*size) for y,u,d,r,t in PALM]
    inner=palm(.835)
    inner[-1]=(299,*inner[-1][1:])
    loft('Palm.'+s,inner,'Skin',hand,16,.63,weights=arms(s))
    section='Перчатки'
    loft('Glove • palm.'+s,palm(1.02),['Leather','Trim','Trim','Trim','Leather'],hand,16,.405,weights=arms(s))
    loft('Gauntlet.'+s,[(y,x,0,w,h) for y,w,h in WRIST],['Ink','Wine','Leather','Wine','Ink'],'Sleeve'+s,20,.48,weights=arms(s))
    # A broad, tapered metacarpal guard with the outer bevel following the knuckle arc.
    def guardrow(y,span,depth):
        return [pos(x+i*(depth+z-.78*abs(u)**3),y,u*span) for u,z in
            [(-1,-2.8),(-1,-.4),(-.86,.42),(-.35,.8),(.42,.8),(.86,.42),(1,-.4),(1,-2.8)]]
    strip('Glove • guard.'+s,[guardrow(*p) for p in [(280,9.8,11.6),(283,12.5,12.6),(287,13.2,12.7),(292,13.2,12.2),(296,11,11.35)]],['Strap','Plum','Plum','Strap'],hand,reverse=i<0)
    pad('Guard • inset',(x+i*16.1,270,.1),(1.6,6.2,15),'Strap','Sleeve'+s,weights=arms(s))
    loft('Thenar.'+s,[(282,x-4*i,7,5.4,6.3),(287,x-5.8*i,9,6.5,8.2),(293,x-6.5*i,10,6.2,8.4),(297,x-6*i,10.2,4.9,6)],'Trim',hand,12,.55)
    for j,key in enumerate(DIGITS):
        if not j:
            pts=[(x+i*u,y,d) for u,y,d in THUMB]
            width=5.1
        else:
            d,y0,length,width=RAYS[j-1]
            pts=[(x+i*offset,y0+length*t,d*fan) for t,offset,fan in [(0,1.08,1),(.44,1.54,1.015),(.755,1.39,1.022),(1,.73,1.028)]]
        prev=hand
        for k,(a,c) in enumerate(zip(pts,pts[1:])):
            b=key+'.'+s+str(k)
            bone(b,a,prev,category='Digits')
            w=width-.095*k
            section='Тело'
            tube('Phalanx.'+b,[a,c],w*.68,'Skin',b,9)
            blob('Joint.'+b,a,(w*.66,w*.68,w*.66),'Skin',b,8)
            section='Перчатки'
            base=pos(*a);end=pos(*c);axis=(end-base).normalized()
            u=axis.cross(Vector((0,1,0))).normalized()
            v=axis.cross(u)
            thick=(1.34-.045*k if j else 1.07)*w
            def digit_ring(z,r):
                return [base.lerp(end,z)+(u*dx*thick+v*dy*w)*r/PX for dx,dy in (ellipse(l,12,.29) for l in range(12))]
            last=k==len(pts)-2
            rings=[digit_ring(t,f) for t,f in FINGER_SECTIONS]
            strip('Glove.'+b,rings,['Leather','Trim','Trim','Trim','Leather'],b)
            blob('Flex.'+b,a,(thick*.966,w*.68,w*.94),'Leather',b,12,.38)
            prev=b
        strip('Cap.'+b,[digit_ring(.87,.982),digit_ring(1.045,.956),digit_ring(1.134,.836),digit_ring(1.164,.685)],['Trim','Strap','Leather'],b)
    section='Ботинки'
    x=i*36
    b='Boot'+s
    def foot(a,y,d,side=s):
        roll=clamp((d-22)/21)*clamp((y-441)/15)
        flex=clamp((454-y)/20)*(1-clamp((d-19)/17)*clamp((y-434)/10))
        return {'Shin'+side:flex, 'Boot'+side:(1-roll)*(1-flex), 'Toe'+side:roll*(1-flex)}
    # Keep the foot inside the flexing boot, including during toe-off.
    for index,(ob,joint,weights,meta) in enumerate(objects):
        if ob.name=='Bare foot.'+s:objects[index]=(ob,joint,foot,meta)
    # One continuous vamp spans ankle and instep. The high counter follows the
    # shin, with progressively less influence towards heel and forefoot.
    loft('Boot • collar.'+s,[(418,x,0,19,20),(419,x,0,21,21),(430,x,0,21,22),(432,x,0,20,20)],['Ink','Leather','Sole'],'Shin'+s,20,.75)
    loft('Boot • quarter.'+s,[(429,x,0,18,19),(433,x,0,18.3,19.2),(439,x,1,18.6,20.7),(445,x+i,3,19,23.5),(450,x+i*2,8,21,30),(456,x+i*3,12,23,35),(463,x+i*3,14,23,37),(470,x+i*3,14,23.5,38)],['Wine','Leather','Boot','Boot','Boot','Boot','Sole'],b,20,.73,weights=foot)
    loft('Boot • toe.'+s,[(447,x+i*5,36,13,9),(449,x+i*5,36,18,15),(454,x+i*5,36,22.5,20),(463,x+i*5,36,23.5,22),(470,x+i*5,36,23.6,22)],['Trim','Boot','Boot','Ink'],b,20,.66,weights=foot)
    loft('Tongue.'+s,[(431,x,20,10,2),(439,x,23,12,2.4),(445,x,27,13,2),(451,x+2*i,38,12,2)],'Trim',b,12,.52,weights=foot)
    for j,(y,d) in enumerate([(433,22),(438,24),(443,27),(448,34)]):
        for k in (-1,1):
            tube('Lacing.'+s,[(x-12*k,y,d-2),(x,y+1,d+2.2),(x+12*k,y+3,d+.5)],1.26,'Sole',b,7,foot)
            blob('Eyelet.'+s,(x+k*12,y,d-2),(2,1.8,1.25),'Pewter',b,8,weights=foot)
    # Cut the welt and the seven tread blocks from the same left/right last.
    def rocker(d):
        return 2.45*clamp((d-43)/18)**2+1.4*clamp((-d-18)/9)**2
    rings=[]
    for y,scale in [(466.8,.955),(468.4,1),(474.9,1),(477,.977)]:
        row=[]
        for side in (1,-1):
            for d,mid,out,inside in LAST[::side]:
                profile=(out if side==i else inside)*scale
                lift=rocker(d)+clamp((y-469)/8)*max(0,1-abs(d-5)/14)*(2.6 if side!=i else 1.65)
                row.append(pos(x+i*mid+side*profile,y-lift,17+(d-17)*(.5+.5*scale)))
        rings.append(row)
    strip('Outsole.'+s,rings,['Trim','Sole','Sole'],b,weights=foot)
    for j,(center,radius) in enumerate([(-19,5.2),(-7,5.35),(3.8,4.1),(17,5.4),(29.1,5.15),(40.8,5.1),(51.9,5.05)]):
        block=[]
        for y,scale in [(474,.95),(480.9,.95),(482,.91)]:
            row=[]
            for k in range(16):
                u,v=ellipse(k,16,.47)
                d=center+v*radius*scale+(1-abs(u))*1.36
                mid,out,inside=curve(LAST,d)
                rise=rocker(d)+(2.45 if j==2 else 0)
                row.append(pos(x+i*mid+u*scale*(out if i*u>0 else inside),y-rise,d))
            block.append(row)
        strip('Tread.'+s,block,['Sole','Boot'],b,weights=foot)
