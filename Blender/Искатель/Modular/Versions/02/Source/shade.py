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
            darken=round((2 if mat=='Skin' else 4.1)*occlusion)
            if not darken:continue
            if mat in ('Team','Tint','Aqua'):
                if mat=='Team' and darken>=2:
                    if o.data.materials.find('Tint')==-1:o.data.materials.append(materials['Tint'])
                    f.material_index=o.data.materials.find('Tint')
                continue
            row=int(8*layer.data[f.loop_start].uv.y)
            amount=min(row,darken)/8
            for index in f.loop_indices:layer.data[index].uv.y-=amount
        o.data.update()
ambient()
