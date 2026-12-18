"""Native Blender light rig. The editable scene and the sandbox share light coordinates."""
from game.data import read
from models.building import sources
from models.form import collection,node
from models.surface import linear
from math import sin,cos
import bpy
C=read('lighting')
def sources_data():
    for k,(p,r,s) in enumerate(sources()):
        x,y,z=p
        offset=C['lamps']['offset']
        yield ['Lantern.%02d'%k,x+sin(r)*offset,y-cos(r)*offset,z,*C['lamps']['hall' if z>0 else 'below']]
    yield from C['points']

def setup_lights(scene):
    c=collection('80 • Свет')
    for typ,lights in [('POINT',sources_data()),('AREA',C['areas'])]:
        for name,x,y,z,power,color,size in lights:
            data=bpy.data.lights.new('Light.'+name,typ)
            data.energy=power
            data.color=linear(color)
            if typ=='POINT':data.shadow_soft_size=size
            else:data.shape='DISK';data.size=size
            node('Light.'+name,data,c,at=(x,y,z))
    scene.world.use_nodes=True
    bg=next(n for n in scene.world.node_tree.nodes if n.type=='BACKGROUND')
    bg.inputs[0].default_value=(*linear(C['env']),1)
    bg.inputs[1].default_value=C['ambient']
    scene.render.engine='CYCLES'
    scene.cycles.samples=10
    scene.cycles.max_bounces=3
    scene.cycles.diffuse_bounces=1
    scene.cycles.use_denoising=True
    scene.view_settings.view_transform='AgX'
    scene.view_settings.look='AgX - Medium High Contrast'
    scene.view_settings.exposure=-.31
    tree=bpy.data.node_groups.new('База • оптика','CompositorNodeTree')
    scene.compositing_node_group=tree
    tree.interface.new_socket(name='Image',in_out='OUTPUT',socket_type='NodeSocketColor')
    src=tree.nodes.new('CompositorNodeRLayers')
    glow=tree.nodes.new('CompositorNodeGlare')
    glow.inputs['Type'].default_value='Fog Glow'
    glow.inputs['Quality'].default_value='Medium'
    for k,v in [('Threshold',C['glare_threshold']),('Strength',C['glare_strength']),('Size',.6)]:
        if glow.inputs.get(k):glow.inputs[k].default_value=v
    out=tree.nodes.new('NodeGroupOutput')
    src.location=(-340,0);glow.location=(0,0);out.location=(355,0)
    tree.links.new(src.outputs[0],glow.inputs[0]);tree.links.new(glow.outputs[0],out.inputs[0])
