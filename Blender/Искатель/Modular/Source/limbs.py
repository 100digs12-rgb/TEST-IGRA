for i,s in SIDES:
    section='Тело'
    x=i*52;hand='Hand'+s
    def palm(size):
        return [(y,x+i*u,d,r*size,t*size) for y,u,d,r,t in [(267,0,0,10,11),(277,0,0,12,13),(285,0,1,13,16),(295,1,0,11,16),(300,1,0,8,12)]]
    # Keep the end faces inside the glove so the two caps never share a plane.
    inner=palm(.81)
    inner[0]=(268,*inner[0][1:])
    inner[-1]=(299,*inner[-1][1:])
    loft('Palm.'+s,inner,'Skin',hand,16,.68,weights=arms(s))
    section='Перчатки'
    loft('Glove • palm.'+s,palm(1.09),['Leather','Trim','Plum','Trim'],hand,16,.68,weights=arms(s))
    loft('Gauntlet.'+s,[(262,x,0,17,18),(264,x,0,19,19),(277,x,0,18,18),(279,x,0,16,16)],['Ink','Leather','Wine'],'Sleeve'+s,16,.77,weights=arms(s))
    pad('Glove • guard.'+s,(x+i*13,287,0),(6,16,24),'Strap',hand)
    for k in range(3):pad('Guard • ridge',(x+16*i,283+k*4,0),(2,2,18),'Violet',hand)
    for j,key in enumerate(DIGITS):
        if not j: pts=[(x-i*6,282,8),(x-i*12,288,14),(x-i*16,300,16)]
        else:
            d=(2.5-j)*7.8
            length=[0,21,24,22,18][j]
            pts=[(x+i*3,294,d),(x+i*5,294+length*.43,d*1.07),(x+i*3,294+length*.76,d*1.09),(x-i,294+length,d*1.05)]
        prev=hand
        for k,(a,c) in enumerate(zip(pts,pts[1:])):
            b=key+'.'+s+str(k)
            bone(b,a,prev,category='Digits')
            w=(5.4 if not j else 4.12)-.32*k
            mid=lambda t:tuple(mix(u,v,t) for u,v in zip(a,c))
            section='Тело'
            tube('Phalanx.'+b,[a,c],w*.68,'Skin',b,9)
            blob('Joint.'+b,a,(w*.65,w*.65,w*.65),'Skin',b,8)
            section='Перчатки'
            tube('Glove.'+b,[a,mid(.3),mid(.79),c],[w*.85,w,w*.94,w*.8],'Trim' if k!=1 else 'Plum',b,10)
            blob('Flex.'+b,a,(w*.92,w,w*.96),'Leather',b,10)
            prev=b
        blob('Cap.'+b,c,(w*.85,w*.9,w*.84),'Trim',b,10)
    section='Ботинки'
    x=i*37
    b='Boot'+s
    foot=between(b,'Toe'+s,lambda a,y,d:(d-16)/23)
    loft('Boot • collar.'+s,[(418,x,0,21,21),(420,x,0,24,23),(431,x,0,24,23),(434,x,0,22,21)],['Ink','Leather','Sole'],b,18,.69,weights=legs(s))
    loft('Boot • quarter.'+s,[(425,x,0,19,20),(437,x,2,20,23),(445,x+i,6,22,29),(452,x+i*4,10,24,36),(461,x+i*6,14,28,44),(471,x+i*7,15,29,46)],['Wine','Leather','Boot','Boot','Sole'],b,20,.61,weights=foot)
    loft('Boot • toe.'+s,[(443,x+6*i,39,13,10),(446,x+6*i,40,21,17),(452,x+7*i,40,26,22),(466,x+7*i,39,28,25),(470,x+7*i,39,28,25)],['Trim','Boot','Boot','Ink'],b,16,.69,weights=foot)
    pad('Tongue.'+s,(x,440,23),(25,23,9),'Trim',b)
    for j in range(3):
        for k in (-1,1):
            tube('Lacing.'+s,[(x-14*k,434+j*5,24+j*4),(x,436+j*5,29+j*5),(x+14*k,439+j*5,28+j*4)],1.5,'Sole',b)
            blob('Eyelet.'+s,(x+k*14,434+j*5,24+j*4),(2,2,1.3),'Pewter',b,8)
    pad('Buckle.'+s,(x+i*23,426,2),(4,9,13),'Trim',b)
    loft('Outsole.'+s,[(465,x+7*i,15,30,49),(468,x+7*i,15,32,51),(475,x+7*i,15,32,51),(478,x+7*i,15,30,49)],['Trim','Sole','Ink'],b,24,.51,weights=foot)
    for j in range(7):
        pad('Tread.'+s,(x+7*i,478,-27+j*14),(63 if j in range(1,6) else 55,8,10),'Ink',b,0,.1,8,.35,foot)
