for i,s in SIDES:
    for label,offset,tip in [('Arm',-60,'Sleeve'),('Leg',65,'Shin')]:
        end=bones[tip+s][1]
        pole=bones[tip+s][0]+Vector((0,-offset/PX,0))
        bone('IK.'+label+s,point(end),'',category='IK')
        bone('Pole.'+label+s,point(pole),'',category='IK')
bpy.context.view_layer.objects.active=rig
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
collections={}
for name,(p,q,parent,category) in bones.items():
    eb=rig.data.edit_bones.new(name);eb.head=p;eb.tail=q
    if category not in collections:collections[category]=rig.data.collections.new(category)
    collections[category].assign(eb)
    eb.use_deform=category!='IK'
for name,(p,q,parent,category) in bones.items():
    if parent:rig.data.edit_bones[name].parent=rig.data.edit_bones[parent]
bpy.ops.object.mode_set(mode='OBJECT')
pb=rig.pose.bones
for b in pb:b.rotation_mode='ZYX' if b.name in ('ArmL','ArmR') else 'XYZ'
for k in BLENDS:
    pb['Face'][k]=0.
    pb['Face'].id_properties_ui(k).update(min=-1. if k in ['Upper','Lower'] else 0.,max=1.)
for ob,key,ctl in morphs:
    drive(ob.data.shape_keys.key_blocks[key],'value','pose.bones["Face"]["'+ctl+'"]')
for b,j,channel,mult in [('Jaw',0,'JawOpen',.32),('Tongue',0,'TongueUp',.51),('Tongue',1,'TongueOut',-8/PX)]:
    drive(pb[b],'location' if channel=='TongueOut' else 'rotation_euler','pose.bones["Face"]["'+channel+'"]',mult,j)
for i,s in SIDES:
    for label,end in [('Arm','Sleeve'),('Leg','Shin')]:
        name=label+s
        rig['IK_'+name]=0.
        rig.id_properties_ui('IK_'+name).update(min=0.,max=1.)
        k=pb[end+s].constraints.new('IK')
        k.name='IK / FK'
        k.target=rig;k.subtarget='IK.'+name;k.chain_count=2;k.use_stretch=False
        k.pole_target=rig;k.pole_subtarget='Pole.'+name
        k.pole_angle=-pi/2 if label=='Leg' else pi/2
        drive(k,'influence','["IK_'+name+'"]')
    b=pb['Brow'+s]
    for attr,idx,expr in [('location',2,'0.022*a-0.006*f'),('rotation_euler',1,str(i)+'*(-.16*f+.42*a)')]:
        drv=b.driver_add(attr,idx).driver
        for ns,path in [('a','Brow'+s),('f','Frown')]:
            v=drv.variables.new();v.name=ns;v.targets[0].id=rig;v.targets[0].data_path='pose.bones["Face"]["'+path+'"]'
        drv.expression=expr
# Bind soft parts in armature space, rigid inserts about their actual attachment point.
for o,b,weights,pivot in objects:
    o.parent=rig
    if not weights:
        origin=pos(*pivot) if pivot else sum((v.co for v in o.data.vertices),Vector())/len(o.data.vertices)
        o.data.transform(Matrix.Translation(-origin),shape_keys=True)
        o.parent_type='BONE';o.parent_bone=b
        o.matrix_parent_inverse=(rig.data.bones[b].matrix_local@Matrix.Translation((0,rig.data.bones[b].length,0))).inverted()
        o.location=origin
    else:
        for v in o.data.vertices:
            for name,w in weights(*point(v.co)).items():
                if w>0:
                    g=o.vertex_groups.get(name) or o.vertex_groups.new(name=name)
                    g.add([v.index],w,'REPLACE')
        mod=o.modifiers.new('Skin weights','ARMATURE');mod.object=rig;mod.use_deform_preserve_volume=True
# Stitch only the perimeter. The centre of each pocket retains thickness
# and follows the original hip/thigh blend as the cloth stretches.
for _,side in SIDES:
    pocket=bpy.data.objects['Back pocket.'+side]
    hem=pocket.vertex_groups.new(name='Hem')
    hem.add([k for k in range(81) if k%9 in (0,8) or k//9 in (0,8)],1,'REPLACE')
    stitch=pocket.modifiers.new('Stitch to seat','SHRINKWRAP')
    stitch.target=seat
    stitch.vertex_group=hem.name
    stitch.wrap_method='NEAREST_SURFACEPOINT'
    stitch.offset=0
# Non-destructive cutaway for fully clothed body segments. Keep the rigged
# skin in the asset so it can be inspected with the garment removed.
covered=group(groups['Тело'],'Под комбинезоном')
for o in list(groups['Тело'].objects):
    if o.name.startswith(('Trunk','Humerus.','Forearm.','Femur.','Calf.','Patella.')):
        covered.objects.link(o)
        groups['Тело'].objects.unlink(o)
covered.hide_viewport=covered.hide_render=True
# Wire control geometry is kept in its own hidden collection.
def widget(name,n):
    m=bpy.data.meshes.new(name)
    m.from_pydata([(cos(2*pi*j/n),0,sin(2*pi*j/n)) for j in range(n)],[(j,(j+1)%n) for j in range(n)],[])
    obj=node_object(name,m,groups['Контроллеры']);obj.hide_render=True;obj.hide_set(True)
    return obj
diamond=widget('Diamond',4);ring=widget('Dial',24)
for k,(_,_,_,cat) in bones.items():
    b=pb[k]
    if cat not in ['Body','Digits']:
        b.custom_shape=diamond if cat=='IK' else ring
        size=.062 if cat=='IK' else .026
        b.use_custom_shape_bone_size=False;b.custom_shape_scale_xyz=(size,)*3
        b.bone.color.palette={'IK':'THEME04','Expression':'THEME03','Equipment':'THEME09','Follow':'THEME02'}[cat]
groups['Контроллеры'].hide_render=True
bpy.context.view_layer.update()
