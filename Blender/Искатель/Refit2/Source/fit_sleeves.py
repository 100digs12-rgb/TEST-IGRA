# Shift the entire assembled sleeve pattern, including finger pivots and rigid guards.
# Per-vertex arm weights are still evaluated in pattern coordinates in anatomy.py.
for i,s in SIDES:
    offset=Vector((i*ARM_X,0,-ARM_Y))/PX
    chain={'Arm'+s,'Sleeve'+s,'Hand'+s}
    chain.update(k for k in bones if any(k.startswith(d+'.'+s) for d in DIGITS))
    for k in chain:
        a,b,parent,category=bones[k]
        bones[k]=(a+offset,b+offset,parent,category)
    for o,k,w,p in objects:
        if k in chain:
            o.data.transform(Matrix.Translation(offset),shape_keys=True)
            o.data.update()
