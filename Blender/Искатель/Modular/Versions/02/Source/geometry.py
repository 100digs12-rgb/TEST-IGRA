"""Model coordinates are (right, down, forward), in 1/252 metre units."""
import numpy as np
from mathutils import Vector,Matrix,Euler
from collections import defaultdict
PX=252.
def pos(x,y,d):return Vector((x,-d,482-y))/PX
def point(v):return (v.x*PX,482-v.z*PX,-v.y*PX)
def clamp(v,a=0,b=1):return max(a,min(b,v))
def mix(a,b,t):return a+(b-a)*t
def curve(seq,y):
    if y<=seq[0][0]:return seq[0][1:]
    for a,b in zip(seq,seq[1:]):
        if y<=b[0]:return [mix(u,v,(y-a[0])/(b[0]-a[0])) for u,v in zip(a[1:],b[1:])]
    return seq[-1][1:]
def sp(q,p):return math.copysign(abs(q)**p,q)
def ellipse(k,n,p):return (sp(cos(k*2*pi/n),p),sp(sin(k*2*pi/n),p))
def node_object(name,data,collection):
    o=bpy.data.objects.new(name,data)
    collection.objects.link(o)
    return o
def group(parent,name):
    g=bpy.data.collections.new(name)
    parent.children.link(g)
    return g
root=group(S.collection,'Искатель • Modular')
groups={k:group(root,str(i+1).zfill(2)+' '+k) for i,k in enumerate(['Скелет','Контроллеры','Тело','Лицо','Волосы','Комбинезон','Капюшон','Очки','Разгрузка','Пояс','Карманы','Перчатки','Ботинки'])}
rig=node_object('Seeker',bpy.data.armatures.new('Seeker Rig'),groups['Скелет'])
rig.data.display_type='STICK'
rig.show_in_front=True
rig['Team']=[.012,.826,.85]
rig.id_properties_ui('Team').update(subtype='COLOR',min=0.,max=1.,description='Цвет игрока')
def drive(owner,attr,path,mult=1,idx=None):
    f=owner.driver_add(attr) if idx is None else owner.driver_add(attr,idx)
    drv=f.driver
    var=drv.variables.new();var.name='v'
    var.targets[0].id=rig;var.targets[0].data_path=path
    drv.expression='v*'+str(mult)
    return f
bones={}
def bone(k,p,parent='',end=None,category='Body'):
    origin=pos(*p)
    bones[k]=(origin,pos(*end) if end else origin+Vector((0,.042,0)),parent,category)
materials={}
texdir=D/'Maps'
texdir.mkdir(exist_ok=True)
def rgb(h):return np.array([int(h[k:k+2],16)/255 for k in (0,2,4)])
def texture(name,hexcolor,kind):
    # Authored, tileable pixel colours. Eight lighting levels keep the facets legible in Workbench.
    rng=np.random.default_rng(120+len(materials))
    size=64
    Y,X=np.mgrid[:size,:size]
    base=rgb(hexcolor)
    a=np.full((size,size,3),base)
    a*=1+rng.normal(0,{'cloth':.022,'scuff':.026,'leather':.024,'skin':.007,'rubber':.015}.get(kind,.004),(size,size,1))
    if kind in ('cloth','scuff','leather','rubber'):
        for j in range({'cloth':20,'scuff':38,'leather':12,'rubber':18}[kind]):
            x,y=rng.integers(0,size,2)
            for _ in range(rng.integers(2,13)):
                x=(x+rng.integers(-1,2))%size;y=(y+rng.integers(-1,2))%size
                a[y,x]=base*rng.choice([.6,.72,1.14])
                if kind=='scuff' and rng.random()<.58:a[y,x]=rgb('783841')*rng.uniform(.8,1.35)
        if kind=='leather':a[(Y%16==1)&(X%6<3)]*=1.24
    if kind=='metal':a[(X-Y//2)%19<4]*=1.2
    if kind=='glass':a[(X+Y)%30<6]*=1.28
    if kind=='seam':a[(X%8<5)&(abs(Y-32)<4)]=rgb('f2bc71')
    if kind=='distress':
        # mottled outer spatter and broad dark scuffs, aligned to physical contact zones
        Y1=Y//2*2+rng.normal(0,1.1,(32,32)).repeat(2,0).repeat(2,1)
        X1=X//2*2+rng.normal(0,1.1,(32,32)).repeat(2,0).repeat(2,1)
        r=np.sqrt((Y1-33)**2+(X1-31)**2)
        d=r+rng.normal(0,1.35,(32,32)).repeat(2,0).repeat(2,1)
        a[d<11.3]=rgb('a05428')
        a[d<10]=rgb('793c39')
        a[d<6.45]=rgb('502741')
        a[(d>=11)&(r<21)&(rng.random((32,32)).repeat(2,0).repeat(2,1)<.135)]=rgb('723344')
        a*=rng.uniform(.86,1.08,(64,64,1))
    if kind in ('cloth','scuff','rubber','leather'):
        for index in range(13 if kind=='cloth' else 24):
            u,v=rng.integers(0,64,2)
            for _ in range(rng.integers(2,7)):
                u=(u+rng.integers(-2,3))%64;v=(v+rng.integers(-2,3))%64
                a[u:u+2,v:v+2]=base*rng.uniform(.51,.89) if kind!='scuff' else rgb('813d31')
    # A continuous UV field, drawn from analytic colour falloffs, follows each facial loop.
    if kind=='face':
        u=(X+.5)*100/64-50
        v=142-(Y+.5)*105/64
        red=np.exp(-((abs(u)-30)/10.8)**2-((v-112)/6.7)**2)
        temple=np.clip((abs(u)-28)/15,0,1)**1.45
        fringe=np.clip((78-v+.25*abs(u))/14,0,1)
        bounce=np.exp(-(u/22)**2-((v-121)/16)**2)
        jaw=np.clip((v-130+abs(u)*.29)/10,0,1)**2
        a-=red[:,:,None]*[.009,.143,.072]
        a-=temple[:,:,None]*[.245,.203,.12]
        a-=fringe[:,:,None]*[.32,.234,.153]
        a-=jaw[:,:,None]*[.28,.208,.12]
        a+=bounce[:,:,None]*[.028,.037,.019]
        a+=rng.uniform(-.009,.009,(64,64,1))
    # Byte images take sRGB samples. Keep the dark end warm.
    buf=np.ones((512,64,4),dtype='f')
    for j in range(8):
        col=np.clip(a*(.45+.089*j),0,1)
        if kind in ('cloth','scuff'): col[:,:,1]*=.72+.045*j
        buf[j*64:j*64+64,:,:3]=col
    img=bpy.data.images.new('Woven_'+name,64,512,alpha=False)
    img.pixels.foreach_set(buf.ravel())
    img.filepath_raw=str(texdir/(name+'.png'));img.file_format='PNG';img.save();img.pack()
    return img
def make_material(name,color,kind):
    m=bpy.data.materials.new(name)
    m.diffuse_color=tuple(rgb(color)**2.2)+(1,)
    m.use_nodes=True
    bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    bs.inputs['Base Color'].default_value=m.diffuse_color
    bs.inputs['Roughness'].default_value={'glass':.14,'metal':.3,'leather':.58}.get(kind,.81)
    if kind=='metal':bs.inputs['Metallic'].default_value=.55
    if kind.startswith('accent'):
        scale={'accent':1,'accent_low':.42,'accent_mid':.74,'accent_deep':.16}[kind]
        for c in range(3):
            drive(m,'diffuse_color',f'["Team"][{c}]',scale,c)
            drive(bs.inputs['Base Color'],'default_value',f'["Team"][{c}]',scale,c)
    else:
        t=m.node_tree.nodes.new('ShaderNodeTexImage')
        t.location=(-470,200);t.image=texture(name,color,kind);t.interpolation='Closest'
        m.node_tree.nodes.active=t
        m.node_tree.links.new(t.outputs['Color'],bs.inputs['Base Color'])
    materials[name]=m
for entry in PALETTE:make_material(*entry)
for s in ('L','R'):make_material('Patina.'+s,'ffac15','distress')
# Mesh parts retain their own origin and are attached after edit bones are built.
objects=[]
def mesh(name,verts,faces,mat,b,weights=None,uv=None,pivot=None):
    data=bpy.data.meshes.new(name)
    data.from_pydata(verts,[],faces);data.update()
    colors=[mat]*len(faces) if isinstance(mat,str) else mat
    # Continuous garment coordinates through the seam between the thigh and shin.
    if name.startswith(('Leg • thigh','Leg • calf','Sleeve • forearm')):
        side=1 if name.endswith('.L') else -1
        limb=name.startswith('Leg')
        for k,f in enumerate(data.polygons):
            x,y,d=point(f.center)
            if d<10 or colors[k]=='Team' or len(f.vertices)>4:continue
            if (limb and 338<=y<395) or (not limb and 237<=y<=263):
                colors[k]='Patina.'+name[-1]
                width=91 if limb else 53
                height=92 if limb else 41
                cx=34*side if limb else 55*side
                cy=367 if limb else 249
                uv[k]=[(.5+(a-cx)/width,.5+(b-cy)/height) for a,b,c in (point(verts[q]) for q in f.vertices)]
    unique=list(dict.fromkeys(colors))
    for k in unique:data.materials.append(materials[k])
    layer=data.uv_layers.new(name='Surface')
    coords=[]
    for i,f in enumerate(data.polygons):
        f.material_index=unique.index(colors[i])
        normal=f.normal
        l=clamp(.56+.385*normal.z-.185*normal.y-.155*normal.x)
        row=round(7*l)
        if name.startswith(('Lining','Hood fold','Hair root','Armpit','Ridge bottom')):row=max(0,row-2)
        if name.startswith(('Shell','Overall','Sleeve','Leg','Forearm','Boot','Glove','Pouch','Hood panel','Face','Hood trim')):
            row=clamp(row+int(1.05*sin(i*8.15)),0,7)
        if colors[i]=='Skin':row=clamp(round(5.5+1.6*normal.z-1.08*normal.y-.62*normal.x),4,7)
        if colors[i] in ('Ink','Pearl','Iris','Gold','Snow','Smile','Freckle','Raven','Lip'):row=6
        if colors[i]=='Complexion':
            row=6 if normal.y<-.4 else 5
            if normal.z<-.71 and abs(f.center.x)*PX>32:row=4
            if abs(f.center.x)*PX<28:row=6
            pairs=[(clamp((x+50)/100),clamp((142-y)/105)) for x,y,d in (point(verts[j]) for j in f.vertices)]
        elif uv and i<len(uv):
            pairs=uv[i]
        else:
            axis=max(range(3),key=lambda j:abs(normal[j]))
            pts=[verts[j] for j in faces[i]]
            pairs=[(p[(axis+1)%3],p[(axis+2)%3]) for p in pts]
            u0,v0=map(min,zip(*pairs))
            pairs=[(clamp((u-u0)*4),clamp((v-v0)*4)) for u,v in pairs]
        for u,v in pairs:coords.extend([u,(row+.015+.97*v)/8])
    layer.uv.foreach_set('vector',coords)
    ob=node_object(name,data,groups[section])
    ob['joint']=b
    objects.append((ob,b,weights,pivot))
    return ob
def strip(name,rings,mat,b,cap=True,weights=None,pivot=None,reverse=False):
    n=len(rings[0]);f=[];m=[];uv=[]
    for j in range(len(rings)-1):
        for i in range(n):
            a=j*n+i;c=j*n+(i+1)%n
            f.append((a,c,c+n,a+n))
            m.append(mat if isinstance(mat,str) else mat[j])
            v=j/(len(rings)-1);w=(j+1)/(len(rings)-1)
            uv.append([(i/n,v),((i+1)/n,v),((i+1)/n,w),(i/n,w)])
    if cap:
        k=(len(rings)-1)*n
        f.extend([tuple(reversed(range(n))),tuple(range(k,k+n))]);m.extend([m[0],m[-1]])
    if reverse:f=[t[::-1] for t in f];uv=[t[::-1] for t in uv]
    return mesh(name,[v for r in rings for v in r],f,m,b,weights,uv,pivot)
def loft(name,rows,mat,b,n=16,p=.86,fold=0,weights=None,cap=True):
    rings=[]
    for j,(y,x,d,w,h) in enumerate(rows):
        ring=[]
        for i in range(n):
            u,v=ellipse(i,n,p)
            t=fold*sin(i*2.39+j*1.63) if j not in (0,len(rows)-1) else 0
            ring.append(pos(x+(w+t*.4)*u,y+t,d+(h+t*.43)*v))
        rings.append(ring)
    return strip(name,rings,mat,b,cap,weights)
def blob(name,center,size,m,b,n=12,p=1,weights=None):
    x,y,d=center;w,h,r=size
    return loft(name,[(y+h*sin(t),x,d,w*cos(t),r*cos(t)) for t in [-1.46,-1.03,-.57,0,.57,1.03,1.46]],m,b,n,p,weights=weights)
def pad(name,center,size,m,b,angle=0,bevel=.13,n=12,p=.42,weights=None):
    x,y,d=center;w,h,r=[t*.5 for t in size]
    cut=min(w,h,r)*bevel*2
    rows=[]
    for dz,k in [(-r,cut),(-r+cut,0),(r-cut,0),(r,cut)]:
        row=[]
        for j in range(n):
            u,v=ellipse(j,n,p)
            u*=(w-k);v*=(h-k)
            row.append(pos(x+u*cos(angle)-v*sin(angle),y+u*sin(angle)+v*cos(angle),d+dz))
        rows.append(row)
    return strip(name,rows,m,b,weights=weights,reverse=True)
def tube(name,points,r,m,b,n=7,weights=None):
    pts=[pos(*q) for q in points];rings=[];u=None
    for j,a in enumerate(pts):
        axis=(pts[min(j+1,len(pts)-1)]-pts[max(0,j-1)]).normalized()
        if u is None or abs(u.dot(axis))>.97:
            u=axis.cross(Vector((0,1,0)) if abs(axis.y)<.9 else Vector((1,0,0))).normalized()
        u=(u-axis*u.dot(axis)).normalized()
        v=axis.cross(u)
        radius=r[j] if isinstance(r,(list,tuple)) else r
        rings.append([a+(u*cos(k*2*pi/n)+v*sin(k*2*pi/n))*radius/PX for k in range(n)])
    return strip(name,rings,m,b,weights=weights)
def patch(name,outline,d,m,b,thick=1):
    ring=[pos(x,y,d(x,y) if callable(d) else d) for x,y in outline]
    if sum(a.x*c.z-a.z*c.x for a,c in zip(ring,ring[1:]+ring[:1]))<0:ring.reverse()
    return strip(name,[[q+Vector((0,thick/PX,0)) for q in ring],ring],m,b)
def between(b1,b2,fn):
    def weight(x,y,d):
        t=clamp(fn(x,y,d))
        return {b1:1-t,b2:t}
    return weight
morphs=[]
def morph(ob,name,fn,control):
    if not ob.data.shape_keys:ob.shape_key_add(name='Basis')
    shape=ob.shape_key_add(name=name)
    for i,v in enumerate(ob.data.vertices):
        shape.data[i].co=pos(*fn(*point(v.co)))
    morphs.append((ob,shape.name,control))
    return shape
