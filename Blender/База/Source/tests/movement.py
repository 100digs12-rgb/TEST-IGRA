"""Deterministic collision regression from every entry point with and without potion buffs."""
from pathlib import Path
import sys
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from game.data import L,BASE,H,STEP
from game.player import Player,HEIGHT,LOW
from game.space import HW,HD,END,DEPTH,barrier,terrain
from game.save import store
from random import Random
from math import hypot,pi

def simulate(seed=927):
    rng=Random(seed)
    trials=[]
    for point,loc in L['stations'].items():
        for boosted in (False,True):
            p=Player()
            p.warp(loc)
            if boosted:
                p.buffs=[300,100,20,3,200]
                p.energy=p.maximum
            steps=0
            distance=0.
            for j in range(120):
                p.yaw=rng.uniform(-pi,pi)
                keys={'forward'}
                if rng.random()<.6:keys.add('sprint')
                if rng.random()<.22:keys.add('duck')
                if rng.random()<.35:keys.add('left')
                jump=rng.random()<.39
                for i in range(rng.randint(17,89)):
                    prev=(p.x,p.y,p.z)
                    p.tick(keys,jump and i==0)
                    steps+=1
                    distance+=hypot(p.x-prev[0],p.y-prev[1])
                    block=barrier(p.x,p.y,p.z,HEIGHT-(HEIGHT-LOW)*p.low)
                    z_ok=(abs(p.z-prev[2])<=.25 and H-.001<=p.z<=L['height']
                          and p.z>=terrain(p.x,p.y,p.z)-.001)
                    xy_ok=(abs(p.x)<=HW and -HD<=p.y<=(HD+DEPTH if p.z>-.01 else END))
                    if block or not z_ok or not xy_ok:
                        raise AssertionError((point,j,i,boosted,block and block.name,prev,p.x,p.y,p.z))
            trials.append(dict(start=point,boosted=boosted,steps=steps,horizontal_m=round(distance,5)))
    steps=sum(r['steps'] for r in trials)
    horizontal=round(sum(r['horizontal_m'] for r in trials),3)
    return dict(seed=seed,steps=steps,horizontal_m=horizontal,seconds=round(steps*STEP,3),trials=trials)

if __name__=='__main__':
    data=simulate()
    store(BASE/'Review'/'movement.json',data)
    print('MOVEMENT',len(data['trials']),'runs',data['steps'],'steps',data['horizontal_m'],'m')
