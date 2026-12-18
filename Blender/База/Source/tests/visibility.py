"""Compare colour frames with and without room/frustum visibility rejection."""
from pathlib import Path
import bpy,sys,math,json
import numpy as np
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
sys.path.insert(0,str(Path(__file__).resolve().parent))
sys.dont_write_bytecode=True
from frames import boot
from game.data import L,BASE
from game.session import Game
from models.surface import png
from view.gpu_tools import Target,preserve_state
from export import save_json

def main():
    v=boot()
    d=BASE/'Review'/'Perf'
    out={}
    w,h=640,360
    t=Target(w,h,'RGBA8')
    g=Game(37);g.advance(.86)
    locs=dict(L['stations'])
    for j,p in enumerate(([-7.17,-5.4,-.253,90,-19],[-5.42,-5.4,-1.42,90,-13],[-3.4,-5.4,-2.766,90,-14],
                           [-1.65,-5.4,-3.2,180,-14],[-1.65,-3.82,-3.5,180,-20],[-1.65,-1.99,-4.4,0,9],
                           [1.32,-1,0,0,-12],[4.2,-4.8,0,-90,-15],[-7.,-3.5,0,0,-41])):
        locs['stairs'+str(j)]=p
    def sample(use):
        v.culling=use
        with preserve_state():
            with t.draw():v.draw(g,w,h)
            return t.pixels()[:,:,:3]
    for key,p in locs.items():
        g.p.warp(p);g.p.first=True
        for angle in [0,90,180,270]:
            g.p.yaw=math.radians(p[3]+angle)
            actual=sample(True);visible=set(v.active)
            full=sample(False)
            delta=np.max(np.abs(actual.astype('i')-full),axis=2)
            tag=key+'-'+str(angle)
            count=int((delta>10).sum())
            out[tag]=dict(different=count,max_delta=int(delta.max()),omitted=sorted(v.active-visible))
            if count>80:
                print(tag,count,out[tag]['omitted'])
                png(d/('diff-'+tag+'.png'),np.hstack([full,actual]))
    save_json(d/'culling.json',out)
    print('VISIBILITY',len(out),'bad:',sum(r['different']>80 for r in out.values()),'worst',max(r['different'] for r in out.values()))
    assert not any(r['different']>80 for r in out.values())
if __name__=='__main__':main()
