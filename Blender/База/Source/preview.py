"""Native Blender playback. Only read the clean clip reel and write a separate copy."""
from pathlib import Path
from math import *
import sys,json,bpy
from mathutils import Matrix,Vector
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from game.data import BASE,L,T,STEP,world,phase
from game.session import Game
from view.animation import instances,mat
from view.actors import Cast
from clips import curves,sample,HZ
from export import save_json
source=BASE/'Animations'/'Клипы.blend'
assert bpy.app.background and Path(bpy.data.filepath).resolve()==source
S=bpy.context.scene
O=S.objects
clips=json.loads((source.parent/'clips.json').read_text(encoding='utf8'))['clips']
C=bpy.data.collections.new('00 • Просмотр движений')
S.collection.children.link(C)
def node(name,data=None):
    item=bpy.data.objects.new('Показ.'+name,data)
    C.objects.link(item)
    return item

def framing(k,name):
    # Positions and focus points are in local metric coordinates of the asset.
    if k=='Closet':
        if name=='Blink':return ((1.,-3.909,2.388),(0,-.55,2.274),37)
        return ((1.38,-4.973,1.862),(0,-.55,1.562),21.5)
    if k=='Lift':return ((.53,-5.71,2.645),(0,-.438,3.203),35)
    if k=='Chest':return ((1.581,-3.824,2.49),(0,-.04,1.071),28)
    if k=='Arcade':
        if name=='Insert':return ((1.022,-2.44,1.794),(.104,-.859,1.23),32)
        return ((-.74,-3.41,1.794),(0,-.51,1.413),28)
    if k=='Forge':return ((.553,-3.75,2.467),(0,0,1.391),27)
    if k in ('Small','Large'):
        if name=='Reels':
            x=.472 if k=='Small' else .63
            return ((x+.046,-1.58,.383),(x,-.575,.225),46)
        return ((.59,-3.261,1.594),(.14,-.147,.811),31)
    if k=='Hearth':return ((1.483,-3.635,1.448),(0,-.329,1.174),28)
    if k=='Pot':return ((-.791,-1.925,2.33),(0,0,1.09),33)
    if k=='Chef':
        if name=='Walk':return ((1.722,-5.48,2.203),(1.86,-.288,1.212),29)
        if name.startswith('Serve'):return ((.479,-4.43,2.563),(-.189,-.664,1.41),28)
        return ((-.369,-2.627,1.745),(0,-.372,1.70),34)
    if name=='Seated':return ((-5.31,2.002,1.407),(-6.19,.483,.907),19)
    if name in ('Sit','Stand'):return ((-4.702,2.108,1.31),(-6.19,.622,.949),16.6)
    if name=='Jump':return ((2.175,.753,1.612),(.04,-3.07,1.391),25)
    if name=='Carry':return ((.75,-.129,1.278),(.065,-3.08,.942),28)
    if name in ('Run','Walk'):return ((3.436,-.139,1.232),(.05,-3.10,.939),26)
    return ((2.09,.014,1.203),(.050,-3.1,.938),31)

def place_camera(k,name,title,frame):
    pos,focus,lens=framing(k,name)
    if k!='Seeker':pos,focus=world(k,*pos),world(k,*focus)
    data=bpy.data.cameras.new('Камера.'+title)
    c=node(title,data)
    data.lens=lens;data.clip_start=.027;data.display_size=.183
    c.location=pos;c.rotation_euler=(Vector(focus)-Vector(pos)).to_track_quat('-Z','Y').to_euler()
    marker=S.timeline_markers[title]
    assert marker.frame==frame
    marker.camera=c
    return c

def key(ob,frame,at):
    p,q,s=at.decompose()
    ob.location=p
    ob.rotation_mode='QUATERNION'
    if q.dot(ob.rotation_quaternion)<0:q.negate()
    ob.rotation_quaternion=q
    ob.scale=s
    for field in ('location','rotation_quaternion','scale'):ob.keyframe_insert(data_path=field,frame=frame,group='Позиция')

def scale_key(ob,frame,value):
    ob.scale=(value,)*3
    ob.keyframe_insert(data_path='scale',frame=frame,group='Показ')

def show(g,group,name,duration,t):
    # The simulation is the source of all moving accessory matrices.
    if group=='Chef' and name.startswith('Serve'):
        idx=int(name[-1])
        g.service=dict(t=t,i=idx,stock=2,slot=idx)
        wanted=('Service','Filling')
    elif group=='Forge':
        g.action=dict(name='forge',t=t,duration=duration,item=g.item('blank',2),slot=0)
        wanted=('OnAnvil','Cut')
    elif group in ('Small','Large') and name=='Press':
        paid=t>=T[group]
        g.machines[group].update(t=t,running=True,age=1+t,paid=paid,
            item=None if paid else g.item('gem' if group=='Small' else 'blank',2))
        wanted=(group+'.',)
    elif group=='Arcade':
        if name=='Insert':g.action=dict(name='insert',t=t,duration=duration,item=g.item('soul'))
        else:
            g.action=dict(name='revive' if name=='Revive' else 'auto',t=t,duration=duration)
            g.tray=g.item('soul') if name=='Revive' and t<.49 else None
        wanted=('Soul','Recall','Reach.')
    elif group=='Seeker' and name=='Carry':
        yield 'Carry','blank1',mat((.05,-3.08,0),(0,0,pi))@mat((0,-.309,1.061))
        return
    else:return
    g.now=t
    for role,asset,matrix,_ in instances(g,Matrix.Identity(4),False):
        if role.startswith(wanted):yield role,asset,matrix

def animate_props(row,k,mode,title):
    start,end=row['start'],row['end']
    seconds=row['seconds']
    g=Game(37)
    g.p.first=False
    if k=='Arcade':g.p.warp(L['stations']['Аппарат'])
    if k=='Chef' and mode.startswith('Serve'):
        stack=O['Stack.'+mode[-1]+'.2']
        for f,v in [(start-1,1),(start,.00001),(end,.00001),(end+1,1)]:scale_key(stack,f,v)
    previous={}
    for f in range(start,end+1):
        active={}
        for role,asset,matrix in show(g,k,mode,seconds,(f-start)*seconds/(end-start)):
            if role in previous:o=previous[role]
            else:
                o=node(title+'.'+role,O[asset+'.Geo'].data)
                scale_key(o,f-1,.00001)
            key(o,f,matrix);active[role]=o
        for role,ob in previous.items():
            if role not in active:scale_key(ob,f,.00001)
        previous=active
    for ob in previous.values():scale_key(ob,end+1,.00001)

def wardrobe(row,rig,cast,mover):
    g=Game(37);g.p.warp(L['stations']['Шкаф']);g.p.first=False
    g.press('interact');g.menu_click('color',1);g.menu_click('wear')
    count=row['samples']-1
    frame=row['start']
    clock=0.
    def motion(t):
        nonlocal clock
        g.advance(t-clock,(),cast.follow);clock=t
        p=g.p
        key(mover,frame+round(t*HZ),mat((p.x,p.y,p.z),(0,0,p.yaw)))
        skeleton=cast.pose_actor(g)
        return {'Seeker/'+k:v.matrix_basis for k,v in skeleton.bones.items()}
    keys=sample(O,motion,count,row['seconds'])
    a=bpy.data.actions.new('Показ.Гардероб.Искатель')
    a.layers.new('Motion').strips.new(type='KEYFRAME')
    slot=curves(a,rig,keys['Seeker'],count+1)
    rig.animation_data.action=None
    track=rig.animation_data.nla_tracks.new()
    track.name='Показ • шкаф'
    strip=track.strips.new(a.name,frame,a)
    strip.action_slot=slot;strip.extrapolation='NOTHING'
    key(mover,frame-1,hidden);key(mover,row['end']+1,hidden)
    for f,v in [(frame,0),(frame+91,0),(frame+92,1),(row['end'],1),(row['end']+1,0)]:
        rig['Team']=v
        rig.keyframe_insert(data_path='["Team"]',frame=f,group='Показ')

def on_stage(row,name,mover):
    start,end=row['start'],row['end']
    key(mover,start-1,hidden)
    g=Game(37);g.p.warp([.05,-3.08,0,180,0])
    if name=='Jump':g.press('jump')
    shift={'Walk':1.4,'Run':2.45,'Crouch':.96}.get(name,0.)
    previous=0.
    for f in range(start,end+1):
        u=(f-start)/(end-start)
        t=u*row['seconds']
        if name=='Jump':g.advance(t-previous)
        previous=t
        p=(.05,-3.08+shift*(u-.5),g.p.z)
        if name in ('Sit','Seated','Stand'):
            ratio=phase(u,0,1) if name=='Sit' else 1-phase(u,0,1) if name=='Stand' else 1.
            p=world('Sofa',0,-1.03+.611*ratio,.016*ratio)
        key(mover,f,mat(p,(0,0,pi)))
    key(mover,end+1,hidden)

hidden=mat((0.,0.,-13.),scale=.001)
def setup():
    rig=O['Seeker']
    assert rig.parent is None
    mover=node('Искатель')
    rig.parent=mover;rig.matrix_basis=Matrix.Identity(4)
    fp=bpy.data.collections['Вид от первого лица']
    fp.hide_viewport=fp.hide_render=True
    cast=Cast(S)
    for row in clips:
        title=row['file'][:-4]
        group,mode=title.split('_')
        camera=place_camera(group,mode,title,row['start'])
        if row['start']==1:S.camera=camera
        animate_props(row,group,mode,title)
        if title=='Closet_Change':wardrobe(row,rig,cast,mover)
        if group=='Seeker':on_stage(row,mode,mover)
    S.name='База • Просмотр движений'
    if 'base_build' in S:del S['base_build']
    S.frame_set(1)
    S.sync_mode='FRAME_DROP'
    S.render.resolution_x=1440;S.render.resolution_y=810
    S.render.resolution_percentage=100
    S.display.render_aa='FXAA'
    S.display.shading.color_type='TEXTURE'
    S.display.shading.show_cavity=True
    S.display.shading.cavity_type='WORLD'
    for screen in bpy.data.screens:
        for a in screen.areas:
            if a.type!='VIEW_3D':continue
            sp=a.spaces.active
            sp.use_local_camera=False
            sp.overlay.show_overlays=False
            sp.shading.type='SOLID';sp.shading.color_type='TEXTURE'
            sp.region_3d.view_perspective='CAMERA'
            sp.region_3d.view_camera_zoom=16
    for r in clips:
        S.frame_set(r['start']+1)
        assert S.camera.name=='Показ.'+r['file'][:-4],(S.camera.name,r['file'])
    S.frame_set(1)
    bpy.context.preferences.filepaths.save_version=0
    dest=source.parent/'Просмотр.blend'
    bpy.ops.wm.save_as_mainfile(filepath=str(dest),compress=True,copy=True,relative_remap=True)
    print('PREVIEW',len(clips),len(C.objects),S.frame_end,dest.stat().st_size,flush=True)
setup()
