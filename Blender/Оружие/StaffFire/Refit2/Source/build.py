"""Build the common fire staff in a fresh Blender process. No scene or external artwork input."""
from pathlib import Path
from math import sin, cos, pi, tau, atan2, exp
import json
import bpy
import bmesh
import numpy as np
from mathutils import Vector, Matrix, Euler

BASE = Path(__file__).resolve().parents[1]
C = json.loads((BASE / "Config/staff.json").read_text(encoding="utf-8"))
bottom = C["floor_px"]
unit = C["height_m"] / (bottom - C["top_px"])
core = C["core_px"]
assert bpy.app.background and not bpy.data.filepath
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.name = "Огонь • Обычный • 02"
scene.unit_settings.system = 'METRIC'
scene.view_settings.view_transform = 'Standard'
scene.render.fps = 60
scene.cursor.location.z = (bottom-C["grip_px"])*unit
collection = bpy.data.collections.new("StaffFire")
scene.collection.children.link(collection)
groups = {}
for i, title in enumerate(["Живой огонь", "Чашка", "Кристалл", "Древко", "Обмотка", "Кольца", "Пятка"],1):
    g = bpy.data.collections.new(f"{i:02}  {title}")
    collection.children.link(g)
    g.color_tag = 'COLOR_%02d' % [1,2,5,3,2,8,3][i-1]
    groups[i]=g

def at(x,y,row):
    return Vector((x,y,bottom-row))

def anchor(name, parent, p):
    ob=bpy.data.objects.new(name,None)
    collection.objects.link(ob)
    ob.empty_display_size=.024
    ob.parent=parent
    ob.location=p*unit
    return ob

root=anchor("StaffFire",None,Vector())
anchor("StaffFire.Grip",root,at(0,0,C["grip_px"]))
anchor("StaffFire.Cast",root,at(0,0,C["cast_px"]))
anchor("StaffFire.Core",root,at(0,-52,core))

# Original nearest-neighbour albedo tiles. No lighting setup or reference projection.
maps=BASE/"Textures"
maps.mkdir(exist_ok=True)
rng=np.random.default_rng(C["texture_seed"])
materials={}
def surface(key, rgb):
    h,w=(512,64) if key=="Ash" else (128,128)
    y,x=np.mgrid[0:h,0:w]
    def noise(dy,dx):
        return rng.uniform(-1,1,(h//dy,w//dx)).repeat(dy,0).repeat(dx,1)
    color=np.array(list(bytes.fromhex(rgb)),float)/255
    v=1+.041*noise(4,4)+.034*noise(2,2)+.016*noise(1,1)
    if key=="Ash":
        v+=.126*noise(64,2)+.083*noise(16,1)+.052*noise(8,2)
        v-=.23*(noise(4,1)>.912)
        v+=.043*np.cos(.022*y+x*.77)
    elif key in ("Hide","HideEdge","Seam"):
        v+=.11*noise(8,8)+.065*noise(1,2)
        v+=.19*(noise(1,2)>.93)
    elif key in ("Fire","Cinder","Heart"):
        t=y/(h-1)
        # Interleaved bands of hot gas run lengthwise around each tuft.
        phi=tau*x/w
        u=np.clip(t+.052*np.sin(phi*4+5*t)+.046*np.sin(3*phi-4*t)+.017*noise(4,4),0,1)
        ramp={"Fire":(["FF9A06","FF4603","EF2405","DB1506","FF7B07","FFCA19"],[0,.21,.45,.69,.88,1]),
              "Cinder":(["FFF223","FFAF01","FF7100","FF4102","FFB60B"],[0,.22,.46,.74,1]),
              "Heart":(["FFFFCA","FFFF78","FFEB19","FFB908","FFEA36"],[0,.2,.53,.78,1])}[key]
        vals=np.array([list(bytes.fromhex(c)) for c in ramp[0]])/255
        color=np.stack([np.interp(u,ramp[1],channel) for channel in vals.T],axis=-1)
        v=1.065+.012*noise(4,4)+.065*np.sin(phi*3+t*4.6)
    elif key in ("Gem0","Rim0","GemDeep","Glint"):
        v=1+.04*noise(4,4)
    else:
        v+=.067*noise(8,4)+.17*(noise(1,2)>.96)-.17*(noise(2,1)>.96)
    pixels=np.clip(color*v[:,:,None],0,1)
    img=bpy.data.images.new("Fire_"+key,width=w,height=h,alpha=False)
    img.pixels.foreach_set(np.dstack((pixels,np.ones((h,w)))).astype('f').ravel())
    img.filepath_raw=str(maps/(key+".png"))
    img.file_format='PNG'
    img.save()
    img.pack()
    m=bpy.data.materials.new("StaffFire."+key)
    m.diffuse_color=(*(np.mean(pixels,axis=(0,1))**2.2),1)
    if not m.node_tree:
        m.use_nodes=True
    nodes=m.node_tree.nodes
    n=nodes.new('ShaderNodeTexImage')
    n.image=img
    n.interpolation='Closest'
    n.location=(-330,290)
    nodes.active=n
    m.node_tree.links.new(n.outputs['Color'],nodes.get('Principled BSDF').inputs['Base Color'])
    materials[key]=m

for k,rgb in C['palette'].items():
    surface(k,rgb)

# A loft of closed rings. Vertex coordinates use the drawing unit and Z is up.
def loft(group,name,rings,paint,origin,uv_size=(1,1),vmap=None):
    n=len(rings[0])
    rows=len(rings)
    faces,keys,uv=[],[],[]
    def face(indices,key,coords):
        faces.append(indices)
        keys.append(key)
        uv.extend(coords)
    def tex(j,i):
        return (i/n*uv_size[0], (vmap[j] if vmap is not None else j/(rows-1))*uv_size[1])
    for j in range(rows-1):
        for i in range(n):
            a=j*n+i
            b=j*n+(i+1)%n
            key=paint(j,i) if callable(paint) else paint
            face((a,b,b+n,a+n),key,[tex(j,i),tex(j,i+1),tex(j+1,i+1),tex(j+1,i)])
    for j in (0,rows-1):
        seq=list(range(n))
        if j==0:seq.reverse()
        cap=keys[0 if j==0 else -n]
        if j and cap=="Fire":cap="Heart"
        face([j*n+i for i in seq],cap,
             [(.5+.39*cos(tau*i/n),.5+.39*sin(tau*i/n)) for i in seq])
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([unit*(Vector(p)-origin) for ring in rings for p in ring],[],faces)
    matlist=list(dict.fromkeys(keys))
    for k in matlist:mesh.materials.append(materials[k])
    for p,k in zip(mesh.polygons,keys):p.material_index=matlist.index(k)
    layer=mesh.uv_layers.new(name="UV")
    layer.data.foreach_set("uv",np.asarray(uv,'f').ravel())
    mesh.update()
    assert not mesh.validate(),name
    ob=bpy.data.objects.new(name,mesh)
    groups[group].objects.link(ob)
    ob.parent=root
    ob.location=origin*unit
    return ob

def lathe(group,name,profile,keys,n=20,center=None,rotation=None,uv_size=(.5,.25)):
    # Absolute drawing rows on the shaft, or local offsets on the chosen axis.
    if center is None:
        center=at(0,0,profile[0][0])
        profile=[(profile[0][0]-z,r) for z,r in profile]
    rot=rotation if rotation is not None else Matrix.Identity(3)
    rings=[[center+rot@Vector((r*cos(tau*i/n),r*sin(tau*i/n),z)) for i in range(n)] for z,r in profile]
    lengths=np.cumsum([0]+[np.hypot(a-c,b-d) for (a,b),(c,d) in zip(profile,profile[1:])])
    return loft(group,name,rings,lambda j,i:keys[j] if isinstance(keys,list) else keys,
                center,uv_size,lengths/lengths[-1])

def studs(group,name,row,radius,size,count,key):
    for i in range(count):
        a=tau*i/count
        center=at((radius-1)*sin(a),-(radius-1)*cos(a),row)
        rot=Matrix.Rotation(a,3,'Z')@Matrix.Rotation(pi/2,3,'X')
        lathe(group,name+f" • {i+1:02}",[(-3,size),(1,size),(size*.56,size*.8),(size*.81,size*.44),(size*.88,size*.2)],
              ["Shade",key,"Gold" if key=="Brass" else "Brass","Gold"],10,center,rot,(.14,.06))

lathe(4,"Ясень",C["shaft"],"Ash",16,uv_size=(1,.99))
lathe(7,"Латунный башмак",C["foot"],["Bronze","Brass","Gold","Bronze","Brass","Gold"],16,uv_size=(.8,.26))
for i,(row,h) in enumerate(C["bands"],1):
    top,bot=row-h/2,row+h/2
    lathe(6,f"Обруч {i}",[(bot,30),(bot-4,36),(top+4,36),(top,31)],
          ["Shade","Steel","SteelEdge"],16)
    studs(6,f"Обруч {i} • заклёпка",row,36,10,6,"Brass")
lathe(2,"Клёпаная чашка",C["socket"],["Bronze","Brass","Shade","SteelEdge","Steel","SteelEdge","Steel"],24)
studs(2,"Чашка • заклёпка",375,84,8.5,10,"Bronze")
# Continuous wound leather strip. The cut ends run under the adjacent ferrules.
w=C['wrap']
grip=at(0,0,C['grip_px'])
lathe(5,"Подкладка",[(976,27.7),(775,27.7)],"Seam",24)
def winding():
    rings=[]
    turns=w['turns']
    pitch=w['pitch_px']
    r=w["radius_px"]
    # Even the short edge of each end must run behind its ferrule.
    guard=turns*pitch/2
    for ring,h in C["bands"][1:3]:
        distance=abs(ring-C["grip_px"])
        assert distance-h/2+2 < guard-.5*pitch < guard+.5*pitch < distance+h/2-1
    for f in np.linspace(-turns/2,turns/2,round(turns*32)+1):
        a=tau*f
        center=grip+Vector((0,0,pitch*f))
        def point(rad,dz):
            tuck=np.clip((abs(f*pitch+dz)-89)/13,0,1)
            rad-=2.2*tuck
            return center+Vector((rad*sin(a),-rad*cos(a),dz))
        rings.append([point(r-3,-pitch*.498),point(r-2,pitch*.498),
                      point(r+.3,pitch*.478),point(r+1,pitch*.432),
                      point(r+1.6,-pitch*.423),point(r,-pitch*.487)])
    loft(5,"Кожаная лента",rings,lambda j,i:["Seam","Seam","HideEdge","Hide","Seam","Seam"][i],
         grip,(.36,3.8))
winding()

# Domed, double-sided lens and a tapering spiral following its curvature.
disc=at(0,0,core)
front=Matrix.Rotation(pi/2,3,'X')
lathe(3,"Сердечник", [(-32,56),(-24,65),(24,65),(32,56)],["Brass","Bronze","Brass"],24,disc,front)
for side,tag in [(1,"Лицевая"),(-1,"Оборотная")]:
    axis=Matrix.Rotation(0 if side==1 else pi,3,'Z')@front
    lathe(3,tag+" • оправа",[(23,64),(31,65),(38,60),(39,50),(35,46),(30,45)],
          ["Bronze","Brass","Gold","Bronze","Shade"],28,disc,axis)
    lathe(3,tag+" • синий кристалл",[(31,45),(38,43),(44,38),(49,28),(51,18),(52,8)],
          ["GemDeep","GemDeep","Gem0","Gem0","Gem0"],28,disc,axis,(.75,.2))
    def depth(r):
        return np.interp(r,[0,8,18,28,38,43,45],[52,52,51,49,44,38,31])
    spiral=[]
    for f in np.linspace(0,1,57):
        a=-tau*1.52*(1-f)+.07
        r=2+34*f
        width=1.5+4.1*sin(pi*f*.68)
        def sp(d,h):
            rad=r+d*width
            return disc+axis@Vector((rad*cos(a),rad*sin(a),depth(abs(rad))+h))
        spiral.append([sp(-.9,-2),sp(-1,1),sp(-.83,2.2),sp(.81,2.2),sp(1,1),sp(.95,-2)])
    loft(3,tag+" • спираль",spiral,"Rim0",disc,(.045,.54))
    # Small faceted reflection, inlaid on each side.
    offset=Vector((-19,25,depth(31)-1))
    lathe(3,tag+" • блик",[(-2,5),(2,5),(3,3)],"Glint",6,disc+axis@offset,
          axis@Matrix.Rotation(-.42,3,'Y')@Matrix.Rotation(-.55,3,'X'),(.05,.04))

# All motion is baked as editable shape keys.
idle=C["idle"]
scene.render.fps=idle["fps"]
period=round(idle["seconds"]*idle["fps"])
step=idle["step_frames"]
assert period%step==0
scene.frame_start=1
scene.frame_end=period
scene.sync_mode='FRAME_DROP'

def repeat_action(data,title):
    action=data.animation_data.action
    action.name=title
    for layer in action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                for curve in bag.fcurves:
                    for p in curve.keyframe_points:
                        p.interpolation='LINEAR'
                    curve.modifiers.new('CYCLES')

def flow(spec,phase):
    # Cross sections travel upwards. The base is embedded in the rim, never in mid-air.
    name,x0,y0,spread,tip,depth,h,rx,ry,p,color=spec
    m,n=idle["levels"],idle["ring_segments"]
    t=np.linspace(0,1,m+1)[:,None]
    a=np.linspace(0,tau,n,endpoint=False)[None,:]
    main = name=="Пламя • поток"
    # The envelope determines growth and collapse. Thin fingers have shorter lives.
    k=4+int(2*p)%5
    cycle=.50+.32*sin(k*phase+p)+.18*sin((k+3)*phase+3*p)
    height=h*((.872+.22*cycle) if main else (.56+.62*cycle))
    wave=4*phase-6.55*t
    ripple=(k+3)*phase-10.3*t+p
    eddy=11*phase-15.6*t+p*2.7
    base=np.sin(t*2.15)**1.17
    bend=t**1.32
    # Stable long S silhouette, with a convected curl rising through it.
    if main:
        path=-28*np.sin(t*tau*1.08)+5*t
    else:
        path=spread*base+tip*t*t
    x=x0+path+bend*(height*.082*np.sin(wave)+height*.072*np.sin(ripple)+height*.023*np.sin(eddy))
    y=y0+depth*t+(.049*height*np.cos(wave)+.054*height*np.sin(.89*p+5*phase-9*t))*bend
    z=bottom-idle["root_row"]+height*t
    # The travelling waist nearly pinches off each tip before the next surge.
    taper=(1-t)**.89*(.70+.85*np.sin(t*3.32))
    swell=(1+(.085+.23*t)*np.sin(ripple+.75)+.102*np.sin(eddy-.45))
    width=.012+taper*swell
    drift=a+.35*np.sin(4*t+phase+p)+t
    corrugation=1+.096*np.sin(3*drift+wave)+.085*np.sin(5*drift+ripple)
    points=np.stack((x+rx*width*corrugation*np.cos(drift),
                     y+ry*width*corrugation*np.sin(drift),
                     z+np.zeros_like(drift)),axis=-1)
    # Keep every buried vertex within the actual bore, then release the plume.
    r=np.linalg.norm(points[:,:,:2],axis=2)
    cap=64+np.maximum(0,z-11-(bottom-idle["root_row"]))*1.27
    points[:,:,:2]*=np.minimum(1,cap/np.maximum(r,.01))[:,:,None]
    return points

for spec in idle["tongues"]:
    name,x0,y0,_,_,_,h,rx,ry,p,key=spec
    origin=at(x0,y0,idle["root_row"])
    pose=flow(spec,0)
    # The reference dimensions belong to the unposed model.
    pose[:,:,2]=origin.z+np.linspace(0,h,len(pose))[:,None]
    flame=loft(1,name,pose,key,origin,(1,.998))
    flame.shape_key_add(name="Basis")
    for frame in range(0,period,step):
        shape=flame.shape_key_add(name=f"Огонь {frame+1:03d}",from_mix=False)
        coords=(flow(spec,tau*frame/period)-np.array(origin))*unit
        shape.data.foreach_set("co",coords.astype('f').ravel())
        for at_frame,value in [(frame-step,0),(frame,1),(frame+step,0)]:
            if at_frame>=0:
                shape.value=value
                shape.keyframe_insert(data_path="value",frame=at_frame+1)
        if frame==0:
            shape.value=0
            shape.keyframe_insert(data_path="value",frame=period-step+1)
            shape.value=1
            shape.keyframe_insert(data_path="value",frame=period+1)
        elif frame+step<period:
            shape.value=0
            shape.keyframe_insert(data_path="value",frame=period+1)
        if frame>step:
            shape.value=0
            shape.keyframe_insert(data_path="value",frame=1)
    repeat_action(flame.data.shape_keys,"Огонь • "+name)
for ob in collection.all_objects:
    if ob.type!='MESH': continue
    bm=bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    assert all(e.is_manifold for e in bm.edges),ob.name
    assert bm.calc_volume(signed=True)>0,ob.name
    bm.to_mesh(ob.data)
    bm.free()
    ob.data.update()
for i in range(idle["embers"]):
    p=idle["ember_radius_px"]*rng.uniform(.52,1.14)
    ember=lathe(1,f"Искра {i+1:02}",[(-p*1.6,p*.12),(0,p),(p*2.1,p*.09)],
                ["Cinder","Heart"],5,Vector(),uv_size=(.1,.2))
    side=(-1)**i
    x=side*rng.uniform(46,111)
    y=rng.uniform(-50,50)
    row=rng.uniform(190,329)
    birth=step*round((i+rng.uniform(-.24,.24))*period/(step*idle["embers"]))/period
    life=rng.uniform(.125,.24)
    for frame in range(0,period+1,step):
        f=((frame%period)/period-birth)%1
        t=min(f/life,1)
        loc=at(x+side*(52*t+12*sin(t*7+i)),y+22*sin(t*4+i),row-idle["travel_px"]*t)
        ember.location=unit*loc
        ember.rotation_euler=(.3*sin(7*t),.46*cos(6*t+i),i+t*3)
        s=max(.00001,sin(pi*t)**.83)
        ember.scale=(s,s,s)
        for field in ("location","rotation_euler","scale"):
            ember.keyframe_insert(data_path=field,frame=frame+1)
    repeat_action(ember,"Уголёк • %02d"%(i+1))
scene.frame_set(1)
bpy.context.view_layer.update()
for a in bpy.context.screen.areas:
    if a.type!='VIEW_3D':continue
    space=a.spaces.active
    space.overlay.show_extras=False
    space.overlay.show_floor=False
    space.overlay.show_axis_x=space.overlay.show_axis_y=False
    space.overlay.show_cursor=False
    space.overlay.show_relationship_lines=False
    space.clip_start=.001
    sh=space.shading
    sh.type='SOLID'
    sh.light='STUDIO'
    sh.studio_light='paint.sl'
    sh.color_type='TEXTURE'
    sh.show_specular_highlight=False
    sh.background_type='VIEWPORT'
    sh.background_color=(.012,.021,.047)
    view=space.region_3d
    view.view_location=(0,0,C['height_m']/2)
    view.view_rotation=Euler((1.49,0,.16)).to_quaternion()
    view.view_distance=C["height_m"]*1.69
    view.view_perspective='ORTHO'
bpy.context.view_layer.objects.active=bpy.data.objects["Пламя • поток"]
print('Triangles',sum(len(m.loop_triangles) for m in bpy.data.meshes))
bpy.ops.wm.save_as_mainfile(filepath=str(BASE/"StaffFire.blend"),compress=True)
