"""Parametric tailoring in rest coordinates, metres. Each panel follows its own joint."""
import bpy, math, random, os
from mathutils import Vector, Euler
from math import sin,cos,pi,sqrt
from pathlib import Path
from collections import defaultdict
D=Path(__file__).parent
S=bpy.context.scene
assert Path(bpy.data.filepath).name=='Base.blend'
rig=S.objects['Seeker']
rng=random.Random(3107)
SWATCHES={
 'ochre':'dc790d','gold':'ffa812','sun':'ffc12c','light':'ffe071','hem':'8e420e',
 'patina':'a95119','soil':'64312c','fleck':'743c36','plum':'452344','violet':'673559',
 'edge':'975878','shade':'241529','black':'100e1e','sole':'2b1d38','grey':'635668',
 'rim':'179999','aqua':'16e7eb','sky':'64fff6','shine':'eefffc','glass':'05758a','navy':'19354b',
 'brass':'d49145','steel':'bba590','silver':'ffe5bb','hair':'33151e','curl':'522022','lock':'25131d',
 'skin':'f69b64','tan':'d87547','lip':'94352a','blush':'ed7141','eye':'fff1cf','teeth':'fff4cd',
 'iris':'5a2823','nose':'cb4a2d','zip':'7d4630'}
materials={}
for k,h in SWATCHES.items():
    m=bpy.data.materials.new('Seek / '+k)
    m.diffuse_color=tuple((int(h[i:i+2],16)/255)**2.2 for i in [0,2,4])+(1,)
    m.roughness=.3 if k in ['steel','silver','glass','aqua','sky'] else .87
    materials[k]=m
meshes=defaultdict(lambda:[[],[],[]])
def face(pts,m):
    v,f,c=meshes[part]
    k=len(v)
    v.extend(pts)
    f.append(tuple(range(k,k+len(pts))))
    c.append(m)
def strip(rows,m,cap=True):
    v,f,c=meshes[part]
    n=len(rows[0]); k=len(v)
    for j,row in enumerate(rows):
        v.extend(row)
        if not j: continue
        a=k+(j-1)*n
        for i in range(n):
            b=a+i; d=a+(i+1)%n
            f.append((b,d,d+n,b+n))
            c.append(m(j-1,i) if callable(m) else m if isinstance(m,str) else m[j-1])
    if cap:
        f.extend([tuple(range(k+n-1,k-1,-1)),tuple(range(len(v)-n,len(v)))])
        c.extend([c[-n],c[-1]])
def ellipse(i,n,p):
    a=2*pi*i/n
    return tuple(math.copysign(abs(q)**p,q) for q in (cos(a),sin(a)))
def loft(rows,m,n=16,p=.86,fold=0):
    # z, horizontal centre, depth centre, radii
    rings=[]
    for j,(z,x,y,w,d) in enumerate(rows):
        ring=[]
        for i in range(n):
            u,v=ellipse(i,n,p)
            t=fold*sin(i*2.7+j*1.6)
            ring.append(Vector((x+u*(w+t*.47),y+v*(d+t*.47),z+t)))
        rings.append(ring)
    strip(rings,m)
    return rings
def plate(pos,w,d,h,m,r=(0,0,0),b=.17,n=12,p=.47):
    rot=Euler(r).to_matrix()
    cut=min(w,d,h)*b
    rows=[]
    for z,q in [(-h/2,cut),(-h/2+cut,0),(h/2-cut,0),(h/2,cut)]:
        rows.append([Vector(pos)+rot@Vector((u*(w*.5-q),v*(d*.5-q),z)) for u,v in [ellipse(i,n,p) for i in range(n)]])
    strip(rows,m)
def bead(pos,w,d,h,m,n=10):
    x,y,z=pos
    loft([(z+h*sin(t),x,y,w*cos(t),d*cos(t)) for t in [-1.4,-.92,-.45,0,.45,.92,1.4]],m,n,1)
def cord(points,r,m,n=7):
    points=list(map(Vector,points))
    rings=[]
    for i,pt in enumerate(points):
        tangent=(points[min(i+1,len(points)-1)]-points[max(0,i-1)]).normalized()
        u=tangent.cross(Vector((0,1,0)) if abs(tangent.y)<.9 else Vector((1,0,0))).normalized()
        v=tangent.cross(u)
        radius=r if isinstance(r,(float,int)) else r[i]
        rings.append([pt+radius*(u*cos(2*pi*j/n)+v*sin(2*pi*j/n)) for j in range(n)])
    strip(rings,m)
def patch(poly,y,m,depth=.003):
    outline=[(x,y(x,z) if callable(y) else y,z) for x,z in poly]
    if sum(x*z2-x2*z for (x,z),(x2,z2) in zip(poly,poly[1:]+poly[:1]))<0: outline.reverse()
    if depth: strip([[(x,b+depth,z) for x,b,z in outline],outline],m)
    else: face(outline,m)
def scratches(rings,density=.16):
    # Place small angular clusters directly on the actual polygon surface.
    for a,b in zip(rings,rings[1:]):
        for i,A in enumerate(a):
            if rng.random()>density: continue
            B=a[(i+1)%len(a)]; C=b[i]; E=b[(i+1)%len(a)]
            normal=(B-A).cross(C-A).normalized()
            nx=max(2,round((B-A).length/.009)); ny=max(2,round((C-A).length/.009))
            ix=rng.randrange(nx); iy=rng.randrange(ny)
            for x0,y0 in {(ix+rng.randint(-2,2),iy+rng.randint(-2,2)) for _ in range(10)}:
                if x0<0 or y0<0 or x0>=nx or y0>=ny: continue
                pts=[]
                for x,y in [(0,0),(1,0),(1,1),(0,1)]:
                    u=(x+x0)/nx; v=(y+y0)/ny
                    pts.append(A.lerp(B,u).lerp(C.lerp(E,u),v)+normal*.0014)
                face(pts,rng.choice(['soil','patina','patina','fleck','hem','light']))
def buckle(x,y,z,w,h,sign=-1):
    for i in [-1,1]:
        plate((x+i*w*.5,y,z),.012,.019,h+.011,'steel')
        plate((x,y,z+i*h*.5),w,.019,.012,'silver' if i==1 else 'steel')
    plate((x+.011,y+sign*.009,z),.036,.01,.009,'steel')
def ghost(cx,y,cz,s,side=-1):
    def draw(poly,mat,layer):
        points=[(cx+s*a,y+side*.0015*layer,cz+s*b) for a,b in poly]
        if side==1: points.reverse()
        face(points,mat)
    draw([(-.64,-.8),(-.49,-.2),(-.48,.29),(-.36,.62),(-.16,.85),(.08,.92),(.34,.72),(.48,.4),(.5,-.26),(.69,-.8),(.29,-.65),(.07,-.92),(-.2,-.68)],'aqua',1)
    for i in (-1,1):
        draw([(i*.38,-.31),(i*.81,.05),(i*.74,.28),(i*.94,.22),(i*.99,.03),(i*.69,-.28),(i*.35,-.49)],'aqua',1)
        draw([(i*.07,.3),(i*.23,.47),(i*.31,.31),(i*.23,.35)],'shade',2)
    draw([(-.32,.16),(-.04,.05),(.32,.18),(.22,-.13),(.02,-.26),(-.18,-.18)],'shade',2)

part='Head'
# The rear panels taper towards a flared, peaked opening.
outline=[(0,.239),(-.138,.19),(-.211,.111),(-.24,.016),(-.288,-.082),(-.237,-.155),(-.162,-.188),(0,-.196),(.162,-.188),(.237,-.155),(.288,-.082),(.24,.016),(.211,.111),(.138,.19)]
hood=[]
for y,w,h,shift in [(.263,.37,.45,.012),(.235,.68,.76,.023),(.161,.89,1,.04),(.055,1,1.14,.056),(-.061,1.02,1.12,.052),(-.17,1,1.01,.028),(-.245,1,.91,.01),(-.265,.982,.90,.009),(-.276,.925,.857,.008),(-.273,.888,.815,.007),(-.216,.849,.796,.006)]:
    hood.append([Vector((x*w,y+.05*abs(x)+(.029 if z<-.15 and y<0 else 0),1.473+z*h+shift)) for x,z in outline])
strip(hood,['ochre','gold','gold','sun','gold','ochre','light','aqua','rim','hem'],False)
face(hood[0][::-1],'gold')
scratches(hood[:6],.23)
for j in [0,2,4,10,12]:
    cord([v[j] for v in hood[:7]],.0025,'hem')
# independent faceted chin, cheeks and hair
bead((0,-.208,1.475),.231,.082,.181,'lock',18)
loft([(1.16,0,0,.087,.085),(1.28,0,-.01,.103,.091),(1.38,0,-.023,.124,.116)],'tan')
loft([(1.299,0,-.272,.046,.037),(1.316,0,-.27,.103,.059),(1.365,0,-.266,.16,.074),(1.433,0,-.253,.187,.09),(1.516,0,-.247,.182,.086),(1.57,0,-.241,.163,.069),(1.628,0,-.222,.12,.046)],['tan','skin','skin','skin','skin','tan'],24,.65)
from mathutils.bvhtree import BVHTree
skin=BVHTree.FromPolygons(*meshes[part][:2])
def cheek(x,z):
    p=skin.ray_cast((x,-.55,z),(0,1,0))[0]
    return p.y-.001 if p is not None else -.336
for i in [-1,1]:
    for j,(x,z,size) in enumerate([(.174,1.39,.039),(.199,1.416,.042),(.195,1.463,.044),(.176,1.512,.045),(.138,1.554,.045),(.09,1.58,.044),(.046,1.598,.042)]):
        bead((i*x,-.283,z),size,size*.72,size*1.14,'hair' if j%2 else 'lock',8)
        bead((i*(x-.007),-.309,z+.008),size*.55,.011,size*.61,'curl',7)
    def eye_poly(points,m,d):
        patch([(x*i,z) for x,z in points],lambda x,z:-.346+.35*x*x+.083*(z-1.446)-d,m,.017)
    eye_poly([(.033,1.494),(.119,1.507),(.15,1.495),(.137,1.432),(.106,1.421),(.041,1.426)],'eye',.005)
    eye_poly([(.038,1.492),(.081,1.493),(.085,1.442),(.071,1.432),(.047,1.435),(.037,1.449)],'hair',.009)
    eye_poly([(.045,1.485),(.076,1.485),(.076,1.451),(.054,1.447),(.045,1.457)],'black',.012)
    eye_poly([(.059,1.481),(.072,1.48),(.072,1.468),(.059,1.468)],'shine',.014)
    eye_poly([(.023,1.488),(.038,1.503),(.122,1.516),(.159,1.494),(.121,1.5)],'lock',.015)
    eye_poly([(.018,1.513),(.108,1.566),(.135,1.544),(.105,1.546),(.035,1.492)],'hair',.019)
    for x,z,r in [(.107,1.404,.005),(.128,1.411,.004),(.139,1.397,.006),(.12,1.391,.003)]:
        bead((i*x,cheek(x,z)-.003,z),r,.003,r,'nose',6)
cord([(.048,-.297,1.62),(-.013,-.316,1.582),(-.032,-.328,1.543),(-.007,-.335,1.539),(.014,-.337,1.551)],[.034,.037,.023,.014,.003],'hair',9)
for a,b,m in [((0,-.335,1.451),(-.028,-.334,1.414),'tan'),((-.028,-.334,1.414),(.003,-.337,1.399),'lip'),((.003,-.337,1.399),(.027,-.334,1.414),'lip'),((.027,-.334,1.414),(0,-.335,1.451),'nose')]:
    face([(a[0],cheek(a[0],a[2]),a[2]),(b[0],cheek(b[0],b[2]),b[2]),(0,-.381,1.416)],m)
patch([(-.079,1.364),(-.038,1.355),(.014,1.361),(.069,1.379),(.079,1.385),(.09,1.362),(.078,1.345),(.043,1.334),(.002,1.335),(-.043,1.347)],lambda x,z:cheek(x,z)-.006,'lock',.012)
patch([(-.029,1.352),(.021,1.357),(.065,1.372),(.076,1.359),(.061,1.347),(.026,1.341),(.002,1.342)],lambda x,z:cheek(x,z)-.011,'teeth')
for x in [.026,.058]:
    cord([(x,cheek(x,z)-.012,z) for z in [1.355+(x-.026)*.31,1.342+(x-.026)*.18]],.0016,'hair')
# Wraparound strap, brass keepers and recessed tinted lenses
surface=BVHTree.FromPolygons(*meshes[part][:2])
def band(a,b,extra):
    direction=Vector((cos(a),sin(a),0))
    center=Vector((0,0,1.618-.05*sin(a)+b))
    hit=surface.ray_cast(center+direction*.55,-direction)[0]
    return (hit if hit is not None else center+direction*.27)+direction*extra
strip([[band(2*pi*k/72,b,.008) for k in range(72)] for b in [-.033,-.018,.018,.033]],['shade','aqua','shade'],False)
plate((0,.272,1.568),.112,.028,.074,'plum')
buckle(0,.29,1.568,.089,.056,1)
ghost(0,.272,1.454,.075,1)
cord([(-.095,-.264,1.692),(-.03,-.277,1.727),(0,-.282,1.733),(.03,-.277,1.727),(.095,-.264,1.692)],.026,'shade',10)
for i in (-1,1):
    for y,w,h,d,m in [(-.221,.244,.191,.122,'plum'),(-.263,.239,.181,.084,'black'),(-.296,.22,.162,.04,'navy'),(-.31,.195,.139,.032,'rim'),(-.322,.18,.123,.02,'glass')]:
        corners=[(-.5,-.21),(-.33,-.5),(.32,-.5),(.5,-.21),(.5,.2),(.31,.5),(-.31,.5),(-.5,.21)]
        mat=Euler((0,.32*i,0)).to_matrix()
        strip([[Vector((i*.127,y,1.711))+mat@Vector((u*w*size,dist*d,v*h*size)) for u,v in corners] for dist,size in [(.5,.9),(.32,1),(-.29,1),(-.5,.92)]],m)
    def lens(points,m,d):
        patch([(i*(.127+x),1.711+z-.32*x) for x,z in points],-.335-d,m)
    lens([(-.081,-.021),(-.036,.025),(.027,.051),(.068,.032),(.079,-.023),(.049,-.045),(-.052,-.044)],'aqua',0)
    lens([(-.064,-.002),(-.053,.029),(-.027,.041),(.014,.028),(-.017,.015),(-.02,.002)],'shine',.002)
    lens([(.032,-.035),(.064,-.014),(.056,-.035)],'sky',.002)
    plate((i*.25,-.047,1.63),.043,.08,.08,'steel',(.28,0,0))
    plate((i*.272,-.047,1.63),.012,.06,.048,'plum',(.28,0,0))

def pocket(x,y,z,w,h,body,flap):
    plate((x,y,z),w,.048,h,body,b=.29)
    plate((x,y-.025,z),w*.88,.013,h*.87,body)
    plate((x,y-.029,z+h*.26),w*1.04,.031,h*.37,flap,(-.13,0,0))
    plate((x,y-.051,z+.01),.025,.016,.047,'hem')
    bead((x,y-.062,z+.017),.009,.005,.009,'silver')
    for s in [-1,1]:
        cord([(x+s*w*.39,y-.032,z-h*.37),(x+s*w*.39,y-.032,z+h*.08)],.002,'brass')
part='Hip'
scratches(loft([(.728,0,0,.172,.127),(.771,0,0,.215,.145),(.812,0,0,.218,.14),(.86,0,0,.204,.137),(.905,0,0,.2,.13)],['ochre','gold','sun','ochre'],20,.8,.006))
for z,w,h,m in [(.889,.221,.08,'shade'),(.888,.225,.058,'plum')]:
    loft([(z-h/2,0,0,w,.163),(z+h/2,0,0,w,.163)],m,24,.75)
for x in [-.159,-.095,.095,.159]:
    plate((x,-.162+.52*x*x,.889),.025,.025,.084,'violet')
buckle(0,-.179,.89,.103,.059)
pocket(.197,-.114,.818,.148,.154,'plum','violet')
plate((.196,-.174,.834),.034,.013,.028,'brass')
part='Chest'
body=loft([(.89,0,0,.174,.128),(.925,0,0,.202,.149),(.957,0,0,.198,.142),(.979,0,0,.184,.131),(1.003,0,0,.203,.151),(1.103,0,0,.236,.159),(1.164,0,0,.25,.153),(1.213,0,0,.221,.138),(1.235,0,0,.158,.104)],['ochre','gold','ochre','gold','gold','sun','gold','sun'],20,.85,.009)
scratches(body,.28)
loft([(1.188,0,0,.118,.126),(1.208,0,0,.14,.144),(1.264,0,0,.155,.145),(1.28,0,0,.147,.149)],['hem','gold','light'],16)
cord([(0,-.159,.914),(0,-.156,.965),(0,-.168,1.05),(0,-.166,1.157),(0,-.15,1.254)],.012,'zip')
for j in range(23):
    z=.932+j*.0135
    plate(((-1)**j*.003,-.176+.014*abs(z-1.09)/.17,z),.01,.012,.005,'brass')
plate((0,-.179,1.204),.025,.015,.037,'silver')
plate((0,-.188,1.203),.012,.009,.019,'zip')
for i in [-1,1]:
    path=[(.193*i,-.064,.979),(.184*i,-.119,1.067),(.16*i,-.145,1.169),(.161*i,-.086,1.218),(.181*i,.024,1.227),(.16*i,.111,1.177),(.127*i,.158,1.084),(.196*i,.073,.989)]
    strip([[(x-w,y-.012,z),(x+w,y-.012,z),(x+w,y+.012,z),(x-w,y+.012,z)] for x,y,z in path for w in [.031]],'plum')
    for side in [-1,1]: cord([(x+.026*side,y,z+.004) for x,y,z in path],.004,'violet')
    buckle(i*.158,-.166,1.166,.052,.049)
    buckle(i*.139,.158,1.117,.05,.044,1)
    for k in range(3):
        cord([(i*.06,-.154,.941+.022*k),(i*.126,-.128,.95+.027*k),(i*.177,-.089,.976+.021*k)],[.001,.008,.001],'ochre')
plate((0,.166,1.117),.22,.018,.036,'plum')
plate((-.093,-.163,1.077),.127,.027,.133,'shade')
plate((-.093,-.18,1.077),.117,.014,.124,'plum')
ghost(-.093,-.19,1.077,.059)
pocket(.092,-.143,1.075,.114,.118,'ochre','sun')
for i,s in [(1,'L'),(-1,'R')]:
    x=.119*i
    part='Thigh'+s
    rings=loft([(z,x+dx*i,y,w,d) for z,dx,y,w,d in [(.403,.004,0,.085,.098),(.438,.002,0,.1,.108),(.484,0,-.007,.102,.107),(.512,0,.004,.094,.102),(.549,0,0,.109,.118),(.608,0,0,.117,.126),(.699,0,0,.122,.132),(.765,-.003,0,.116,.129),(.809,0,0,.097,.113)]],['ochre','gold','ochre','sun','gold','gold','sun','gold'],16,.84,.013)
    scratches(rings,.4)
    pocket(x+.078*i,-.066,.627,.114,.161,'ochre','sun')
    for j in range(2):
        cord([(x-.071*i,-.083,.525+j*.024),(x,-.118,.529+j*.025),(x+.065*i,-.096,.564+j*.025)],[.001,.009,.001],'ochre')
    # Pixel-worn knees
    surface=BVHTree.FromPolygons(*meshes[part][:2])
    for a in range(-6,7):
        for b in range(-5,6):
            if a*a+b*b>rng.randint(10,36): continue
            dots=[]
            for dx,dz in [(0,0),(1,0),(1,1),(0,1)]:
                pt=surface.ray_cast((x+(a+dx)*.01,-.25,.452+(b+dz)*.01),(0,1,0))[0]
                if pt is not None: dots.append(pt+Vector((0,-.003,0)))
            if len(dots)==4: face(dots,rng.choice(['soil','patina','fleck','hem']))
    part='Shin'+s
    legs=loft([(z,x,y,w,d) for z,y,w,d in [(.15,0,.075,.074),(.184,0,.082,.084),(.209,0,.096,.096),(.226,0,.104,.104),(.265,.003,.113,.11),(.322,.006,.118,.115),(.356,0,.104,.101),(.384,.005,.11,.105),(.407,0,.094,.093),(.461,0,.093,.092)]],['shade','gold','ochre','aqua','gold','sun','ochre','gold','gold'],16,.87,.009)
    scratches(legs,.29)
    part='Boot'+s
    loft([(z,x,y,w,d) for z,y,w,d in [(.002,-.046,.108,.161),(.032,-.046,.113,.165),(.054,-.046,.112,.166),(.062,-.046,.106,.161),(.09,-.045,.102,.16),(.12,-.042,.098,.148),(.146,-.015,.089,.111),(.174,.002,.083,.086),(.202,.001,.083,.083)]],['black','sole','grey','shade','sole','plum','shade','sole'],16,.63)
    for j in range(6):
        plate((x,-.181+.052*j,.021),.227,.034,.04,'black')
    for j in range(3):
        cord([(x-.064,-.15+.023*j,.127+.014*j),(x,-.15+.023*j,.14+.014*j),(x+.064,-.15+.023*j,.127+.014*j)],.006,'grey')
    plate((x,0,.187),.188,.191,.049,'plum',n=16,p=.77)
    plate((x+i*.084,-.064,.184),.027,.073,.034,'steel')
    part='Arm'+s
    x=.281*i
    arm=loft([(z,x+i*dx,0,w,w) for z,dx,w in [(.835,0,.071),(.872,0,.085),(.909,0,.078),(.929,0,.089),(.955,0,.082),(1.015,0,.095),(1.063,0,.1),(1.127,0,.107),(1.169,-.005,.106),(1.206,-.009,.088),(1.221,-.018,.054)]],['gold','ochre','sun','ochre','gold','aqua','sun','gold','sun','gold'],16,.92,.008)
    scratches(arm,.29)
    plate((x+.094*i,0,1.14),.025,.126,.099,'plum',(0,-.12*i,0))
    for j in [-1,0,1]: plate((x+.109*i,0,1.14+.02*j),.009,.077-.013*abs(j),.009,'brass')
    part='Sleeve'+s
    sleeve=loft([(z,x,y,w,w) for z,y,w in [(.611,0,.068),(.653,0,.071),(.672,0,.08),(.695,0,.083),(.739,0,.087),(.791,0,.091),(.82,0,.081),(.84,.004,.088),(.881,0,.07)]],['shade','plum','ochre','gold','sun','gold','ochre','sun'],14,.93,.009)
    scratches(sleeve,.4)
    part='Hand'+s
    loft([(.517,x,0,.044,.059),(.545,x,0,.057,.073),(.579,x,0,.063,.071),(.616,x,0,.057,.059),(.641,x,0,.055,.057)],['shade','plum','violet','shade'],12,.72)
    plate((x,0,.626),.153,.154,.052,'sole',n=16,p=.8)
    plate((x+i*.064,0,.581),.015,.084,.048,'plum')
    for j in range(4):
        y=-.052+.034*j
        dz=[.006,0,.008,.021][j]
        cord([(x+.021*i,y,.553),(x+.028*i,y,.504+dz),(x+.01*i,y,.464+dz),(x-.016*i,y-.002,.449+dz),(x-.022*i,y,.455+dz)],[.021,.02,.018,.014,.007],'plum',9)
        bead((x+.04*i,y,.521+dz),.011,.016,.02,'violet',8)
        plate((x+.041*i,y,.493+dz),.007,.03,.008,'shade')
    cord([(x-.015*i,-.051,.586),(x-.043*i,-.08,.56),(x-.057*i,-.083,.523),(x-.046*i,-.079,.508)],[.031,.027,.022,.013],'plum',10)

for name,(verts,faces,colors) in meshes.items():
    obj=S.objects[name]
    data=bpy.data.meshes.new('Detailed / '+name)
    if name=='Head':
        verts=[(x,y,z-.017) for x,y,z in verts]
    data.from_pydata(verts,[],faces)
    keys=list(dict.fromkeys(colors))
    for k in keys: data.materials.append(materials[k])
    data.polygons.foreach_set('material_index',[keys.index(k) for k in colors])
    data.update()
    assert not data.validate(verbose=True),name
    obj.data=data
    if 'FP'+name in S.objects: S.objects['FP'+name].data=data
S.display.shading.show_specular_highlight=False
S.view_settings.exposure=.38
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D': area.spaces.active.shading.show_specular_highlight=False
S.camera.location=(1.34,1.20,1.46)
S.camera.rotation_euler=(Vector((0,5,.928))-S.camera.location).to_track_quat('-Z','Y').to_euler()
S.camera.data.lens=40
bpy.context.view_layer.update()
print('FACES',sum(len(f) for v,f,c in meshes.values()))
if 'save' in os.sys.argv:
    assert not (D/'Seeker.blend').exists()
    bpy.ops.wm.save_as_mainfile(filepath=str(D/'Seeker.blend'),compress=True)
def render(name,pos,target,lens=40,w=900,h=1000):
    S.camera.location=pos
    S.camera.rotation_euler=(Vector(target)-S.camera.location).to_track_quat('-Z','Y').to_euler()
    S.camera.data.lens=lens
    S.render.resolution_percentage=100
    S.render.resolution_x=w
    S.render.resolution_y=h
    S.render.filepath=str(D/(name+'.png'))
    bpy.ops.render.render(write_still=True)
render('portrait',(.67,2.77,1.6),(0,5,1.51),80,850,675)
render('front',(0,1.02,1.16),(0,5,.93),70,570,1000)
render('rear',(-2,8.48,1.43),(0,5,.93),70,570,1000)
render('side',(4,5,1.16),(0,5,.93),70,570,1000)
render('preview',(1.58,1.34,1.53),(0,5,.93),65,1100,1040)

env={'__name__':'__main__'}
exec(bpy.data.texts['control.py'].as_string(),env)
view=env['View'](S)
for key,buttons,t in [('sprint',{'W','SHIFT'},.67),('jump',set(),.41),('low',{'CTRL'},.3)]:
    p=env['Player']()
    p.advance(t,buttons,key=='jump')
    view.show(p)
    bpy.context.view_layer.update()
    assert all(abs(q)<50 for b in rig.pose.bones for q in b.matrix.translation)
    render(key,(3,p.y+1,1.31+p.z),(0,p.y,.85+p.z),49,500,630)
p.first=True
view.show(p)
for o in S.objects:
    if o.type=='MESH': o.hide_render=o.hide_viewport
S.render.resolution_x=850
S.render.resolution_y=480
S.render.filepath=str(D/'hands.png')
bpy.ops.render.render(write_still=True)
