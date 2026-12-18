"""Configuration shared by the simulator, Blender view and offline checks."""
import json
from pathlib import Path
from math import sin, cos, pi, radians
BASE = Path(__file__).resolve().parents[2]
ROOT = BASE.parents[1]
SEEKER = BASE.parent/'Искатель'/'Refit3'
CONFIG = BASE/'Config'

def read(name):
    return json.loads((CONFIG/(name+'.json')).read_text(encoding='utf-8'))

L, R, INPUT = map(read, ('layout', 'rules', 'input'))
H = L['lower']
STEP = 1/R['step_hz']
ZONES, SIZES = L['zones'], L['sizes']
T = R['durations_s']
EVENTS = R['events_s']
BIND = INPUT['bindings']
FACINGS = {name:(cos(radians(v[3])),sin(radians(v[3]))) for name,v in ZONES.items()}

def world(zone, x=0, y=0, z=0):
    a,b,c,_=ZONES[zone]
    u,v=FACINGS[zone]
    return a+x*u-y*v,b+x*v+y*u,c+z

def local(zone, x,y,z):
    a,b,c,_=ZONES[zone]
    u,v=FACINGS[zone]
    return (x-a)*u+(y-b)*v,(y-b)*u-(x-a)*v,z-c

def grid(name, i):
    n,m,dx,dz,b,y=L['slots'][name]
    assert 0<=i<n*m
    return (i%n-(n-1)*.5)*dx,y,b+dz*(i//n)

def seat(i):
    if i<3:
        return 'Sofa', (i-1)*L['seat_pitch']
    return ('ChairL' if i==3 else 'ChairR'),0

def cap(x,a=0,b=1):return min(b,max(a,x))
def smooth(x):
    x=cap(x)
    return x*x*(3-2*x)
def phase(t,a,b):return smooth((t-a)/(b-a))
def mix(a,b,t):return a+(b-a)*t
def between(a,b,t):return tuple(mix(x,y,t) for x,y in zip(a,b))
def wrap(a):return (a+pi)%(2*pi)-pi
def eye(p):return (p.x,p.y,p.z+R['body_m'][3]-.394*p.low)
def front(yaw,pitch=0):return (sin(yaw)*cos(pitch),-cos(yaw)*cos(pitch),sin(pitch))
