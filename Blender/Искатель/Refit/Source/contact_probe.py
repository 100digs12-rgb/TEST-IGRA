"""Locate contacts near the silhouette without saving files or changing the authored clips."""
from mathutils.bvhtree import BVHTree
def run_probe():
    def tree(o):
        ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get())
        return BVHTree.FromPolygons([ev.matrix_world@v.co for v in ev.data.vertices],[tuple(f.vertices) for f in ev.data.polygons])
    for mode,frames in [(0,[1]),(2,[4,25,34]),(3,[18,22,25,31,34,40,49]),(4,[12,25,26,27,28,29]),(5,[31,91,157,163])]:
        for f in frames:
            t=(f-1)/24 if mode!=2 else (f-1)/39*4/2.45
            set_pose(mode,t)
            tests=[(('Glove.','Flex.','Cap.','Thenar.','Pouch • utility','Pouch piping','Pocket tab','Pocket lock'),('Leg •','Pouch • cargo.')), (('Boot • quarter.',),('Leg • calf.',)),(('Bare foot.',),('Boot • quarter.','Outsole.'))] if mode!=5 else [(('Face',),('Upper tooth','Lower tooth'))]
            for ga,gb in tests:
                targets={o.name:tree(o) for o,b,w,p in objects if o.name.startswith(gb)}
                for o,b,w,p in objects:
                    if not o.name.startswith(ga) or b.startswith(('Pocket','FlapPocket')):continue
                    a=tree(o)
                    for n,targ in targets.items():
                        hits=a.overlap(targ)
                        if mode==5:hits=[q for q in hits if q[0]<666]
                        if hits: print('contact',mode,f,o.name,n,len(hits),sorted(set(x[0] for x in hits))[:6])
run_probe()
