"""Sample the live solvers, export isolated FBX takes and a marked NLA timeline."""
import sys,bpy,math,shutil,json
from math import sin,pi
from pathlib import Path
from mathutils import Matrix,Vector
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from export import OUT,I,fbx,save_json
from game.data import L,BASE,T,phase,EVENTS,world
from game.session import Game
from game.actions import chef_service
from view.animation import (chest_pose,gaze,closet_pose,fire_pose,forge_pose,press_pose,
                            arcade_pose,pop,mat)
from view.actors import Cast
from view.cook import CookPose
import numpy as np
DEST=BASE/'Animations'
HZ=60

def motions(scene):
    gaze_at=lambda t:(1.8*sin(t*1.651),-2.37,1.547)
    yield 'Closet','Blink',3.21,lambda t:gaze('Closet.Carcass',gaze_at(t),t)
    yield 'Closet','Change',T['closet'],lambda t:closet_pose(t,t,(0,-1.89,0))|gaze('Closet.Carcass',(0,-1.89,1.572),t)
    yield 'Lift','Watch',4.39,lambda t:gaze('Lift.Entrance',gaze_at(t),t)
    yield 'Chest','Open',T['open'],lambda t:chest_pose(phase(t,.08,.571))
    yield 'Chest','Close',T['close'],lambda t:chest_pose(1-phase(t,0,T['close']))
    yield 'Arcade','Insert',T['insert'],lambda t:arcade_pose(phase(t,0,.216),0)
    yield 'Arcade','Revive',T['revive'],lambda t:arcade_pose(1-phase(t,.108,.403),pop(t,.168,.477,.686,.958))
    yield 'Arcade','Recall',T['auto'],lambda t:arcade_pose(0,pop(t,.088,.36,.549,.769))
    yield 'Forge','Upgrade',T['forge'],forge_pose
    for key in ('Small','Large'):
        yield key,'Reels',.6,lambda t:press_pose(key,0,t)
        yield key,'Press',T[key]+T['return_press'],lambda t:press_pose(key,t,1.)
    yield 'Hearth','Burn',2.4,fire_pose
    def stir(t):
        k=sin(t*9.34)*pop(t,1.28,1.819,2.213,2.59)
        return {'Pot.Ladle':mat((.238+.034*k,.101,1.104),(.291*k,.53-.121*k,0))}
    yield 'Pot','Serve',T['serve'],stir
    cast=Cast(scene)
    cook=cast.chef
    def pose(t,**kwargs):
        cook.apply(t,**kwargs)
        out={'Cook':mat(cast.cook.location)}
        for name,b in cast.cook.bones.items():out['Cook/'+name]=b.matrix_basis
        return out
    yield 'Chef','Idle',3.37,lambda t:pose(t)
    yield 'Chef','Hello',1.64,lambda t:pose(t,focus=phase(t,0,.68),look=-.49*phase(t,0,.481))
    yield 'Chef','Approve',1.18,lambda t:pose(t,focus=1,reply=pop(t,0,.119,.2,1.18))
    yield 'Chef','Refuse',.8,lambda t:pose(t,focus=1,refuse=pop(t,0,.11,.32,.8))
    yield 'Chef','Walk',3.57,lambda t:pose(t,travel=3.87*phase(t,0,3.57))
    for j in range(3):yield 'Chef','Serve'+str(j),T['serve'],lambda t:pose(t,service=(t,j,2,j),focus=1)
    for act,duration,keys in [('Idle',2.5,()),('Walk',1.4/3,['forward']),('Run',2.45/6,['forward','sprint']),
                    ('Crouch',.96/1.5,['forward','duck']),('Jump',1.08,()),('Sit',T['sit'],()),
                    ('Seated',2.7,()),('Stand',T['stand'],()),('Carry',1.82,())]:
        g=Game(37)
        cast.follow=cast.follow.__class__()
        if keys:g.advance(.56,keys,cast.follow)
        if act=='Jump':g.press('jump')
        if act in ('Sit','Seated','Stand'):
            g.p.warp(L['stations']['Диван']);g.seat_start(1)
            if act!='Sit':g.advance(.61,(),cast.follow)
            if act=='Stand':g.rise()
        if act=='Carry':
            g.p.first=False
            g.give(g.item('blank',1))
        previous=0
        def body(t):
            nonlocal previous
            g.advance(t-previous,keys,cast.follow)
            previous=t
            actor=cast.pose_actor(g)
            return {'Seeker/'+k:v.matrix_basis for k,v in actor.bones.items()}
        yield 'Seeker',act,duration,body

def bind(o,action,slot):
    d=o.animation_data_create()
    d.action=action;d.action_slot=slot

def curves(action,obj,channels,frames):
    slot=action.slots.new('OBJECT',obj.name)
    strip=action.layers[0].strips[0]
    bag=strip.channelbag(slot,ensure=True)
    for prop,values in channels.items():
        arr=np.array(values,'f')
        assert len(arr)==frames and np.all(np.isfinite(arr)),(obj.name,prop)
        for i,col in enumerate(arr.T):
            fc=bag.fcurves.new(prop,index=i)
            if np.ptp(col)<1e-7:col=col[[0,-1]]
            pts=fc.keyframe_points
            pts.add(len(col))
            pos=np.column_stack((np.linspace(1.,frames,len(col)),col)).astype('f')
            pts.foreach_set('co',pos.ravel())
            for p in (pts if len(pts)<3 else ()):p.interpolation='LINEAR'
            if len(pts)>2:
                code=bpy.types.Keyframe.bl_rna.properties['interpolation'].enum_items['LINEAR'].value
                pts.foreach_set('interpolation',np.full(len(col),code,dtype='i'))
            fc.update()
    bind(obj,action,slot)
    return slot

def sample(objects,func,count,duration):
    last={}
    data={}
    for i in range(count+1):
        for key,m in func(i*duration/count).items():
            ob,_,bone=key.partition('/')
            target=objects[ob].pose.bones[bone] if bone else objects[ob]
            path=target.path_from_id()+'.' if bone else ''
            chan=data.setdefault(ob,{})
            p,q,s=m.decompose()
            if key in last and q.dot(last[key])<0:q.negate()
            last[key]=q.copy()
            target.rotation_mode='QUATERNION'
            for prop,v in [('location',p),('rotation_quaternion',q),('scale',s)]:
                chan.setdefault(path+prop,[]).append(tuple(v))
    return data

def bake(scene,subset=(),emit=True):
    DEST.mkdir(exist_ok=True,parents=True)
    scene.render.fps=HZ;scene.render.fps_base=1.
    objects=scene.objects
    timeline=[];start=1;rows=[]
    for group,name,duration,func in motions(scene):
        title=group+'_'+name
        if subset and title not in subset:continue
        n=round(HZ*duration)
        scene.frame_start=1;scene.frame_end=n+1;scene.frame_set(1)
        root=objects[group]
        orig=root.matrix_basis.copy();root.matrix_basis=I
        poses=sample(objects,func,n,duration)
        action=bpy.data.actions.new('Base.'+title)
        action.layers.new('Motion').strips.new(type='KEYFRAME')
        action.use_fake_user=True
        action['duration_s']=duration
        selection={root}
        rest={}
        slots=[]
        for key,channels in poses.items():
            obj=objects[key]
            node=obj
            while node:
                selection.add(node)
                node=node.parent
            rest[key]=obj.matrix_basis.copy()
            slot=curves(action,obj,channels,n+1)
            slots.append((obj,slot))
        scene.frame_set(1)
        path=DEST/(title+'.fbx')
        if emit:
            size=fbx(path,[root]+sorted(selection-{root},key=lambda o:o.name),True)
            (OUT/'Animations').mkdir(exist_ok=True,parents=True)
            shutil.copyfile(path,OUT/'Animations'/path.name)
        for obj,slot in slots:
            obj.animation_data.action=None
            obj.matrix_basis=rest[obj.name]
            if obj.type=='ARMATURE':
                for bone in obj.pose.bones:bone.matrix_basis=I
        root.matrix_basis=orig
        timeline.append((start,action,slots))
        rows.append(dict(file=path.name,model=group,action=action.name,parts=sorted(poses),
                    seconds=duration,samples=n+1,start=start,end=start+n))
        print('TAKE',title,n+1,start,flush=True)
        start+=n+13
    tracks={}
    for frame,action,slots in timeline:
        scene.timeline_markers.new(action.name[5:],frame=frame)
        for obj,slot in slots:
            if obj.name not in tracks:
                track=tracks[obj.name]=obj.animation_data.nla_tracks.new()
                track.name='База'
            strip=tracks[obj.name].strips.new(action.name,frame,action)
            strip.action_slot=slot
            strip.extrapolation='NOTHING';strip.blend_type='REPLACE'
    scene.frame_start=1;scene.frame_end=start-13
    scene.frame_set(1)
    if emit and not subset:
        meta=dict(fps=HZ,events_s=EVENTS,clips=rows)
        for d in (DEST,OUT/'Animations'):save_json(d/'clips.json',meta)
        paths={}
        for i in range(3):
            paths['Serve'+str(i)]=[chef_service(t/HZ,i,2,i)[1] for t in range(round(T['serve']*HZ)+1)]
        for d in (DEST,OUT/'Animations'):save_json(d/'bowl_local_to_Chef.json',paths)
    return rows
if __name__=='__main__':
    s=bpy.context.scene
    assert bpy.app.background and s.get('base_build')
    subset=sys.argv[sys.argv.index('--')+1:]
    rows=bake(s,subset)
    if not subset:
        s.name='База • Анимации'
        bpy.context.preferences.filepaths.save_version=0
        bpy.ops.wm.save_as_mainfile(filepath=str(DEST/'Клипы.blend'),compress=True,copy=True,relative_remap=True)
    print('CLIPS',len(rows),flush=True)
