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
        if y>=282:return 110+u*2.6,clamp(y,282,300)
        return clamp(95+u*9+(y-266)*.39,86,109),clamp(y,255,280)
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
            if key.startswith('Thigh') and rows[0][1]>50:tag=0
            if key=='Hip' and abs(depth)<.53 and rows[0][1]==0:tag=3
            uv=[]
            for idx,x,y,d,u,v in cells:
                if tag==3:
                    if key.startswith('Boot'):
                        tx=1587+d*1.87
                        ty=747+(y-420)*1.8
                        tx=clamp(tx,1553,1623 if y<443 else 1690)
                    elif key=='Hip':
                        tx=1609+d*1.5
                        ty=420+(y-237)*1.77
                    else:
                        tx=1601+d*1.72
                        ty=clamp(523+(y-295)*1.8,486,745)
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
                    if key.startswith('Thigh') and rows[0][1]>50:
                        x=55+u*7
                        y=clamp(y,298,343)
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
        poly([p[0] for p in row],[(240+side*x,y) for x,y in coords])

def gauss(q,w):return math.exp(-(q/w)**2)
def head(x,y,d,u,v):
    a=abs(x)
    if v<0:return d
    if y<65:
        d+=gauss(a-34,26)*gauss(y-42,21)*9
    d+=8*gauss(a-47,8)*gauss(y-93,31)
    d-=2*gauss(a-19,13)*gauss(y-93,8)
    d+=11*gauss(x,5)*gauss(y-109,5)
    d+=3*gauss(a-19,12)*gauss(y-115,8)
    d+=2*gauss(x,15)*gauss(y-124,4)
    d+=6*gauss(y-56-.34*a,4)
    return d
def side_panel(cells,front):
    y=sum(c[2] for c in cells)/4
    v=sum(c[5] for c in cells)/4
    return int(-.73<v<.52 and 29<y<135)
key='Head'
shape([(y,0,w,r,d,0) for y,w,r,d in [(20,7,9,0),(24,31,34,2),(31,48,46,2),(42,56,59,2),(50,59,64,2),(62,62,69,2),(73,63,69,2),(84,66,69,1),(96,71,68,0),(110,77,68,0),(122,67,62,-1),(132,56,54,-3),(139,39,45,-4),(144,22,32,-4),(147,12,16,-4)]],power=.84,n=80,relief=head,mapper=side_panel,dense=2)
# The goggles sit forward on the hood, with physically raised bevels.
for i in [-1,1]:
    def lens(x,y,d,u,v):
        base=58-abs(x-10)*.23+(y-26)*.23
        return base+v*11
    shape([(y,31,w,10,0,s) for y,w,s in [(21,10,2),(23,19,6),(29,27,9),(42,29,10),(53,26,10),(57,21,8),(60,12,5)]],i,.62,32,lens,dense=3)
key='Chest'
def cloth(x,y,d,u,v):
    if v>0:
        d+=gauss(abs(x)-33,7)*3+gauss(x,2)*1.5
        d+=gauss(x+8,15)*gauss(y-201,14)*3
    return d
shape([(y,0,w,r,d,0) for y,w,r,d in [(137,21,24,0),(146,29,29,0),(156,31,31,0),(161,45,33,0),(166,54,34,0),(176,54,37,0),(191,46,40,0),(203,43,39,0),(219,39,35,0),(226,39,33,0),(235,42,36,0),(241,38,33,0),(248,34,29,0)]],n=36,relief=cloth,dense=3)
key='Hip'
shape([(y,0,w,r,0,0) for y,w,r in [(235,37,33),(238,42,37),(241,44,39),(255,44,39),(259,41,37),(271,48,39),(285,50,37),(294,40,32),(301,14,24)]],n=32)
shape([(y,x,w,r,off,0) for y,x,w,r,off in [(246,41,8,7,22),(249,42,15,12,24),(259,43,16,15,24),(266,44,15,13,24),(283,46,15,12,24),(288,46,12,10,24)]],power=.55)

for i,s in [(1,'L'),(-1,'R')]:
    key='Thigh'+s
    def folds(x,y,d,u,v):
        return d+gauss(x-54,9)*gauss(y-320,24)*5+gauss(x-36,15)*gauss(y-367,14)*3
    shape([(y,x,w,r,0,0) for y,x,w,r in [(263,25,18,24),(275,26,23,31),(289,28,28,33),(298,30,28,32),(311,31,29,32),(328,33,30,33),(346,34,29,30),(357,35,26,28),(370,36,26,27),(378,36,22,22)]],i,.84,32,folds)
    shape([(y,x,w,r,17,0) for y,x,w,r in [(296,51,9,9),(299,52,13,13),(311,53,13,13),(315,54,11,11),(344,55,12,11),(349,55,10,9)]],i,.55,16)
    key='Shin'+s
    shape([(y,x,w,r,0,0) for y,x,w,r in [(355,36,20,20),(363,36,25,26),(371,36,26,28),(386,37,32,31),(391,37,30,29),(398,37,27,27),(410,37,27,26),(418,38,21,21),(424,38,18,18)]],i,.88,24,folds)
    key='Boot'+s
    shape([(y,x,w,r,d,0) for y,x,w,r,d in [(418,38,19,21,0),(422,38,22,23,0),(434,38,22,23,0),(437,38,19,20,0),(444,39,20,26,3),(451,40,25,34,9),(459,41,27,38,11),(466,41,27,39,12),(468,41,29,41,12),(480,41,29,41,12),(482,41,27,39,12)]],i,.64)
    key='Arm'+s
    shape([(y,x,w,r,0,t) for y,x,w,r,t in [(163,48,5,7,0),(169,50,13,14,2),(179,54,18,20,0),(190,59,20,22,-6),(200,63,20,21,-10),(211,69,21,21,-10),(219,73,21,20,-8),(226,76,15,16,-7),(231,77,11,12,-5)]],i)
    key='Sleeve'+s
    shape([(y,x,w,r,0,t) for y,x,w,r,t in [(211,70,12,13,-6),(217,72,18,18,-9),(223,75,21,21,-9),(229,78,20,20,-8),(232,79,16,17,-8),(243,85,19,20,-8),(252,89,18,18,-8),(258,91,14,15,-5),(264,92,12,13,-4)]],i)
    key='Hand'+s
    shape([(y,x,w,r,0,t) for y,x,w,r,t in [(253,90,16,17,-6),(256,91,18,19,-6),(268,96,18,18,-6),(271,97,14,15,-5),(282,100,14,16,-4),(291,105,12,15,-3),(296,108,8,13,-2)]],i)
    shape([(y,x,w,r,9,0) for y,x,w,r in [(273,94,4,6),(280,92,6,6),(291,91,5,6),(299,91,4,4)]],i)
    for k in range(4):
        shape([(y,x,w,r,(k-1.5)*6.7,0) for y,x,w,r in [(287,108,6,3),(296,111,8,3.8),(306,111,7,3.5),(314-abs(k-1)*1.5,108,6,3),(318-abs(k-1)*1.5,106,3,2)]],i,.87,10)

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
        fp.matrix_basis=Matrix.Translation((-.022*i,.07,-.095))@Matrix.Translation(-xyz(75*i,222,0))@inv.inverted()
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
    assert not (D/'Seeker.blend').exists()
    bpy.ops.wm.save_as_mainfile(filepath=str(D/'Seeker.blend'),compress=True)
def pose_pic(file,angle):
    S.camera.data.type='ORTHO'
    S.camera.data.ortho_scale=2
    target=Vector((0,5,.928))
    S.camera.location=target+Vector((sin(angle)*4,-cos(angle)*4,0))
    S.camera.rotation_euler=(target-S.camera.location).to_track_quat('-Z','Y').to_euler()
    S.render.resolution_x=510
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

for f,k,t in [('sprint',{'W','SHIFT'},.67),('jump',set(),.41),('low',{'CTRL'},.3)]:
    p=env['Player']()
    p.advance(t,k,f=='jump')
    p.x=p.z=0
    p.y=5
    view.show(p)
    bpy.context.view_layer.update()
    print(f,[(k,round(min((S.objects[k].matrix_world@v.co).z for v in S.objects[k].data.vertices),3)) for k in ['ThighL','ShinL','BootL','BootR']])
    pose_pic(f,1.08)
S.camera.data.type='PERSP'
p.first=True
view.show(p)
S.camera.data.type='PERSP'
for o in S.objects:
    if o.type=='MESH':o.hide_render=o.hide_viewport
S.render.resolution_x=720
S.render.resolution_y=410
S.render.filepath=str(D/'hands.png')
bpy.ops.render.render(write_still=True)
