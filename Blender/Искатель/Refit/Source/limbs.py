for i,s in SIDES:
    section='Тело'
    x=i*52;hand='Hand'+s
    # A shallow arch across the knuckles and a flattened palm.
    def palm(size):
        return [(y,x+i*u,d,r*size,t*size) for y,u,d,r,t in [(267,0,0,10,11),(277,0,0,10,13),(285,.5,1,10.6,15),(293,1,.6,9,16),(300,1,0,7.6,15.7)]]
    inner=palm(.84)
    inner[0]=(268,*inner[0][1:]);inner[-1]=(299,*inner[-1][1:])
    loft('Palm.'+s,inner,'Skin',hand,16,.63,weights=arms(s))
    section='Перчатки'
    loft('Glove • palm.'+s,palm(1.05),['Leather','Trim','Plum','Trim'],hand,16,.47,weights=arms(s))
    loft('Gauntlet.'+s,[(262,x,0,15,16),(264,x,0,16.3,17),(277,x,0,15.7,17),(279,x,0,14.4,15)],['Ink','Leather','Wine'],'Sleeve'+s,16,.57,weights=arms(s))
    pad('Glove • guard.'+s,(x+i*10.4,287,.2),(3.3,14,23),'Strap',hand)
    pad('Guard • inset',(x+i*12.23,286,.2),(1,8.5,17),'Violet',hand)
    blob('Thenar.'+s,(x-6*i,286,9),(6,9,7),'Trim',hand,12,.54)
    for j,key in enumerate(DIGITS):
        if not j:pts=[(x-i*6,282,9),(x-i*10,290,15.2),(x-i*12.4,301,17)]
        else:
            d=(2.5-j)*8
            length=[0,24,26,24,19.5][j]
            y0=295+abs(j-2)*1.12
            pts=[(x+i*2,y0,d),(x+i*2,y0+length*.44,d*1.03),(x+i*.8,y0+length*.76,d*1.035),(x-i*1.5,y0+length,d*1.025)]
        prev=hand
        for k,(a,c) in enumerate(zip(pts,pts[1:])):
            b=key+'.'+s+str(k)
            bone(b,a,prev,category='Digits')
            w=(5.18 if not j else 4.01-.18*(j==4))-.18*k
            section='Тело'
            tube('Phalanx.'+b,[a,c],w*.68,'Skin',b,9)
            blob('Joint.'+b,a,(w*.66,w*.68,w*.66),'Skin',b,8)
            section='Перчатки'
            # Rounded rectangular cross-sections. Recesses at joints are buried
            # beneath the adjoining section, including during a tight curl.
            base=pos(*a);end=pos(*c);axis=(end-base).normalized()
            u=axis.cross(Vector((0,1,0))).normalized()
            v=axis.cross(u)
            def digit_ring(z,r):
                return [base.lerp(end,z)+(u*dx*(1.17-.065*k)+v*dy)*w*r/PX for dx,dy in (ellipse(l,12,.395) for l in range(12))]
            last=k==len(pts)-2
            rings=[digit_ring(t,f) for t,f in [(-.14,.86),(-.035,.989),(.14,1),(.78,.97),(.94,.94),(1,.81 if last else .89)]]
            strip('Glove.'+b,rings,['Leather','Leather','Trim','Trim','Strap'],b)
            blob('Flex.'+b,a,(w*1.055,w*.74,w*.895),'Strap',b,12,.58)
            prev=b
        strip('Cap.'+b,[digit_ring(.92,.923),digit_ring(1.075,.85),digit_ring(1.16,.62)],'Trim',b)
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
    loft('Boot • quarter.'+s,[(429,x,0,18,19),(433,x,0,18.3,19.2),(439,x,1,18.6,20.7),(445,x+i,3,19,23.5),(450,x+i*2,8,21,30),(456,x+i*3,12,23,35),(463,x+i*4,14,24,38),(470,x+i*4,14,25,39)],['Wine','Leather','Boot','Boot','Boot','Boot','Sole'],b,20,.63,weights=foot)
    loft('Boot • toe.'+s,[(447,x+i*5,36,13,9),(449,x+i*5,36,18,15),(454,x+i*5,36,22.5,20),(463,x+i*5,36,24,23),(470,x+i*5,36,24.5,23)],['Trim','Boot','Boot','Ink'],b,20,.66,weights=foot)
    loft('Tongue.'+s,[(431,x,20,10,2),(439,x,23,12,2.4),(445,x,27,13,2),(451,x+2*i,38,12,2)],'Trim',b,12,.52,weights=foot)
    for j,(y,d) in enumerate([(433,22),(438,24),(443,27),(448,34)]):
        for k in (-1,1):
            tube('Lacing.'+s,[(x-12*k,y,d-2),(x,y+1,d+2.2),(x+12*k,y+3,d+.5)],1.26,'Sole',b,7,foot)
            blob('Eyelet.'+s,(x+k*12,y,d-2),(2,1.8,1.25),'Pewter',b,8,weights=foot)
    loft('Outsole.'+s,[(466,x+4*i,15,25.8,44.5),(468,x+4*i,15,27.7,46),(475,x+4*i,15,27.7,46),(477,x+4*i,15,26.8,45)],['Trim','Sole','Ink'],b,24,.55,weights=foot)
    for j in range(7):
        pad('Tread.'+s,(x+4*i,478,-23+j*12.7),(53 if j in range(1,6) else 42,8,9.3),'Ink',b,0,.1,8,.35,foot)
