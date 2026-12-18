import bpy,time,blf
from mathutils import Vector,Euler
exec(bpy.data.texts['motion.py'].as_string())
from mathutils import Matrix
exec(bpy.data.texts['settings.py'].as_string())
exec(bpy.data.texts['animate.py'].as_string())

class View:
    def __init__(self,scene):
        self.scene=scene
        self.rig=scene.objects['Seeker']
        self.first=None
        self.follow=Follow()
        self.body=[o for o in scene.objects if o.type=='MESH' and o.parent==self.rig]
        self.arms=[o for o in scene.objects if o.type=='MESH' and o.name.startswith('FP.')]
    def show(self,p,preview=False):
        rig=self.rig
        rig.location=(p.x,p.y,p.z)
        rig.rotation_euler.z=p.yaw
        if not p.time or preview:self.follow=Follow()
        if self.first!=p.first:
            self.first=p.first
            for obj in self.body:obj.hide_viewport=obj.hide_render=p.first
            for obj in self.arms:obj.hide_viewport=obj.hide_render=not p.first
            self.scene.camera=self.scene.objects['Eyes' if p.first else 'Orbit']
        a=p.air
        flex=sin(pi*p.land/.19)+(.75*(1-p.prep/.1) if p.prep else 0)
        stride=p.phase%1
        pose_state(rig,self.follow,p.time,stride,p.move,p.run,p.low,a,p.vz/6,flex)
        if p.first:
            joints={}
            for i,s in SIDES:
                joints['Sleeve'+s]=Matrix.Identity(4)
                for k in ['Hand'+s]+[name+'.'+s+str(j) for idx,name in enumerate(DIGITS) for j in range(2 if idx==0 else 3)]:
                    bone=rig.pose.bones[k]
                    m=bone.bone.matrix_local
                    joints[k]=joints[bone.parent.name]@m@bone.matrix_basis@m.inverted()
            for obj in self.arms:
                obj.matrix_basis=joints[obj['joint']]@Matrix.Translation(Vector(obj['offset']))
        camera=self.scene.camera
        target=Vector((p.x,p.y,p.z+(.94 if not p.first else 1.49)-(.394 if p.first else .32)*p.low))
        if preview:
            camera.location=(1.87,1.56,1.59)
            camera.data.lens=40
        elif p.first:
            camera.data.lens=21
            camera.location=target
            camera.rotation_euler=(pi/2+p.pitch,0,p.yaw+pi)
            for i,s in [(1,'L'),(-1,'R')]:
                ob=self.scene.objects['FP'+s]
                swing=i*p.move*cos(2*pi*stride)
                ob.location=(-i*.305,-.283+.034*swing+.055*a,-.36-.04*swing)
                ob.rotation_euler=(.56+.11*swing+.12*a,-.43*i,-.08*i)
            return
        else:
            camera.data.lens=31
            vec=Vector((-sin(p.yaw)*cos(p.pitch),cos(p.yaw)*cos(p.pitch),-sin(p.pitch)))
            distance=4.25
            for j in range(1,86):
                q=target+vec*(j*.05)
                if q.z<.13 or max(abs(q.x),abs(q.y))>SIZE/2-.14 or any(l-.12<q.z<h+.12 for l,h in near(q.x,q.y,.13)):
                    distance=max(.15,(j-1)*.05)
                    break
            camera.location=target+vec*distance
        camera.rotation_euler=(target-camera.location).to_track_quat('-Z','Y').to_euler()

def hud(op):
    if bpy.context.area!=op.area: return
    p=op.p
    h=bpy.context.region.height
    for y,sz,col,msg in [(h-42,21,(1,.8,.14,1),f'ЭНЕРГИЯ    {p.energy:.0f} / 100'),
        (h-68,16,(.32,1,1,1),f'{p.speed:.1f} м/с    •    {p.z:.2f} м'),
        (28,15,(1,1,1,1),'WASD   движение     Shift   бег     Ctrl   присед     Space   прыжок     V   вид     R   сброс     Esc   выход')]:
        blf.size(0,sz)
        blf.position(0,23,y,0)
        blf.color(0,*col)
        blf.enable(0,blf.SHADOW)
        blf.shadow(0,5,0,0,0,1)
        blf.draw(0,msg)
        blf.disable(0,blf.SHADOW)

class SEEKER_OT_Play(bpy.types.Operator):
    bl_idname='seeker.play'
    bl_label='Начать тест'
    bl_options={'BLOCKING','GRAB_CURSOR'}
    def invoke(self,ctx,event):
        if ctx.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
        self.area=ctx.area
        self.space=self.area.spaces.active
        self.space.region_3d.view_perspective='CAMERA'
        self.space.region_3d.view_camera_zoom=16
        self.space.show_region_ui=False
        self.p=Player()
        self.keys=set()
        self.last_mouse=None
        self.view=View(ctx.scene)
        self.previous=self.view.rig.animation_data.action if self.view.rig.animation_data else None
        if self.previous: self.view.rig.animation_data.action=None
        self.view.show(self.p)
        self.last=time.perf_counter()
        wm=ctx.window_manager
        self.timer=wm.event_timer_add(1/60,window=ctx.window)
        self.draw=bpy.types.SpaceView3D.draw_handler_add(hud,(self,),'WINDOW','POST_PIXEL')
        ctx.window.cursor_modal_set('NONE')
        wm.modal_handler_add(self)
        return {'RUNNING_MODAL'}

    def cancel(self,ctx):
        ctx.window_manager.event_timer_remove(self.timer)
        bpy.types.SpaceView3D.draw_handler_remove(self.draw,'WINDOW')
        ctx.window.cursor_modal_restore()
        self.space.show_region_ui=True
        self.view.show(Player(),True)
        if self.previous: self.view.rig.animation_data.action=self.previous
        self.area.tag_redraw()

    def modal(self,ctx,e):
        if e.type in {'ESC','WINDOW_DEACTIVATE'}:
            self.cancel(ctx)
            return {'CANCELLED'}
        if e.type=='TIMER':
            now=time.perf_counter()
            self.p.follow=self.view.follow
            self.p.advance(min(.25,now-self.last),self.keys)
            self.last=now
            self.view.show(self.p)
            self.area.tag_redraw()
        elif e.type=='MOUSEMOVE':
            dx,dy=e.mouse_x-e.mouse_prev_x,e.mouse_y-e.mouse_prev_y
            # Blender may send absolute positions with an empty delta, including event_simulate.
            if not (dx or dy) and self.last_mouse is not None:
                dx,dy=e.mouse_x-self.last_mouse[0],e.mouse_y-self.last_mouse[1]
            self.last_mouse=(e.mouse_x,e.mouse_y)
            if abs(dx)+abs(dy)<450:
                self.p.yaw-=dx*.003
                self.p.pitch=max(-1.35,min(1.2,self.p.pitch+dy*.003))
        else:
            key=e.type.split('_')[-1]
            if e.value=='RELEASE': self.keys.discard(key)
            elif e.value=='PRESS' and not e.is_repeat:
                self.keys.add(key)
                if key=='SPACE': self.p.pending=True
                if key=='V': self.p.first=not self.p.first
                if key=='R':
                    self.p=Player()
                    self.keys.clear()
                    self.last_mouse=None
        return {'RUNNING_MODAL'}

class SEEKER_PT_Test(bpy.types.Panel):
    bl_idname='SEEKER_PT_test'
    bl_label='Искатель   /   Полигон'
    bl_space_type='VIEW_3D'
    bl_region_type='UI'
    bl_category='Искатель'
    @classmethod
    def poll(cls,ctx): return 'Seeker' in ctx.scene.objects
    def draw(self,ctx):
        layout=self.layout
        row=layout.row()
        row.scale_y=1.6
        row.operator('seeker.play',icon='PLAY')
        for line in ['WASD   •   Движение','Мышь   •   Обзор','Shift   •   Спринт','Ctrl   •   Присед','Пробел   •   Прыжок','V   •   Камера','R   •   Сброс','Esc   •   Выход']:
            layout.label(text=line)
for cls in (SEEKER_OT_Play,SEEKER_PT_Test):
    old=getattr(bpy.types,cls.bl_idname if cls==SEEKER_PT_Test else 'SEEKER_OT_play',None)
    if old: bpy.utils.unregister_class(old)
    bpy.utils.register_class(cls)
def focus_panel():
    if bpy.context.screen and 'Seeker' in bpy.context.scene.objects:
        for area in bpy.context.screen.areas:
            if area.type=='VIEW_3D':
                area.spaces.active.show_region_ui=True
                region=next(r for r in area.regions if r.type=='UI')
                try: region.active_panel_category='Искатель'
                except (RuntimeError,AttributeError): pass
                area.tag_redraw()
if 'Seeker' in bpy.context.scene.objects:
    View(bpy.context.scene).show(Player(),True)
    if not bpy.app.background: bpy.app.timers.register(focus_panel,first_interval=.6)
