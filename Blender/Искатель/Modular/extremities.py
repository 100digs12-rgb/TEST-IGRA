for i,s in SIDES:
    section='Перчатки'
    x=49*i
    joint='Hand'+s
    wrist=between('Sleeve'+s,joint,lambda x,y,d:(y-267)/14)
    section='Тело'
    blob('Palm.'+s,(x,285,0),(11,17,13),'Skin',joint)
    section='Перчатки'
    loft('Gauntlet.'+s,[(265,x,0,17,18),(268,x,0,19,19),(280,x,0,18,18),(282,x,0,16,16)],['Ink','Leather','Boot'],'Sleeve'+s,16,.8,weights=wrist)
    loft('Glove.'+s,[(274,x,0,13,15),(282,x,0,14,16),(291,x,0,15,17),(300,x,0,13,15),(303,x,0,11,13)],['Boot','Trim','Plum','Trim'],joint,14,.74)
    pad('Glove • pad.'+s,(x+13*i,289,0),(6,15,21),'Strap',joint)
    for k in range(3):pad('Glove rib',(x+16*i,285+k*4,0),(2,2,18),'Violet',joint)
    for j,key in enumerate(DIGITS):
        if j==0:
            pts=[(x-i*5,284,8),(x-i*11,290,12),(x-i*14,301,15)]
        else:
            d=(2.5-j)*7.4
            ln=[0,20,23,21,17][j]
            pts=[(x+i*4,296,d),(x+i*6,296+ln*.43,d),(x+i*4,296+ln*.74,d),(x,296+ln,d)]
        parent=joint
        for k,(a,c) in enumerate(zip(pts,pts[1:])):
            b=key+'.'+s+str(k)
            bone(b,a,parent,category='Digits')
            w=4.75 if not j else 3.85-.24*k
            section='Тело'
            tube('Digit.'+b,[a,c],w*.68,'Skin',b,9)
            blob('Knuckle.'+b,a,(w*.67,w*.64,w*.64),'Skin',b,8)
            section='Перчатки'
            tube('Glove.'+b,[a,tuple(mix(u,v,.78) for u,v in zip(a,c)),c],[w,w*.98,w*.88],'Trim' if k!=1 else 'Strap',b,9)
            blob('Fold.'+b,a,(w,w*.81,w),'Leather',b,8)
            parent=b
        blob('Fingertip.'+b,c,(w*.88,w*.86,w*.88),'Trim',b,9)
    section='Ботинки'
    x=38*i
    b='Boot'+s
    foot=between(b,'Toe'+s,lambda a,y,d:(d-15)/24)
    loft('Boot • cuff.'+s,[(418,x,0,22,22),(420,x,0,23,23),(433,x,0,23,23),(435,x,0,21,21)],['Ink','Leather','Sole'],b,14,.68)
    loft('Boot • vamp.'+s,[(429,x,0,18,19),(438,x,0,20,24),(445,x+2*i,4,22,28),(453,x+5*i,13,25,40),(462,x+6*i,16,28,47),(471,x+7*i,16,29,48)],['Trim','Leather','Boot','Boot','Sole'],b,16,.68,weights=foot)
    pad('Tongue.'+s,(x,442,22),(27,21,9),'Trim',b)
    blob('Toe cap.'+s,(x+7*i,460,43),(26,14,21),'Boot',b,16,.73,foot)
    for j in range(3):
        for k in [-1,1]:
            tube('Lace.'+s,[(x-14*k,436+j*5,25+j*4),(x,438+j*5,30+j*5),(x+14*k,441+j*5,28+j*4)],1.26,'Sole',b)
            blob('Eyelet.'+s,(x+k*14,436+j*5,25+j*4),(2,1.9,1.3),'Pewter',b,8)
    pad('Boot • ankle clip.'+s,(x+i*22,426,2),(4,9,13),'Pewter',b)
    loft('Outsole.'+s,[(465,x+7*i,16,29,48),(468,x+7*i,16,31,50),(477,x+7*i,16,31,50),(480,x+7*i,16,29,49)],['Trim','Sole','Ink'],b,20,.48,weights=foot)
    for j in range(7):
        pad('Tread.'+s,(x+7*i,478,-26+j*14),(61 if j in range(1,6) else 54,8,10),'Ink',b,0,.1,8,.35,foot)
