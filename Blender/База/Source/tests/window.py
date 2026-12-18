"""Launch in a fresh --enable-event-simulate process. Never inject OS input.
The only window addressed is the current Blender test instance. No cursor warp.
"""
import bpy,time,traceback,sys,json,os
from pathlib import Path
assert not bpy.app.background and bpy.app.use_event_simulate
assert '--factory-startup' in sys.argv and '--disable-autoexec' in sys.argv
if not bpy.context.window_manager.windows[0].scene.get('base_build'):
    print('TEST failed to open the base',flush=True)
    bpy.ops.wm.quit_blender()
    raise RuntimeError('No base')
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from view import runtime as rt
from game.data import BASE,L,world,eye
from game.actions import served
from game.target import aim
from game.save import store
from models.surface import png
from math import *
import numpy as np
import gpu
path=BASE/'Review'/'InputCheck'
path.mkdir(exist_ok=True,parents=True)
report={'tests':[],'captures':[],'passed':False}
report['opened']=Path(bpy.data.filepath).name
report['local_temp']=Path(os.environ['TEMP']).resolve()==(path/'Temp').resolve()
report['entrypoint']=next((Path(f).name for f in sys.argv if f.endswith(('boot.py','play.py'))),None)
capture=None
started=time.monotonic()
w=bpy.context.window_manager.windows[0]
def log(msg):
    print('SCENARIO',msg,flush=True)
    report['tests'].append(msg)
def check():
    if rt.ERRORS:raise RuntimeError(rt.ERRORS[-1])
    if time.monotonic()-started>140:raise TimeoutError('window test')
def active():
    check()
    run=rt.ACTIVE
    if not run or not run.ready:raise RuntimeError('operator inactive')
    return run
def event(key,state='PRESS',xy=None):
    run=active();r=rt.region_for(run.area)
    x,y=xy if xy is not None else (r.width//2,r.height//2)
    w.event_simulate(type=key,value=state,x=r.x+round(x),y=r.y+round(y))
def tap(k,pos=None):
    event(k,'PRESS',pos);event(k,'RELEASE',pos)
def mouse(dx,dy):
    region=rt.region_for(active().area)
    event('MOUSEMOVE','NOTHING',(region.width/2+dx,region.height/2+dy))
def click(cmd,k=None):
    a=active().a
    opts=[box for box in a.widgets if box[4:]==(cmd,k)]
    assert opts,(cmd,k,active().c.menu)
    x,y,p,q,*_=opts[0]
    pos=((x+p/2)*a.scale,a.height-(y+q/2)*a.scale)
    event('MOUSEMOVE','NOTHING',pos);tap('LEFTMOUSE',pos)
def capture_frame():
    global capture
    if not capture or bpy.context.area!=active().area:return
    tag=capture;capture=None
    fb=gpu.state.active_framebuffer_get()
    x,y,width,height=gpu.state.viewport_get()
    buf=fb.read_color(x,y,width,height,4,0,'UBYTE')
    data=np.array(buf,dtype='uint8',copy=True).reshape(height,width,4)
    png(path/(tag+'.png'),data[::-1,:,:3])
    report['captures'].append(tag)
def wait_for(predicate,timeout=12.):
    until=time.monotonic()+timeout
    while not predicate():
        check()
        if time.monotonic()>until:raise TimeoutError('waiting for UI')
        yield .057
    yield .086
def wait_menu(menu):
    yield from wait_for(lambda:active().c.menu==menu and (not menu or len(active().a.widgets)>0))
def shot(name):
    global capture
    capture=name
    yield from wait_for(lambda:capture is None)
def warp(name):
    tap('F1');yield from wait_menu('panel')
    click('tour');yield from wait_menu('tour')
    click('warp',name);yield from wait_menu(None)
def aim_at(g,position):
    # Geometric target for repetitive pickup and lever checks. The mouse itself
    # is tested at startup using Blender's event queue.
    x,y,z=[a-b for a,b in zip(position,eye(g.p))]
    g.p.yaw=atan2(x,-y);g.p.pitch=atan2(z,hypot(x,y))
def panel(*commands):
    tap('F1');yield from wait_menu('panel')
    for cmd in commands:
        click(*cmd) if isinstance(cmd,tuple) else click(cmd)
        yield .16
    if active().c.menu:click('close')
    yield from wait_menu(None)
def steps():
    global handler
    yield from wait_for(lambda:rt.ACTIVE is not None and rt.ACTIVE.frames>2,timeout=35.)
    run=active();c=run.c;g=c.game
    assert c.path.parent==path and c.pref_path.parent==path
    if report['entrypoint']=='boot.py':
        assert Path(bpy.data.filepath).resolve()==BASE/'Полигон.blend'
        assert report['local_temp']
    handler=bpy.types.SpaceView3D.draw_handler_add(capture_frame,(),'WINDOW','POST_PIXEL')
    log('Started '+str(run.size))
    yield from shot('window')
    assert g.p.first
    yaw=g.p.yaw
    mouse(0,0);yield .171
    mouse(74,34);yield .247
    assert abs(g.p.yaw-yaw)>.02,(g.p.yaw,yaw)
    log('Mouse')
    tap('R');yield .233
    y0=g.p.y
    event('W');yield .527
    assert g.p.y>y0+.23
    event('LEFT_SHIFT');yield .501
    event('LEFT_SHIFT','RELEASE');event('W','RELEASE');yield .214
    assert g.p.energy<100
    log('W and Shift')
    event('LEFT_CTRL');yield .414
    assert g.p.low>.31
    event('LEFT_CTRL','RELEASE');yield .322
    tap('SPACE');yield .382
    assert g.p.z>.025,g.p.z
    yield .765
    tap('V');yield .171
    assert not g.p.first
    tap('V');tap('R');yield .284
    log('Ctrl, jump, V, R')
    tap('F1');yield from wait_menu('panel')
    yield from shot('testing')
    frozen=g.now
    event('W');yield .39
    assert g.now==frozen
    event('W','RELEASE')
    click('fund');yield .201
    assert g.coins>=2500
    click('blank',3);yield .238
    assert g.held and g.held['i']==3
    click('controls');yield from wait_menu('controls')
    click('remap','interact');yield .218
    tap('K');yield .211
    assert c.key('interact')=='K'
    click('defaults');yield .235
    assert c.key('interact')=='E'
    click('close');yield from wait_menu('panel')
    click('close');yield from wait_menu(None)
    log('Panel, pause, click, bindings')
    tap('F5');yield .248
    tap('G');yield .232
    assert not g.held and g.drops
    tap('F9');yield .391
    g=c.game
    assert g.held and g.held['i']==3 and not g.drops
    log('Checkpoint')
    yield from warp('Шкаф')
    tap('E');yield from wait_menu('closet')
    click('color',1);yield .24
    yield from shot('cabinet')
    click('wear');yield .343
    assert g.action and g.action['name']=='closet'
    tap('F1');yield from wait_menu('panel')
    frozen=g.now;yield .21
    assert g.now==frozen
    if run.sound:
        h=next(h for h,k,*_ in run.sound.playing if k=='closet')
        pos=h.position
        yield .24
        assert abs(h.position-pos)<.024,(pos,h.position)
        report['paused_position']=[pos,h.position]
    tap('F1');yield from wait_menu(None)
    if run.sound:
        yield .23
        assert h.position-pos>.1,(pos,h.position)
        report['resumed_position']=h.position
    log('Action clock and sound pause')
    yield from wait_for(lambda:not g.action)
    assert g.p.team==1
    assert not run.sound or 'closet'in run.sound.names
    log('Wardrobe')
    yield from warp('Сундук')
    tap('E');yield from wait_menu('chest')
    click('tab',1);yield .237
    click('stored',0);yield .253
    click('take');yield .247
    assert len(g.blank_slots())==2
    yield from shot('locker')
    tap('ESC');yield .893
    assert not c.menu and not g.action
    log('Locker and menu Esc')
    yield from warp('Стрельбище')
    tap('LEFTMOUSE');yield .15
    assert g.combo==2
    yield from shot('damage')
    log('LMB')
    yield from warp('Диван')
    tap('E');yield .936
    assert g.seated is not None
    tap('SPACE');yield .846
    assert g.seated is None
    log('Sit and stand')
    yield from panel('fresh')
    g=c.game
    yield from warp('Лавка')
    assert aim(g).cmd=='soup',aim(g)
    coins=g.coins
    tap('E');yield .34
    assert g.service and g.coins<coins
    yield from wait_for(lambda:not g.service)
    n=next(j for j,it in enumerate(g.ready) if it)
    aim_at(g,world('Soup',*served(n)));yield .13
    assert aim(g).cmd=='ready',aim(g)
    yield from shot('served')
    tap('E');yield .19
    assert g.held and g.held['kind']=='soup'
    tap('RIGHTMOUSE');yield .16
    assert g.action and g.action['name']=='drink'
    yield from wait_for(lambda:not g.action)
    yield from warp('Зелья')
    tap('E');yield .19
    assert g.held and g.held['kind']=='potion'
    k=g.held['i']
    tap('RIGHTMOUSE');yield .16
    yield from wait_for(lambda:not g.action)
    assert g.p.buffs[k]==1
    log('Hot meal, pickup and potion')
    yield from panel('shelf')
    yield from warp('Припасы')
    tap('E');yield .32
    assert g.held and g.held['kind']=='soup'
    assert sum(bool(it) for it in g.shelves['Stores'])==29
    zone,index=aim(g).arg
    from game.data import grid
    x,y,z=grid(zone,index+1)
    aim_at(g,world(zone,x,y,z+.207));yield .17
    assert aim(g).cmd=='shelf' and aim(g).arg==(zone,index+1)
    original=g.shelves[zone][index+1]['id']
    assert '[Shift+E]' in c.hint(aim(g))[1]
    yield from shot('shelf')
    event('LEFT_SHIFT');tap('E');event('LEFT_SHIFT','RELEASE')
    yield .68
    assert not g.held and all(g.shelves[zone])
    assert g.shelves[zone][index+1]['id']==original
    log('Shelf, aim at occupied place, Shift+E')
    yield from panel('shelf')
    for name,key in [('Малый пресс','Small'),('Большой пресс','Large')]:
        if key=='Large':yield from panel(('blank',3))
        yield from warp(name)
        tap('FOUR' if key=='Small' else 'E');yield .69
        x,z,l,*rest=L['press'][key]
        aim_at(g,world(key,x,-.159,z+l));yield .17
        d=g.machines[key]
        coins=g.coins
        assert d['item'] and aim(g).cmd=='lever',aim(g)
        tap('E');yield .34
        assert d['running']
        yield from shot(key)
        yield from wait_for(lambda:not g.machines[key]['running'])
        assert g.coins==coins+d['amount'] and d['paid']
        log(key+' lever and payout')
    yield from panel(('blank',2),('forced',0))
    yield from warp('Ковка')
    tap('E');yield from wait_menu('forge')
    click('upgrade',1);yield from wait_menu(None)
    assert g.action['name']=='forge'
    yield from wait_for(lambda:g.action and g.action['hits']>=1)
    yield from shot('forge')
    yield from wait_for(lambda:not g.action)
    assert g.held['levels']==[3,3]
    log('Smith and three strikes')
    yield from panel('soul')
    yield from warp('Аппарат')
    tap('E');yield .17
    yield from wait_for(lambda:g.tray and not g.action)
    hp=g.p.hp
    tap('E');yield .94
    yield from shot('revive')
    yield from wait_for(lambda:not g.action)
    assert g.ally_hp>0 and g.p.hp<hp and not g.tray
    log('Revive ally')
    yield from warp('Кабина')
    pos=g.p.x,g.p.y,g.p.z
    assert aim(g).cmd=='lift',aim(g)
    event('E');yield 3.14
    event('E','RELEASE')
    assert not g.action and pos==(g.p.x,g.p.y,g.p.z)
    assert g.validate()
    log('Lift stays open')
    report['frame_count']=run.frames
    report['mean_frame_ms']=round(sum(run.durations)*1000/max(1,len(run.durations)),2)
    report['device']=gpu.platform.renderer_get()
    report['audio']=run.sound.names if run.sound else None
    tap('ESC');yield .682
    assert rt.ACTIVE is None
    log('Exit and restore')
    rt.start()
    yield from wait_for(lambda:rt.ACTIVE is not None and rt.ACTIVE.frames>1)
    assert active().c.game.p.first
    tap('ESC');yield .629
    assert rt.ACTIVE is None
    log('Relaunch')
handler=None
script=steps()
def poll():
    try:return next(script)
    except StopIteration:
        report['passed']=not rt.ERRORS
    except Exception:
        report['error']=traceback.format_exc()
        print(report['error'],flush=True)
    if handler:bpy.types.SpaceView3D.draw_handler_remove(handler,'WINDOW')
    report['runtime']=rt.ERRORS
    store(path/'window.json',report)
    print('WINDOW TEST',report['passed'],flush=True)
    if rt.ACTIVE:rt.ACTIVE.finish(bpy.context)
    assert bpy.app.use_event_simulate and '--factory-startup' in sys.argv
    bpy.ops.wm.quit_blender()
bpy.app.timers.register(poll,first_interval=.17)
