"""One private audio device. This adapter never changes Windows or Blender preferences."""
from math import *
from random import Random
from game.data import BASE,read,cap,world,eye,front

CFG=read('audio')
SOUNDS=CFG['events']
def route(event):
    name=event['name']
    if name=='crush':return CFG['route']['crush'][event['kind']]
    if name=='outcome':return CFG['route']['outcome'][event['outcome']]
    return name if name in SOUNDS else None
def attenuation(d,reach):
    if not reach:return 1.
    s=cap((d-CFG['reference_m'])/max(.1,reach-CFG['reference_m']))
    return (1-s)*(1-s)/(1+1.144*s)
def gains(p,at,reach):
    if not at or not reach:return (1.,(0.,0.,-1.))
    x,y,z=eye(p)
    dx,dy,dz=at[0]-x,at[1]-y,at[2]-z
    d=hypot(dx,dy,dz)
    fx,fy,_=front(p.yaw)
    side=(fy*dx-fx*dy)/max(.78,d)
    forward=(fx*dx+fy*dy)/max(.78,d)
    return attenuation(d,reach),(side,dz/max(.78,d),-forward)
class Mixer:
    def __init__(self,mute=False):
        import aud
        self.rng=Random(261)
        self.device=aud.Device(rate=CFG['sample_rate'])
        if mute:self.device.volume=0.
        self.device.doppler_factor=0.
        self.clips={}
        self.playing=[]
        self.names=[]
        self.paused=set()
        for key,row in SOUNDS.items():
            f=BASE/'Audio'/row['wav']
            sound=aud.Sound.file(str(f))
            # Positional panning in aud works with mono voices. Files remain intact.
            if row['radius_m'] and sound.specs[1]!=aud.CHANNELS_MONO:
                sound=sound.rechannel(aud.CHANNELS_MONO)
            self.clips[key]=sound.cache()
    def trigger(self,key,at=None,gain=1.,position=0.):
        cfg=SOUNDS[key]
        h=self.device.play(self.clips[key])
        h.volume=0.
        h.relative=True;h.attenuation=0.
        if key in CFG['loops']:h.loop_count=-1
        if position>0:h.position=position
        if cfg['pitch_variation']:h.pitch=1.+self.rng.uniform(-1,1)*cfg['pitch_variation']
        self.playing.append((h,key,at,gain))
        self.names=(self.names+[key])[-64:]
        return h
    def open(self,g):
        for key,source in CFG['loops'].items():
            self.trigger(key,world(*source) if source else None)
        if g.action and g.action['name']=='closet':
            self.trigger('closet',world('Closet',0,-.64,1.58),position=g.action['t'])
        for key,v in g.machines.items():
            if v['running'] and not v['paid']:
                self.trigger('lever'+key,world(key),position=v['t'])
    def update(self,p,volume,events,paused=False,freeze_world=False):
        for e in events:
            key=route(e)
            if key:self.trigger(key,e.get('at'),e.get('force',1.))
        live=[]
        for h,key,at,gain in self.playing:
            if not h.status:
                self.paused.discard(id(h))
                continue
            cfg=SOUNDS[key]
            # Blender 5.3 exposes a boolean h.status for both active states.
            # Track only transitions made by this mixer. Focus loss and F1 overlap.
            stop_clock=paused or (freeze_world and cfg['bus']==1)
            if stop_clock and id(h) not in self.paused:
                if h.pause():self.paused.add(id(h))
            elif not stop_clock and id(h) in self.paused:
                if h.resume():self.paused.discard(id(h))
            amount,direction=gains(p,at,cfg['radius_m'])
            h.location=direction
            h.volume=cap(volume[cfg['bus']]*cfg['gain']*amount*gain)
            live.append((h,key,at,gain))
        self.playing=live
    def stop(self):
        for h,*_ in self.playing:h.stop()
        self.playing.clear()
        self.paused.clear()
