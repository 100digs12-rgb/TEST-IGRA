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
        press('W')
        yield .45
        assert w.scene.objects['Seeker'].location.y<4.8
        press('W','RELEASE')
        press('V')
        press('V','RELEASE')
        yield .3
        assert w.scene.camera.name=='Eyes'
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
