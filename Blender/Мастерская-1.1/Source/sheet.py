"""Orthographic checks rendered from the evaluated scene, without compositing images."""
from math import radians
import bpy
import numpy as np
from mathutils import Matrix, Vector


def frozen_mesh(parts, view):
    # Evaluate all constraints once. One mesh for all views keeps shape keys and armature transforms intact.
    deps=bpy.context.evaluated_depsgraph_get()
    vertices=[]
    faces=[]
    ids=[]
    uv=[]
    palette={}
    for item in parts:
        if item.type!='MESH':continue
        obj=item.evaluated_get(deps)
        data=obj.data
        data.calc_loop_triangles()
        offset=len(vertices)
        vertices.extend([obj.matrix_world@v.co for v in data.vertices])
        uv0=data.uv_layers.active
        mats=[palette.setdefault(m,len(palette)) for m in data.materials]
        for face in data.loop_triangles:
            faces.append(tuple(offset+x for x in face.vertices))
            ids.append(mats[face.material_index])
            if uv0:uv.extend([tuple(uv0.uv[i].vector) for i in face.loops])
            else:uv.extend([(0.,0.)]*3)
    mesh=bpy.data.meshes.new(view)
    mesh.from_pydata(vertices,[],faces)
    for m in palette:mesh.materials.append(m)
    mesh.polygons.foreach_set('material_index',np.asarray(ids,dtype='i'))
    layer=mesh.uv_layers.new(name='Surface')
    layer.uv.foreach_set('vector',np.asarray(uv,dtype='f').ravel())
    mesh.update()
    cloud=np.array(vertices)
    lower=cloud.min(axis=0)
    upper=cloud.max(axis=0)
    return mesh, Vector((lower+upper)*.5),float(max(upper-lower))


def sheet(parts,path,span=None,res=448):
    # A two-row full length turntable. Bottom row is untextured for reading the silhouettes and soles.
    root=parts[0]
    armatures=[o for o in parts if o.type=='ARMATURE']
    rest=[o.data.pose_position for o in armatures]
    for o in armatures:o.data.pose_position='REST'
    if root.name=='Seeker':
        previous={b.name:b.matrix_basis.copy() for b in root.pose.bones}
        root.data.pose_position='POSE'
        for b in root.pose.bones:b.matrix_basis=Matrix.Identity(4)
        for sign,side in ((1,'L'),(-1,'R')):
            root.pose.bones['Arm'+side].rotation_euler.z=-sign*radians(90)
    bpy.context.view_layer.update()
    mesh,center,width=frozen_mesh(parts,path.stem)
    if root.name=='Seeker':
        for name,value in previous.items():root.pose.bones[name].matrix_basis=value
    for o,p in zip(armatures,rest):o.data.pose_position=p
    bpy.context.view_layer.update()
    scene=bpy.data.scenes.new('Контроль '+root.name)
    s=scene
    s.world=bpy.data.worlds.new('Studio backdrop')
    s.world.color=(.51,.49,.5)
    s.render.engine='BLENDER_WORKBENCH'
    s.view_settings.view_transform='Standard'
    s.render.resolution_percentage=100
    s.render.resolution_x=res*4
    s.render.resolution_y=res*2
    s.render.dither_intensity=0
    s.render.film_transparent=False
    s.display.render_aa='8'
    sh=s.display.shading
    sh.light='STUDIO'
    sh.show_specular_highlight=False
    sh.color_type='TEXTURE'
    sh.background_type='WORLD'
    sh.show_cavity=True
    sh.cavity_type='WORLD'
    sh.cavity_ridge_factor=.46
    sh.cavity_valley_factor=.83
    sh.show_object_outline=False
    clay=bpy.data.materials.new('Clay')
    clay.diffuse_color=(.4,.32,.27,1)
    pitch=span or round(width*1.14,3)
    for i,(angle,elevation) in enumerate([(0,0),(180,0),(-90,0),(38,9),(0,0),(140,20),(25,-60),(-32,62)]):
        view=bpy.data.objects.new('Pose '+str(i),mesh)
        col=i%4
        row=i//4
        s.collection.objects.link(view)
        rot=Matrix.Rotation(radians(elevation),4,'X')@Matrix.Rotation(radians(-angle),4,'Z')
        view.matrix_world=Matrix.Translation(((col-1.5)*pitch,0,(.5-row)*pitch))@rot@Matrix.Translation(-center)
        if row:
            for slot in view.material_slots:
                slot.link='OBJECT'
                slot.material=clay
    camera=bpy.data.objects.new('Camera',bpy.data.cameras.new('Review lens'))
    camera.location=(0,-pitch*3,0)
    camera.rotation_euler.x=radians(90)
    camera.data.type='ORTHO'
    camera.data.ortho_scale=pitch*4
    s.collection.objects.link(camera)
    s.camera=camera
    s.render.image_settings.file_format='PNG'
    s.render.filepath=str(path)
    result=bpy.ops.render.render(scene=s.name,write_still=True)
    assert 'FINISHED' in result and path.stat().st_size>10000,path
    return pitch
