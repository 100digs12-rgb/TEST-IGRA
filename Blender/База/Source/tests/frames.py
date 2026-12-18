"""Headless rendering through the very same GPU code used in POST_PIXEL."""
from pathlib import Path
import bpy,sys,time,json,gpu
from math import *
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from game.data import L,BASE,world,STEP
from game.session import Game
from models.surface import png
from view.gpu_tools import Target,preserve_state,camera

def boot():
    if bpy.app.background:gpu.init()
    from view.render import Renderer
    start=time.perf_counter()
    renderer=Renderer(bpy.context.scene)
    print('GPU:',gpu.platform.renderer_get(),round(time.perf_counter()-start,3),'s to load',flush=True)
    return renderer

def snap(v,g,dest,w=1280,h=720,**kwargs):
    screen=Target(w,h,'RGBA8')
    with preserve_state():
        with screen.draw():
            v.draw(g,w,h,**kwargs)
        data=screen.pixels()
    png(dest,data)
    print(dest.stem,data[:,:,:3].mean((0,1)),flush=True)

def main(args):
    folder=BASE/'Review'/args.pop(0)
    folder.mkdir(exist_ok=True,parents=True)
    v=boot()
    g=Game(37);g.restock(True);g.charms=1
    g.advance(.843,follow=v.cast.follow)
    for name in args:
        opts={}
        g.p.first=True
        if name=='portrait':opts['portrait']=True
        elif name=='view':
            opts['override']=(camera((.1,-3.22,1.52),(-1.8,5.3,1.34)),radians(98))
        else:
            cam=int(name.rstrip('v'))
            g.p.warp(list(L['stations'].values())[cam])
            if name.endswith('v'):g.p.first=False
        snap(v,g,folder/(name+'.png'),1152 if name!='portrait' else 548,648 if name!='portrait' else 796,**opts)

if __name__=='__main__':main(sys.argv[sys.argv.index('--')+1:])
