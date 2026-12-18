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
    size=64
    Y,X=np.mgrid[:size,:size]
    base=rgb(hexcolor)
    a=np.full((size,size,3),base)
    # Large quiet surfaces. The stepped highlights follow a common direction
    # and repeat across the UV seam. Hair, rubber and skin have no grain.
    if kind in ('cloth','scuff','leather'):
        warp=(X//4+2*(Y//8))%16
        a[warp<3]*=1.032
        a[warp>=14]*=.97
    if kind=='metal':a[(X-Y//2)%64<13]*=1.095
    if kind=='seam':a[(X%16<10)&(abs(Y-32)<3)]=base*1.14
    if name.startswith('Wear_'):
        region=name.split('_')[1]
        for kind_id,cx,cy,flip,opacity in WEAR_LAYOUT[region]:
            strength,stencil=CLOTH_MARKS[kind_id]
            for j,line in enumerate(stencil):
                row=32+cy-len(stencil)//2+j
                for k,letter in enumerate(line):
                    if letter==' ':continue
                    col=32+cx+flip*(k-len(stencil[0])//2)
                    a[row,col]=mix(base,rgb(WEAR_TONES[int(letter)-1]),opacity*strength*WEAR_STRENGTH)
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
    # Byte images take sRGB samples. Keep the dark end warm.
    buf=np.ones((512,64,4),dtype='f')
    for j in range(8):
        if kind in ('cloth','scuff','distress'):
            col=a*FABRIC_SHADE[j]
            col[:,:,1]*=.81+.031*j
        elif kind in ('leather','rubber','hair','metal','seam'):
            col=a*(.59+.068*j)
        else:
            col=a*(.45+.089*j)
        col=np.clip(col,0,1)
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
objects=[]
fabric={label:(base,kind) for label,base,kind in PALETTE if kind in ('cloth','scuff')}
def garment(name,x,y,d):
    # Bind-space coordinates keep the texel pitch the same across the knee joint.
    side=name[-1]
    sign=1 if side=='L' else -1
    if name.startswith('Leg •'):
        if d>6 and 325<y<397:return 'Knee.'+side,lambda a,v,c:((a-34*sign)*sign*.92,(v-367)*.92)
        if d<-6 and 358<y<397:return 'Heel.'+side,lambda a,v,c:(a-34*sign,v-389)
    if name.startswith('Sleeve • forearm.') and y>230 and x*sign>34:
        return 'Cuff.'+side,lambda a,v,c:(20*math.atan2(c,a*sign-52),v-250)
    if name=='Overall • jacket' and y>195:
        return ('Waist' if d>=0 else 'Back'),lambda a,v,c:(a,v-219)
    if name=='Shell • hood' and 59<y<125 and abs(x)>48:
        return 'Temple.'+('L' if x>0 else 'R'),lambda a,v,c:(c+24,v-95)
    if name=='Nape':return 'Nape',lambda a,v,c:(a,v-59)
    if name.startswith('Pouch • cargo.') and name.endswith('cover'):
        return 'Flap',lambda a,v,c:(c-16,v-305)
    return None
def weave(name,data,verts,colors,uv):
    for k,f in enumerate(data.polygons):
        if colors[k] not in fabric or len(f.vertices)>4:continue
        mapping=garment(name,*point(f.center))
        if not mapping:continue
        region,plane=mapping
        mat='Wear_'+region+'_'+colors[k]
        if mat not in materials:make_material(mat,*fabric[colors[k]])
        colors[k]=mat
        uv[k]=[tuple(clamp(.5+v/124,.01,.99) for v in plane(*point(verts[q]))) for q in f.vertices]
def mesh(name,verts,faces,mat,b,weights=None,uv=None,pivot=None):
    data=bpy.data.meshes.new(name)
    data.from_pydata(verts,[],faces);data.update()
    colors=[mat]*len(faces) if isinstance(mat,str) else mat
    # Unwrap across stitched panels before calculating the lighting rows.
    if name.startswith(('Overall • jacket','Leg •','Sleeve • forearm','Shell • hood','Nape','Pouch • cargo.')):
        uv=list(uv or [])+[None]*(len(faces)-len(uv or []))
        weave(name,data,verts,colors,uv)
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
        if colors[i]=='Skin':row=clamp(round(5.5+1.6*normal.z-1.08*normal.y-.62*normal.x),4,7)
        if colors[i] in ('Ink','Pearl','Iris','Snow','Smile','Freckle','Raven','Lip'):row=6
        if colors[i]=='Complexion':
            row=6 if normal.y<-.4 else 5
            if normal.z<-.71 and abs(f.center.x)*PX>32:row=4
            if abs(f.center.x)*PX<28:row=6
            pairs=[(clamp((x+50)/100),clamp((142-y)/105)) for x,y,d in (point(verts[j]) for j in f.vertices)]
        elif uv and i<len(uv) and uv[i]:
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
