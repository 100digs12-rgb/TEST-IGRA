"""Bake the Seeker and equip one approved, unmodified staff. Background Blender 5.3."""
from pathlib import Path
import math, json, runpy, sys, bpy
from mathutils import Matrix, Vector, Euler, Quaternion
from math import sin, cos, pi, tau, radians, sqrt, exp
BASE=Path(__file__).resolve().parents[1]
SEEK=BASE.parents[2]/'Искатель/Refit3'
def read(path):return json.loads(path.read_text(encoding='utf8'))
cfg=read(BASE/'Config/motion.json')
spells=read(BASE.parents[2]/'База/Config/staffs.json')
settings=runpy.run_path(str(SEEK/'Source/settings.py'))
anim=runpy.run_path(str(SEEK/'Source/animate.py'),init_globals=settings)
move=runpy.run_path(str(SEEK/'Source/motion.py'))
assert bpy.app.background and not bpy.data.filepath
fps=cfg['fps']
def frame(t):return 1+round(t*fps)
def append(file,key):
    with bpy.data.libraries.load(str(file),link=False) as (available,out):
        assert key in available.collections
        out.collections=[key]
    col=out.collections[0]
    scene.collection.children.link(col)
    bpy.context.view_layer.update()
    return col
def start(idx):
    global scene,rig,staff,pose,grip,hand_basis,hero,weapon
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    scene.render.fps=fps
    scene.frame_end=frame(cfg['duration_s'])-1
    scene.sync_mode='FRAME_DROP'
    scene.view_settings.view_transform='Standard'
    scene.unit_settings.system='METRIC'
    hero=append(SEEK/'Искатель.blend','Искатель • Modular')
    path='Rarities/'+cfg['tiers'][idx]+'.blend' if idx else 'Refit2/StaffFire.blend'
    weapon=append(BASE.parent/path,'StaffFire')
    rig=bpy.data.objects['Seeker']
    rig.animation_data_clear()
    rig.hide_render=True
    pose=rig.pose.bones
    staff=bpy.data.objects['StaffFire']
    grip=bpy.data.objects['StaffFire.Grip'].location.copy()
    for b in pose:b.matrix_basis=Matrix.Identity(4)
    bpy.context.view_layer.update()
    # Calibrate the palm and thumb in the approved Refit2 fitting pose.
    def align(name,delta):
        b=pose[name]
        h=Matrix.Translation(b.head)
        b.matrix=h@delta.to_4x4()@h.inverted()@b.matrix
        bpy.context.view_layer.update()
    for key,v in [('ArmR',(-.86,.01,-.51)),('SleeveR',(-.66,-.65,-.48)),('HandR',(0,-1,0))]:
        b=pose[key]
        align(key,(b.tail-b.head).rotation_difference(Vector(v)).to_matrix())
    align('HandR',Matrix.Rotation(-1.51,3,'Y'))
    hand_basis=pose['HandR'].matrix.to_3x3().normalized()
    for j,digit in enumerate(settings['DIGITS']):
        for k,a in enumerate([.02,.18] if not j else [.0,.49,.61]):
            pose[digit+'.R'+str(k)].rotation_euler=(0,-a,0)
    bpy.context.view_layer.update()
    align('Thumb.R0',(pose['Thumb.R1'].head-pose['Thumb.R0'].head).rotation_difference(Vector((.049,-.012,.022))).to_matrix())
    staff.parent=rig
    staff.parent_type='BONE'
    staff.parent_bone='HandR'
    staff.matrix_parent_inverse=Matrix.Identity(4)
    staff.matrix_basis=Matrix.Translation((0,-pose['HandR'].length,0))@hand_basis.inverted().to_4x4()@Matrix.Translation(Vector(cfg['grip_from_wrist_m'])-grip)
    bpy.context.view_layer.update()
    print('grip check',staff.matrix_world@grip-pose['HandR'].head,flush=True)
    return {b.name:b.matrix_basis.copy() for b in pose if '.R' in b.name and b.name.split('.')[0] in settings['DIGITS']}
if '--probe' in sys.argv:
    start(0)
    for name in ['Hip','Chest','ArmR','SleeveR','HandR','Head','Thumb.R0','Index.R0']:
        b=pose[name]
        print(name,b.parent.name if b.parent else '-',b.head,b.tail,b.length,b.matrix.to_quaternion())
    print('rig',rig.matrix_world,'groups',[(c.name,c.hide_render,len(c.objects)) for c in hero.children])
    print('mats',[(m.name,m.node_tree.nodes.active.name if m.node_tree and m.node_tree.nodes.active else '-') for m in list(bpy.data.materials)[:10]])
    print('weap',[(m.name) for m in bpy.data.materials if 'StaffFire' in m.name])
    raise SystemExit(0)

def smooth(x):
    x=min(1.,max(0.,x))
    return x*x*(3-2*x)
def window(t,a,b,c,d):
    return smooth((t-a)/(b-a))*smooth((d-t)/(d-c))
def locomotion(t):
    w,r,low,sneak,stride=[window(t,*cfg[k+'_s']) for k in ('walk','run','duck','sneak','attack_walk')]
    _,_,_,_,air,rise,impact,h=anim['preview_state'](4,t-cfg['jump_s'])
    speed=(w+stride)*move['WALK']+(move['RUN']-move['WALK'])*r+sneak*move['SNEAK']
    return w+sneak+stride,r,low,air,rise,impact,h,speed

def world(b):
    if not b.parent:return b.bone.matrix_local@b.matrix_basis
    return world(b.parent)@b.parent.bone.matrix_local.inverted()@b.bone.matrix_local@b.matrix_basis
def orient(b,q):
    base=world(b.parent)@b.parent.bone.matrix_local.inverted()@b.bone.matrix_local
    b.rotation_quaternion=base.to_quaternion().inverted()@q

def solve_arm(s,wrist,hand,release):
    # Two link solve in armature space, with an outward pole and fixed bone lengths.
    arm,fore=pose['ArmR'],pose['SleeveR']
    a,b=arm.length,fore.length
    d=wrist-s
    n=d.normalized()
    length=min(d.length,a+b-.004)
    projection=(a*a+length*length-b*b)/(2*length)
    pole=Vector((-.9,1.10,-.86+1.15*release))
    side=(pole-n*n.dot(pole)).normalized()
    elbow=s+n*projection+side*sqrt(max(0,a*a-projection**2))
    for bone,vec in ((arm,elbow-s),(fore,s+n*length-elbow)):
        q=bone.bone.matrix_local.to_quaternion()
        orient(bone,(q@Vector((0,1,0))).rotation_difference(vec)@q)
    orient(pose['HandR'],hand)

def body(t,step,state,follow,idx,fingers):
    w,r,low,air,rise,impact,h,speed=state
    anim['pose_state'](rig,follow,t,step,w,r,low,air,rise,impact)
    pose['Hip'].location.z+=h
    tau0=cfg['cast_s']
    on=tau0+cfg['raise_s']
    off=on+cfg['hold_s']
    fire=window(t,tau0,on,off,off+cfg['release_s'])
    start=cfg['ultimate_s']
    burst=start+spells['ultimate_s']
    u=(t-start)/(burst-start)
    gather=window(u,0,.53,.61,1)
    wind=window(t,tau0-.055,tau0+.084,tau0+.105,on-.032)
    lead=window(t,tau0-.04,on-.076,off,off+.33)
    fire=window(t,tau0+.06,on,off+.028,off+cfg['release_s'])
    phase=(t-on)/cfg['hold_s']
    pan=radians(cfg['sweep_deg'])*sin(tau*phase)*sin(pi*phase)**2*fire
    finish=anim['bell'](t,off+.21,.098)
    reach=window(u,.54,.91,1.14,1.82)
    thrust=window(t,start+.25,burst,burst+.12,burst+cfg['ultimate_recovery_s'])
    kick=anim['bell'](t,burst+.085,.083)
    strength=cfg['ultimates'][idx]
    pitch,roll,lift,draw=strength['pose']
    sling=gather*(.35+.65*idx/3)
    lock=fire+thrust
    # Counter-rotation and a small transfer of weight into the casting shoulder.
    pose['Chest'].rotation_euler.z+=.27*lead-.16*wind+.68*pan-.32*sling+.29*reach+.12*thrust
    pose['Chest'].rotation_euler.x+=.126*lead-.072*wind-.19*sling+.21*thrust-.14*kick
    pose['Head'].rotation_euler.z-=.235*lead-.12*wind-.32*pan-.25*sling+.32*thrust
    pose['Head'].rotation_euler.x-=.10*fire-.17*sling+.20*thrust
    pose['ArmL'].rotation_euler.x+=.36*lead-.22*wind+.52*thrust-(.63+.14*idx)*sling+.21*finish
    pose['ArmL'].rotation_euler.z-=.35*lock+.25*sling
    pose['SleeveL'].rotation_euler.x-=.48*sling+.14*lock
    pose['Face']['Frown']=max(pose['Face']['Frown'],.5*lock,.7*gather)
    pose['Face']['Squint']+=.18*fire+.33*gather
    pose['Face']['JawOpen']+=.38*thrust
    # Lead foot lands before release. Shift the pelvis between the two grounded feet.
    stance=cfg['stance']
    enter=window(t,stance['start_s'],stance['step_s'][1],*stance['return_s'])
    plant=window(t,*stance['step_s'],*stance['return_s'])
    transfer=window(t,start+.18,burst+.075,burst+.25,burst+.96)
    followthrough=anim['bell'](t,burst+stance['follow_s'],.125)
    if enter>0:
        back=gather*.076
        forward=transfer*stance['transfer_m']
        drop=stance['drop_m']*(.68*enter+.46*followthrough)+.034*gather
        pose['Hip'].location.y+=back-forward
        pose['Hip'].location.z-=drop
        pose['Hip'].location.x+=.028*(transfer-gather)
        for side in ('L','R'):
            lead=side=='L'
            mid=sin(pi*plant) if lead else sin(pi*enter)
            distance=(-stance['lead_m']*plant if lead else stance['brace_m']*enter)-back+forward
            height=.702-drop-(.079 if lead else .037)*mid
            bend=math.acos(min(1,math.hypot(distance,height)/.702))
            angle=math.atan2(distance,height)
            pose['Thigh'+side].rotation_euler.x=angle-bend
            pose['Shin'+side].rotation_euler.x=2*bend
            pose['Boot'+side].rotation_euler.x=-angle-bend+.09*mid
            pose['Toe'+side].rotation_euler.x=-.11*mid
        pose['Bag'].rotation_euler.x-=.59*plant
        pose['Bag'].location.z+=.028*plant
    settle=anim['bell'](t,burst+.32,.114)
    recoil=anim['bell'](t,on+.064,.052)
    pose['Chest'].rotation_euler.z+=.14*transfer-.12*gather+.037*fire
    pose['Chest'].rotation_euler.x+=.112*followthrough-.037*settle-.05*recoil
    pose['Head'].rotation_euler.z+=.115*gather-.132*transfer
    pose['Head'].rotation_euler.x-=.04*followthrough
    pose['ArmL'].rotation_euler.x+=.42*followthrough-.31*gather
    pose['HandL'].rotation_euler.y+=.36*gather-.23*transfer
    for j,key in enumerate(settings['DIGITS']):
        for k in range(2 if j==0 else 3):
            pose[key+'.L'+str(k)].rotation_euler.y+=.34*gather-.09*transfer
    pose['Face']['BlinkL']+=.73*anim['bell'](t,burst+.055,.038)
    pose['Face']['BlinkR']+=.79*anim['bell'](t,burst+.055,.038)
    pose['Face']['JawOpen']+=.14*followthrough
    for key in ('Hood','Bangs','StrapR','StrapL','PocketR','PocketL'):
        pose[key].rotation_euler.x+=.063*(followthrough-settle)
    p=step*tau
    a,b,c,d,e=cfg['carry_deg']
    carry=a+(b-a)*w+(c-b)*r+(d-a-(b-a)*w)*low+(e-a)*air
    carry+=w*(4+4*r)*sin(p-.5)+1.4*sin(t*3)+9*impact
    aim=cfg['cast_deg']+1.9*sin(phase*tau)+.45*sin(15*t)
    drawBack=window(u,.22,.55,.62,.94)
    slice_=sin(pi*min(1,max(0,(u-.48)/.7)))**2
    after=anim['bell'](t,burst+.117,.087)
    pan+=radians([0,13*sin(tau*u),-26,0][idx])*drawBack
    pan+=radians([0,-6,12,0][idx])*after
    angle=radians(carry*(1-fire)*(1-thrust)+aim*fire+89*thrust+(pitch-a)*gather-11*wind+6*finish-4*kick+3*settle-2*recoil+[3,10,7,15][idx]*after)
    tilt=radians(2*sin(t*2)*(1-lock)+roll*gather-1.6*fire-3*wind+5*finish)
    if idx==1:angle+=gather*.38*sin(u*tau)
    if idx==2:tilt-=gather*.17*cos(u*tau)
    rotation=Matrix.Rotation(pan,3,'Z')@Euler((angle,tilt,0),'YXZ').to_matrix()
    twist=Matrix.Rotation(radians(cfg['grip_twist_deg']),3,'Z')
    hand=(rotation@twist@hand_basis).to_quaternion()
    arm=pose['ArmR']
    s=world(arm).translation
    delta=Vector((-.213,-.124-.085*w*cos(p)-.038*low,-.135+.033*w*sin(2*p)+.04*low+.08*air))
    delta=delta.lerp(Vector((-.164,-.314+.024*sin(t*12)*fire,.028-.066*kick)),lock)
    delta.y+=.058*recoil+.025*settle+.052*wind-.021*lead*(1-fire)
    delta.z+=.055*wind-.025*finish+.015*fire*sin(phase*tau)-.049*after
    delta.x+=.125*pan-.03*wind-.033*slice_
    delta+=gather*Vector((-.014,-draw,lift))
    # Set minimum clearance for the entire shoe even at the bottom of the stride.
    offset=rotation@twist@Vector(cfg['grip_from_wrist_m'])
    delta.z=max(delta.z,grip.z*max(0,cos(angle)*cos(tilt))+.126-offset.z-s.z)
    solve_arm(s,s+delta,hand,lock)
    for name,m in fingers.items():pose[name].matrix_basis=m
    return world(pose['HandR'])@Matrix.Translation((0,pose['HandR'].length,0))@staff.matrix_basis

def bake(idx,fingers):
    # Bulk insert only varying channels. Leave finger curls in the Action for reuse.
    from collections import defaultdict
    channels=defaultdict(list)
    last={}
    qnames=['ArmR','SleeveR','HandR']
    for name in qnames:pose[name].rotation_mode='QUATERNION'
    follow=anim['Follow']()
    step=0
    tips=[]
    for f in range(1,scene.frame_end+1):
        t=(f-1)/fps
        for tt in (t-.5/fps,t):
            state=locomotion(tt)
            w,r,low,air,rise,impact,h,speed=state
            step+=speed/(1.4+1.05*r-.44*low)/120
            follow.step(w,r,step,rise,impact,0,speed)
        mat=body(t,step,state,follow,idx,fingers)
        tips.append(mat)
        for b in pose:
            if b.name.startswith(('Pole.','IK.','Brow')) or b.name in ('Face','Tongue','Jaw','Lift'):continue
            if b.name in qnames:
                q=b.rotation_quaternion.copy()
                if b.name in last and q.dot(last[b.name])<0:q.negate()
                last[b.name]=q
                channels[b.name,'rotation_quaternion'].append(tuple(q))
            else:channels[b.name,'rotation_euler'].append(tuple(b.rotation_euler))
            if b.name in ('EyeL','EyeR','Hip','Bag','ArmL','ArmR'):channels[b.name,'location'].append(tuple(b.location))
        for k in settings['BLENDS']:channels['Face','["'+k+'"]'].append((pose['Face'][k],))
    action=bpy.data.actions.new('Искатель • '+spells['rarities'][idx]+' • '+cfg['ultimates'][idx]['title'])
    rig.animation_data_create()
    rig.animation_data.action=action
    slot=action.slots.new('OBJECT',rig.name)
    rig.animation_data.action_slot=slot
    bag=action.layers.new('Движения').strips.new(type='KEYFRAME').channelbags.new(slot)
    for (name,attr),values in channels.items():
        path=pose[name].path_from_id()+('' if attr.startswith('[') else '.')+attr
        for i,col in enumerate(zip(*values)):
            curve=bag.fcurves.new(path,index=i)
            if max(col)-min(col)<1e-7:col=col[:1]
            curve.keyframe_points.add(len(col))
            curve.keyframe_points.foreach_set('co',[v for j,value in enumerate(col,1) for v in (j,value)])
            for point in curve.keyframe_points:point.interpolation='LINEAR'
            curve.update()
    return tips

def look(ob,pos,target):
    ob.location=Vector(pos)
    ob.rotation_euler=(Vector(target)-ob.location).to_track_quat('-Z','Y').to_euler()
def stage(idx):
    scene.world=bpy.data.worlds.new("Студия")
    scene.world.color=(.008,.016,.034)
    scene.display.render_aa='5'
    scene.render.engine='BLENDER_WORKBENCH'
    scene.render.resolution_x=1280
    scene.render.resolution_y=720
    scene.render.resolution_percentage=100
    cam=bpy.data.objects.new('Показ',bpy.data.cameras.new('Показ'))
    scene.collection.objects.link(cam)
    scene.camera=cam
    cam.data.type='ORTHO'
    cam.data.ortho_scale=cfg['stand_m']
    look(cam,cfg['camera'],(0,-.25,1.05))
    # Reframe the same spatial performance for locomotion, cast and blast.
    s0=cfg['cast_s']
    u0=cfg['ultimate_s']
    for t,pos,center,width in cfg['camera_keys']:
        look(cam,pos,center)
        for k in ('rotation_euler','location'):cam.keyframe_insert(k,frame=frame(t))
        cam.data.ortho_scale=width
        cam.data.keyframe_insert('ortho_scale',frame=frame(t))
    for data in [cam,cam.data]:
        for layer in data.animation_data.action.layers:
            for strip in layer.strips:
                for bag in strip.channelbags:
                    for curve in bag.fcurves:
                        for k in curve.keyframe_points:
                            k.handle_left_type=k.handle_right_type='AUTO_CLAMPED'
    for title,t in [('Стойка',0),('Шаг',1),('Бег',2.85),('Присед',5.6),('Шаг в приседе',6.1),('Прыжок',cfg['jump_s']),
                    ('Атака',s0),('Струя',s0+cfg['raise_s']),('Отпускание',s0+cfg['raise_s']+cfg['hold_s']),
                    ('Заряд',u0),('Пекло • '+cfg['ultimates'][idx]['title'],u0+spells['ultimate_s'])]:
        scene.timeline_markers.new(title,frame=frame(t))
    # Non-game display plinth, divided into facets to make foot contact visible.
    base=bpy.data.collections.new('Подставка • только показ')
    scene.collection.children.link(base)
    def plate(label,r,z,h,color):
        bpy.ops.mesh.primitive_cylinder_add(vertices=64,radius=r,depth=h,location=(0,0,z-h/2))
        ob=bpy.context.object
        ob.name=label
        ob.data.materials.append(bpy.data.materials.new(label))
        ob.active_material.diffuse_color=(*color,1)
        for col in list(ob.users_collection):col.objects.unlink(ob)
        base.objects.link(ob)
    plate('Борт',1.14,-.024,.071,(.032,.046,.078))
    plate('Кромка',1.10,-.016,.025,(.195,.132,.066))
    plate('Площадка',1.084,-.006,.032,(.032,.058,.098))
    plate('Контур',.91,-.004,.012,(.073,.106,.143))
    plate('Пол',.898,-.003,.016,(.039,.061,.094))
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active=rig
    for area in bpy.context.screen.areas:
        if area.type!='VIEW_3D':continue
        v=area.spaces.active
        v.overlay.show_overlays=False
        v.region_3d.view_perspective='CAMERA'
        v.region_3d.view_camera_zoom=21
        v.shading.background_type='WORLD'
        for sh in (v.shading,scene.display.shading):
            sh.light='STUDIO'
            sh.studio_light='paint.sl'
            sh.type='SOLID'
            sh.color_type='TEXTURE'
            sh.show_specular_highlight=False
    scene.frame_set(1)
    bpy.context.view_layer.update()
    scene.name='Огонь • '+spells['rarities'][idx]
    bpy.context.preferences.filepaths.save_version=0
def generate(idx):
    fingers=start(idx)
    tips=bake(idx,fingers)
    if not preview_pose:
        runpy.run_path(str(BASE/'Source/effects.py'))['create'](scene,weapon,tips,cfg,idx,spells,frame)
    stage(idx)
    if preview_pose:
        next(c for c in weapon.children if c.name.startswith('01')).hide_render=True
        scene.render.resolution_percentage=42
        for f in ([557,571,631,749,756] if idx==3 else [])+[738]:
            scene.frame_set(f)
            scene.render.filepath=str(BASE/'Review'/f'Pose{idx}-{f}.png')
            bpy.ops.render.render(write_still=True)
        return
    print('Baked',idx,flush=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(BASE/(cfg['tiers'][idx]+'.blend')),compress=True)
preview_pose="--poses" in sys.argv
for idx in (map(int,[x for x in sys.argv[sys.argv.index('--')+1:] if x!='--poses']) if '--' in sys.argv else range(4)):
    generate(idx)
