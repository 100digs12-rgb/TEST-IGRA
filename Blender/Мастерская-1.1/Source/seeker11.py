"""Fitted details for the approved three-view sheet. Original Refit3 armature and face loops stay compatible."""
from math import sin,cos,pi
from mathutils import Vector, Matrix
from models.form import Rx,Ry,Rz
from cut import Cut
import bpy


def at(x,y,d):
    # Refit3 pattern coordinates, 252 per metre, positive depth faces the viewer.
    return Vector((x,-d,482-y))/252


def reshape(obj,mapper):
    # Edit in rest space, taking rigid bone parents back to their binding coordinates.
    matrix=obj.matrix_world.copy()
    inverse=matrix.inverted()
    def apply(v):
        v.co=inverse@mapper(matrix@v.co)
    if obj.data.shape_keys:
        for key in obj.data.shape_keys.key_blocks:
            for v in key.data:apply(v)
    else:
        for v in obj.data.vertices:apply(v)
    obj.data.update()


def sculpt(rig,fit):
    # Maintain the exact stitch rows at shoulders, gusset, knee and cuffs.
    for obj in rig.children:
        if obj.type!='MESH':continue
        name=obj.name
        if name.startswith('Leg •'):
            def ease(v):
                s=1 if v.x>0 else -1
                y=482-v.z*252
                if 320<y<365 or 365<y<389:
                    u=(y-365)/(-45 if y<365 else 24)
                    fold=fit['kneeEase']*sin(pi*u)**2
                    v.x+=(v.x-s*.133)*fold
                    v.y+=fold*(v.y-.008)*1.46
                return v
            reshape(obj,ease)
        if name.startswith('Sleeve •'):
            def elbow(v):
                z=v.z*252
                amp=max(0,1-abs(z-258)/19)
                fold=fit['sleeveEase']*amp**2
                v.x+=(v.x-(.16429 if v.x>0 else -.16429))*fold
                v.y*=1+fold
                return v
            reshape(obj,elbow)
        if name=='Face':
            def cheek(v):
                # Stop below the eyes and clear of all the UV positions used by the painted smile.
                f=max(0,min(1,(abs(v.x)-.111)/.045))*max(0,1-abs(v.z-1.446)/.07)
                v.x*=1+fit['cheekEase']*f*f
                return v
            reshape(obj,cheek)
        if name.startswith(('Freckles.','Ringlet.','Lock.')):
            scale=1.14 if name.startswith('Freckles.') else 1.073
            obj.data.transform(Matrix.Scale(scale,4))
        if name=='Pouch • utility':
            def pleat(v):
                # Expand the bottom gusset but leave the flap hinge and strap mounts in place.
                p=Rz(-.32)@(v-at(38,262,42.4))
                p.x*=1+fit['bagBellows']*max(0,min(1,-p.z/.07))
                return Rz(.32)@p+at(38,262,42.4)
            reshape(obj,pleat)


def hood(rig,obj,fit):
    # Front lip and recessed lens rivets use the exact projected axes of the two lenses.
    lens=Cut('Visor • pressed rims')
    for s in (-1,1):
        for suffix in ('L' if s>0 else 'R',):
            bezel=obj['Frame.'+suffix]
            normal=Vector((.33*s,-.80,.65)).normalized()
            edge=[bezel.matrix_world@v.co for v in bezel.data.vertices[20:30]]
            lens.tube([p+normal*.0005 for p in edge],fit['goggleRim_m'],'Pewter',6,True)
            for i in (0,3,5,8):
                p=edge[i]-.002*normal
                lens.orb(p,(.006,.006,.006),'Brass',7,4)
        for j in range(3):
            a=s*(.39+.099*j)
            lens.box((.261*sin(a),.261*cos(a),1.565+.038*abs(a)),(.012,.008,.036),
                     'Brass' if j==0 else 'Pewter',.002,Rz(-a))
    lens.attach(obj['Frame.L'],rig,'Lift')
    # Centre rear patch follows the actual sloping nape instead of floating above the buckle.
    patch=Cut('Hood • crew seal')
    front=obj['Ghost Team']
    scale=fit['backBadgeWidth_m']/.089
    nape=obj['Nape']
    rows=[nape.matrix_world@v.co for v in nape.data.vertices[:24]]
    def depth(z):
        for a,b in zip(rows,rows[1:13]):
            if a.z>=z>=b.z:
                return a.lerp(b,(z-a.z)/(b.z-a.z)).y
        return rows[9].y
    z0=1.459
    for name in ('Ghost Team','Ghost Ink','Ghost Ink.001','Ghost Ink.002'):
        src=obj[name]
        vs=[]
        for v in src.data.vertices:
            p=src.matrix_world@v.co
            z=(p.z-1.12)*scale+z0
            x=-(p.x+.0595)*scale
            vs.append((x,depth(z)+.005-(p.y+.154),z))
        patch.mesh(vs,[tuple(f.vertices) for f in src.data.polygons],'Team' if name=='Ghost Team' else 'Ink')
    patch.attach(nape,rig,'Hood')
    tuft=Cut('Fringe • swept curl')
    tuft.tube([at(x,y,d) for x,y,d in ((-17,60,46),(-11,62,54),(-3,62,59),(6,64,59),(11,69,55),(9,72,54))],
              [.008,.018,.021,.022,.015,.003],'Lock',7)
    tuft.attach(obj['Forelock'],rig,'Bangs')
    for sign,side in ((1,'L'),(-1,'R')):
        strand=Cut('Sideburn • '+side)
        r=fit['templeCurl_m']
        strand.orb(at(49*sign,106,38),(r*.9,r*.83,r*1.08),'Curl',8,5)
        strand.tube([at(sign*(49+cos(a)*(8-i*.81)),106+sin(a)*(9-i*.8),43+i*.76)
                     for i in range(8) for a in (i*.76,)], [.005,.009,.012,.014,.013,.012,.008,.002],'Lock',6)
        strand.attach(obj['Ringlet.'+side+'6'],rig,'Curls'+side)


def equipment(rig,obj,fit):
    trim=Cut('Harness • keeper plates')
    for s,side in ((1,'L'),(-1,'R')):
        back=[at(s*x,y,d) for x,y,d in [(34,159,-21),(31,174,-29.3),(28,184,-31.6),(29,194,-31),(36,209,-26.8)]]
        for x in (-.016,.016):
            trim.tube([p+Vector((x,.006,s*x*.1)) for p in back],.0025,'Plum',5)
        for y in (179,191):
            trim.bolt(at(s*28,y,-35.8),.0056,'Brass')
        trim.box(at(s*15,185,-39),(.011,.013,.043),'Strap',.002)
        snap=obj['Collar snap.'+side]
        center=sum((snap.matrix_world@v.co for v in snap.data.vertices),Vector())/len(snap.data.vertices)
        trim.disc(center+Vector((.0009*s,-.002,0)),.0052,.008,'Brass',8,.001)
    trim.attach(obj['Back strap'],rig,'Chest')
    flaps=[('Bag',38,262,42.4,29,35,10,.32)]
    for sign,side in ((1,'L'),(-1,'R')):
        flaps.append(('Pocket'+side,56*sign,322,13,32,46,11,1.04*sign))
    for joint,x,y,d,w,h,r,ang in flaps:
        seam=Cut('Accordion • '+joint)
        with seam.bind(at(x,y,d),Rz(ang)):
            for sign in (-1,1):
                u=sign*w/252
                seam.tube([(u*a,-b*r/252,-c*h/252) for a,b,c in ((.33,.463,-.16),(.34,.522,.21),(.28,.502,.394),(.03,.501,.447))],
                          .0035,'Plum' if joint=='Bag' else 'Burnt',5)
                for j in range(2):
                    seam.box((u*(.24-.1*j),-.503*r/252,-.33*h/252),(.009,.004,.004),'Brass',.0006)
            if joint=='Bag':
                seam.box((0,-.021,-.006),(.025,.011,.039),'Strap',.003,edge='Plum')
                seam.disc((0,-.026,-.012),.007,.008,'Steel',8,.001)
        seam.attach(obj['Pouch • utility'],rig,joint)


def limbs(rig,obj,fit):
    for sign,side in ((1,'L'),(-1,'R')):
        glove=Cut('Glove • ribbed metacarpals.'+side)
        for j in range(4):
            glove.box(at(53.8*sign,286,9.3-6.2*j),(.008,.018,.047),'Plum',.0035,
                      Ry(.04*sign),edge='Trim')
        glove.tube([at(54*sign,279,d) for d in (-8,0,8)],.003,'Plum',5)
        glove.attach(obj['Glove • guard.'+side],rig,'Hand'+side)
        cuff=Cut('Cuff • cinch.'+side)
        cuff.box(at(57.7*sign,268,.2),(.013,.072,.036),'Strap',.004,edge='Plum')
        for d in (-6,6):
            cuff.orb(at(59.3*sign,268,d),fit['knuckleGuard_m'],'Brass',7,4)
        cuff.attach(obj['Gauntlet.'+side],rig,'Sleeve'+side)
        boot=Cut('Boot • bootstraps.'+side)
        boot.tube([at((36+u)*sign,y,d) for u,y,d in ((-6,434,-16),(-6,424,-23),(-5,417,-25),(5,417,-25),(6,424,-23),(6,434,-16))],
                  .006,'Trim',6)
        for v in (-1,1):
            boot.box(at((37+v*18)*sign,449,-1),(.014,.073,.06),'Trim',.005,Ry(.13*v*sign),edge='Leather')
            boot.orb(at((37+v*19.6)*sign,446,4),.007,'Pewter',7,4)
        boot.attach(obj['Boot • quarter.'+side],rig,'Boot'+side)
        welt=Cut('Boot • toe bumper.'+side)
        profile=[(-23,37),(-22,47),(-17,54),(-10,57),(0,58),(10,57),(17,54),(22,47),(23,37)]
        welt.tube([at((41+u)*sign,459+abs(u)*.073,d) for u,d in profile],fit['toeWelt_m'],'Trim',6)
        for j in range(3):
            welt.box(at((39+j*3)*sign,466,57),(.007,.009,.014),'Sole',.002)
        welt.attach(obj['Boot • toe.'+side],rig,'Toe'+side)


def refit(rig,fit):
    original=rig.data.pose_position
    rig.data.pose_position='REST'
    bpy.context.view_layer.update()
    obj=bpy.data.objects
    sculpt(rig,fit)
    hood(rig,obj,fit)
    equipment(rig,obj,fit)
    limbs(rig,obj,fit)
    from glove11 import fit_glove
    fit_glove(rig,obj,at)
    bpy.context.view_layer.update()
    from workwear11 import dress
    dress(rig)
    rig.data.pose_position=original
    bpy.context.view_layer.update()
