from models.items import *
from game.data import L, R
from models.lounge import log

def counter(key):
    w,d,h=SIZES[key]
    soup=key=='Soup'
    with model(key,'Похлёбка' if soup else 'Зелья') as a:
        a.box((0,0,.49),(w-.23,d-.156,.825),'Beam',.069)
        n=ceil((w-.201)/.138)
        dx=(w-.201)/n
        for i in range(n):
            x=-w/2+.102+(i+.5)*dx
            for y in [-.469,.469]:
                a.box((x,y,.491),(dx-.005,.068,.69),'Board' if i%3 else 'Elm',.007)
        for z,ht,k in [(.09,.154,'Elm'),(.193,.054,'Brassy'),(.771,.059,'Burnish'),(.948,.142,'Honey')]:
            a.box((0,0,z),(w-.01,d,ht),k,.019,edge='Gilt' if z>.9 else 'Bronze')
        for z in [.232,.736]:
            a.box((0,-.496,z),(w-.084,.063,.029),'Azule',.006)
        if soup:
            for side in (-1,1):
                a.box((0,side*.579,.958),(w-.025,.082,.122),'Honey',.011,edge='Gilt')
        for x in [-1,1]:
            for y in [-1,1]:
                with a.bind((x*(w*.5-.114),y*(d*.5-.108),0)):
                    a.box((0,0,.022),(.216,.203,.044),'Bronze',.008,edge='Brassy')
                    a.box((0,0,.467),(.163,.161,.897),'Beam',.025,edge='Oak')
                    for z in [.138,.79]:
                        a.box((0,0,z),(.216,.203,.151),'Burnish',.016,edge='Brassy')
                        a.bolt((0,y*.128,z),.045)
        r=.353 if soup else .376
        medallion(a,(0,-.512,.467),r,'soup' if soup else 'potion')
        for s in [-1,1]:
            x=.691 if soup else 1.323
            a.curl((s*x,-.551,.442),.224 if soup else .394,'Gilt',s,-.041*s,.14)
            if not soup:
                a.curl((s*1.98,-.546,.478),.263,'Brassy',-s,.01,.111)
        positions=L['soup_x'] if soup else L['vials_x']+[L['relic_x']]
        for i,x in enumerate(positions):
            w0=.561 if soup else .397
            with a.part('Tag'+str(i),(x,-.577,.869)) as t:
                t.ob.rotation_euler.x=-.215
                t.box((0,0,0),(w0,.064,.188),'Gilt',.027,edge='Brassy')
                t.box((0,-.033,0),(w0-.042,.026,.153),'Iron',.009)
                t.disc((w0*.31,-.059,0),.044,.027,'Brassy',10,.006,'Edge')
                t.bolt((w0*.31,-.082,0),.021,'Edge')
                price=R['soup']['price'][i] if soup else R['potion']['price'][i%5] if i<10 else None
                t.text('Price',str(price) if price is not None else '—',(-.045,-.061,.001),.161 if soup else .139)
            if soup:
                for j in range(R['soup']['stock']):
                    instance('Stack.'+str(i)+'.'+str(j),'bowl',i,a,(x,L['bowl_rows_y'][-1],h+j*L['radii'][i]*.724))
            else:
                a.cyl((x,-.066,h+.016),.163 if i<10 else .202,.044,'Bronze',14,.009,edge='Gilt')
                a.cyl((x,-.066,h+.041),.144 if i<10 else .173,.009,'Brassy',14)
                if i<10:instance('Shop.'+str(i),'potion',i%5,a,(x,-.066,h+.045))
        if not soup:
            x=L['relic_x']
            a.cyl((x,.31,h+.299),.061,.606,'Brassy',10,.012)
            a.cyl((x,.31,h+.056),.114,.122,'Gilt',10,.019)
            a.tube([(x,.31,h+.497),(x,.31,h+.64),(x,.244,h+.745),(x,.023,h+.79),(x,-.106,h+.692)],.028,'Gilt',8)
            a.lathe((x,-.106,h+.48),[(.158,.032),(.166,.06),(.126,.136),(.04,.211)],'Brassy',10)
            a.orb((x,-.106,h+.513),(.078,.077,.046),'Hot',10,5)

def pot():
    with model('Pot','Чан') as a:
        a.cyl((0,0,.158),.595,.316,'Board',8,.023)
        for z in [.062,.272]:
            a.cyl((0,0,z),.621,.082,'Gilt',8,.013,edge='Burnish')
            a.cyl((0,0,z+(.052 if z<.1 else -.052)),.60,.022,'Azule',8)
        for t in circle(8):
            with a.bind((0,0,0),Rz(t)):
                a.box((0,-.551,.164),(.079,.067,.256),'Bronze',.016)
                for z in [.067,.27]:a.bolt((0,-.571,z),.027)
        for q in circle(4):
            with a.bind((0,0,0),Rz(q)):
                a.orb((0,-.254,.488),(.074,.093,.149),'Gunmetal',9,6,Rx(-.51))
                a.orb((0,-.306,.369),(.088,.115,.063),'Gunmetal',9,5)
                for j in [-1,0,1]:
                    a.orb((j*.049,-.392,.349),(.026,.054,.041),'Gilt',7,4,Rx(.43))
        a.lathe((0,0,0),[(.186,.451),(.336,.532),(.451,.663),(.486,.836),(.441,.984),(.466,1.017),(.493,1.039),(.497,1.088),(.444,1.118),(.417,1.083),(.414,.956),(.36,.877)],'Gunmetal',18)
        a.lathe((0,0,0),[(.471,.749),(.501,.77),(.493,.903),(.45,.928)],'Brassy',18,loop=True)
        for t in circle(12):
            with a.bind((0,0,0),Rz(t)):
                a.bolt((0,-.491,.843),.031)
        for s in [-1,1]:
            a.orb((s*.48,0,.871),(.085,.062,.068),'Burnish',9)
            a.hoop((s*.54,0,.785),.104,.026,'Gilt',8,6,Ry(-s*.453)@Rx(pi/2),1.216)
        shield(a,(0,-.501,.848),.128)
        food(a,(0,0,1.052),.418)
        with a.part('Ladle',(.238,.101,1.104)) as l:
            l.ob.rotation_euler.y=.53
            l.lathe((0,0,0),[(.024,-.065),(.094,-.033),(.107,.025),(.097,.03),(.084,-.014),(.033,-.048)],'Brassy',13)
            l.bar((.081,0,.016),(.081,0,.598),.046,.044,'Honey',.009)
            l.box((.081,0,.609),(.061,.062,.108),'Bronze',.012)
            l.bolt((.083,-.028,.617),.017)
            l.curl((.149,0,.662),.073,'Brassy',1,.323,.162)
        # Stirring spoons hang on the stand, out of the service path.
        for j in range(2):
            x=-.4+j*.071
            a.tube([(x,-.207,.357),(x,-.285,.668)],.014,'Oak')
            a.orb((x,-.275,.66),(.037,.022,.065),'Honey',7,5)

def create():
    templates()
    counter('Soup')
    counter('Vials')
    pot()
