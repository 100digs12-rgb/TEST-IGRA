from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from game.player import Player
from game.space import *
from math import atan2,dist
def walk(p,x,y,fps=60,run=False):
    p.yaw=atan2(x-p.x,p.y-y)
    seconds=hypot(x-p.x,y-p.y)/(6 if run else 3)
    keys={'forward','sprint'} if run else {'forward'}
    while seconds>1e-6:
        dt=min(seconds,1/fps)
        p.advance(dt,keys)
        seconds-=dt
    assert hypot(x-p.x,y-p.y)<.055,('blocked',x,y,p.x,p.y,p.z)
def routes(fps):
    p=Player()
    walk(p,LIFT,-2,fps);walk(p,LIFT,HD+2.42,fps)
    assert p.z==0
    walk(p,LIFT,-3.3,fps)
    x=(LX+RX)/2
    path=[(TOP-.72,-3.3),(TOP-.72,SY),(x,SY),(x,FOOT+1),(0,0),(0,8.5),(0,15)]
    for dest in path:walk(p,*dest,fps)
    assert abs(p.z-H)<.001
    for dest in reversed(path[:-1]):walk(p,*dest,fps)
    assert abs(p.z)<.001
    return p.time,p.hp
if __name__=='__main__':
    for name,q in L['stations'].items():
        block=barrier(*q[:3],1.86)
        if block:print(name,block.name,'overlap')
    for f in [30,60,120]:print(f,routes(f))
