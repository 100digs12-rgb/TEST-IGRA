from models.ornament import *
from models.building import B
from game.data import L, R

def worktop(a,w,d,h,closed):
    for i in [-1,0,1]:
        for j in [-1,1]:
            x,y=i*(w/2-.229),j*(d/2-.204)
            a.box((x,y,(h-.114)/2),(.224,.211,h-.114),'Elm',.02)
            a.box((x,y,.098),(.263,.256,.196),'Brassy',.012,edge='Gilt')
            if i:
                a.box((x,y,h-.133),(.226,.269,.221),'Gunmetal',.019,edge='Bronze')
    for s in [-1,1]:
        a.box((0,s*(d/2-.188),.278),(w-.34,.124,.144),'Beam',.016)
        if closed:
            a.box((0,s*(d/2-.186),.491),(w-.32,.084,.524),'Board',.026)
            a.box((0,s*(d/2-.234),.724),(w-.322,.061,.041),'Azule',.008)
        a.box((0,s*(d/2-.048),h-.092),(w,.122,.177),'Elm',.015,edge='Honey')
        a.box((s*(w*.5-.194),0,h-.107),(.147,d+.079,.219),'Bronze',.019,edge='Brassy')
        a.bolt((s*(w*.5-.194),-d/2-.034,h-.102),.056,'Gilt')
    if closed:
        medallion(a,(0,-d*.5+.024,.501),.342,'forge')
        for s in (-1,1):a.curl((s*.826,-d*.5+.006,.438),.412,'Gilt',s,.177,.114)
        # Through-cut basin, not a painted patch.
        for x1,x2 in [(-w/2,-1.978),(.074,w/2)]:
            a.box(((x1+x2)/2,0,h-.096),(x2-x1,d,.19),'Oak',.019,edge='Honey')
        for s in [-1,1]:
            a.box((-.952,s*(d/2-.146),h-.098),(2.087,.292,.191),'Oak',.016,edge='Honey')
            a.box((-.952,s*.411,h-.086),(2.106,.102,.208),'SteelBlue',.019,edge='Silver')
            a.box((-.952+s*1.001,0,h-.086),(.093,.769,.211),'SteelBlue',.018,edge='Silver')
        a.box((-.952,0,h-.228),(2.093,.924,.074),'Gunmetal',.013)
    else:
        for i in range(6):
            a.box((0,(i-2.5)*d/6,h-.071),(w-.026,d/6-.005,.14),'Oak' if i%2 else 'Plank3',.01)
        a.disc((0,-d/2-.02,h-.103),.103,.064,'Gilt',12,.016)
        a.disc((0,-d/2-.057,h-.104),.075,.022,'Brassy',12,.007)

def press(zone):
    small=zone=='Small'
    x,z,l,plate,_=L['press'][zone]
    w=1.298 if small else 2.199
    h=1.319 if small else 1.382
    p=w/2-.17
    with model(zone,'Малый пресс' if small else 'Большой пресс',B) as a:
        a.profile([(-w/2-.043,.0),(-w/2+.037,plate-.027),(w/2-.037,plate-.027),(w/2+.043,0)],(0,0,0),.818,'Gunmetal')
        a.box((0,0,plate-.038),(w,.838,.079),'SteelBlue',.017,edge='Bronze')
        top=.624 if small else 1.567
        a.box((0,-.021,plate+.024),(top,.616,.064),'Brassy',.019,edge='Gilt')
        for s in [-1,1]:
            a.box((s*p,0,.088),(.309,1.008,.176),'Iron',.027,edge='SteelBlue')
            a.cyl((s*p,0,(plate+h)/2),.097,h-plate,'SteelBlue',12,.012)
            for c in [plate+.067,h-.098]:
                a.cyl((s*p,0,c),.133,.137,'Brassy',12,.011,edge='Gilt')
                a.bolt((s*p,-.128,c),.032)
                a.bolt((s*p+.083,-.093,c),.025)
                a.bolt((s*p-.083,-.093,c),.025)
            for j in [-1,1]:
                a.orb((s*(top/2-.046),j*.235,plate+.06),.022,'Gilt',8,5)
            a.box((s*p,0,h+.053),(.263,.483,.279),'Gunmetal',.036,edge='SteelBlue')
        a.profile([(t*w*.5,v+h) for t,v in [(-.774,-.084),(-.832,.16),(-.562,.191),(-.286,.243),(-.149,.337),(.149,.337),(.286,.243),(.562,.191),(.832,.16),(.774,-.084)]],(0,0,0),.422,'Gunmetal')
        a.box((0,-.227,h-.059),(w-.428,.042,.049),'Bronze',.009,edge='Brassy')
        a.disc((0,-.253,h+.162),.098,.043,'Gilt',13,.018)
        for i in [-1,1]:a.curl((i*.229,-.234,h+.062),.144,'Gilt',i,.052,.147)
        a.cyl((0,0,h+.346),.209,.067,'Gilt',14,.013,edge='Edge')
        # Telescoping guide stays inside the bronze sleeve at full travel.
        journal=plate+.519
        a.cyl((0,0,(journal+h)/2),.098,h-journal,'SteelBlue',14,.006)
        a.cyl((0,0,h-.101),.168,.109,'Burnish',14,.014,edge='Gilt')
        with a.part('Piston',(0,0,plate+.51)) as ram:
            ram.cyl((0,0,.273),.134,.445,'Brassy',12,.018,edge='Gilt')
            ram.cyl((0,0,.115),.174,.109,'Gilt',12,.014)
            if small:ram.cyl((0,0,.047),.261,.106,'Brassy',14,.017,edge='Gilt')
            else:ram.box((0,0,.057),(1.552,.633,.124),'Gilt',.016,edge='Edge')
        a.cyl(((p+x)/2,-.067,z),.075,x-p+.044,'Iron',10,.006,Ry(pi*.5))
        a.disc((x,-.066,z),.128,.134,'Brassy',11,.018,edge='Gilt')
        with a.part('Lever',(x,-.159,z)) as lever:
            lever.disc((0,0,0),.082,.071,'Bronze',12,.009)
            lever.cyl((0,0,l*.5),.032 if small else .046,l,'Gilt',10,.009)
            lever.orb((0,0,l),.087 if small else .11,'Gilt',10,6)
            if not small:lever.cyl((0,0,l-.111),.065,.128,'Belt',10,.009,edge='Brassy')
        # Coin chute and rimmed receiving tray.
        a.box((0,-.432,.179),(.512,.064,.148),'Burnish',.016)
        a.box((0,-.473,.185),(.443,.035,.092),'Void',.009)
        a.box((0,-.576,.028),(.537,.359,.055),'Brassy',.012)
        for i in [-1,1]:
            a.box((i*.249,-.571,.084),(.049,.364,.127),'Gilt',.01,Rx(.176))
        a.box((0,-.732,.064),(.52,.044,.098),'Gilt',.012)
        dx=.472 if small else .63
        with a.part('Board',(dx,-.504,.211)) as sign:
            sign.box((0,0,0),(.443,.118,.218),'Brassy',.017,edge='Gilt')
            sign.box((0,-.061,0),(.413,.021,.181),'Chain',.006)
            sign.disc((-.151,-.087,0),.046,.029,'Gilt',10,.006,'Edge')
            for j in range(4):
                with sign.part('Reel'+str(j),(-.061+j*.072,-.092,0)) as reel:
                    reel.cyl((0,0,0),.083,.068,'Iron',10,.004,Ry(pi/2))
                    # One physical roller per decimal place. Labels change at each notch.
                sign.text('D'+str(j),'–',(-.061+j*.072,-.181,.001),.108,'Label')

def forge():
    with model('Forge','Мастерская',B) as a:
        worktop(a,*SIZES['Forge'],True)
        with a.part('Bath',(-.952,0,.852)) as bath:
            bath.box((0,0,.062),(1.916,.726,.12),'Gem0',.016)
            bath.ob.scale.z=.02
        # The horn of the anvil points away from the hammer rest.
        with a.bind((.852,0,1.04)):
            a.box((0,0,.053),(.667,.426,.11),'Gunmetal',.019,edge='SteelBlue')
            a.profile([(-.316,.102),(-.143,.161),(-.119,.262),(-.247,.328),(-.413,.35),(-.411,.441),(.375,.441),(.372,.349),(.161,.298),(.137,.177),(.262,.108)],(0,0,0),.326,'Iron')
            a.box((-.022,0,.432),(.849,.398,.075),'SteelBlue',.015,edge='Silver')
            a.lathe((-.383,0,.362),[(.106,0),(.096,.124),(.024,.293)],'SteelBlue',10,Ry(-pi/2))
        with a.part('Hammer',(1.821,-.276,1.139)) as m:
            m.ob.rotation_euler.y=1.468
            m.cyl((0,0,-.139),.047,.521,'Honey',10,.01)
            m.cyl((0,0,-.321),.054,.191,'Belt',11,.008)
            m.box((0,0,.131),(.191,.33,.198),'SteelBlue',.027,edge='Silver')
            for j in [-1,1]:m.box((0,j*.097,.13),(.209,.047,.208),'Gunmetal',.011)
        with a.part('Odds',(1.5,.374,2.185)) as board:
            board.box((0,0,0),(1.879,.132,.866),'Bronze',.054,edge='Gilt')
            board.box((0,-.076,0),(1.771,.061,.752),'Pitch',.027)
            for i,word in enumerate(['УСПЕХ','РАЗРУШЕНИЕ','БЕЗ ИЗМЕНЕНИЙ']):
                color=['GreenText','RedText','CyanText'][i]
                board.text('Title'+str(i),word,(-.237,-.113,.216-i*.221),.148,color)
                board.text('Odds'+str(i),str(R['forge']['basis'][i])+'%',(.579,-.113,.216-i*.221),.182,color)
            rivets(board,.858,-.126,[-.339,.339],.041)
            for x in [-.554,.554]:
                board.bar((x,.045,.36),(x,.36,.659),.034,.037,'Iron')
                board.box((x,.342,.65),(.101,.064,.148),'Bronze',.013,edge='Brassy')
                board.bolt((x,.297,.684),.019)
def create():
    with model('Bench','Опора прессов',B) as a:worktop(a,*SIZES['Bench'],False)
    press('Small');press('Large')
    forge()
