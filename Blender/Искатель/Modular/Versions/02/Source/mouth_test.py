import bpy
from mathutils.bvhtree import BVHTree
sc=bpy.context.scene
rig=sc.objects['Seeker']
rig.animation_data.action=bpy.data.actions['06 Face']
for ix,m in enumerate(sc.timeline_markers):
    sc.frame_set(m.frame)
    graph=bpy.context.evaluated_depsgraph_get()
    def tree(o):
        ob=o.evaluated_get(graph)
        return BVHTree.FromPolygons([ob.matrix_world@v.co for v in ob.data.vertices],[list(f.vertices) for f in ob.data.polygons])
    face=tree(sc.objects['Face'])
    teeth=[o for o in sc.objects if 'tooth' in o.name]
    hits=[(o.name[0]+o.name[-1],i) for o in teeth for i,j in face.overlap(tree(o)) if i<666]
    print(m.name,len(hits),sorted(set(i for i,j in hits)),sorted(set(j for i,j in hits))[:15])
