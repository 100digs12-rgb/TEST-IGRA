"""Create the editable model scene in an empty Blender batch process."""
import bpy
from mathutils import Vector
from pathlib import Path
D=Path(__file__).parent
assert bpy.app.background and not bpy.data.filepath
assert not (D/'Искатель.blend').exists()
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
s.name='Искатель'
with bpy.data.libraries.load(str(D/'Character.blend')) as (src,dst):
    dst.collections=src.collections
    dst.actions=src.actions
c=dst.collections[0]
c.name='Искатель • базовый костюм'
s.collection.children.link(c)
c.instance_offset=(0,0,0)
rig=c.objects['Seeker']
rig.location=(0,0,0)
for act in dst.actions:act.use_fake_user=True
assert len(dst.actions)==5 and len(rig.pose.bones)==15
assert all(x.packed_file for x in bpy.data.images if x.type=='IMAGE')
s.world=bpy.data.worlds.new('Paper')
s.world.color=(.763,.728,.736)
s.render.engine='BLENDER_WORKBENCH'
s.view_settings.view_transform='Standard'
s.render.resolution_x=960
s.render.resolution_y=1180
s.render.resolution_percentage=100
s.render.fps=48
s.frame_start=1
s.frame_end=49
s.render.image_settings.file_format='PNG'
cam=bpy.data.objects.new('Портрет',bpy.data.cameras.new('Портрет'))
s.collection.objects.link(cam)
s.camera=cam
cam.data.type='ORTHO'
cam.data.ortho_scale=2.08
target=Vector((0,0,.922))
cam.location=(1.74,-4.8,1.37)
cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
def colors(settings):
    settings.light='FLAT'
    settings.color_type='TEXTURE'
    settings.show_cavity=False
    settings.show_specular_highlight=False
    settings.background_type='WORLD'
colors(s.display.shading)
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type!='VIEW_3D':continue
        sp=area.spaces.active
        sp.overlay.show_overlays=False
        sp.show_gizmo=False
        sp.shading.type='SOLID'
        colors(sp.shading)
        view=sp.region_3d
        view.view_perspective='ORTHO'
        view.view_rotation=cam.rotation_euler.to_quaternion()
        view.view_location=target
        view.view_distance=2.22
bpy.context.view_layer.objects.active=rig
rig.select_set(True)
bpy.context.view_layer.update()
s.render.filepath='//portrait.png'
bpy.ops.wm.save_as_mainfile(filepath=str(D/'Искатель.blend'),compress=True)
bpy.ops.render.render(write_still=True)
