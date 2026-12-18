"""Reach every F1 destination on foot, starting from the same spawn at three frame rates."""
from pathlib import Path
import math,sys
from collections import deque
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from game.data import L,BASE
from game.player import Player,HEIGHT,RADIUS
from game.space import barrier,terrain,LIFT
from game.save import store
from walk import walk
STEP=.2
DEST=BASE/'Review'
def grid(x,y,z):
    return round(x/STEP),round(y/STEP),round(z,3)
def xy(node):return round(node[0]*STEP,3),round(node[1]*STEP,3)
def network():
    origin=grid(*L['start'][:3])
    queue=deque([origin]);parent={origin:None}
    while queue:
        node=queue.popleft()
        i,j,z=node
        for u,v in ((1,0),(0,1),(-1,0),(0,-1)):
            a,b=i+u,j+v
            x,y=a*STEP,b*STEP
            next_z=round(terrain(x,y,z),3)
            k=a,b,next_z
            if k in parent or abs(z-next_z)>.145:continue
            if barrier(x,y,next_z,HEIGHT,RADIUS+.04):continue
            assert -9.61<x<9.61 and -6.51<y<17.41
            parent[k]=node;queue.append(k)
    return parent

def course(pmap,where):
    x,y,z=where[:3]
    target=min((k for k in pmap if abs(k[2]-z)<.001),key=lambda p:(p[0]*STEP-x)**2+(p[1]*STEP-y)**2)
    assert math.dist(xy(target),(x,y))<.26
    path=[]
    while target:
        path.append(target)
        target=pmap[target]
    path.reverse()
    turns=[L['start'][:3]]
    prev=None
    for i,node in enumerate(path):
        if i==len(path)-1:q=None
        else:q=(path[i+1][0]-node[0],path[i+1][1]-node[1],path[i+1][2]==node[2])
        if i==0 or q!=prev or i==len(path)-1:
            turns.append([*xy(node),node[2]])
        prev=q
    turns.append(list(where[:3]))
    return turns

def stations(parent):
    records={}
    for name,q in L['stations'].items():
        times=[];misses=[]
        path=[L['start'][:3]] if name=='Старт' else course(parent,q)
        for fps in (30,60,120):
            p=Player()
            for k,(x,y,z) in enumerate(path[1:],1):
                walk(p,x,y,fps)
                assert abs(p.z-z)<.055 and not barrier(p.x,p.y,p.z,HEIGHT),(name,k,p.x,p.y,p.z,z)
            assert p.hp==100 and p.ground
            times.append(round(p.time,4));misses.append(round(math.dist((p.x,p.y,p.z),q[:3]),4))
        assert times.count(times[0])==3 and max(misses)<.055
        records[name]=dict(path=path,times_s=times,arrival_error_m=misses)
        print(name,times,misses)
    return records

def hall():
    # Physical space only. The playtest remains single-player.
    players=[(round(LIFT+sign*2.15,3),y,0.) for sign in (-1,1) for y in (-2.4,-1.05,.3,1.65,3.)]
    for x,y,z in players:
        assert not barrier(x,y,z,HEIGHT) and terrain(x,y,z)==z
    centre_gap=2*(2.15-RADIUS)
    spacing=min(math.dist(a,b) for i,a in enumerate(players) for b in players[i+1:])
    assert spacing>2*RADIUS and centre_gap>3.
    for j in range(129):
        y=-3.+j*.09
        for off in (-.98,0.,.98):
            assert not barrier(LIFT+off,y,0,HEIGHT)
    return dict(centres=players,diameter_m=RADIUS*2,spacing_m=spacing,centre_gap_m=centre_gap)

if __name__=='__main__':
    parent=network()
    data=dict(fps=[30,60,120],stations=stations(parent),hall=hall(),grid_m=STEP,nodes=len(parent))
    store(DEST/'routes.json',data)
    print('Reached',len(data['stations']),'on',len(parent),'nodes')
