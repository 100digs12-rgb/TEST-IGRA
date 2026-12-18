"""Run in background on the saved Refit3 character. PNG preview only. Never save the modified Blender session."""
from pathlib import Path
import bpy, json, math
from mathutils import Vector
src=Path(__file__).resolve().parent
cfg=json.loads((src/'light.json').read_text(encoding='utf8'))
sc=bpy.context.scene
rig=sc.objects['Seeker']
assert bpy.app.background and Path(bpy.data.filepath).resolve()==(src.parent/'Искатель.blend').resolve()
assert 'SoftLight' not in rig
rig['SoftLight']=cfg['amount']
rig.id_properties_ui('SoftLight').update(min=0.,max=1.,description='Сила цветных краёв и полутонов')
group=bpy.data.node_groups.new('Искатель • Свет','ShaderNodeTree')
for name,typ in [('Краска','Color'),('Край','Float'),('Блик','Float')]:
    group.interface.new_socket(name=name,in_out='INPUT',socket_type='NodeSocket'+typ)
group.interface.new_socket(name='Свет',in_out='OUTPUT',socket_type='NodeSocketShader')
def node(tree,kind,label,x,y):
    t=tree.nodes.new(kind)
    t.label=label
    t.location=(x,y)
    return t
def put(tree,sock,v):
    if isinstance(v,bpy.types.NodeSocket):tree.links.new(v,sock)
    else:sock.default_value=v
def operation(kind,op,label,x,y,pairs):
    n=node(group,'ShaderNode'+kind,label,x,y)
    if kind=='MixRGB':
        n.blend_type=op
    else:n.operation=op
    for k,v in enumerate(pairs):put(group,n.inputs[k],v)
    return n.outputs[1 if op=='DOT_PRODUCT' else 0]
def ramp(inp,stops,label,x,y):
    n=node(group,'ShaderNodeValToRGB',label,x,y)
    put(group,n.inputs[0],inp)
    for j,(at,col) in enumerate(stops):
        p=n.color_ramp.elements[j] if j<2 else n.color_ramp.elements.new(at)
        p.position=at
        p.color=(*col,1)
    return n.outputs[0]
def dot(label,x,y,direction):
    return operation('VectorMath','DOT_PRODUCT',label,x,y,[normal,Vector(direction).normalized()])
def mul(label,x,y,a,b):
    return operation('Math','MULTIPLY',label,x,y,[a,b])
def control(sock,key,k=None,source=None):
    f=sock.driver_add('default_value') if k is None else sock.driver_add('default_value',k)
    drv=f.driver
    var=drv.variables.new()
    var.name='amount'
    if source:var.targets[0].id_type="MATERIAL"
    var.targets[0].id=source or rig
    var.targets[0].data_path=key
    drv.expression='amount'
inputs=node(group,'NodeGroupInput','От материала',-430,740).outputs
knob=node(group,'ShaderNodeValue','Сила на скелете',760,740).outputs[0]
control(knob,'["SoftLight"]')
geo=node(group,'ShaderNodeNewGeometry','Нормаль грани',-1390,170)
view=node(group,'ShaderNodeVectorTransform','Камера',-1190,170)
view.vector_type='NORMAL'
view.convert_from='WORLD'
view.convert_to='CAMERA'
put(group,view.inputs[0],geo.outputs['Normal'])
normal=view.outputs[0]
components=node(group,'ShaderNodeSeparateXYZ','Край силуэта',-980,0)
put(group,components.inputs[0],normal)
key=dot('Тёплый свет',-970,320,cfg['key'])
tone=ramp(key,cfg['tones'],'Полутон',-720,390)
side=operation('Math','ABSOLUTE','Боковые грани',-740,-120,[components.outputs['X']])
forward=operation('Math','ABSOLUTE','Фронтальная проекция',-795,60,[components.outputs['Z']])
grazing=operation('Math','SUBTRACT','Скользящий угол',-620,60,[1.,forward])
falloff=operation('Math','POWER','Ширина края',-510,40,[grazing,cfg['edge_power']])
side_mask=mul('Защита плоских участков',-310,20,side,falloff)
edge=mul('Материал края',-80,20,side_mask,inputs['Край'])
color=operation('MixRGB','MIX','Розовый и голубой',100,-150,[components.outputs['X'],(*cfg['left'],1),(*cfg['right'],1)])
shine=dot('Угол блика',-970,-380,cfg['shine'])
lobe=operation('Math','MAXIMUM','Только светлая сторона',-725,-380,[0.,shine])
spec=operation('Math','POWER','Узкий блик',-530,-380,[lobe,cfg['gloss_power']])
strength=mul('Блеск материала',320,-340,spec,inputs['Блик'])
base=operation('MixRGB','MULTIPLY','Объём',0,440,[1.,inputs['Краска'],tone])
lit=operation('MixRGB','ADD','Отсвет',330,430,[edge,base,color])
final=operation('MixRGB','ADD','Фурнитура и линзы',560,430,[strength,lit,(.84,.93,1.,1)])
blend=operation('MixRGB','MIX','Общая сила',950,430,[knob,inputs['Краска'],final])
emit=node(group,'ShaderNodeEmission','Цвет без внешних ламп',1170,430)
put(group,emit.inputs[0],blend)
out=node(group,'NodeGroupOutput','Результат',1390,430)
put(group,out.inputs[0],emit.outputs[0])
materials={m for o in sc.objects if o.type=='MESH' and o.parent==rig for m in o.data.materials if m}
for m in materials:
    tree=m.node_tree
    output=next(n for n in tree.nodes if n.type=='OUTPUT_MATERIAL')
    old=output.inputs['Surface'].links[0].from_node
    base=old.inputs['Base Color']
    n=node(tree,'ShaderNodeGroup','Лёгкое затенение',-100,450)
    n.node_tree=group
    n.width=220
    output.location=(240,450)
    old.location=(-90,120)
    if base.is_linked:
        col=base.links[0].from_socket
        put(tree,n.inputs[0],col)
        tree.nodes.active=col.node
    else:
        # Keep the existing colour driver on the original shader and share its value.
        for k in range(3):
            control(n.inputs[0],f'diffuse_color[{k}]',k,m)
    edge,shine=cfg['default']
    for rule in cfg['rules']:
        if m.name in rule['names']:edge,shine=rule['value']
    n.inputs[1].default_value=edge
    n.inputs[2].default_value=shine
    tree.links.new(n.outputs[0],output.inputs['Surface'])
sc.render.engine='CYCLES'
sc.cycles.device='CPU'
sc.cycles.samples=cfg['samples']
sc.cycles.preview_samples=3
sc.cycles.use_denoising=False
sc.cycles.use_preview_denoising=False
sc.cycles.max_bounces=0
sc.cycles.use_adaptive_sampling=False
sc.render.image_settings.file_format='PNG'
sc.render.resolution_percentage=100
sc.camera.data.type='ORTHO'
sc.render.resolution_x=740
sc.render.resolution_y=860
world=sc.world
world.use_nodes=True
world.node_tree.nodes.get('Background').inputs[0].default_value=(.655,.632,.644,1)
def render(label,frame,angle,amount,scale=2.06,aim=.924):
    rig['SoftLight']=amount
    rig.update_tag()
    sc.frame_set(frame)
    target=Vector((0,0,aim))
    sc.camera.location=target+Vector((5*math.sin(angle),-5*math.cos(angle),.35))
    sc.camera.rotation_euler=(target-sc.camera.location).to_track_quat('-Z','Y').to_euler()
    sc.camera.data.ortho_scale=scale
    bpy.context.view_layer.update()
    assert abs(knob.default_value-amount)<.001
    assert all(f.driver.is_valid for m in materials if m.node_tree.animation_data for f in m.node_tree.animation_data.drivers)
    sc.render.filepath=str(src/(label+'.png'))
    bpy.ops.render.render(write_still=True)
print('SHADERS',len(materials),flush=True)
render('Light',1,.29,cfg['amount'])
