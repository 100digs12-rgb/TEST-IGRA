"""One cancellable view operator. No preference writes, global hotkeys or scene saves."""
import bpy,gpu,traceback,sys,time,statistics
from game.controls import Controller
from game.data import BASE
from game.save import SAVE
from view.render import Renderer,quad_shader,DEFAULTS
from view.gpu_tools import preserve_state,Target
from ui.interface import Interface
from view.audio import Mixer
from collections import deque

ACTIVE=None
ERRORS=[]
MAXIMIZED=False
TESTING=bool(bpy.app.use_event_simulate)
def record():
    msg=traceback.format_exc()
    print(msg,flush=True)
    ERRORS.append(msg)
def areas(window):
    return [a for a in window.screen.areas if a.type=='VIEW_3D']
def main_view(window):
    return max(areas(window),key=lambda a:a.width*a.height)
def region_for(area):return next(r for r in area.regions if r.type=='WINDOW')
def focus_window(window,area):
    return bpy.context.temp_override(window=window,screen=window.screen,area=area,region=region_for(area))
def maximize(window):
    global MAXIMIZED
    if len(window.screen.areas)>1 and not window.screen.show_fullscreen:
        with focus_window(window,main_view(window)):
            MAXIMIZED='FINISHED' in bpy.ops.screen.screen_full_area(use_hide_panels=True)
def restore_layout():
    global MAXIMIZED
    if not MAXIMIZED:return
    MAXIMIZED=False
    w=bpy.context.window_manager.windows[0]
    if w.screen.show_fullscreen and areas(w):
        with focus_window(w,main_view(w)):bpy.ops.screen.screen_full_area(use_hide_panels=True)

class Run:
    def __init__(self,context):
        self.window=context.window;self.area=context.area
        self.scene=context.scene
        self.saved={}
        self.c=Controller(folder=(BASE/'Review'/'InputCheck') if TESTING else SAVE)
        self.v=None;self.a=None;self.sound=None
        self.draw=self.timer=None
        self.ready=self.failed=self.ended=False
        self.sync=-1
        self.time=time.perf_counter()
        self.prev=None
        self.durations=deque(maxlen=240)
        self.frames=0
        self.mode=None
        self.size=(0,0)
        self.cursor=None
        self.old_cursor=False
        self.hover_t=0.
        self.injected=[]
        self.output=None
    def change(self,sp,key,value):
        if hasattr(sp,key):
            self.saved[key]=getattr(sp,key)
            setattr(sp,key,value)
    def enter(self,context):
        sp=self.area.spaces.active
        self.change(sp,'show_gizmo',False)
        self.change(sp,'show_region_ui',False)
        self.change(sp,'show_region_toolbar',False)
        self.overlay=sp.overlay.show_overlays
        sp.overlay.show_overlays=False
        for kind in ('mesh','armature','empty','camera','light','font','curve','surface','lattice','light_probe'):
            self.change(sp,'show_object_viewport_'+kind,False)
        self.draw=bpy.types.SpaceView3D.draw_handler_add(render_callback,(self,),'WINDOW','POST_PIXEL')
        self.timer=context.window_manager.event_timer_add(1/DEFAULTS['frame_cap'],window=self.window)
        self.area.tag_redraw()
    def initialize(self):
        self.v=Renderer(self.scene)
        self.present=quad_shader('present',[],['sceneColor'])
        self.a=Interface()
        try:
            from view.effects import System
            self.v.fx=System()
        except ModuleNotFoundError:pass
        try:self.sound=Mixer(mute=TESTING)
        except Exception:
            record()
            self.c.game.notify('Звуковое устройство недоступно')
        self.generation()
    def generation(self):
        self.sync=self.c.generation
        self.v.cast.follow=self.v.cast.follow.__class__()
        self.a.history.clear()
        if self.v.fx:self.v.fx.clear()
        if self.sound:
            self.sound.stop();self.sound.open(self.c.game)
    def update_cursor(self):
        menu=bool(self.c.menu or self.c.pause)
        if self.mode==menu:return
        self.mode=menu;self.prev=None
        r=region_for(self.area)
        self.c.pointer=(r.width//2,r.height//2)
        if TESTING:return
        if self.old_cursor:self.window.cursor_modal_restore()
        self.window.cursor_modal_set('DEFAULT' if menu else 'NONE')
        self.old_cursor=True
        if not self.c.pause:self.window.cursor_warp(r.x+r.width//2,r.y+r.height//2)
    def finish(self,ctx):
        global ACTIVE
        if self.ended:return
        self.ended=True
        self.c.flush()
        if self.timer:ctx.window_manager.event_timer_remove(self.timer)
        if self.draw:bpy.types.SpaceView3D.draw_handler_remove(self.draw,'WINDOW')
        if self.old_cursor:self.window.cursor_modal_restore()
        if self.sound:self.sound.stop()
        try:
            sp=self.area.spaces.active
            for k,value in self.saved.items():setattr(sp,k,value)
            sp.overlay.show_overlays=self.overlay
            self.area.tag_redraw()
        except (ReferenceError,AttributeError):pass
        self.a=self.v=self.sound=self.output=None
        ACTIVE=None
        if MAXIMIZED:bpy.app.timers.register(restore_layout,first_interval=.01)
    def mouse(self,e,r):
        x,y=e.mouse_x-r.x,e.mouse_y-r.y
        self.c.pointer=x,y
        dx,dy=e.mouse_x-e.mouse_prev_x,e.mouse_y-e.mouse_prev_y
        if self.prev is not None:
            if not (dx or dy) or TESTING:dx,dy=x-self.prev[0],y-self.prev[1]
            if abs(dx)+abs(dy)<max(462,.38*r.width) and not self.c.pause:self.c.move(dx,dy)
        self.prev=x,y
        if self.c.menu and self.a:
            hit=self.a.hit((x,y)) if self.a.widgets else None
            self.c.hover_at(hit)
        if not TESTING and not self.mode and (x<81 or y<61 or x>r.width-81 or y>r.height-61):
            self.prev=None
            self.window.cursor_warp(r.x+r.width//2,r.y+r.height//2)
    def handle(self,ctx,e):
        if self.scene!=ctx.scene or self.failed or self.ended:return False
        key=e.type
        if key=='WINDOW_DEACTIVATE':
            if not TESTING:
                self.c.pause=True
                self.c.down.clear();self.c.transition()
                self.update_cursor()
                self.area.tag_redraw()
            return True
        if key=='TIMER':
            self.area.tag_redraw()
            return not self.c.quit
        if not self.ready:return key!='ESC'
        r=region_for(self.area)
        if key=='MOUSEMOVE':self.mouse(e,r)
        elif key in ('WHEELUPMOUSE','WHEELDOWNMOUSE'):
            if not self.c.pause:self.c.wheel(1 if key=='WHEELDOWNMOUSE' else -1)
        elif e.value in ('PRESS','RELEASE') and not e.is_repeat:
            hit=None
            if key=='LEFTMOUSE' and self.c.menu and self.a.widgets:
                self.c.pointer=e.mouse_x-r.x,e.mouse_y-r.y
                hit=self.a.hit(self.c.pointer)
            self.c.feed(key,e.value=='PRESS',hit)
        self.update_cursor()
        return not self.c.quit

    def render(self,region):
        if self.v is None:self.initialize()
        now=time.perf_counter()
        delta=now-self.time if self.ready else 0
        if delta>0:self.durations.append(delta)
        self.time=now
        if self.sync!=self.c.generation:self.generation()
        self.c.advance(min(.25,delta),self.v.cast.follow)
        g=self.c.game
        events=g.drain()
        self.a.events(events)
        if self.v.fx:self.v.fx.events(events)
        if self.sound:
            try:self.sound.update(g.p,self.c.prefs['volume'],events,self.c.pause,
                                  self.c.menu in ('panel','controls','tour'))
            except Exception:
                record();self.sound.stop();self.sound=None
        self.v.quality=self.c.quality
        w,h=region.width,region.height
        if self.size!=(w,h):
            self.size=(w,h)
            self.output=Target(w,h,'RGBA8')
        viewport=gpu.state.viewport_get()
        with self.output.draw():
            self.v.draw(g,w,h)
            self.a.paint(self.c,self.v,w,h)
        gpu.state.viewport_set(*viewport)
        gpu.state.blend_set('NONE')
        gpu.state.depth_test_set('NONE');gpu.state.depth_mask_set(False)
        self.present.bind()
        self.present.uniform_sampler('sceneColor',self.output.color)
        self.v.screen.draw(self.present)
        self.frames+=1
        if not self.ready:self.time=time.perf_counter()
        self.ready=True
        self.update_cursor()

def render_callback(run):
    if run.ended or run.failed or bpy.context.area!=run.area:return
    try:
        with preserve_state():
            run.render(bpy.context.region)
    except Exception:
        run.failed=True
        record()

class BASE_OT_play(bpy.types.Operator):
    bl_idname='base.play'
    bl_label='База • Начать тест'
    bl_description='Первое лицо, E для взаимодействия, F1 для сценариев'
    bl_options={'BLOCKING'}
    @classmethod
    def poll(cls,c):
        return c.scene.get('base_build') and c.area and c.area.type=='VIEW_3D' and ACTIVE is None
    def invoke(self,ctx,event):
        global ACTIVE
        run=Run(ctx)
        self.run=run
        ACTIVE=run
        try:
            if ctx.screen.is_animation_playing:bpy.ops.screen.animation_cancel(restore_frame=False)
            run.enter(ctx)
            ctx.window_manager.modal_handler_add(self)
            return {'RUNNING_MODAL'}
        except Exception:
            record();run.finish(ctx);return {'CANCELLED'}
    def cancel(self,ctx):self.run.finish(ctx)
    def modal(self,ctx,event):
        try:
            if self.run.handle(ctx,event):return {'RUNNING_MODAL'}
        except Exception:record()
        self.run.finish(ctx)
        if self.run.failed:self.report({'ERROR'},'Не удалось отрисовать полигон. Проверьте системную консоль Blender.')
        return {'CANCELLED'}

def invoke():
    w=bpy.context.window_manager.windows[0]
    if not w.scene.get('base_build'):return
    if not areas(w):return .1
    try:
        with focus_window(w,main_view(w)):
            result=bpy.ops.base.play('INVOKE_DEFAULT')
            print('BASE session',result,flush=True)
            if 'RUNNING_MODAL' not in result:restore_layout()
    except Exception:record();restore_layout()
def start():
    w=bpy.context.window_manager.windows[0]
    if not w.scene.get('base_build'):return
    if not areas(w):return .1
    try:maximize(w)
    except RuntimeError:pass
    bpy.app.timers.register(invoke,first_interval=.16)
def launch():
    if ACTIVE:return
    if getattr(bpy.types,'BASE_OT_play',None) is None:bpy.utils.register_class(BASE_OT_play)
    if not bpy.app.background:bpy.app.timers.register(start,first_interval=.45)
