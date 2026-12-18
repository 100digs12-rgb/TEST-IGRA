"""Render and check HUD, text, menu targets and preview at exact output sizes."""
from pathlib import Path
import bpy,sys,time,json,gpu
from math import *
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from game.data import L,BASE,world,STEP
from game.controls import Controller
from game.session import Game
from models.surface import png
from view.gpu_tools import Target,preserve_state
from ui.interface import Interface
from game.testing import scenario
sys.path.insert(0,str(Path(__file__).resolve().parent))
from frames import boot

def snap(v,a,c,dest,w=1280,h=720):
    g=c.game
    events=g.drain()
    a.events(events)
    if v.fx:v.fx.events(events)
    screen=Target(w,h,'RGBA8')
    with preserve_state():
        with screen.draw():
            v.draw(g,w,h)
            a.paint(c,v,w,h)
        data=screen.pixels()
    png(dest,data)
    click=[]
    for x,y,p,q,cmd,k in a.widgets:
        assert 0<=x<=a.w-p+.1 and 0<=y<=a.h-q+.1,(cmd,x,y,p,q)
        hit=a.hit(((x+p*.5)*a.scale,h-(y+q*.5)*a.scale))
        assert hit==(cmd,k),(cmd,k,hit)
        click.append((cmd,k))
    print(dest.stem,len(click),'targets',flush=True)
    return click

def main(args):
    folder=BASE/'Review'/args.pop(0)
    folder.mkdir(exist_ok=True,parents=True)
    v=boot()
    a=Interface()
    g=Game(37);g.restock(True);g.charms=1
    c=Controller(g,folder)
    c.advance(1.02,v.cast.follow)
    g.give(g.item('blank',3,levels=(1,3)))
    g.give(g.item('potion',2))
    g.give(g.item('blank',2))
    a.events(g.drain())
    for name in args:
        if name in ('panel','controls','tour','chest','closet','forge'):
            g.open_menu(name)
            if name=='chest':g.tab=2;g.selection=['stored',0]
            if name=='forge':g.selection=0
            if name=='closet':g.color=3;c.turn=.219;g.taken=[2]
        elif name=='plus':
            g.open_menu('chest')
            g.tab=3;g.capacity[3]=16;g.scroll=2;g.coins=12;g.selection=['carried',2]
        else:
            g.menu=None
            if name=='world':g.p.warp(L['start'])
            elif name=='shop':g.p.warp(L['stations']['Лавка'])
            elif name=='press':g.p.warp(L['stations']['Малый пресс'])
            elif name=='held':g.active=1
            elif name=='range':
                g.p.warp(L['stations']['Стрельбище'])
                g.charge=.827;g.combo=12;g.targets=[[360,.863],[90,.482]]
                g.combo_left=2.57
            elif name=='max':
                g.menu='panel';scenario(g,'max');g.menu=None;g.delta(125)
                c.advance(.28)
        if name=='resolutions':
            from view.effects import System
            v.fx=System()
            report=[]
            g.menu='panel';scenario(g,'max');g.menu=None
            g.p.warp(L['stations']['Стрельбище'])
            g.charge=.827;g.combo=12;g.targets=[[360,.863],[90,.482]];g.combo_left=2.57
            for w,h in [(1280,720),(1920,1080),(2560,1440)]:
                for which in ['max','closet','chest','controls','panel','forge','tour']:
                    g.menu=None
                    if which!='max':g.open_menu(which)
                    if which=='chest':g.tab=2;g.selection=['stored',0]
                    if which=='forge':g.selection=0
                    if which=='closet':g.color=3;c.turn=.219;g.taken=[2]
                    dest=folder/(which+'-'+str(w)+'.png')
                    controls=snap(v,a,c,dest,w,h)
                    report.append(dict(file=dest.name,width=w,height=h,hit_tests=len(controls),hp=g.p.hp,energy=g.p.energy))
            (folder/'results.json').write_text(json.dumps(report,indent=2),encoding='utf8')
        else:snap(v,a,c,folder/(name+'.png'))

if __name__=='__main__':main(sys.argv[sys.argv.index('--')+1:])
