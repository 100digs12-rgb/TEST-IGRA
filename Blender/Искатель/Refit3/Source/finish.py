load('animate.py')
def studio_view():
    camera(.31,up=.4)
    for screen in bpy.data.screens:
        for a in screen.areas:
            if a.type!='VIEW_3D':continue
            sp=a.spaces.active
            sp.shading.type='SOLID';style(sp.shading)
            sp.overlay.show_overlays=False;sp.show_gizmo=False
            sp.region_3d.view_rotation=cam.rotation_euler.to_quaternion()
            sp.region_3d.view_location=(0,0,1.365)
            sp.region_3d.view_distance=3.92
            sp.region_3d.view_perspective='ORTHO'
studio_view()
S.frame_end=289
S.render.resolution_x=900;S.render.resolution_y=1080;S.render.resolution_percentage=100
def set_pose(k,t):
    follow=Follow()
    for j in range(120):
        u=t-(119-j)/120
        step,walk,run,low,air,rise,impact,h=preview_state(k,u)
        follow.step(walk,run,step,rise,impact,0,walk*(3+3*run))
    pose_state(rig,follow,t,step,walk,run,low,air,rise,impact,facial(t) if k==5 else None)
    bpy.context.view_layer.update()
def photos():
    set_pose(0,0)
    for name,a in [('front',0),('turn',.7),('side',pi/2),('back',pi)]:render(name,a,w=510)
    render('portrait',.26,.925,2.1,.38,930,1050)
    render('head',.27,1.53,.81,.24,740,700)
    S.display.shading.color_type='SINGLE';S.display.shading.light='STUDIO'
    S.display.shading.show_cavity=True
    render('clay',.55)
    style(S.display.shading)
    for key in ['Карманы','Пояс','Капюшон','Разгрузка','Очки','Перчатки','Ботинки']:groups[key].hide_render=True
    render('base',.36)
    for g in groups.values():g.hide_render=False
    for name,k,t in [('walk',1,.125),('sprint',2,.32),('low',3,.44),('jump',4,.54)]:
        set_pose(k,t)
        render(name,1.04,size=2.1,w=800,h=810)
    for name,expr in [('fear',MOODS['Fear']),('blink',{'BlinkL':1}),('angry',MOODS['Anger']),('mbp',VISEMES['MBP']),('aa',VISEMES['AA']),('oo',VISEMES['OO']),('tongue',VISEMES['TH'])]:
        set_pose(0,0);set_face(rig,expr,0)
        bpy.context.view_layer.update()
        keys=bpy.data.objects['Face'].data.shape_keys
        print(name,keys.key_blocks['JawOpen'].value,keys.animation_data.drivers[0].is_valid,pb['Face']['JawOpen'],pb['Jaw'].rotation_euler.x)
        render(name,0,1.5,.63,0,500,440)
    set_pose(0,0)
def save(file):
    S.render.filepath='//'
    bpy.context.view_layer.update()
    assert not (D/file).exists(), 'Choose a clean output folder for a new build'
    bpy.ops.wm.save_as_mainfile(filepath=str(D/file),compress=True)
if 'fit' in sys.argv or 'photos' in sys.argv:
    set_pose(0,0)
    render('dome',1.03,1.58,.85,4.2,740,700)
    render('jacket',.26,1.085,.84,.27,700,600)
    render('sling',1.09,1.114,.79,.43,640,610)
    render('cuff',0,.713,1.13,.25,870,410)
    render('shoes',.73,.18,.79,1.4,660,460)
    set_pose(3,.46)
    render('squat',1.57,.745,1.75,0,650,700)
    for mode,t in [(3,.46),(3,1.23),(3,1.6),(0,0)]:
        set_pose(mode,t)
        graph=bpy.context.evaluated_depsgraph_get()
        print('TOP',mode,t,max((o.matrix_world@v.co).z for obj,b,w,p in objects if b in ('Hood','Lift','Head') for o in [obj.evaluated_get(graph)] for v in o.data.vertices))
if 'focus' in sys.argv or 'photos' in sys.argv:
    set_pose(0,0)
    render('face_front',0,1.58,.74,0,840,755)
    render('face_left',-pi/2,1.58,.76,.01,840,755)
    render('face_profile',pi/2,1.58,.76,.01,840,755)
    render('face_angle',-.72,1.58,.76,.06,840,755)
if 'focus' in sys.argv:
    for label,angle in [('front',0),('side',pi/2),('back',pi)]:render(label,angle,w=510)
    for label,expr in [('blink',dict(BlinkL=1)),('aa',VISEMES['AA']),('fear',MOODS['Fear'])]:
        set_face(rig,expr,0)
        bpy.context.view_layer.update()
        render(label,0,1.505,.54,0,490,420)
def detail(title,aim,a,up,size,w=720,h=490):
    target=Vector(aim)
    cam.location=target+Vector((5*sin(a),-5*cos(a),up))
    cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.ortho_scale=size
    S.render.resolution_x=w;S.render.resolution_y=h
    S.render.filepath=str(OUT/(title+'.png'))
    bpy.ops.render.render(write_still=True)
def handviews():
    for bone in rig.pose.bones:bone.matrix_basis=Matrix.Identity(4)
    for i,s in SIDES:pb['Arm'+s].rotation_euler.z=-i*pi/2
    bpy.context.view_layer.update()
    detail('glove_side',(.612,0,1.19),0,0,.38)
    detail('glove_top',(.612,0,1.19),.38,11,.40)
    for name,k,t in [('glove_idle',0,0),('glove_run',2,.32),('glove_jump',4,.54)]:
        set_pose(k,t)
        pt=pb['Middle.L0'].head
        detail(name,pt,1.06,1.81,.46,510,550)
    set_pose(0,0)

if 'adjust' in sys.argv or 'photos' in sys.argv:
    set_pose(0,0)
    detail('hips',(0,0,.799),0,0,.74,730,490)
    detail('beltBack',(0,0,.849),2.85,1.3,.80)
    detail('topBelt',(.065,0,.90),1,5,.74)
    detail('keeper',(.10,.192,1.59),2.49,2,.56)
    detail('strapTop',(.126,.204,1.59),2.64,9,.36)
    detail('tread',(0,0,.084),.35,-18,.72,680,510)
    detail('footwear',(0,-.055,.084),.63,6,.82,680,510)
    detail('collar',(0,-.099,1.278),1.16,.22,.33)
    detail('zipper',(0,-.099,1.278),0,0,.42)
    detail('lips',(0,-.218,1.435),1.563,0,.235,520,470)
    detail('lips2',(0,-.218,1.435),-1.56,0,.235,520,470)
    detail('smile',(0,-.218,1.435),.58,0,.32,590,380)
    for name,k,t in [('run',2,.021),('run2',2,.236),('low',3,.46),('low2',3,1.15)]:
        set_pose(k,t)
        for view,angle in [('Front',0),('Side',pi/2)]:
            render(name+view,angle,.84,2.03,0,480,572)
        print(name,[(b.name,tuple(round(q,3) for q in b.head)) for b in pb if b.name in ('HandL','SleeveL','HandR','SleeveR')])
    set_pose(0,0)

if 'hands' in sys.argv or 'photos' in sys.argv:handviews()
if 'photos' in sys.argv:photos()
if 'probe' in sys.argv:load('contact_probe.py')
if 'validate' in sys.argv:
    bake(rig)
    exec(compile(read('verify.py'),'verify.py','exec'),dict(__file__=str(SRC/'verify.py')))
if 'export' in sys.argv:
    bake(rig)
    print('BAKED',list(bpy.data.actions.keys()),flush=True)
    rig.animation_data.action=bpy.data.actions['07 Motion']
    for label,info in [('Инструкция','Нажмите пробел для просмотра. Включите оверлеи (кнопка Overlays) для работы со скелетом. Выберите Seeker и перейдите в режим позы. Выражения задаются через свойства кости Face. Параметр Team в свойствах объекта Seeker меняет цвет игрока. Сведения о диапазонах клипов и управлении в README.md.')]:
        bpy.data.texts.new(label).write(info)
    for label,frame in [('Стойка',1),('Ходьба',37),('Бег',97),('Присед',156),('Прыжок',229),('Остановка',265)]:S.timeline_markers.new(label,frame=frame)
    root.asset_mark();root.asset_data.description='Искатель • экипировка и управление лицом'
    S.frame_set(1)
    studio_view()
    S.render.resolution_x=900;S.render.resolution_y=1080;S.render.resolution_percentage=100
    assert not (D/'Character.blend').exists()
    bpy.data.libraries.write(str(D/'Character.blend'),{root,*bpy.data.actions},fake_user=True,compress=True)
    save('Искатель.blend')
    for m in list(S.timeline_markers):S.timeline_markers.remove(m)
    rig.animation_data.action=bpy.data.actions['06 Face']
    S.frame_end=247
    for j,title in enumerate(['Smile',*MOODS,*VISEMES,'Wink.L','Wink.R','Smile']):S.timeline_markers.new(title,frame=round(1+j*.54*24))
    S.frame_set(1)
    camera(.09,1.526,.744,.13)
    S.render.resolution_x=920;S.render.resolution_y=790
    for a in bpy.context.screen.areas:
        if a.type=='VIEW_3D':a.spaces.active.region_3d.view_perspective='CAMERA'
    save('Мимика.blend')
    rig.animation_data.action=None
    S.frame_end=289
    for m in list(S.timeline_markers):S.timeline_markers.remove(m)
if 'export' in sys.argv or 'stage' in sys.argv:
    S.name='Полигон • Modular'
    with bpy.data.libraries.load(str(BASE)) as (src,dst):
        dst.collections=[name for name in src.collections if 'ПОЛИГОН' in name]
    S.collection.children.link(dst.collections[0])
    S.world.color=(.014,.02,.055)
    S.render.resolution_x=1440;S.render.resolution_y=810
    cam.name='Orbit';cam.data.type='PERSP'
    cam.data.clip_start=.025
    eyes=node_object('Eyes',bpy.data.cameras.new('Eyes'),S.collection)
    eyes.data.clip_start=.025
    fp=group(S.collection,'Вид от первого лица')
    for i,s in SIDES:
        anchor=node_object('FP'+s,None,fp);anchor.parent=eyes
        for o,b,weights,_ in objects:
            if not (b=='Sleeve'+s or b=='Hand'+s or any(b.startswith(d+'.'+s) for d in DIGITS)):continue
            if o.users_collection[0] in (groups['Тело'],covered):continue
            ob=node_object('FP.'+o.name,o.data,fp)
            ob.parent=anchor
            ob.matrix_parent_inverse=Matrix.Translation(-pos(i*49+i*ARM_X,230+ARM_Y,0))
            ob['offset']=list(o.location);ob['joint']=b
            ob.hide_render=ob.hide_viewport=True
    for file in ('settings.py','animate.py','motion.py','control.py'):
        txt=bpy.data.texts.new(file)
        txt.write(read(file))
    scope={'__name__':'__main__'}
    exec(read('control.py'),scope)
    view=scope['View'](S);p=scope['Player']()
    for a in bpy.context.screen.areas:
        if a.type=='VIEW_3D':
            a.spaces.active.region_3d.view_perspective='CAMERA'
            a.spaces.active.region_3d.view_camera_zoom=16
    view.show(p,True)
    if 'export' in sys.argv:save('Seeker.blend')
    for title,first in [('third',False),('hands',True)]:
        p.first=first
        view.show(p)
        S.render.resolution_percentage=60
        S.render.filepath=str(OUT/(title+'.png'))
        bpy.ops.render.render(write_still=True)
