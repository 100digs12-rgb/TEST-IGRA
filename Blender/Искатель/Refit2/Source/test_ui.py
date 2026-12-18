"""Run exclusively with --enable-event-simulate in a separate test process."""
import bpy,traceback
assert bpy.app.use_event_simulate
w=bpy.context.window_manager.windows[0]
area=next(a for a in w.screen.areas if a.type=='VIEW_3D')
region=next(r for r in area.regions if r.type=='WINDOW')
def press(key,value='PRESS'):
    w.event_simulate(type=key,value=value,x=area.x+area.width//2,y=area.y+area.height//2)
def scenario():
    for _ in range(2):
        with bpy.context.temp_override(window=w,area=area,region=region):
            assert bpy.ops.seeker.play('INVOKE_DEFAULT')=={'RUNNING_MODAL'}
        yield .24
        initial=w.scene.objects['Seeker'].rotation_euler.z
        evt=w.event_simulate(type='MOUSEMOVE',value='NOTHING',x=area.x+area.width//2,y=area.y+area.height//2)
        print('cursor1',evt.mouse_x,evt.mouse_y,evt.mouse_prev_x,evt.mouse_prev_y,flush=True)
        yield .22
        evt=w.event_simulate(type='MOUSEMOVE',value='NOTHING',x=area.x+area.width//2+60,y=area.y+area.height//2+32)
        print('cursor2',evt.mouse_x,evt.mouse_y,evt.mouse_prev_x,evt.mouse_prev_y,flush=True)
        yield .22
        print('angle',initial,w.scene.objects['Seeker'].rotation_euler.z,flush=True)
        assert abs(w.scene.objects['Seeker'].rotation_euler.z-initial)>.01, 'mouse'
        press('R')
        press('R','RELEASE')
        yield .2
        press('W')
        yield .45
        assert w.scene.objects['Seeker'].location.y<4.8
        y0=w.scene.objects['Seeker'].location.y
        press('LEFT_SHIFT')
        yield .42
        assert y0-w.scene.objects['Seeker'].location.y>1.45,'sprint'
        press('LEFT_SHIFT','RELEASE')
        press('W','RELEASE')
        press('V')
        press('V','RELEASE')
        yield .3
        assert w.scene.camera.name=='Eyes'
        press('R')
        press('R','RELEASE')
        yield .36
        assert w.scene.camera.name=='Orbit' and abs(w.scene.objects['Seeker'].location.y-5)<.01
        press('LEFT_CTRL')
        yield .34
        assert w.scene.objects['Seeker'].pose.bones['Hip'].location.z<-.21
        press('LEFT_CTRL','RELEASE')
        yield .34
        press('SPACE')
        press('SPACE','RELEASE')
        yield .32
        assert w.scene.objects['Seeker'].location.z>.08
        yield .64
        press('ESC')
        press('ESC','RELEASE')
        yield .4
        assert w.scene.camera.name=='Orbit' and area.spaces.active.show_region_ui
    print('SEEKER UI OK',flush=True)
steps=scenario()
def run():
    try: return next(steps)
    except StopIteration: pass
    except Exception: traceback.print_exc()
    bpy.ops.wm.quit_blender()
bpy.app.timers.register(run,first_interval=1.5)
