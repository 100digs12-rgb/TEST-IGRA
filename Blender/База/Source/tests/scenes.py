"""Visual probes run by game commands and deterministic event time."""
from pathlib import Path
import bpy,sys
from math import *
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
sys.path.insert(0,str(Path(__file__).resolve().parent))
from game.data import L,BASE,world,STEP,eye
from game.controls import Controller
from game.session import Game
from game.target import aim
from game.testing import scenario
from ui.interface import Interface
from screens import snap
from frames import boot

def pose_at(g,position):
    x,y,z=[a-b for a,b in zip(position,eye(g.p))]
    g.p.yaw=atan2(x,-y);g.p.pitch=atan2(z,hypot(x,y))
    return aim(g)
def go(g,station):g.p.warp(L['stations'][station])

def setup(g,name):
    g.restock(True);g.charms=1
    if name.startswith('hand'):
        item=int(name[4:])
        g.give(g.item(('blank','soup','relic','potion','soul')[item],(3,2,1,1,0)[item]))
    elif name in ('Small','Large'):
        go(g,'Малый пресс' if name=='Small' else 'Большой пресс')
        if name=='Small':g.press('gem2')
        else:g.give(g.item('blank',3));g.press('interact')
        g.advance(.7)
        x,z,l,*rest=L['press'][name]
        pose_at(g,world(name,x,-.159,z+l))
        assert g.press('interact')
    elif name=='closet':
        go(g,'Шкаф');g.press('interact');g.menu_click('color',1);g.menu_click('wear')
    elif name=='revive':
        go(g,'Аппарат');g.give(g.item('soul'));g.press('interact');g.advance(.64);g.press('interact')
    elif name=='auto':
        go(g,'Старт');g.death()
    elif name=='pour':g.give(g.item('potion',3));g.press('use')
    elif name=='drink':g.give(g.item('soup',2));g.press('use')
    elif name=='chest':
        go(g,'Сундук');g.press('interact')
    elif name=='hit':
        go(g,'Стрельбище');g.press('attack')
    elif name=='shelf':
        go(g,'Припасы');g.menu='panel';scenario(g,'shelf');g.close_menu()
    elif name.startswith('forge'):
        go(g,'Ковка')
        g.give(g.item('blank',2));g.press('interact')
        g.force=int(name[5:]) if len(name)>5 else 1
        g.menu_click('upgrade',1)
    elif name=='soup':
        go(g,'Лавка');g.buy('soup',2)
    elif name.startswith('seat') and len(name)>4:
        j=int(name[4:])
        from game.data import seat
        zone,x=seat(j)
        g.p.warp([*world(zone,x,-1.03),0,-20])
        pose_at(g,world(zone,x,-.119,.61))
        assert g.press('interact')
    elif name=='seat':
        go(g,'Диван');g.press('interact')
def main(args):
    folder=BASE/'Review'/args.pop(0)
    folder.mkdir(exist_ok=True,parents=True)
    v=boot()
    try:
        from view.effects import System
        v.fx=System()
    except ModuleNotFoundError:pass
    a=Interface()
    for arg in args:
        name,*values=arg.split('_')
        g=Game(37)
        c=Controller(g,folder)
        v.cast.follow=v.cast.follow.__class__()
        if v.fx:v.fx.clear()
        a.history.clear()
        c.advance(.7,v.cast.follow)
        mode=name.endswith('3p')
        setup(g,name[:-2] if mode else name)
        g.p.first=not mode
        start=g.now
        for val in values or ['0']:
            dt=max(0,float(val)-g.now+start)
            c.advance(dt,v.cast.follow)
            tag=name+('-'+val if val!='0' else '')
            snap(v,a,c,folder/(tag+'.png'),1008,567)
if __name__=='__main__':main(sys.argv[sys.argv.index('--')+1:])
