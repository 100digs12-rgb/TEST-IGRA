"""Decode the delivery files, including audio, with no display or sound output."""
import bpy,sys,aud,json
import numpy as np
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
sys.dont_write_bytecode=True
from export import BASE,save_json
assert bpy.app.background and not bpy.data.filepath
d=BASE/'Review'
folder=d/'Video'
folder.mkdir(exist_ok=True)
report={}
for key,times in [('Обзор',[.87,4.91,8.65,10.03,14.61,15.69,16.39,18.55,20.61,22.72,24.3,27.04,30.71,33.23,35.81,37.18]),
                  ('Арсенал',[.76,2.1,3.74,5.3,7.88,12.25,16.78,21.32,24.55,27.7,30.23,32.87]),
                  ('Маршрут',[1.,4.22,6.53,11.02,14.37,16.3,18.4,19.91,22.04,25.06,29.3,32.75,34.48,38.2,41.72,44.22,47.51,50.75,53.35,54.89])]:
    path=d/(key+'.mp4')
    desc=json.loads((d/(key+'.json')).read_text(encoding='utf8'))
    if key=='Маршрут':
        assert len(desc['trail'])==17
        assert desc['trail'][-1][-1]==0. and min(r[-1] for r in desc['trail'])==-4.4
        assert sum(name=='strike' for i,name in desc['events'])==2
    s=bpy.data.scenes.new(key)
    bpy.context.window.scene=s
    s.frame_start=1
    s.frame_end=desc['frames']
    s.view_settings.view_transform='Standard'
    r=s.render
    r.use_sequencer=True
    r.fps=24;r.fps_base=1.
    v=s.sequence_editor_create()
    track=v.strips.new_movie(key,str(path),1,1)
    assert track.frame_duration==desc['frames'] and track.fps==desc['fps']
    assert (track.elements[0].orig_width,track.elements[0].orig_height)==(1280,720)
    sound=aud.Sound.file(str(path));pcm=sound.data()
    assert sound.specs==(48000,2)
    assert abs(len(pcm)-2000*desc['frames'])<2500
    peak=float(np.max(abs(pcm)))
    rms=float(np.mean(pcm**2)**.5)
    assert peak<1.01 and rms>.001
    r.resolution_x=1280;r.resolution_y=720;r.resolution_percentage=100
    r.image_settings.file_format='PNG';r.image_settings.color_mode='RGB'
    for i,stamp in enumerate(times):
        s.frame_set(1+round(stamp*24))
        r.filepath=str(folder/(key+'-'+str(i)+'.png'))
        bpy.ops.render.render(write_still=True)
        assert Path(r.filepath).stat().st_size>50000
    import hashlib
    assert len({hashlib.sha256((folder/(key+'-'+str(i)+'.png')).read_bytes()).digest() for i in range(len(times))})==len(times)
    report[key]=dict(frames=desc['frames'],fps=24,seconds=round(desc['frames']/24,3),audio_hz=48000,channels=2,peak=peak,rms=rms,times=times)
    print(key,report[key],flush=True)
save_json(folder/'decoded.json',report)
