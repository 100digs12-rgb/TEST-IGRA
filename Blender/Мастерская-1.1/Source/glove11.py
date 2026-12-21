"""Rest-pose cutting pattern for gloves. All rings remain on the existing knuckle pivots."""
from math import sin,cos,pi,copysign
from mathutils import Vector
from cut import Cut

def power(d,k):
    return copysign(abs(d)**k,d)

def rows(obj,n=12):
    pts=[obj.matrix_world@v.co for v in obj.data.vertices]
    return [pts[i:i+n] for i in range(0,len(pts),n)]

def put(obj,grid):
    inverse=obj.matrix_world.inverted()
    indices=(v for row in grid for v in row)
    for v,p in zip(obj.data.vertices,indices,strict=True):v.co=inverse@p
    obj.data.update()

def digit(obj,end,thumb):
    grid=rows(obj)
    means=[sum(r,Vector())/12 for r in grid]
    axis=(means[-1]-means[0]).normalized()
    for j,r in enumerate(grid):
        center=means[j]
        u=(r[0]-center)
        v=(r[3]-center)
        radius=(1.017,.956,.804,.485)[j] if end else (.965,.994,1.011,1.018,.967,.92)[j]
        exp=(.56,.63,.74,.91)[j] if end else (.641,.538,.542,.537,.596,.648)[j]
        if end:center+=axis*(.00036,.00067,.0029,.00428)[j]
        # Raise the cushion slightly on the long pad. A tapered pad at the
        # joint keeps the finger closed without creating a blunt box.
        for k in range(12):
            q=2*pi*k/12
            adjusted=u*power(cos(q),exp)+v*power(sin(q),exp)
            if thumb:adjusted*=1.061
            r[k]=center+adjusted*radius
    put(obj,grid)

def fit_glove(rig,obj,at):
    for sign,side in ((1,'L'),(-1,'R')):
        palm=obj['Glove • palm.'+side]
        # Keep a convex hand back and hollow the centre of the gripping palm.
        grid=rows(palm,16)
        for j,r in enumerate(grid):
            for p in r:
                rel=p.x*sign-.164286
                if rel<0:
                    p.x+=sign*min(.0115,-rel*.25)*(.0,.08,.54,.91,1,.846)[j]
        put(palm,grid)
        for name in ('Thumb','Index','Middle','Ring','Little'):
            tip=1 if name=='Thumb' else 2
            key=name+'.'+side
            for j in range(tip+1):
                glove=obj['Glove.'+key+str(j)]
                digit(glove,False,name=='Thumb')
                if j==tip:digit(obj['Cap.'+key+str(j)],True,name=='Thumb')
                # A rolled seam at the first articulation, sloping to the open palm.
                if j==0:
                    line=Cut('Binding • '+key)
                    pad=rows(glove)
                    loop=[a.lerp(b,.816) for a,b in zip(pad[2],pad[3])]
                    origin=sum(loop,Vector())/len(loop)
                    line.tube([p.lerp(origin,.003) for p in loop],.00095,'Plum',4,True)
                    line.attach(glove,rig,key+'0')
        guard=obj['Glove • guard.'+side]
        back=Cut('Basting • '+side)
        for direction in (-1,1):
            # Lower welt tapered towards the base of the four fingers.
            back.tube([at(sign*x,y,d*direction) for x,y,d in [
                (53.21,278.7,7.3),(54.14,281,10.06),(54.27,285.2,11.44),
                (53.96,289.76,11.62),(53.54,292.71,10.01),(52.47,294.32,7.02)]],
                .0018,'Strap',5)
            for x,y,d in ((53.89,281.68,10.48),(54.19,284.3,11.13),(54.14,286.92,11.34),
                          (53.94,289.32,11.36),(53.63,291.72,10.81)):
                back.tube([at(sign*(x+.094),y-.658,d*direction),at(sign*(x+.29),y+.77,d*direction)],
                          .00102,'Piping',4)
        back.attach(guard,rig,'Hand'+side)
        wrist=obj['Gauntlet.'+side]
        # The cinch, hardware and edge loops should turn together. Mixing the
        # hand into the stiff cuff used to shear one edge as the wrist twisted.
        def rigid(ob):
            if ob.parent_type!='OBJECT':return
            for v in ob.vertex_groups:v.remove(range(len(ob.data.vertices)))
            joint=ob.vertex_groups.get('Sleeve'+side) or ob.vertex_groups.new(name='Sleeve'+side)
            joint.add(list(range(len(ob.data.vertices))),1,'REPLACE')
        rigid(wrist)
        rigid(obj['Guard • inset'+('' if side=='L' else '.001')])
        cuff=Cut('Welt • '+side)
        loops=rows(wrist,20)
        for r in (1,4):
            edge=loops[r]
            cuff.tube(edge,.00262,'Trim',6,True)
            under=loops[2 if r==1 else 3]
            underline=[a.lerp(b,.896) for a,b in zip(edge,under)]
            cuff.tube(underline,.00108,'Strap',4,True)
            mid=sum(underline,Vector())/20
            for a,b in zip(underline,underline[1:]+underline[:1]):
                t=a.lerp(b,.19);e=a.lerp(b,.812)
                cuff.tube([t.lerp(mid,-.006),e.lerp(mid,-.006)],.00093,'Piping',4)
        cuff.attach(wrist,rig,'Sleeve'+side)
        # Recut the folds towards the cinch; end rings remain shared with the upper sleeve.
        sleeve=obj['Sleeve • forearm.'+side]
        cloth=rows(sleeve,16)
        for j,strength in enumerate((0,.023,.047,.061,.16,.152,.176,.039,0)):
            ring=cloth[j]
            center=sum(ring,Vector())/16
            for k,p in enumerate(ring):
                a=k*pi/8
                fold=(.76*sin(a*3+1.317*j)+.34*sin(a*5+.68*j))*strength
                p.x+=fold*(p.x-center.x)
                p.y+=fold*(p.y-center.y)
                p.z+=.039*strength*sin(3*a+1.213*j)
        put(sleeve,cloth)
        shoulder=obj['Sleeve • deltoid.'+side]
        grid=rows(shoulder,16)
        for j in (6,7):
            ring=grid[j]
            center=sum(ring,Vector())/16
            for k,p in enumerate(ring):
                a=k*pi/8
                fold=.075*sin(3*a+j*1.41)+.043*sin(5*a-.86*j)
                p.x+=fold*(p.x-center.x)
                p.y+=fold*(p.y-center.y)
                p.z+=.003*sin(a*2+1.52*j)
        put(shoulder,grid)
