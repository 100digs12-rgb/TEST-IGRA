"""Warm frames with GPU readback; native window cadence is measured separately."""
import sys,bpy,gpu,time,statistics,cProfile,pstats,io,json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
sys.path.insert(0,str(Path(__file__).resolve().parent))
sys.dont_write_bytecode=True
from frames import boot
from game.controls import Controller
from game.session import Game
from game.data import L,BASE
from ui.interface import Interface
from view.gpu_tools import Target,preserve_state
from view.effects import System
from export import save_json

def run(name):
    v=boot();v.fx=System()
    a=Interface()
    d=BASE/'Review'/'Perf'
    d.mkdir(exist_ok=True,parents=True)
    stats=[]
    profile=cProfile.Profile()
    for key in ('Старт','Лавка','Подвал','Припасы'):
        for w,h,q in ((1280,720,1),(1920,1080,1),(1920,1080,0)):
            v.quality=q
            g=Game(37);g.p.warp(L['stations'][key])
            g.restock(True);g.charms=1
            if key=='Припасы':g.shelves['Stores']=[g.item('soup',2) for _ in range(30)]
            c=Controller(g,d);c.advance(.7);a.history.clear();v.fx.clear()
            screen=Target(w,h,'RGBA8')
            def render():
                c.advance(1/60,v.cast.follow)
                events=g.drain();v.fx.events(events);a.events(events)
                with preserve_state():
                    with screen.draw():
                        v.draw(g,w,h);a.paint(c,v,w,h)
                        screen.buffer.read_color(8,8,1,1,4,0,'UBYTE')
            for _ in range(9):render()
            times=[]
            for _ in range(45):
                start=time.perf_counter()
                render()
                times.append(1000*(time.perf_counter()-start))
            row=dict(station=key,size=[w,h],effects=q,samples=len(times),median_ms=round(statistics.median(times),2),
                mean_ms=round(statistics.mean(times),2),p95_ms=round(sorted(times)[42],2),
                visible=len(v.active),particles=len(v.fx.points),instances=len(v.instances))
            stats.append(row)
            print(row,flush=True)
            if w==1280:
                profile.enable()
                for _ in range(12):render()
                profile.disable()
    save_json(d/(name+'.json'),dict(gpu=gpu.platform.renderer_get(),rows=stats))
    s=io.StringIO()
    pstats.Stats(profile,stream=s).strip_dirs().sort_stats('tottime').print_stats(30)
    (d/(name+'.txt')).write_text(s.getvalue(),encoding='utf8')
if __name__=='__main__':run(sys.argv[sys.argv.index('--')+1])
