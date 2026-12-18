# Bake local contact shading into the authored texture atlas, in bind space.
from mathutils.bvhtree import BVHTree
def ambient():
    points=[];polys=[]
    visible=[o for o,b,w,p in objects if o.users_collection[0]!=groups['Тело']]
    for o in visible:
        n=len(points)
        points.extend(v.co.copy() for v in o.data.vertices)
        polys.extend([n+i for i in f.vertices] for f in o.data.polygons)
    tree=BVHTree.FromPolygons(points,polys)
    rays=[Vector((cos(t*2.4)*.88,sin(t*2.4)*.88,z)).normalized() for t,z in enumerate([.9,.37,.5,1.3,.46,.88,.25,1.8])]
    for o in visible:
        if o.name.startswith(('Glove.','Phalanx','Eye','Pupil','Iris','Cap.','Lock','Tongue','Flex.','Slide','Ringlet','Rivet','Flash')):continue
        layer=o.data.uv_layers[0]
        panels={}
        adjacent=defaultdict(list)
        for f in o.data.polygons:
            mat=o.data.materials[f.material_index].name
            if mat in {'Ink','Iris','Snow','Pearl','Smile','Lip','Tongue','Nose','Hair','Curl','Freckle','Lock','Complexion','Raven','Lip','Pewter','Steel','Brass'}:continue
            if f.normal.length<.05:continue
            normal=f.normal
            transform=normal.to_track_quat('Z','Y')
            center=f.center+normal*.002
            length=.042 if mat=='Skin' else .083
            hits=[tree.ray_cast(center,transform@r,length)[3] for r in rays]
            occlusion=sum(1-q/length for q in hits if q is not None)/8
            if mat in ('Team','Tint','Aqua','Deep'):continue
            row=int(8*layer.data[f.loop_start].uv.y)
            panels[f.index]=row, max(0,row-(2 if mat=='Skin' else CONTACT_DEPTH)*occlusion)
            for edge in f.edge_keys:adjacent[edge].append(f.index)
        # Share only the baked lighting, never the material or the normals.
        # Respect breaks at seams, tight folds and hard corners.
        for i,(row,value) in panels.items():
            face=o.data.polygons[i]
            avg=0
            weight=0
            for edge in face.edge_keys:
                for j in adjacent[edge]:
                    if j==i:continue
                    fac=max(0,face.normal.dot(o.data.polygons[j].normal))**2
                    avg+=fac*panels[j][1]
                    weight+=fac
            if weight:
                value=mix(value,avg/weight,SHADING_BLEND*min(1,weight))
            offset=(round(value)-row)/8
            if offset:
                for index in face.loop_indices:layer.data[index].uv.y+=offset
        o.data.update()
ambient()
