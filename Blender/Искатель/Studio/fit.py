"""Fit the protagonist to the project turnaround. Dimensions in sheet pixels and metres."""
import bpy,math,sys
from pathlib import Path
from math import cos,sin,pi,sqrt
from mathutils import Vector,Matrix
from collections import defaultdict
D=Path(__file__).parent
S=bpy.context.scene
rig=S.objects['Seeker']
assert Path(bpy.data.filepath).name=='Base.blend'
folder=D.parents[2]/'Концепт'/'ТЕСТ-Игра'/'Референсы'/'Скины'
def atlas(name):
    img=bpy.data.images.load(str(folder/(name+'.png')))
    img.pack()
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    nodes=m.node_tree.nodes
    tex=nodes.new('ShaderNodeTexImage')
    tex.image=img
    tex.interpolation='Linear'
    nodes.active=tex
    bs=next(n for n in nodes if n.type=='BSDF_PRINCIPLED')
    m.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
    bs.inputs['Roughness'].default_value=.8
    print(name,tuple(img.size))
    return m,tuple(img.size)
pages=[atlas('Искатель-цвета-игроков'),atlas('Искатель')]
PX=252
parts=defaultdict(lambda:[[],[],[],[]])
def xyz(x,y,d):return Vector((x/PX,-d/PX,(482-y)/PX))
def poly(ids,coords,page=0):
    v,f,t,m=parts[key]
    w,h=pages[page][1]
    f.append(ids)
    t.extend([(x/w,1-y/h) for x,y in coords])
    m.append(page)
def interp(rows,y):
    if y<=rows[0][0]:return rows[0][1:]
    for a,b in zip(rows,rows[1:]):
        if y<=b[0]:
            r=(y-a[0])/(b[0]-a[0])
            return tuple(u+(v-u)*r for u,v in zip(a[1:],b[1:]))
    return rows[-1][1:]
def clamp(v,a,b):return max(a,min(b,v))
def fit_uv(x,y,u,front,side):
    a=abs(x)
    if key=='Head':
        return x-u*1.7,clamp(y,24,142)
    if key=='Chest':
        w=interp([(140,22),(155,25),(163,43),(175,49),(201,43),(221,38),(236,34)],y)[0]
        return clamp(x,-w,w),y
    if key=='Hip':
        w=interp([(234,35),(244,38),(254,39),(274,47),(284,50),(300,51)],y)[0]
        if front and x>39 and 251<y<286:w=55
        return clamp(x,-w,w),y
    if key.startswith(('Arm','Sleeve')):
        low,high=interp([(161,38,43),(170,45,54),(185,50,67),(197,50,73),(211,51,81),(220,52,88),(232,58,92),(245,65,96),(255,71,103),(267,80,105)],y)
        if not front:low+=5;high+=3
        return clamp(x,low,high),max(166,y)
    if key.startswith('Hand'):
        if y>=282:return 110+u*3.1,clamp(y,282,300)
        return clamp(97+u*8+(y-266)*.46,92,109),clamp(y,255,280)
    if key.startswith('Boot'):
        low,high=interp([(415,25,55),(432,25,55),(440,27,55),(450,24,63),(460,23,69),(470,22,72)],y)
        return clamp(x+3,low,high),min(y,478)
    low,high=interp([(260,0,39),(280,0,49),(298,3,53),(312,6,59),(329,9,60),(345,11,57),(360,15,56),(374,14,59),(386,13,63),(400,17,60),(410,18,59),(421,24,55)],y)
    return clamp(x,low,high),y
def shape(rows,side=1,power=.87,n=24,relief=None,mapper=None,dense=5):
    # row: vertical coordinate, centre x, radius x, radius in depth, depth offset, slope
    sections=[]
    for a,b in zip(rows,rows[1:]):
        count=max(1,math.ceil((b[0]-a[0])/dense))
        sections.extend(a[0]+(b[0]-a[0])*k/count for k in range(count))
    sections.append(rows[-1][0])
    verts=parts[key][0]
    samples=[]
    for y in sections:
        cx,w,r,off,slope=interp(rows,y)
        ring=[]
        for i in range(n):
            angle=2*pi*i/n
            u,v=[math.copysign(abs(q)**power,q) for q in (cos(angle),sin(angle))]
            x=cx+w*u
            yy=y+u*slope
            depth=off+r*v
            if relief: depth=relief(x,yy,depth,u,v)
            ring.append((len(verts),x,yy,depth,u,v))
            verts.append(xyz(side*x,yy,depth))
        samples.append(ring)
    for a,b in zip(samples,samples[1:]):
        for i in range(n):
            j=(i+1)%n
            cells=[a[i],a[j],b[j],b[i]][::side]
            front=i<n//2
            tag=mapper(cells,front) if mapper else 0
            median=sum(p[1] for p in cells)/4
            level=sum(p[2] for p in cells)/4
            depth=sum(p[5] for p in cells)/4
            if key.startswith(('Arm','Sleeve')):tag=2
            if key.startswith(('Boot','Thigh','Shin')) and abs(depth)<.56 and sum(p[4] for p in cells)>0: tag=3
            if key.startswith('Thigh') and rows[0][1]>50:tag=4
            if key.startswith('Hand') and rows[0][0]>=273:tag=5
            if key.startswith('Boot') and abs(depth)<.72:tag=3
            if key=='Hip' and abs(depth)<.53 and rows[0][1]==0:tag=3
            uv=[]
            for idx,x,y,d,u,v in cells:
                if tag==5:
                    if rows[0][0]==273:
                        uv.append((clamp(125-(y-273)*.96,97,125),322+u*6))
                    else:
                        uv.append((clamp(131-(y-287)*.47,116,131),309-5.7*u))
                elif tag==4:
                    angle=math.atan2(v,u)
                    across=clamp((angle-.53)/1.8,-1,1)
                    if angle<-2.2: across=1
                    uv.append((1607+across*45,526+(y-296)*1.77))
                elif tag==3:
                    if key.startswith('Boot'):
                        ty=interp([(418,746),(434,767),(444,789),(451,808),(466,832),(469,836),(482,852)],y)[0]
                        toe=interp([(417,1626),(436,1624),(444,1633),(451,1683),(463,1694),(482,1699)],y)[0]
                        tx=clamp(1586+d*1.73,1551,toe)
                    elif key=='Hip':
                        tx=1609+d*1.5
                        ty=420+(y-237)*1.77
                    else:
                        tx=clamp(1596+d*1.88,1552,1655)
                        ty=interp([(263,473),(295,526),(352,628),(386,675),(398,698),(410,720),(424,745)],y)[0]
                        if 516<ty<628:
                            tx=1598+d*1.35
                    uv.append((tx,ty))
                elif tag==2:
                    along=clamp((x-48)*.45+(y-170)*.89,0,96)
                    tx=clamp(303-along*1.23,182,295)
                    ty=311-(24 if tx<220 else 28)*u
                    uv.append((tx,ty))
                elif tag==1:
                    edge=interp([(27,1644),(53,1639),(73,1616),(110,1595),(138,1613)],y)[0]
                    uv.append((clamp(edge+(d-33)*1.22,1517,1640),clamp(32+(y-20)*1.78,54,209)))
                else:
                    if key.startswith('Thigh') and 292<level<352 and x>29:
                        x=min(40,29+(x-29)*.33)
                    if key=='Chest' and front and median>19 and 157<level<210:
                        x=-clamp(x,22,44)
                    if key=='Chest' and front and 0<median<=19 and 157<level<210:
                        x=min(16,x)
                    xx,sy=fit_uv(x,y,u,front,side)
                    uv.append((240+(1 if front else -1)*side*xx,sy if front else 520+(sy-17)*1.08 if key=='Head' else sy+512))
            poly([p[0] for p in cells],uv,int(tag>0))
    for ring,order in [(samples[0],-side),(samples[-1],side)]:
        row=ring[::order]
        coords=[fit_uv(x,y,u,True,side) for _,x,y,d,u,v in row]
        if key.startswith('Boot') and order==side:
            poly([p[0] for p in row],[(1585+u*36,844+v*5) for _,x,y,d,u,v in row],1)
        else:
            poly([p[0] for p in row],[(240+side*x,y) for x,y in coords])

def gauss(q,w):return math.exp(-(q/w)**2)
key='Head'
# Each horizontal section follows the centreline of the face, the curls,
# the piping and the back seam, measured on the two turnaround sheets.
# row, half width, front depth, back depth, piping depth, half cheek width
HEAD=[(21,8,7,-6,0,4),(24,24,22,-20,1,16),(31,39,35,-34,6,26),
 (39,49,46,-46,10,31),(49,55,53,-55,19,36),(55,58,58,-59,26,38),
 (63,60,61,-63,31,40),(72,61,60,-66,29,41),(80,64,59,-68,24,42),
 (89,68,57,-69,18,42),(99,72,57,-70,11,42),(109,77,57,-72,5,42),
 (115,74,57,-69,7,41),(122,69,56,-64,10,39),(130,61,54,-58,16,34),
 (136,51,52,-50,20,28),(141,40,48,-42,25,22),(144,35,37,-33,17,14),
 (147,28,24,-24,8,12)]
def head_section(y):
    w,nose,back,lip,cheek=interp(HEAD,y)
    half=[]
    for j in range(17):
        t=j/16
        x=cheek*t
        z=nose-(nose-lip)*.42*t**3.8
        z+=10*max(0,1-abs(x)/8-abs(y-110)/8)
        z+=3.8*gauss(y-123,7)*gauss(x,21)
        z+=2.6*gauss(x-23,13)*gauss(y-114,8)
        z-=1.4*gauss(x-20,12)*gauss(y-95,8)
        z+=3.8*gauss(x,17)*gauss(y-76,8)
        z+=2.5*gauss(y-54-.33*x,3)
        half.append((x,z))
    for j in range(1,9):
        t=j/8
        x=cheek+(w-cheek)*t
        z=lip+(nose-lip)*(.58*(1-t)**1.17)
        if 62<=y<=135:
            z+=gauss(t-.27,.17)*(2.2+1.6*cos(y*.36))
            z+=gauss(t-.78,.13)*6.7
        half.append((x,z))
    for j in range(1,21):
        a=j*pi/40
        half.append((w*cos(a)**.86,lip+(back-lip)*sin(a)**.94))
    return half
def vertex(x,y,d):
    v=parts[key][0]
    v.append(xyz(x,y,d))
    return len(v)-1
def shell_grid(rows,material,flip):
    for a,b in zip(rows,rows[1:]):
        for j in range(len(a)-1):
            cells=[a[j],a[j+1],b[j+1],b[j]][::flip]
            poly([p[0] for p in cells],[p[1] for p in cells],material)
# one continuous shell, texture boundaries on the folded rim and rear stitch
ys=list(range(21,148))
rings=[]
for y in ys:
    line=head_section(y)
    points=line+[(-x,d) for x,d in reversed(line[1:-1])]
    rings.append([(vertex(x,y,d),x,y,d) for x,d in points])
def hood_uv(x,y,d,j):
    if j<24:
        safe=interp([(21,7),(54,59),(75,60),(110,75),(123,64),(130,57),(135,49),(139,40),(143,30)],y)[0]
        return (240+clamp(x*.987,-safe,safe),min(y,142))
    wy=interp(HEAD,y)[0]
    rear_y=clamp(520+(y-17)*1.08,525,658)
    wx=clamp(x,-max(10,wy-3),max(10,wy-3))
    if y<52: wx*=.63+.37*clamp((y-39)/13,0,1)
    if y>123:
        width=interp([(123,59),(131,48),(136,39),(141,31),(147,24)],y)[0]
        wx=clamp(wx,-width,width)
    if 57<y<88: rear_y=clamp(580+(y-75)*1.13,562,602)
    return (240-wx,rear_y)
for a,b in zip(rings,rings[1:]):
    for i in range(len(a)):
        k=(i+1)%len(a)
        j=min(i,len(a)-i-1)
        cells=[a[i],b[i],b[k],a[k]]
        mid=a[i][2]
        use_side=24<=j<34 and 51<=mid<136
        uv=[]
        for idx,x,y,d in cells:
            if j<24 and mid<50:
                uv.append((240+x*.51,531+(y-21)*.78))
            elif use_side:
                # Match the seams on the yellow temple panel to the profile.
                xx=interp([(40,1608),(65,1625),(84,1602),(110,1582),(132,1603)],y)[0]
                edge=interp(HEAD,y)[3]
                tx=max(1514,xx+1.29*(d-edge))
                ty=interp([(51,150),(85,169),(110,195),(136,218)],y)[0]
                uv.append((tx,min(ty,208)))
            else: uv.append(hood_uv(x,y,d,j))
        poly([p[0] for p in cells],uv,int(use_side))
for r,dir_ in [(rings[0],1),(rings[-1],-1)]:
    poly([p[0] for p in r[::dir_]],[(240+x,544+d*.33) for _,x,y,d in r[::dir_]])
# A raised elastic band conforms to the hood on both temples.
from mathutils.bvhtree import BVHTree
skull=BVHTree.FromPolygons(*parts[key][:2])
def surface(a,y):
    ray=Vector((sin(a),-cos(a),0))
    point=skull.ray_cast(xyz(0,y,0)+ray*.61,-ray)[0]
    assert point is not None
    return point.dot(ray)*PX
for sign in [-1,1]:
    def strap(t,b,offset):
        ang=.77+t*(pi-.77)
        y=43+32*sin(t*pi/2)+b
        r=surface(ang,y)+offset+gauss(t-.14,.052)*1.9
        return vertex(sign*r*sin(ang),y,r*cos(ang))
    for lo,hi,uv0,uv1 in [(-8,-6.8,566,568),(-6.8,6.8,573,586),(6.8,8,590,592)]:
        rows=[]
        for b,tv in [(lo,uv0),(hi,uv1)]:
            row=[]
            for j in range(65):
                t=j/64
                tx=240-sign*(22+max(0,.92-t)*74) if t>.72 else 240-sign*(42+2*cos(t*25))
                row.append((strap(t,b,2.8),(tx,tv)))
            rows.append(row)
        shell_grid(rows,0,-sign)
    for t0,t1 in [(.27,.405),(.926,1.)]:
        rows=[]
        for b in [-10,-8,-6,0,6,8,10]:
            row=[]
            for j in range(7):
                t=t0+(t1-t0)*j/6
                tx=240+sign*((j-3)*3.3 if t0<.8 else (j-6)*1.9)
                row.append((strap(t,b,4.6 if abs(b)<10 else 2.4),(tx,580+b*.88)))
            rows.append(row)
        shell_grid(rows,0,-sign)
# Solid frames with bevels, tinted glass and a raised bridge.
outline=[(7,25),(23,17),(35,19),(53,27),(61,42),(60,55),(49,64),(21,55),(8,46),(5,35)]
for sign in [-1,1]:
    layers=[]
    for scale,depth in [(.82,-12),(1,-5),(1,5),(.92,9),(.79,10),(.72,8),(.46,9)]:
        row=[]
        for a,b in outline:
            x=32+(a-32)*scale
            y=39+(b-39)*scale
            d=56-.34*(x-26)+.43*(y-36)+depth
            uv=(240+sign*(32+(a-32)*scale*.93),39+(b-39)*scale*.93)
            if depth<=5:uv=(240+sign*(29+(a-32)*.14),55+(b-39)*.11)
            row.append((vertex(sign*x,y,d),uv))
        layers.append(row+[row[0]])
    shell_grid(layers[:3],0,-sign)
    layers[2]=[(idx,(240+sign*(32+(a-32)*.925),39+(b-39)*.925)) for (idx,_),(a,b) in zip(layers[2],outline+[outline[0]])]
    shell_grid(layers[2:],0,-sign)
    for row,order in [(layers[0],sign),(layers[-1],-sign)]:
        poly([q[0] for q in row[:-1][::order]],[q[1] for q in row[:-1][::order]])
shape([(26,0,8,5,51,0),(31,0,11,7,54,0),(41,0,10,7,58,0),(43,0,6,5,59,0)],power=.65,n=12)
def applique(cx,cy,w,h,depths,source,trim=2):
    # Bevelled fabric and hardware patches retain their own UVs around the edge.
    contour=[(-1,-.8),(-.83,-1),(.83,-1),(1,-.8),(1,.8),(.83,1),(-.83,1),(-1,.8)]
    rows=[]
    for level,(offset,scale) in enumerate([(0,.96),(depths[1]-.7,1),(depths[1],.94)]):
        row=[]
        for u,v in contour:
            x=cx+u*w*.5*scale
            y=cy+v*h*.5*scale
            d=depths[0]+offset-(abs(x)*.07)
            row.append((vertex(x,y,d),(source[0]+u*(w*.5-trim)*scale,source[1]+v*(h*.5-trim)*scale)))
        rows.append(row+[row[0]])
    shell_grid(rows,0,-1)
    for row,order in [(rows[0],1),(rows[-1],-1)]:
        pts=row[:-1][::order]
        poly([p[0] for p in pts],[p[1] for p in pts])
key='Chest'
def cloth(x,y,d,u,v):
    if v>0:
        d+=gauss(abs(x)-33,7)*3+gauss(x,2)*1.5
        d+=gauss(x+8,15)*gauss(y-201,14)*3
    return d
shape([(y,0,w,r,d,0) for y,w,r,d in [(137,21,24,0),(146,29,29,0),(156,31,31,0),(161,45,33,0),(166,54,34,0),(176,54,37,0),(191,46,40,0),(203,43,39,0),(219,39,35,0),(226,39,33,0),(235,42,36,0),(241,38,33,0),(248,34,29,0)]],n=36,relief=cloth,dense=3)
applique(-8,200,34,36,(31,15),(232,200),.4)
for x in [-32,32]:
    applique(x,182,17,17,(23,14),(209,182),.25)
key='Hip'
shape([(y,0,w,r,0,0) for y,w,r in [(235,37,33),(238,42,37),(241,44,39),(255,44,39),(259,41,37),(271,48,39),(285,50,37),(294,40,32),(301,14,24)]],n=32)
shape([(y,x,w,r,off,0) for y,x,w,r,off in [(246,41,8,7,22),(249,42,15,12,24),(259,43,16,15,24),(266,44,15,13,24),(283,46,15,12,24),(288,46,12,10,24)]],power=.55)

applique(0,248,27,22,(35,8),(240,248),.3)
for i,s in [(1,'L'),(-1,'R')]:
    key='Thigh'+s
    def folds(x,y,d,u,v):
        return d+gauss(x-54,9)*gauss(y-320,24)*5+gauss(x-36,15)*gauss(y-367,14)*3
    shape([(y,x,w,r,0,0) for y,x,w,r in [(263,25,18,24),(275,26,23,31),(289,28,28,33),(298,30,28,32),(311,31,29,32),(328,33,30,33),(346,34,29,30),(357,35,26,28),(370,36,26,27),(378,36,22,22)]],i,.84,32,folds)
    shape([(y,x,w,r,4,0) for y,x,w,r in [(296,54,9,20),(299,54,12,24),(311,55,13,25),(315,55,11,24),(344,56,12,24),(349,55,10,21)]],i,.56,24)
    key='Shin'+s
    shape([(y,x,w,r,0,0) for y,x,w,r in [(355,36,20,20),(363,36,25,26),(371,36,26,28),(386,37,32,31),(391,37,30,29),(398,37,27,27),(410,37,27,26),(418,38,21,21),(424,38,18,18)]],i,.88,24,folds)
    key='Boot'+s
    shape([(y,x,w,r,d,0) for y,x,w,r,d in [(418,39,19,21,0),(422,40,22,24,0),(434,40,22,24,0),(437,41,19,21,0),(444,42,20,27,3),(451,45,26,40,13),(459,47,29,45,16),(466,47,29,46,16),(468,47,31,49,16),(480,47,31,49,16),(482,47,29,48,16)]],i,.64)
    key='Arm'+s
    shape([(y,x,w,r,0,t) for y,x,w,r,t in [(163,46,5,7,0),(169,48,12,14,2),(179,50,17,20,1),(190,54,18,22,-3),(200,60,17,21,-6),(211,66,17,21,-8),(219,70,17,19,-7),(226,74,14,16,-7),(231,77,11,12,-5)]],i)
    key='Sleeve'+s
    shape([(y,x,w,r,0,t) for y,x,w,r,t in [(211,67,11,13,-5),(217,70,16,18,-9),(223,73,19,21,-9),(229,75,19,20,-8),(232,76,17,17,-8),(243,81,20,20,-7),(252,85,17,18,-7),(258,89,14,15,-5),(264,91,12,13,-4)]],i)
    key='Hand'+s
    shape([(y,x,w,r,0,t) for y,x,w,r,t in [(253,87,16,17,-6),(256,88,19,19,-6),(268,93,19,18,-6),(271,97,14,15,-5),(282,100,16,16,-4),(291,105,15,15,-3),(296,108,10,13,-2)]],i)
    shape([(y,x,w,r,z,0) for y,x,w,r,z in [(273,94,5,6,6),(280,92,7,8,7),(287,90,6,6,8),(294,89,5,5,10),(298,90,4,4,11),(300,91,2,2,12)]],i)
    for k in range(4):
        shape([(y,x,w,r,(k-1.5)*6.7,0) for y,x,w,r in [(287,108,6,3),(296,112,8,3.8),(306,111,8,3.5),(314-abs(k-1)*1.5,109,6,3),(318-abs(k-1)*1.5,109,3,2)]],i,.87,10)

# Place pivots at the anatomical landmarks. Store the sheet pose in bone space.
bpy.context.view_layer.objects.active=rig
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
for i,s in [(1,'L'),(-1,'R')]:
    for name,x,z in [('Arm',53,1.193),('Sleeve',75,1.03),('Hand',94,.878),('Thigh',28,.8),('Shin',36,.45),('Boot',38,.1)]:
        b=rig.data.edit_bones[name+s]
        b.head=(i*x/PX,0,z)
        b.tail=b.head+Vector((0,.09,0))
bpy.ops.object.mode_set(mode='OBJECT')
env={'__name__':'__main__'}
exec(bpy.data.texts['control.py'].as_string(),env)
bpy.context.view_layer.update()
for name,(verts,faces,uv,mats) in parts.items():
    obj=S.objects[name]
    data=bpy.data.meshes.new('Atlas / '+name)
    rest=rig.data.bones[name].matrix_local
    inv=rest@rig.pose.bones[name].matrix.inverted()
    if name.startswith(('Arm','Sleeve','Hand')):
        verts=[inv@v for v in verts]
    data.from_pydata(verts,[],faces)
    for m,dim in pages:data.materials.append(m)
    data.polygons.foreach_set('material_index',mats)
    layer=data.uv_layers.new(name='Turnaround')
    layer.uv.foreach_set('vector',[t for pair in uv for t in pair])
    data.update()
    assert not data.validate(),name
    obj.data=data
    obj.matrix_parent_inverse=Matrix.Translation(-rig.data.bones[name].tail_local)
    if 'FP'+name in S.objects:
        fp=S.objects['FP'+name]
        fp.data=data
        i=1 if name.endswith('L') else -1
        fp.matrix_basis=Matrix.Translation((-.022*i,.05,-.095))@Matrix.Translation(-xyz(75*i,222,0))@inv.inverted()
for shade in [S.display.shading]+[a.spaces.active.shading for a in bpy.context.screen.areas if a.type=='VIEW_3D']:
    shade.color_type='TEXTURE'
    shade.light='FLAT'
    shade.show_cavity=False
    shade.show_specular_highlight=False
S.view_settings.exposure=0
# Keep the calves above floor level as the centre of mass moves over the feet.
action=bpy.data.actions['04 Crouch']
curves=action.layers[0].strips[0].channelbag(action.slots[0]).fcurves
def axis(label,path='rotation_euler',index=0):
    return next(f for f in curves if f.data_path=='pose.bones["'+label+'"].'+path and f.array_index==index)
for i,pt in enumerate(axis('Hip','location',1).keyframe_points):
    pt.co.y=.055
    for suffix in ['L','R']:
        joints=[axis(k+suffix).keyframe_points[i] for k in ['Thigh','Shin','Boot']]
        thigh,shin,boot=[p.co.y for p in joints]
        z=.35*(cos(thigh)+cos(thigh+shin))
        y=.35*(sin(thigh)+sin(thigh+shin))-.41*.46+.055
        bend=math.acos(min(1,math.hypot(y,z)/.7))
        shift=min(math.atan2(y,z),1.37-bend)
        for node,value in zip(joints,[shift-bend,2*bend,thigh+shin+boot-shift-bend]):
            node.co.y=value
for f in curves:f.update()
env={'__name__':'__main__'}
exec(bpy.data.texts['control.py'].as_string(),env)
view=env['View'](S)
p=env['Player']()
view.show(p,True)
bpy.context.view_layer.update()
if 'save' in sys.argv:
    assert not any((D/file).exists() for file in ('Character.blend','Seeker.blend'))
    collection=rig.users_collection[0]
    collection.asset_mark()
    collection.asset_data.description='Искатель • базовый костюм, голубые детали, риг и материалы'
    collection.instance_offset=(0,5,0)
    assert set(collection.objects)=={rig}|{S.objects[name] for name in parts}
    bpy.data.libraries.write(str(D/'Character.blend'),{collection,*bpy.data.actions},fake_user=True,compress=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(D/'Seeker.blend'),compress=True)
def pose_pic(file,angle):
    S.camera.data.type='ORTHO'
    S.camera.data.ortho_scale=2.35 if file in ('jump','sprint') else 2
    target=Vector((0,5,.928))
    S.camera.location=target+Vector((sin(angle)*4,-cos(angle)*4,0))
    S.camera.rotation_euler=(target-S.camera.location).to_track_quat('-Z','Y').to_euler()
    S.render.resolution_x=740 if file in ('sprint','jump') else 510
    S.render.resolution_y=800
    S.render.resolution_percentage=100
    S.render.filepath=str(D/(file+'.png'))
    bpy.ops.render.render(write_still=True)
for f,a in [('front',0),('turn',.71),('side',pi/2),('back',pi)]:pose_pic(f,a)
S.camera.data.type='PERSP'
view.show(p,True)
S.render.resolution_x=960
S.render.resolution_y=720
S.camera.data.lens=50
S.render.filepath=str(D/'preview.png')
bpy.ops.render.render(write_still=True)

# Orthographic inspection plate of the same meshes in the idle pose.
for ob in list(S.objects):
    if ob.type in {'MESH','FONT'}:ob.hide_render=True
bpy.context.view_layer.update()
for x,a in [(-1.85,0),(-.5,-.69),(.64,pi/2),(1.81,pi)]:
    rot=Matrix.Translation((x,0,0))@Matrix.Rotation(a,4,'Z')@Matrix.Translation((0,-5,0))
    for label in parts:
        source=S.objects[label]
        dup=bpy.data.objects.new('Review '+label,source.data)
        S.collection.objects.link(dup)
        dup.matrix_world=rot@source.matrix_world
S.camera.location=(0,-6,.925)
S.camera.rotation_euler=(pi/2,0,0)
S.camera.data.type='ORTHO'
S.camera.data.ortho_scale=5.1
S.render.resolution_x=2040
S.render.resolution_y=852
S.render.film_transparent=False
S.display.shading.background_type='WORLD'
S.world.color=(.763,.728,.736)
S.render.filepath=str(D/'turnaround.png')
bpy.ops.render.render(write_still=True)

# Print alignment statistics in original sheet coordinates, on a fresh isolated render.
for ob in S.objects:
    if ob.type in {'MESH','FONT'}: ob.hide_render=ob.parent!=rig
S.camera=S.objects['Orbit']
S.render.film_transparent=True
p=env['Player']()
view.show(p,True)
pose_pic('isolated',0)
exec((D/'compare.py').read_text(encoding='utf8'))

for f,k,t in [('sprint',{'W','SHIFT'},.67),('jump',set(),.41),('low',{'CTRL'},.3)]:
    p=env['Player']()
    p.advance(t,k,f=='jump')
    p.x=p.z=0
    p.y=5
    view.show(p)
    bpy.context.view_layer.update()
    print(f,[(k,round(min((S.objects[k].matrix_world@v.co).z for v in S.objects[k].data.vertices),3)) for k in ['ThighL','ShinL','BootL','BootR']])
    pose_pic(f,.84)
S.camera.data.type='PERSP'
p.first=True
view.show(p)
S.camera.data.type='PERSP'
for o in S.objects:
    if o.type in {'MESH','FONT'}:o.hide_render=o.hide_viewport or o.name.startswith('Review ')
S.render.resolution_x=720
S.render.resolution_y=410
S.render.filepath=str(D/'hands.png')
bpy.ops.render.render(write_still=True)
