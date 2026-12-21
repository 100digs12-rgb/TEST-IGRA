"""The 14 weapon gestures. Grip follows the shoulders and overshoots the aim.
Local coordinates are expressed in the actor convention x right, y up, z front.
Blender's empty channels are authored at 60 fps. Nothing here changes hit time.
"""
from pathlib import Path
import math, json, sys
import bpy
from mathutils import Vector as V, Matrix as M, Quaternion as Q

HERE=Path(__file__).resolve().parent
ATELIER=HERE.parent
ROOT=ATELIER.parents[1]
OUT=ATELIER/'Motion'
OUT.mkdir(exist_ok=True)
FPS=60
FIELDS='pitch yaw roll right lift reach chest lean bank weight sink push guide finger aim'.split()
# Angles in degrees, offsets in millimetres. Guide, finger extension and aim in percent.
REST=(17,-7,-8, 0,0,0, 0,0,0, 0,0,0, 0,0,0)
def pose(f,g,b,h,a):
    return (*f,*g,*b,*h,*a)

def interp(a,b,t):
    return tuple(i+(j-i)*t for i,j in zip(a,b))

def shots():
    # The short attacks share a release but differ in the path of the tip,
    # offset of the free palm, bank of the shoulder and recovery.
    rows=[
        ('Flame',(-2,3,-12),(31,61,-52),(12,-4,-4),(22,18,-20),(13,8,-11),3),
        ('Frost',(9,-18,8),(-22,127,-22),(9,-5,2),(21,19,-9),(38,15,17),-7),
        ('Poison',(23,18,-36),(69,-31,-45),(17,4,-7),(29,36,-32),(26,16,-14),6),
        ('Rage',(-27,4,-14),(41,159,-72),(23,-8,-4),(38,29,-45),(35,22,6),18),
        ('Heal',(12,-21,6),(-58,92,42),(6,-2,7),(-10,14,-16),(47,56,19),-11),
        ('Starter',(6,7,-24),(32,29,-58),(13,-1,-7),(21,31,-13),(16,28,-7),14)]
    for k,(name,angle,grip,torso,hip,free,over) in enumerate(rows):
        take=pose(angle,grip,torso,hip,free[:2]+(0,))
        small=interp(REST,take,.52)
        prep=(*interp(REST,take,.86)[:6],*torso,*hip,free[0]*.85,free[1],0)
        swing=(*take[:6],*interp(torso,(-12,5,0),.48),*interp(hip,(0,35,25),.57),free[0],free[1],0)
        send=pose((88,-5,-3),(-57,77,164),(-12,6,2),(-24,38,38),(46,60,100))
        settle=pose((88+over,-8,-1+free[2]*.34),(-83,61-over*3,138),(-14,6+over*.21,4),(-33,46,53),(51,75,92))
        if k==0: # Hold the nozzle level. The return starts only on release.
            settle=pose((91,-5,-5),(-49,63,131),(-9,6,2),(-21,32,31),(38,42,92))
        yield name,15,[(0,REST),(4,small),(7,prep),(10,swing),(13,interp(swing,send,.43)),
            (15,send),(18,settle),(23,interp(settle,REST,.29)),(29,interp(settle,REST,.945)),(33,REST)]

def bursts():
    # First three columns are the tip orbit. Every gesture has a crest and a separate sweep.
    arcs=[
        ('Rupture',
          ((31,-3,-9),(20,-44,-46),(11,6,-3),(18,31,-22)),
          ((4,10,-16),(51,116,-138),(28,-7,-6),(48,55,-56)),
          ((18,3,-13),(44,136,-65),(3,-1,-1),(15,71,-9)),(14,2,-5)),
        ('Cyclone',
          ((60,-23,18),(-72,-92,71),(2,6,9),(-26,46,4)),
          ((32,39,-52),(96,26,-67),(34,-3,-12),(54,74,-42)),
          ((4,1,-17),(47,231,-29),(4,-4,-11),(31,38,-13)),(-8,-12,21)),
        ('Sickles',
          ((72,-33,21),(-81,-44,74),(-16,7,9),(-34,42,-7)),
          ((52,12,-58),(99,89,-57),(29,-5,-14),(58,38,-29)),
          ((56,9,-42),(111,167,-34),(3,2,-2),(24,49,-6)),(7,-24,36)),
        ('Phoenix',
          ((4,4,-21),(59,28,-84),(17,6,-9),(43,72,-46)),
          ((-32,3,-12),(48,295,-93),(32,-9,-8),(42,28,-41)),
          ((2,8,-20),(54,325,-19),(1,-7,-6),(11,18,3)),(11,-4,9)),
        ('IceCircle',
          ((26,-23,21),(-68,31,44),(-6,3,7),(-27,28,-8)),
          ((37,27,-47),(108,-98,-62),(27,8,-8),(48,79,-51)),
          ((42,19,-40),(89,-54,8),(2,6,-2),(9,84,7)),(-21,-18,19)),
        ('BlackSpore',
          ((16,-14,8),(-54,107,48),(-5,5,7),(-15,46,8)),
          ((-6,13,-24),(84,102,-96),(26,-4,-7),(43,55,-42)),
          ((38,14,-33),(101,1,-44),(5,5,-12),(41,68,-17)),(13,-23,26)),
        ('Fault',
          ((-16,-11,2),(-18,171,-18),(13,-1,-3),(32,47,-18)),
          ((-46,5,-13),(41,279,-131),(37,-13,-5),(56,21,-69)),
          ((-3,3,-14),(52,246,-29),(4,-1,-3),(17,47,5)),(27,-3,-6))]
    for k,(name,start,peak,drag,over) in enumerate(arcs):
        high=pose(*peak,(92 if k in (3,6) else 70,96 if k!=6 else 19,0))
        lead=pose(*drag,(87,84,11))
        throw=pose((88,-5,-2),(-66,96,201),(-21,9,3),(-32,62,47),(65,97,100))
        after=pose((88+over[0],-5+over[1],-2+over[2]),(-88+over[1]*1.3,64-over[0]*4,165),
                   (-24+over[1]*.27,8+over[0]*.29,4+over[2]*.16),(-41,64+over[0],64),(50,100,92))
        rebound=pose((56,-12,-11),(-13,82,89),(-6,5,-3),(-15,41,23),(34,46,45))
        yield name,30,[(0,REST),(10,pose(*start,(54,47,0))),(18,high),(23,lead),
            (26,interp(lead,throw,.25)),(30,throw),(34,after),(40,interp(after,rebound,.61)),
            (45,rebound),(53,(14,-6,-6,9,-4,-8,2,-1,-1,6,7,1,7,12,0)),(58,REST)]

def spirits():
    offer=pose((37,-12,-6),(-22,193,78),(-7,-3,4),(-11,21,5),(93,92,13))
    keys=[(0,REST),(8,pose((7,-16,4),(-52,79,-31),(12,4,-1),(27,47,-27),(44,37,0))),
          (16,pose((-2,-5,-12),(46,231,-15),(15,-8,-7),(27,14,-23),(81,66,2))),(24,offer)]
    for f in range(32,120,8):
        u=(f-24)*math.pi/28
        a,b=math.sin(u),math.cos(u)
        keys.append((f,pose((37+7*a,-12+7*b,-6-12*b),(-22+32*b,193+21*a,78-11*b),
                            (-7+5*b,-3+a,4+2*a),(-11+15*b,21+9*a,5),(87+10*a,93+5*b,13))))
    keys.extend([(120,offer),(126,pose((54,-22,14),(-83,134,92),(-16,5,9),(-29,42,18),(67,91,36))),
                 (134,interp(offer,REST,.67)),(144,REST)])
    return 'HealingSpring',120,keys


def book():
    # Keep authored keys and the evaluated rig in different actions in the same file.
    clock=bpy.data.objects.new('Score • cast',None)
    bpy.context.scene.collection.objects.link(clock)
    clock.empty_display_size=.01
    clock.hide_render=True
    all_clips=[*shots(),*bursts(),spirits()]
    clips=[]
    scene=bpy.context.scene
    scene.timeline_markers.clear()
    begin=0
    for name,fire,keys in all_clips:
        assert keys[0][1]==REST and keys[-1][1]==REST
        scene.timeline_markers.new(name,frame=begin)
        scene.timeline_markers.new(name+' • release',frame=begin+fire)
        for f,values in keys:
            assert len(values)==len(FIELDS)
            for field,value in zip(FIELDS,values):
                clock[field]=float(value)
                clock.keyframe_insert(data_path='["'+field+'"]',frame=begin+f)
        last=keys[-1][0]
        clips.append(dict(name=name,release=fire,offset=begin,end=last,keys=[k[0] for k in keys]))
        begin+=last+8
    scene.frame_start=0;scene.frame_end=begin-8
    scene.render.fps=FPS
    ctrl=clock.animation_data
    curves=ctrl.action.layers[0].strips[0].channelbag(ctrl.action_slot).fcurves
    curves={f.data_path[2:-2]:f for f in curves}
    ctrl.action.name='01 • Gesture controls'
    return clips,curves

def sample(clips,curves,blocking):
    for c in curves.values():
        for k in c.keyframe_points:
            k.interpolation='CONSTANT' if blocking else 'BEZIER'
            k.handle_left_type=k.handle_right_type='AUTO_CLAMPED'
        c.update()
    dense={}
    for clip in clips:
        steps=clip['keys'] if blocking else range(clip['end']+1)
        clip['data']=[]
        for i in steps:
            f=clip['offset']+i
            v=tuple(round(curves[ch].evaluate(f),4) for ch in FIELDS)
            assert all(math.isfinite(x) for x in v)
            dense[f]=v
            clip['data'].extend(v)
    return dense

def rot(x,y,z):
    def r(a,axis):return M.Rotation(math.radians(a),4,axis)
    return r(-y,'Z')@r(x,'X')@r(z,'Y')

def xyz(x,y,z):return V((-x,-z,y))

def place(pos,r):
    m=r.to_4x4().copy();m.translation=pos
    return m

def around(pivot,r):
    return M.Translation(pivot)@r@M.Translation(-pivot)

def correct_arm(a,g,angle):
    wrist=g+angle.to_3x3()@xyz(.058,.001,-.035)-(angle@rot(-3,-8,3)).to_3x3()@xyz(0,0,.061)
    d=wrist-a
    return g+(d.normalized()*min(.453,d.length)-d)

def rod(arm,chest,hood,hip,knee,desired,orientation,aim):
    # Same lateral arc as StaffPath.Fit. A keying artist can inspect both
    # sides of the elbow against the animated mesh in Blender.
    def clamp(x,a,b):return max(a,min(b,x))
    def limit(q,low,high):
        a=q.to_3x3()@xyz(0,1,0)
        y=clamp(a.z,low,high)
        if abs(a.z-y)<.00001:return q
        f=V((a.x,a.y,0))
        if f.length_squared<.015:f.y-=.145
        goal=f.normalized()*math.sqrt(max(0,1-y*y))+V((0,0,y))
        return a.rotation_difference(goal).to_matrix().to_4x4()@q
    a=orientation.to_3x3()@xyz(0,1,0)
    lead=clamp(max(.01*aim,(-a.y-.21)/.663),0,1)
    lead*=lead*(3-2*lead)
    desired+=xyz(lead*.151,0,0)
    wrist=rot(0,10+84*lead,0)
    for k in range(4):
        hand=orientation@wrist
        grip=correct_arm(arm,desired,hand)
        if k==3:break
        orientation=limit(orientation,-clamp((grip.z-.161)/1.083,.097,1),clamp((grip.z-.097)/1.006,.21,1))
        a=orientation.to_3x3()@xyz(0,1,0)
        sweep=0
        for anchor,r in [(arm,.162),(chest,.233),(hood+xyz(0,.123,0),.353),(hip,.194),(knee,.171)]:
            delta=anchor-grip
            along=clamp(-delta.dot(a),.125,1.006)
            gap=delta+a*along
            room=r*r-gap.y*gap.y-gap.z*gap.z
            if room>0:sweep=max(sweep,(-gap.x+math.sqrt(room))/max(.174,along))
        if sweep>.001:
            right=max(-.839,-a.x-min(sweep*.94,.49))
            direction=V((0,a.y,a.z)).normalized()*math.sqrt(max(0,1-right*right))
            direction.x=-right
            orientation=a.rotation_difference(direction).to_matrix().to_4x4()@orientation
    return grip,orientation,hand,lead

def solve(home,v):
    # Return skin deformations, i.e. posed matrix multiplied by inverse rest matrix.
    p,y,r,x,h,z,twist,lean,roll,weight,sink,push,guide,finger,aim=v
    guide*=.01;finger*=.01
    point=lambda a:home[a].translation
    move=xyz(weight,-sink,push)*.001
    out={'Hip':M.Translation(move)@around(point('Hip'),rot(0,twist*.31,roll*.18))}
    chest=out['Hip']@point('Chest')
    out['Chest']=around(chest,rot(lean,twist*.69,roll*.82))@out['Hip']
    out['Head']=around(out['Chest']@point('Head'),rot(-lean*.74,-twist,-roll*.7))@out['Chest']
    def joint(a,b,c,origin,wrist,pole):
        s,t,u=point(a),point(b),point(c)
        l,m=(t-s).length,(u-t).length
        d=wrist-origin
        d0=max(.0001,d.length)
        extend=min(1.235,max(1,d0/(l+m)))
        l*=extend;m*=extend
        length=max(abs(l-m)+.01,min(l+m-.0005,d0))
        forward=d.normalized()
        target=origin+forward*length
        bend=(pole-forward*pole.dot(forward)).normalized()
        advance=(l*l-m*m+length*length)/(2*length)
        elbow=origin+forward*advance+bend*math.sqrt(max(0,l*l-advance*advance))
        for key,base,vec,hp,end in ((a,s,t-s,origin,elbow),(b,t,u-t,elbow,target)):
            out[key]=place(hp,vec.rotation_difference(end-hp).to_matrix())@M.Translation(-base)
        return target
    arm=out['Chest']@point('ArmR')
    p+=5*(1-min(1,guide*2.35+aim*.01))
    grip,shaft,wrist_roll,lead=rod(arm,chest,out['Head']@point('Head'),
        out['Hip']@point('ThighR'),point('ShinR'),xyz(.356+x*.001,1.14+h*.001,.326+z*.001),
        rot(p,y,r),aim)
    staff=place(grip,shaft)@M.Translation((0,0,-.264))
    for sign,side in ((1,'R'),(-1,'L')):
        boot=point('Boot'+side)
        knee=joint('Thigh'+side,'Shin'+side,'Boot'+side,out['Hip']@point('Thigh'+side),boot,xyz(0,0,1))
        out['Boot'+side]=M.Translation(knee-boot)
        shoulder=out['Chest']@point('Arm'+side)
        if side=='R':
            hand=wrist_roll@rot(-3,-8,3)
            end=grip+wrist_roll.to_3x3()@xyz(.058,.001,-.035)
        else:
            hand=rot(-2-guide*43,9+guide*24,16+guide*43)
            end=xyz(-.322+guide*.047,.929+guide*.382,.167+guide*.193)
        wrist=end-hand.to_3x3()@xyz(0,0,.061)
        w=joint('Arm'+side,'Sleeve'+side,'Hand'+side,shoulder,wrist,xyz(sign*.71-(.55*lead if sign>0 else 0),-.79,-.52))
        mid=.5*(point('Index.'+side+'0')+point('Little.'+side+'0'))
        d=(mid-point('Hand'+side)).normalized()
        up=point('Index.'+side+'0')-point('Little.'+side+'0')
        sideways=(-d).cross(up).normalized()
        orth=M((sideways,-d,sideways.cross(-d))).transposed().to_4x4()
        out['Hand'+side]=place(w,hand@orth.inverted())@M.Translation(-point('Hand'+side))
        for j,key in enumerate(('Index','Middle','Ring','Little','Thumb')):
            prev=out['Hand'+side]
            for k in range(2 if j==4 else 3):
                name=key+'.'+side+str(k)
                curl=(69 if k==0 else -21) if j==4 else (17,52,46)[k]
                curl*=1 if side=='R' else .28-.18*finger
                a=hand@rot(0,-sign*curl,0)@hand.inverted()
                prev=out[name]=around(prev@point(name),a)@prev
    return out,staff

def animate(obj,path,sequence,blocking):
    obj.rotation_mode='QUATERNION'
    for f,m in sequence:
        obj.location=m.translation
        q=m.to_quaternion()
        if obj.rotation_quaternion.dot(q)<0:q.negate()
        obj.rotation_quaternion=q
        for key in ('location','rotation_quaternion'):
            obj.keyframe_insert(data_path=key,frame=f)

def timing(obj,blocking):
    a=obj.animation_data
    for curve in a.action.layers[0].strips[0].channelbag(a.action_slot).fcurves:
        for key in curve.keyframe_points:key.interpolation='CONSTANT' if blocking or curve.data_path=='scale' else 'LINEAR'
        curve.update()

def bake(rig,weapons,clips,frames,blocking):
    home={b.name:b.matrix_local.copy() for b in rig.data.bones}
    inv={k:r.inverted() for k,r in home.items()}
    rig.animation_data_clear()
    rig.data.pose_position='POSE'
    for b in rig.pose.bones:b.matrix_basis=M.Identity(4)
    solved=[(frame,*solve(home,sample)) for frame,sample in frames.items()]
    for name in solved[0][1]:
        b=rig.pose.bones[name]
        parent=b.parent
        while parent and parent.name not in solved[0][1]:parent=parent.parent
        def local(v):
            return inv[name]@(v[parent.name].inverted() if parent else M.Identity(4))@v[name]@home[name]
        animate(b,name,[(f,local(v)) for f,v,w in solved],blocking)
    rig.animation_data.action.name='02 • Seeker '+('blocking' if blocking else 'performance')
    timing(rig,blocking)
    for k,(driver,root) in weapons.items():
        driver.animation_data_clear()
        seq=[]
        for i,c in enumerate(clips):
            begin=c['offset']
            active=keys[i]==k
            driver.scale=(1,1,1) if active else (.00001,)*3
            for f in (begin,begin+c['end']):driver.keyframe_insert(data_path='scale',frame=f)
            if active:seq.extend((f,m) for f,v,m in solved if begin<=f<=begin+c['end'])
        animate(driver,k,seq,blocking)
        timing(driver,blocking)
        driver.animation_data.action.name='03 • '+k

keys=['Legendary','StaffFrost3','StaffPoison3','StaffRage3','StaffHeal3','StaffStarter',
      'Common','Rare','Epic','Legendary','StaffFrost3','StaffPoison3','StaffRage3','StaffHeal3']

def load_weapons(scene):
    loaded={}
    for name in dict.fromkeys(keys):
        driver=bpy.data.objects.new('Grip • '+name,None)
        driver.empty_display_size=.04;scene.collection.objects.link(driver)
        if name.startswith('Staff'):
            path=ATELIER/'Library'/name/(name+'.blend')
            with bpy.data.libraries.load(str(path)) as (src,dst):
                dst.objects=[k for k in src.objects if k==name or k.startswith(name+'.')]
            for o in dst.objects:
                scene.collection.objects.link(o)
            root=next(o for o in dst.objects if o.name==name)
            root.parent=driver
        else:
            path=ROOT/'Blender'/'Оружие'/'StaffFire'/'Motion3'/(name+'.blend')
            with bpy.data.libraries.load(str(path)) as (src,dst):
                dst.collections=['StaffFire']
            base=dst.collections[0]
            base.name='Fire • '+name
            scene.collection.children.link(base)
            grip=next(o for o in base.all_objects if o.name.startswith('StaffFire.Grip'))
            root=grip.parent
            root.constraints.clear()
            root.parent_type='OBJECT'
            offset=V((0,0,.264))-grip.location
            for o in base.all_objects:o.animation_data_clear()
            root.parent=driver;root.matrix_parent_inverse=M.Identity(4);root.matrix_basis=M.Translation(offset)
        loaded[name]=(driver,root)
    return loaded


def lookbook(rig,weapons,clips,blocking):
    # Four full-height views of two clips, with a second review from the side.
    from sheet import frozen_mesh
    scene=bpy.context.scene
    action=bpy.data.scenes.new('Контактный лист')
    action.world=bpy.data.worlds.new('Studio • grey')
    action.world.color=(.336,.322,.371)
    action.render.engine='BLENDER_WORKBENCH'
    action.view_settings.view_transform='Standard'
    action.render.resolution_percentage=100
    action.render.resolution_x=1440;action.render.resolution_y=720
    action.render.film_transparent=False
    action.display.render_aa='5'
    sh=action.display.shading
    sh.light='STUDIO';sh.show_specular_highlight=False;sh.color_type='TEXTURE'
    sh.background_type='WORLD';sh.show_cavity=True;sh.cavity_type='WORLD'
    sh.cavity_ridge_factor=.46;sh.cavity_valley_factor=.83;sh.show_object_outline=False
    camera=bpy.data.objects.new('Pose',bpy.data.cameras.new('Pose'))
    camera.location=(0,-8,0)
    camera.rotation_euler.x=math.pi*.5
    camera.data.type='ORTHO';camera.data.ortho_scale=11.2
    action.collection.objects.link(camera);action.camera=camera
    for ix,key in enumerate((9,12) if blocking else (7,11)):
        c=clips[key]
        for j,f in enumerate((10,18,30,34) if blocking else (13,24,29,39)):
            scene.frame_set(c['offset']+f)
            items=[rig,*rig.children_recursive,*weapons[keys[key]][0].children_recursive]
            items=[o for o in items if not o.hide_render and all(not col.hide_render and not col.hide_viewport for col in o.users_collection)]
            mesh,center,width=frozen_mesh(items,c['name']+str(f))
            obj=bpy.data.objects.new(c['name']+str(f),mesh)
            action.collection.objects.link(obj)
            cam=M.Rotation(math.radians(4),4,'X')@M.Rotation(math.radians((-55 if ix else -33) if blocking else (152 if ix else -65)),4,'Z')
            obj.matrix_world=M.Translation(((j-1.5)*2.8,0,(.5-ix)*2.8))@cam@M.Translation((.199,.22,-1.164))
    action.render.image_settings.file_format='PNG'
    action.render.filepath=str(OUT/('Keys.png' if blocking else 'Arcs.png'))
    bpy.ops.render.render(scene=action.name,write_still=True)

def main():
    assert not bpy.data.filepath and bpy.app.background
    sys.path[:0]=[str(HERE),str(ROOT/'Blender'/'База'/'Source'),str(ROOT/'Blender'/'Вылазка'/'Source')]
    from blueprints import DOCS
    for item in DOCS+['Концепт/Пайплайн/Анимация.md','Концепт/Пайплайн/Спецэффекты.md']:
        assert len((ROOT/item).read_text(encoding='utf-8-sig'))>150
    bpy.context.preferences.filepaths.save_version=0
    bpy.context.preferences.filepaths.file_preview_type='NONE'
    bpy.ops.wm.open_mainfile(filepath=str(ATELIER/'Library'/'Seeker'/'Seeker.blend'),load_ui=False,use_scripts=False)
    scene=bpy.context.scene
    rig=bpy.data.objects['Seeker']
    weapons=load_weapons(scene)
    clips,curves=book()
    blocking='blocking' in sys.argv
    frames=sample(clips,curves,blocking)
    bake(rig,weapons,clips,frames,blocking)
    if not blocking:
        data=dict(fps=FPS,channels=FIELDS,clips=clips)
        (ROOT/'Unity'/'Assets'/'Resources'/'Data'/'Gestures.json').write_text(json.dumps(data,separators=(',',':')),encoding='utf8')
    scene.frame_set(clips[9]['offset']+18)
    for a in bpy.context.screen.areas:
        if a.type=='VIEW_3D':
            space=a.spaces.active;space.overlay.show_overlays=False
            space.shading.color_type='TEXTURE'
            region=space.region_3d
            region.view_distance=3.6;region.view_perspective='ORTHO'
            region.view_location=(-.135,-.18,.972)
            region.view_rotation=Q((0,0,1),-.742)@Q((1,0,0),1.405)
    file='Blocking.blend' if blocking else 'Gestures.blend'
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT/file),compress=True,relative_remap=True)
    print('WORKSHOP',file,len(clips),len(frames),flush=True)
    lookbook(rig,weapons,clips,blocking)

if __name__=='__main__':main()
