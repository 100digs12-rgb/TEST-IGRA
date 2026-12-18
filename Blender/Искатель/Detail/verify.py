"""Run inside Blender after opening Seeker.blend."""
import bpy
import time
from types import SimpleNamespace
env={'__name__':'__main__'}
exec(bpy.data.texts['control.py'].as_string(),env)
scene=bpy.context.scene
rig=scene.objects['Seeker']
assert len(rig.pose.bones)==15
assert all(bpy.data.actions.get(name) for name in env['ACTIONS'])
def event(kind,value='PRESS'):
    e=SimpleNamespace(type=kind,value=value,is_repeat=False,mouse_x=45,mouse_y=10,mouse_prev_x=0,mouse_prev_y=0)
    return env['SEEKER_OT_Play'].modal(op,bpy.context,e)
for _ in range(2):
    op=SimpleNamespace(view=env['View'](scene),p=env['Player'](),keys=set(),area=SimpleNamespace(tag_redraw=lambda:None))
    event('W')
    event('LEFT_SHIFT')
    op.last=time.perf_counter()-.2
    event('TIMER')
    bpy.context.view_layer.update()
    assert rig.location.y<4 and op.p.speed>5.99
    event('LEFT_SHIFT','RELEASE')
    event('V')
    event('MOUSEMOVE')
    event('SPACE')
    op.last=time.perf_counter()-.2
    event('TIMER')
    bpy.context.view_layer.update()
    assert op.p.z>0 and op.p.yaw<0 and scene.camera.name=='Eyes'
    assert scene.objects['Head'].hide_viewport and not scene.objects['FPHandR'].hide_viewport
    event('R')
    op.last=time.perf_counter()-.02
    event('TIMER')
    assert scene.camera.name=='Orbit' and op.p.energy==100
    assert not scene.objects['Head'].hide_viewport and scene.objects['FPHandR'].hide_viewport
    op.view.show(op.p,True)
print('SEEKER OK')
