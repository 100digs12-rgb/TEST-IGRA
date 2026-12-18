import bpy
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
r=bpy.data.objects['Seeker']
s=bpy.context.scene
a=r.pose.bones
r.animation_data.action=None
for b in a:b.matrix_basis=Matrix.Identity(4)
for bone,tip in [('Arm','Sleeve'),('Leg','Shin')]:
    k=bone+'L'
    target=a['IK.'+k]
    target.location=Vector((.04,-.08,.12))
    r['IK_'+k]=1.
    for angle in (-1.57,1.57,0,3.14159):
        a[tip+'L'].rotation_euler.x=.25 if bone=='Leg' else -.25
        a[tip+'L'].constraints[0].pole_angle=angle
        r.update_tag()
        bpy.context.view_layer.update()
        print(k,angle,(a[tip+'L'].tail-target.head).length,[round(z,3) for z in a[tip+'L'].head])
    r['IK_'+k]=0.
r.animation_data.action=bpy.data.actions['01 Idle']
s.frame_set(1)
g=bpy.context.evaluated_depsgraph_get()
def tree(ob):
    o=ob.evaluated_get(g)
    return BVHTree.FromPolygons([o.matrix_world@v.co for v in o.data.vertices],[list(f.vertices) for f in o.data.polygons])
obs=list(s.objects)
face=tree(s.objects['Face'])
for o in obs:
    if o.type!='MESH' or not ('tooth' in o.name or 'Очки' in o.users_collection[0].name or 'Капюшон' in o.users_collection[0].name):continue
    hits=face.overlap(tree(o))
    if hits:print(o.name,len(hits),sorted(set(i for i,j in hits))[:15])
