"""Assemble the three approved upgrades from the packed Refit2 collection."""
import bpy, bmesh, json, math, sys
import numpy as np
from mathutils import Vector, Matrix, Euler
from math import sin, cos, pi, tau
from pathlib import Path

BASE=Path(__file__).resolve().parents[1]
COMMON=BASE.parent/'Refit2'
cfg=json.loads((BASE/'Config/rarities.json').read_text(encoding='utf-8'))
common=json.loads((COMMON/'Config/staff.json').read_text(encoding='utf-8'))
bottom=common['floor_px']
unit=common['height_m']/(bottom-common['top_px'])
assert bpy.app.background and not bpy.data.filepath
def pt(x,y,row):
    return Vector((x,y,bottom-row))

def fresh():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s=bpy.context.scene
    s.unit_settings.system='METRIC'
    s.render.fps=common['idle']['fps']
    s.frame_end=round(s.render.fps*common['idle']['seconds'])
    s.sync_mode='FRAME_DROP'
    s.view_settings.view_transform='Standard'
    return s

def append(path,key):
    with bpy.data.libraries.load(str(path),link=False) as (available,selected):
        assert key in available.collections
        selected.collections=[key]
    col=selected.collections[0]
    bpy.context.scene.collection.children.link(col)
    bpy.context.view_layer.update()
    return col

def setup_view(distance,ob):
    bpy.context.view_layer.objects.active=ob
    for area in bpy.context.screen.areas:
        if area.type!='VIEW_3D':continue
        s=area.spaces.active
        for k in ['extras','floor','axis_x','axis_y','cursor','relationship_lines']:
            setattr(s.overlay,'show_'+k,False)
        s.clip_start=.001
        s.shading.type='SOLID'
        s.shading.light='STUDIO'
        s.shading.studio_light='paint.sl'
        s.shading.color_type='TEXTURE'
        s.shading.show_specular_highlight=False
        s.shading.background_type='VIEWPORT'
        s.shading.background_color=(.012,.021,.047)
        r=s.region_3d
        r.view_location=(0,0,common['height_m']/2)
        r.view_rotation=Euler((pi/2,0,0)).to_quaternion()
        r.view_distance=distance
        r.view_perspective='ORTHO'
    bpy.context.scene.frame_set(1)
    bpy.context.view_layer.update()

def tint(key,hexcolor):
    folder=BASE/'Textures'/tier
    folder.mkdir(parents=True,exist_ok=True)
    template=mats.get(key,mats['Brass'])
    material=template.copy()
    material.name=tier+'.'+key
    tex=material.node_tree.nodes.active
    source=tex.image
    w,h=source.size
    # Retain grain and pixel size, remap the palette in sRGB.
    data=np.array(source.pixels[:],dtype='f').reshape(h,w,4)
    detail=data[:,:,:3].max(axis=2)
    detail=np.clip(detail/detail.mean(),.5,1.56)
    rgb=np.array(list(bytes.fromhex(hexcolor)))/255
    data[:,:,:3]=np.clip(detail[:,:,None]*rgb,0,1)
    img=bpy.data.images.new(tier+'.'+key,width=w,height=h,alpha=False)
    img.pixels.foreach_set(data.ravel())
    img.file_format='PNG'
    img.filepath_raw=str(folder/(key+'.png'))
    img.save()
    img.pack()
    tex.image=img
    material.diffuse_color=(*(rgb**2.2),1)
    if key in mats:
        template.user_remap(material)
    mats[key]=material

def mesh(group,name,points,faces,keys,uv):
    origin=sum(points,Vector())/len(points)
    me=bpy.data.meshes.new(name)
    me.from_pydata([(p-origin)*unit for p in points],[],faces)
    slots=list(dict.fromkeys(keys))
    for k in slots:me.materials.append(mats[k])
    for f,k in zip(me.polygons,keys):f.material_index=slots.index(k)
    layer=me.uv_layers.new(name='UV')
    layer.data.foreach_set("uv",np.asarray(uv,'f').ravel())
    assert not me.validate(),name
    bm=bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    assert all(e.is_manifold for e in bm.edges) and bm.calc_volume(signed=True)>0,name
    bm.to_mesh(me)
    bm.free()
    me.update()
    o=bpy.data.objects.new(name,me)
    groups[group].objects.link(o)
    o.parent=root
    o.location=origin*unit
    return o

def sweep(group,name,rings,paint,closed=False):
    n=len(rings[0])
    count=len(rings)
    faces,uv,colors=[],[],[]
    path=[sum(r,Vector())/n for r in rings]
    length=0.
    for j in range(count if closed else count-1):
        k=(j+1)%count
        u=length
        length+=(path[k]-path[j]).length/360
        if length-u<1e-5:length+=.012
        for i in range(n):
            l=(i+1)%n
            faces.append((j*n+i,j*n+l,k*n+l,k*n+i))
            colors.append(paint(j,i))
            uv.extend([(u,i/n*.36),(u,(i+1)/n*.36),(length,(i+1)/n*.36),(length,i/n*.36)])
    if not closed:
        for j in (0,count-1):
            faces.append(tuple(j*n+i for i in range(n)))
            colors.append(paint(max(j-1,0),0))
            uv.extend([(.5+.13*cos(tau*i/n),.5+.13*sin(tau*i/n)) for i in range(n)])
    return mesh(group,name,[p for ring in rings for p in ring],faces,colors,uv)

def lathe(group,name,profile,colors,n=20):
    rings=[[pt(r*cos(tau*i/n),r*sin(tau*i/n),row) for i in range(n)] for row,r in profile]
    return sweep(group,name,rings,lambda j,i:colors[j])

def coin(group,name,x,row,r,d,kind='stone'):
    # The bezel is a single solid mount, extending to its mirrored back.
    prof=[(d+5,.91),(d+8,1),(d+14,.95),(d+17,.81),(d+15,.73)]
    outer=['Bronze','Brass','Gold','Bronze']
    if kind=='stone':
        prof.extend([(d+18,.65),(d+21,.49),(d+23,.23)])
        outer.extend(['GemDeep','Gem0','Gem0'])
    else:
        prof.extend([(d+19,.64),(d+22,.35)])
        outer.extend(['Brass','Gold'])
    rows=[(-y,s) for y,s in reversed(prof)]+prof
    rings=[[pt(x+r*s*cos(tau*i/16),-y,row+r*s*sin(tau*i/16)) for i in range(16)] for y,s in rows]
    colors=outer[::-1]+['Bronze']+outer
    def facet(j,i):
        if kind=='stone' and (j<=1 or j>=len(colors)-2):
            if i==10:return 'Glint'
            if i in (9,11):return 'Rim0'
            if i in (1,2,3,4,5) and (j==1 or j==len(colors)-2):return 'GemDeep'
        return colors[j]
    return sweep(group,name,rings,facet)

def diamond(group,name,x,row,w,h,depth,colored=True,angle=0,yoffset=0):
    profile=[(0,1),(depth*.62,1),(depth*.72,.87),(depth*.74,.76),(depth*.84,.55),(depth,.055)]
    rows=[(-d,r) for d,r in reversed(profile[1:])]+profile
    def vertex(i,d,r):
        a,b=w*cos(pi*i/2)*r,h*sin(pi*i/2)*r
        return pt(x+a*cos(angle)-b*sin(angle),yoffset-d,row+a*sin(angle)+b*cos(angle))
    rings=[[vertex(i,d,r) for i in range(4)] for d,r in rows]
    def paint(j,i):
        k=max(j-5,4-j)
        if k<3:return ['Bronze','Gold','Brass'][k]
        if colored:return ['Gem0','GemDeep','Gem0','Rim0'][(i+k)%4] if k==3 else ['GemDeep','Gem0','Rim0','Gem0'][i]
        return ['Bronze','Brass','Gold','Brass'][i]
    sweep(group,name,rings,paint)

# Sweep a ridged blade along a rounded path. Widths are half-widths measured on the artwork.
def blade(group,name,style,y,depth,points,side=1):
    points=np.array(points,dtype=float)
    smooth=[points[0]]
    for a,b,c in zip(points,points[1:],points[2:]):
        smooth.extend([.26*a+.74*b,.74*b+.26*c])
    smooth.append(points[-1])
    profile=[(-1,0),(-.81,-.57),(-.52,-.74),(0,-1),(.52,-.74),(.81,-.57),(1,0),
             (.81,.57),(.52,.74),(0,1),(-.52,.74),(-.81,.57)]
    bands={'black':['Gold','Brass','Steel','Shade','Brass','Bronze'],
           'bronze':['Gold','Gold','Brass','Bronze','Brass','Bronze'],
           'red':['Gold','Brass','RubyEdge','Lacquer','Gold','Bronze'],
           'gold':['Gold','Brass','Gold','Brass','Brass','Bronze'],
           'light':['Gem0','Rim0','Rim0','Gem0','Gem0','GemDeep']}[style]
    rings=[]
    for j,(x,z,w) in enumerate(smooth):
        dx,dz=(smooth[min(j+1,len(smooth)-1)]-smooth[max(j-1,0)])[:2]
        length=math.hypot(dx,dz)
        dx,dz=dx/length,dz/length
        thickness=min(depth,w*1.35)
        rings.append([pt(side*(x+dz*w*f),y+g*thickness,z-dx*w*f) for f,g in profile])
    sweep(group,name,rings,lambda j,i:bands[min(i,11-i)])

def leafset(group,label,design,mirror=True):
    for i,(style,y,depth,points) in enumerate(design):
        for side in ([1,-1] if mirror else [1]):
            blade(group,label+f' {i+1}.'+('R' if side>0 else 'L'),style,y,depth,points,side)
            if group in (4,7) or tier=='Rare':
                blade(group,label+f' {i+1} • оборот.'+('R' if side>0 else 'L'),style,-y,depth,points,side)

def halo(h):
    x,z,y,row=h['radius_x'],h['radius_z'],h['depth'],h['center']
    def arc(name,rx,rz,r,depth,start,end,n,full=False):
        section=[(-1,-.48),(-.78,-1),(.41,-1),(.83,-.76),(1,-.32),(1,.32),(.83,.76),(.41,1),(-.78,1),(-1,.48)]
        rings=[]
        for i in range(n if full else n+1):
            t=start+(end-start)*i/n
            taper=1 if full else min(1,(min(i,n-i)+.3)/4)
            rings.append([pt((rx+a*r*taper)*cos(t),y+b*depth*taper,row-(rz+a*r*taper)*sin(t)) for a,b in section])
        sweep(2,name,rings,lambda j,i:['Bronze','Brass','Gold','Gold','Brass','Gold','Gold','Brass','Bronze','Bronze'][i],full)
    arc('Солнечный венец',x,z,13,12,0,tau,64,True)
    for side in (-1,1):
        a=pi if side<0 else 0
        arc('Серп венца',h['outside_x'],z+23,9,10,a-.947,a+.947,26)
        for x1,z1,x2,z2 in h['rays']:
            dx,dz=(x2-x1)*side,z2-z1
            diamond(2,'Луч',side*(x2+x1)/2,(z1+z2)/2,24,math.hypot(dx,dz)/2,17,False,math.atan2(dx,-dz),y)
        blade(2,'Связка венца','gold',y,10,[[side*163,210,6],[side*180,213,12],[side*221,210,7]])
        blade(2,'Перемычка','gold',y,9,[[side*157,186,4],[side*180,180,7],[side*206,171,4]])
        blade(2,'Опора венца','gold',84,23,[[side*22,393,12],[side*78,373,17],[side*144,329,10],[side*191,282,3]])

def change(obj,swap):
    for slot in obj.material_slots:
        for src,dst in swap.items():
            if slot.material==mats[src]:
                slot.material=mats[dst]
                break

def throat():
    profile=[(728,28),(721,32),(714,30),(634,32),(579,40),(547,48),(512,60),(490,54)]
    # Flatten the upper socket into the space between the two round bezels.
    depths=[28,32,30,32,36,32,24,21]
    rings=[[pt(r*cos(tau*i/20),d*sin(tau*i/20),row) for i in range(20)] for (row,r),d in zip(profile,depths)]
    sweep(4,'Втулка',rings,lambda j,i:['Brass','Gold','Steel','Steel','Steel','Steel','Shade'][j])
    for side in (-1,1):
        rings=[]
        for (row,_),r,w in zip(profile,depths,[2,4,4,5,6,9,1]):
            rings.append([pt(w*cos(tau*i/8),side*(r-1+4*sin(tau*i/8)),row) for i in range(8)])
        sweep(4,'Прожилка втулки',rings,lambda j,i:'Rim0' if i in (1,2) else 'Gem0')
    trim=[['gold',-23,10,[[12,688,1],[18,630,6],[32,604,9],[45,581,9],[53,547,1]]]]
    if tier=='Legendary':
        for offset in range(4):
            z=660-18*offset
            trim.append(['gold',-34,6,[[0,z,1],[9,z-15,7],[20,z-31,1]]])
        diamond(4,'Колос',0,564,11,26,47,False)
        trim.extend([['gold',-25,9,[[9,638,2],[13,600,7],[32,568,13],[71,541,10],[85,513,1]]],
                     ['red',-17,11,[[30,598,2],[49,573,11],[72,562,9],[92,540,1]]]])
    leafset(4,'Золотые перья',trim)

def save(name):
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(BASE/(name+'.blend')),compress=True)

for index,(tier,sty) in enumerate(cfg['styles'].items(),1):
    scene=fresh()
    scene.name='Посох огня • '+sty['label']
    col=append(COMMON/'StaffFire.blend','StaffFire')
    root=bpy.data.objects['StaffFire']
    groups={int(g.name[:2]):g for g in col.children}
    mats={m.name.split('.')[-1]:m for m in bpy.data.materials if m.name.startswith('StaffFire.')}
    for k,v in sty['palette'].items(): tint(k,v)
    for o in list(col.all_objects):
        if o.name.startswith(('Обруч 1','Чашка • заклёпка')) or (tier!='Rare' and o.name.startswith('Обруч 4')):
            o.users_collection[0].objects.unlink(o)
        elif o.name=='Ясень':o.name=sty['wood']
        elif 'синий кристалл' in o.name:o.name=o.name.replace('синий ','')
        elif o.name=='Клёпаная чашка':
            change(o,{'Steel':'Brass','SteelEdge':'Gold'})
        elif o.name=='Латунный башмак' and tier!='Rare':
            change(o,{'Brass':'Steel'})
            o.name='Окованный башмак'
        elif 'оправа' in o.name and tier=='Legendary':
            change(o,{'Brass':'SteelEdge','Gold':'Steel','Bronze':'Shade'})
        elif o.name=='Кожаная лента' and tier=='Legendary':
            change(o,{'HideEdge':'Gold'})
            # Seat a fine gold wire along the raised edge of the wrap.
            rings=[]
            for j in range(193):
                v=j/192
                a=tau*common['wrap']['turns']*v-pi/2
                row=common['grip_px']+common['wrap']['pitch_px']*(3-6*v)-15
                radius=30.5-2.6*np.clip((abs(row-common['grip_px'])-89)/13,0,1)
                rings.append([pt((radius+1.65*cos(tau*i/6))*cos(a),(radius+1.65*cos(tau*i/6))*sin(a),row+1.65*sin(tau*i/6)) for i in range(6)])
            sweep(5,'Золотая нить',rings,lambda j,i:'Gold' if (i+j)%3 else 'Brass')
    crest=sty['crest']
    if tier=='Rare':
        lathe(6,'Кант рукояти',[(790,31),(788,37),(782,37),(780,33)],['Bronze','Brass','Gold'])
    else:
        crest=[[kind,y+43,d,p] for kind,y,d,p in crest]
        throat()
        for side in (-1,1):
            blade(2,'Плечо чаши','black',0,25,[[46,556,4],[61,522,17],[64,483,22],[69,435,24],[94,403,26],[99,381,12]],side)
            coin(2,'Кнопка чаши',side*52,387,11,57,'plain')
        wide=81 if tier=='Legendary' else 56
        shoe=bpy.data.objects['Окованный башмак']
        shoe.scale.x=shoe.scale.y=.78
        lathe(7,'Золотая подошва',[(1688,wide-5),(1684,wide),(1676,wide-2),(1673,wide-9),(1650,wide-14),(1644,wide-10),(1639,36)],['Bronze','Brass','Gold','Steel','Gold','Brass'],16)
        row,w,h=sty['bottom_jewel']
        diamond(7,'Камень пятки',0,row,w,h,49)
        for row,h in common['bands'][1:3]:
            for e in (-1,1):
                z=row+e*(h/2-5)
                lathe(6,'Кант рукояти',[(z+4,33),(z+2,37),(z-2,37),(z-4,33)],['Bronze','Brass','Gold'])
    leafset(2,'Крыло чаши',crest)
    leafset(7,'Накладка пятки',sty['shoe'],tier!='Rare')
    for side in (-1,1):
        w=sty['stone_width']
        diamond(3,'Боковая грань',side*sty['stone_x'],485,w,w*1.22,48,tier!='Rare')
        rare=tier=='Rare'
        coin(2,'Розетка',side*sty['boss_x'],sty['boss_row'],12 if rare else 26,82 if rare else 30,'plain' if rare else 'stone')
    if 'halo' in sty:
        halo(sty['halo'])
        leafset(4,'Насечка древка',[['gold',-22,8,p] for p in sty['inlays']],False)
    for key in ('Gem0','Rim0'):mats[key].name=tier+'.'+key[:-1]+str(index)
    root['rarity']=tier
    root['reference']=sty['reference']+'.png'
    setup_view(3.45,root)
    save(tier)

scene=fresh()
scene.name='Посохи огня'
for i,tier in enumerate(['Common',*cfg['styles']]):
    col=append(COMMON/'StaffFire.blend' if i==0 else BASE/(tier+'.blend'),'StaffFire')
    col.name=str(i+1)+' • '+('Обычный' if i==0 else cfg['styles'][tier]['label'])
    root=next(o for o in col.all_objects if o.parent is None)
    root.name='StaffFire.'+tier
    root.location.x=(i-1.5)*cfg['spacing_m']
    # Keep the individual assets at phase zero. Stagger the four loops on the display stand.
    for obj in col.all_objects:
        if obj.type!='MESH': continue
        data=obj.data.shape_keys or obj
        if not data.animation_data:continue
        for layer in data.animation_data.action.layers:
            for strip in layer.strips:
                for bag in strip.channelbags:
                    for curve in bag.fcurves:
                        for p in curve.keyframe_points:p.co.x-=[0,39,73,137][i]
                        curve.update()
setup_view(3.55,root)
save('Lineup')
