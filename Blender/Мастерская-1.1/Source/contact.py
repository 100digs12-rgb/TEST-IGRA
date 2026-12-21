"""Find disconnected detail solids in bind space. Surface distances are measured in metres."""
import bpy
import bmesh
from mathutils.bvhtree import BVHTree


def audit(parts,detail):
    all_vertices=[]
    all_faces=[]
    deps=bpy.context.evaluated_depsgraph_get()
    for part in parts:
        if part.type!='MESH' or part in detail:continue
        obj=part.evaluated_get(deps)
        offset=len(all_vertices)
        all_vertices.extend([obj.matrix_world@v.co for v in obj.data.vertices])
        all_faces.extend([[j+offset for j in p.vertices] for p in obj.data.polygons])
    tree=BVHTree.FromPolygons(all_vertices,all_faces)
    report=[]
    for part in detail:
        if part.type!='MESH':continue
        obj=part.evaluated_get(deps)
        b=bmesh.new()
        b.from_mesh(obj.data)
        seen=set()
        for v in b.verts:
            if v in seen:continue
            chunk=[v]
            seen.add(v)
            for x in chunk:
                for e in x.link_edges:
                    next_v=e.other_vert(x)
                    if next_v not in seen:
                        seen.add(next_v)
                        chunk.append(next_v)
            points=[obj.matrix_world@x.co for x in chunk]
            center=sum(points[1:],points[0].copy())/len(points)
            dist=min(tree.find_nearest(p)[-1] for p in points+[center])
            report.append({'detail':part.name,'distance_mm':round(1000*dist,2),'at_m':[round(k,4) for k in center]})
        b.free()
    return sorted(report,key=lambda q:-q['distance_mm'])
