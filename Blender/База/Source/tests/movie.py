"""Direct capture of the real HUD, geometry and deterministic game actions.
Audio is a stereo render of the game event stream. No screen or microphone access.
"""
from pathlib import Path
import bpy,sys,tempfile,wave,json,time,shutil
import numpy as np
from math import *
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
sys.path.insert(0,str(Path(__file__).resolve().parent))
from game.data import L,BASE,eye,world,phase,INPUT,cap,wrap
from game.controls import Controller
from game.session import Game
from game.target import aim
from game.actions import served
from game.testing import scenario
from view.gpu_tools import Target,preserve_state
from view.audio import CFG,SOUNDS,gains,route
from view.effects import System
from ui.interface import Interface
from models.surface import png
from frames import boot
from scenes import go,pose_at
from export import save_json
REVIEW=BASE/'Review'
FPS=24;RATE=48000;BLOCK=RATE//FPS
W,H=1280,720
class Mix:
    def __init__(self):
        self.cache={};self.voices=[];self.stream=[];self.log=[]
        for key,source in CFG['loops'].items():
            self.add(key,world(*source) if source else None,1.)
    def add(self,key,at,gain):
        row=SOUNDS[key]
        if key not in self.cache:
            with wave.open(str(BASE/'Audio'/row['wav']),'rb') as w:
                assert w.getsampwidth()==2 and w.getframerate()==RATE
                pcm=np.frombuffer(w.readframes(w.getnframes()),'<i2').reshape(-1,w.getnchannels())
            pcm=pcm.astype('f')/32768
            if row['radius_m']:pcm=pcm.mean(axis=1,keepdims=True)
            self.cache[key]=pcm
        self.voices.append((key,at,gain,0))
    def frame(self,p,events):
        for e in events:
            key=route(e)
            if key:
                self.log.append((len(self.stream),key))
                self.add(key,e.get('at'),e.get('force',1.))
        m=np.zeros((BLOCK,2),'f')
        keep=[]
        for key,at,gain,i in self.voices:
            row=SOUNDS[key];buf=self.cache[key]
            amount,direction=gains(p,at,row['radius_m'])
            pan=direction[0]*.78 if row['radius_m'] else 0
            scale=cap(INPUT['volume'][row['bus']]*row['gain']*amount*gain)
            channel=np.sqrt(np.array([1-pan,1+pan],'f'))*scale
            count=min(BLOCK,len(buf)-i)
            m[:count]+=buf[i:i+count]*channel
            if count<BLOCK and key in CFG['loops']:m[count:]+=buf[:BLOCK-count]*channel
            if i+BLOCK<len(buf) or key in CFG['loops']:keep.append((key,at,gain,(i+BLOCK)%len(buf)))
        self.voices=keep;self.stream.append(m)
    def finish(self,dest):
        pcm=np.concatenate(self.stream)
        n=min(RATE//10,len(pcm)//2)
        pcm[:n]*=np.linspace(0,1,n)[:,None];pcm[-n:]*=np.linspace(1,0,n)[:,None]
        pcm=np.tanh(pcm*1.52)
        with wave.open(str(dest),'wb') as w:
            w.setparams((2,2,RATE,len(pcm),'NONE','not compressed'))
            w.writeframes((pcm*32700).astype('<i2').tobytes())
        return {'peak':round(float(abs(pcm).max()),4),'events':self.log,'frames':len(self.stream)}

def encode(folder,total,dest):
    scene=bpy.data.scenes.new('Обзор')
    scene.view_settings.view_transform='Standard'
    scene.view_settings.look='None';scene.view_settings.exposure=0.
    seq=scene.sequence_editor_create()
    track=seq.strips.new_image('Полигон',str(folder/'00000.png'),1,1)
    for i in range(1,total):track.elements.append('%05d.png'%i)
    track.frame_final_duration=total
    r=scene.render
    r.fps=FPS;r.fps_base=1.
    music=seq.strips.new_sound('Звук игры',str(folder/'mix.wav'),2,1)
    scene.frame_start=1;scene.frame_end=total
    r.use_sequencer=True
    r.resolution_x=W;r.resolution_y=H;r.resolution_percentage=100
    r.image_settings.media_type='VIDEO';r.image_settings.file_format='FFMPEG'
    r.ffmpeg.format='MPEG4';r.ffmpeg.codec='H264'
    r.ffmpeg.constant_rate_factor='HIGH';r.ffmpeg.ffmpeg_preset='REALTIME'
    r.ffmpeg.audio_codec='AAC';r.ffmpeg.audio_bitrate=192;r.ffmpeg.audio_mixrate=RATE
    r.ffmpeg.audio_channels='STEREO'
    r.filepath=str(folder/'video.mp4')
    r.threads_mode='FIXED';r.threads=3
    assert 'FINISHED' in bpy.ops.render.render(animation=True,scene=scene.name)
    f=folder/'video.mp4'
    assert f.is_file() and f.stat().st_size>10000,list(folder.glob('*.mp4'))
    with f.open('rb') as stream:
        stream.seek(max(0,f.stat().st_size-1024*1024))
        trailer=stream.read()
    assert b'avc1' in trailer and b'mp4a' in trailer
    shutil.copyfile(f,dest)
    print('MOVIE',dest.name,total,dest.stat().st_size,flush=True)

class Record:
    def __init__(self,v,folder):
        self.v=v;self.folder=folder
        self.v.fx=System();self.ui=Interface();self.target=Target(W,H,'RGBA8')
        self.sound=Mix();self.frame=0;self.chapters=[]
    def cut(self,key):
        self.g=g=Game(37)
        g.restock(True);g.charms=1
        self.c=Controller(g,self.folder)
        go(g,key)
        self.v.cast.follow=self.v.cast.follow.__class__()
        self.v.fx.clear()
        self.ui.history.clear()
        self.c.advance(.74,self.v.cast.follow);g.drain()
        self.chapters.append([round(self.frame/FPS,3),key])
        print('SHOT',key,self.frame,flush=True)
        return g
    def wait(self,seconds,yaw=None,pitch=None,walk=False):
        g,c=self.g,self.c
        start=g.p.yaw;up=g.p.pitch
        frames=round(seconds*FPS)
        c.keys={'forward'} if walk else set()
        for idx in range(frames):
            u=phase(idx+1,0,frames)
            if yaw is not None:g.p.yaw=start+wrap(radians(yaw)-start)*u
            if pitch is not None:g.p.pitch=up+(radians(pitch)-up)*u
            c.advance(1/FPS,self.v.cast.follow)
            events=g.drain()
            if getattr(self,'dry',False):
                self.frame+=1
                continue
            self.ui.events(events);self.v.fx.events(events);self.sound.frame(g.p,events)
            with preserve_state():
                with self.target.draw():
                    self.v.draw(g,W,H)
                    self.ui.paint(c,self.v,W,H)
                image=self.target.pixels()
            png(self.folder/('%05d.png'%self.frame),image[:,:,:3],1)
            self.frame+=1
        c.keys.clear()
    def face(self,at,dt=.48):
        x,y,z=[a-b for a,b in zip(at,eye(self.g.p))]
        self.wait(dt,degrees(atan2(x,-y)),degrees(atan2(z,hypot(x,y))))
    def upstairs(self):
        wait=self.wait
        g=self.cut('Старт')
        wait(.94,184,1,True);wait(1.23,218,-7)
        g=self.cut('Диван')
        wait(.54);g.press('interact');wait(1.2);assert g.seated is not None
        wait(.85,165,-5);g.press('camera');wait(1.34);g.press('jump');wait(.87)
        g=self.cut('Шкаф')
        wait(.66);g.press('interact');wait(.54);self.c.click('color',1)
        wait(1.18);self.c.click('wear');wait(3.55)
        assert g.p.team==1
        self.chapters.append([round(self.frame/FPS,3),'Шкаф и Искатель'])
        g.press('camera');wait(.53)
        assert g.press('interact') and g.menu=='closet'
        self.c.click('color',3);wait(.77)
        self.c.click('wear');wait(3.66)
        assert g.p.team==3
        g=self.cut('Лавка')
        self.face(world('Soup',.8,.408,1.22),.6)
        assert aim(g).cmd=='soup' and aim(g).arg==2,aim(g)
        g.press('interact');wait(1.54,104,-4);wait(.76);wait(1.39,81,-7);wait(.89)
        j=next(j for j,it in enumerate(g.ready) if it)
        self.face(world('Soup',*served(j)),.56)
        assert aim(g).cmd=='ready',aim(g)
        g.press('interact');wait(.71);g.p.hp=40;g.press('use');wait(1.44)
        g=self.cut('Зелья')
        wait(.59);g.press('interact');wait(.59);g.press('use');wait(1.78)
        g=self.cut('Аппарат')
        g.give(g.item('soul'));wait(.51);g.press('interact');wait(.86);g.press('interact');wait(2.87)
        assert g.p.hp<100
        g=self.cut('Кабина')
        wait(.4);g.press('interact');wait(.61);wait(1.43,170,0)
        g=self.cut('Старт');g.press('panel');wait(1.2);self.c.click('tour');wait(1.21)
    def below(self):
        wait=self.wait
        g=self.cut('Лестница')
        wait(.18);wait(2.292,walk=True);wait(.6,180,-25);wait(1.64,pitch=-4,walk=True)
        assert g.p.z< -4.39,g.p.z
        wait(1.3,124,-7)
        g=self.cut('Сундук');wait(.54);g.press('interact');wait(1.12)
        self.c.click('tab',2);self.c.click('stored',0);wait(1.08);self.c.click('take');wait(.65)
        self.c.escape();wait(.9)
        for key,place in [('Small','Малый пресс'),('Large','Большой пресс')]:
            g=self.cut(place)
            if key=='Large':g.give(g.item('blank',3))
            wait(.6);g.press('gem2' if key=='Small' else 'interact');wait(.71)
            x,z,l,*rest=L['press'][key]
            self.face(world(key,x,-.159,z+l))
            assert aim(g).cmd=='lever',aim(g)
            g.press('interact');wait(2.46 if key=='Small' else 3.46)
        g=self.cut('Ковка')
        g.give(g.item('blank',2));wait(.46);g.press('interact');wait(1.28)
        g.force=1;self.c.click('upgrade',1);wait(4.96)
        g=self.cut('Припасы');g.menu='panel';scenario(g,'shelf');g.close_menu()
        wait(.66,76,-14);wait(.74,97,-13);g.press('interact');wait(.73)
        g=self.cut('Стрельбище')
        for _ in range(4):g.press('attack');wait(.23)
        self.face(world('Target1',0,0,1.14),.41)
        assert aim(g).cmd=='hit' and aim(g).arg==1
        for _ in range(3):g.press('attack');wait(.23)
        wait(1.03)
        g=self.cut('Подвал');g.press('camera');wait(1.72,184,-10,True)
    def route(self):
        """One uninterrupted first-person walk. Travel only by controller input."""
        from game.space import TOP,SY,LX,RX,FOOT,H,LIFT,HD
        g=self.cut('Старт')
        wait=self.wait
        trail=[]
        def mark(label):
            self.chapters.append([round(self.frame/FPS,3),label])
        def step(x,y,pitch=-6,turn=.68):
            dx,dy=x-g.p.x,y-g.p.y
            yaw=degrees(atan2(dx,-dy))
            wait(turn,yaw,pitch)
            wait(hypot(dx,dy)/3,walk=True)
            assert hypot(x-g.p.x,y-g.p.y)<.076,(x,y,g.p.x,g.p.y,g.p.z)
            assert g.p.first and g.p.hp==100 and not self.c.menu
            trail.append([self.frame,*[round(a,4) for a in (g.p.x,g.p.y,g.p.z)]])
        wait(.54)
        step(LIFT,-2)
        step(LIFT,HD+2.42,3)
        mark('Кабина')
        wait(.36);wait(.83,80,0);wait(.74,4,-3)
        step(LIFT,-3.3,-4,.2)
        mark('К лестнице')
        step(TOP-.72,-3.3,-9)
        step(TOP-.72,SY,-14)
        mark('Спуск')
        x=(LX+RX)/2
        step(x,SY,-27,.93)
        step(x,FOOT+1,-28,.79)
        assert abs(g.p.z-H)<.001
        mark('Арсенал')
        wait(.97,241,-5);wait(.74,193,-3)
        step(0,0,-6)
        step(0,8.5,-4)
        mark('Стрельбище')
        for i in [0,1]:
            self.face(world('Target'+str(i),0,0,1.15),.53)
            assert aim(g).cmd=='hit' and aim(g).arg==i
            g.press('attack');wait(.49)
        step(0,15,-5)
        mark('Обратный путь')
        wait(.66,83,0);wait(.71,0,-5)
        step(0,8.5,-6,.16)
        step(0,0,-7,.16)
        step(x,FOOT+1,-8)
        mark('Подъём')
        step(x,SY,18,.57)
        step(TOP-.72,SY,18,.7)
        assert abs(g.p.z)<.001
        step(TOP-.72,-3.3,-3)
        mark('У камина')
        wait(.81,136,-1);wait(.79)
        step(*L['start'][:2],-5)
        wait(.85,L['start'][3],-5);wait(.92)
        assert g.p.z==0 and g.validate()
        self.trail=trail
        print('CONTINUOUS',len(trail),'points',self.frame,'frames',flush=True)
def make(v,mode):
    if mode=='dry':
        rec=Record(v,REVIEW)
        rec.dry=True
        rec.upstairs();rec.below();rec.route()
        return
    dest={'main':'Обзор','range':'Арсенал','route':'Маршрут','smoke':'Проба'}[mode]
    with tempfile.TemporaryDirectory(prefix='Capture-',dir=REVIEW) as work:
        folder=Path(work)
        rec=Record(v,folder)
        if mode=='main':rec.upstairs()
        elif mode=='range':rec.below()
        elif mode=='route':rec.route()
        else:
            g=rec.cut('Стрельбище');g.press('attack');rec.wait(.75)
        report=rec.sound.finish(folder/'mix.wav')
        report.update(chapters=rec.chapters,fps=FPS)
        if hasattr(rec,'trail'):report['trail']=rec.trail
        encode(folder,rec.frame,REVIEW/(dest+'.mp4'))
        save_json(REVIEW/(dest+'.json'),report)
if __name__=='__main__':
    args=sys.argv[sys.argv.index('--')+1:]
    assert bpy.app.background and bpy.context.scene.get('base_build')
    v=boot()
    for arg in args:make(v,arg)
