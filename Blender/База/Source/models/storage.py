from models.ornament import *
from models.building import B
from game.data import L,grid

def chest():
    with model('Chest','Оружейная',B) as a:
        a.box((0,0,.095),(2.842,1.391,.19),'BlueWood',.036,edge='Bronze')
        a.box((0,0,.207),(2.534,1.117,.067),'Night',.022)
        for s in [-1,1]:
            for q in range(4):
                m=['Teal','Pine','Teal','BlueWood'][q]
                a.box((0,s*.608,.244+q*.163),(2.733,.158,.157),m,.009)
                a.box((1.322*s,0,.244+q*.163),(.163,1.219,.157),m,.009)
            for x in [-1,1]:
                a.box((x*1.308,s*.611,.465),(.195,.197,.765),'Burnish',.026,edge='Gilt')
                a.box((x*1.308,s*.611,.152),(.241,.226,.237),'Brassy',.02,edge='Gilt')
                for z in [.156,.437,.706]:
                    a.bolt((x*1.31,s*.732,z),.045)
                    a.orb((x*1.429,s*.61,z),.036,'Gilt',8,5)
            a.box((0,s*.607,.823),(2.782,.157,.058),'Bronze',.013,edge='Gilt')
            a.cyl((s*.831,.674,.858),.074,.34,'Gilt',12,.013,Ry(pi/2))
            a.box((s*.902,-.715,.635),(.24,.091,.322),'Burnish',.037,edge='Gilt')
            a.box((s*.902,-.767,.627),(.056,.026,.148),'Void',.009)
            a.disc((s*.902,-.778,.675),.054,.024,'Night',11)
            for x in [-1,1]:a.bolt((s*.902+x*.065,-.767,.519),.022)
            a.box((1.396*s,0,.642),(.083,.43,.144),'Bronze',.022)
            a.hoop((s*1.442,0,.501),.177,.028,'Gilt',12,7,Rz(s*pi/2)@Rx(pi/2),.73)
        medallion(a,(0,-.721,.46),.303,'swords')
        for s in [-1,1]:
            glint(a,(s*.459,-.708,.319),.052,'Azule')
        with a.part('Lid',(0,.648,.854)) as lid:
            for j in range(7):
                lid.box((0,-.07-j*.195,.107),(2.76,.191,.209),'Teal' if j%2 else 'Pine',.012)
            lid.box((0,-.619,-.007),(2.479,1.096,.037),'BlueWood',.009)
            for y in [-1.314,.022]:
                lid.box((0,y,.102),(2.816,.102,.22),'Brassy',.014,edge='Gilt')
            for x in [-1,1]:
                lid.box((x*1.316,-.644,.107),(.171,1.392,.24),'Burnish',.022,edge='Gilt')
                lid.box((x*1.221,-.626,-.043),(.074,1.075,.061),'Gilt',.012)
                for y in [-.05,-.644,-1.23]:lid.orb((x*1.316,y,.222),.043,'Gilt',8,4)
                for dx in [-.111,.111]:lid.cyl((x*.833+dx,.033,.007),.091,.077,'Brassy',10,.012,Ry(pi/2))
                with lid.part('Clasp'+str(x),(x*.902,-1.37,.102)) as c:
                    c.cyl((0,0,0),.059,.222,'Gilt',12,.009,Ry(pi*.5))
                    c.box((0,-.038,-.099),(.163,.076,.209),'Brassy',.019,edge='Gilt')
                    c.bolt((0,-.091,-.154),.038)
        with a.part('Core',(0,0,.245)) as core:
            core.box((0,0,.014),(2.458,1.041,.051),'Sky',.023)
            core.ob.scale=(.001,)*3

def shelf(key):
    supply=key=='Stores'
    w,d,h=SIZES[key]
    n,m,dx,dz,b,y=L['slots'][key]
    width=n*dx+.036
    with model(key,'Полка припасов' if supply else 'Реликвии',B) as a:
        a.box((0,d*.5-.064,h*.49),(width+.12,.118,h*.954),'Pitch',.014)
        for i in range(n*2):
            a.box(((i+.5-n)*dx*.5,d*.5-.132,h*.49),(dx*.5-.006,.069,h*.925),'Beam' if i%2 else 'Elm',.007)
        for row in range(m+1):
            z=b+row*dz
            thick=.084 if supply else .062
            a.box((0,0,z-thick/2),(w,d,thick),'Oak',.014,edge='Honey')
            a.box((0,-d/2,z-thick+.004),(width+.105,.036,.023),'Bronze',.005)
            if not supply and row<m:
                for j in range(1,n):a.box(((j-n/2)*dx,0,z+(dz-thick)*.5),(.035,d-.017,dz-thick),'Elm',.006)
            if row<m:
                for col in range(n):
                    x,y,zz=grid(key,row*n+col)
                    a.cyl((x,y,zz-.0009),.197 if supply else .168,.003,'Elm',12)
                    a.box((x,-d/2-.006,z-thick/2),(.054,.016,.018),'Brassy',.004)
        for i in [-1,1]:
            sx=i*(width/2+.065)
            a.box((sx,.03,(h-.114)*.5),(.125,d-.048,h-.114),'Elm',.017)
            if not supply:
                # Exposed triangular brackets and backplates penetrate the stone by 16 mm.
                a.box((sx,.351,h*.52),(.105,.09,h-.14),'Bronze',.009,edge='Brassy')
                a.bar((sx,.351,.193),(sx,-.147,.017),.053,.054,'Iron')
                for z in (.211,h-.24):a.bolt((sx,-d*.5-.014,z),.026)
            for j in range(m+1):
                # The bottom collar of the wall rack must clear the anvil.
                z=b+j*dz-(.063 if supply or j else -.028)
                a.box((sx,0,z),(.197,d+.041,.167),'Brassy',.016,edge='Gilt')
                a.bolt((sx,-d*.5-.03,z),.047)
        if supply:
            a.box((0,0,.051),(w-.177,d-.072,.101),'Beam',.016)
            a.profile([(-w/2,1.988),(-w/2+.278,2.214),(w/2-.278,2.214),(w/2,1.988)],(0,0,0),d,'Elm')
            a.box((0,-.511,2.11),(.893,.131,.32),'Burnish',.039,edge='Gilt')
            a.box((0,-.582,2.11),(.817,.057,.261),'Beam',.019)
            a.orb((-.138,-.648,2.075),(.076,.03,.067),'Gilt',12)
            a.box((-.138,-.648,2.158),(.05,.038,.102),'Gilt')
            a.profile([(-.114,0),(-.057,-.083),(.054,-.083),(.114,0)],(.116,-.645,2.094),.041,'Gilt')
            for j in range(3):a.tube([(.071+j*.043+sin(k*1.35)*.011,-.655,2.115+k*.016) for k in range(6)],.009,'Gilt',5)
        for j in range(n*m):
            socket=node(key+'.Socket'+str(j),None,a.col,a.ob,grid(key,j))
            socket.empty_display_size=.037
            socket['capacity']=1

def dummy(i):
    with model('Target'+str(i),'Манекен • '+str(i+1),B) as a:
        a.cyl((0,0,.141),.393,.284,'Oak',9,.028,edge='Honey')
        a.cyl((0,0,.542),.113,.639,'Beam',10,.012)
        for z in [.047,.217,.745,1.478]:
            a.cyl((0,0,z),.403 if z<.3 else .348,.071,'Bronze',12,.009,edge='Gilt')
        a.cyl((0,0,1.107),.325,.742,'Honey',14,.019)
        for q in circle(12):
            with a.bind((0,0,0),Rz(q)):
                for z in [.742,1.474]:a.bolt((0,-.352,z),.034)
        a.cyl((0,0,1.724),.214,.453,'Oak',12,.025,edge='Honey')
        for sign in (-1,1):
            a.lathe((sign*.297,0,1.354),[(.081,0),(.07,.101),(.129,.282),(.116,.317)],'Honey',10,Ry(sign*pi/2))
        for j,(r,m) in enumerate([(.273,'VelvetD'),(.232,'Brassy'),(.187,'Crimson'),(.128,'Wax'),(.064,'Ruby')]):
            a.disc((0,-.296-j*.016,1.112),r,.039,m,18,.006)
def create():
    chest()
    shelf('Stores')
    shelf('Relics')
    dummy(0);dummy(1)
