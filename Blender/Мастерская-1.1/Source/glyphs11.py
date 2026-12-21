"""Faceted accents for instant-hit magic, with a pose sheet in Blender.
The local Z axis points away from the contact. X is width. -Y faces the viewer.
Each face carries its base tint and a glint value. No texture, normals or bone
matrices must be copied back and forth during an attack.
"""
import math
import struct
import sys
from pathlib import Path
import bpy
from math import cos,sin,pi,tau
from mathutils import Vector as V, Quaternion as Q

sys.path.insert(0,str(Path(__file__).parent))
from studio import read_guides,STUDIO,ROOT
OUT=STUDIO/'Motion'
OUT.mkdir(exist_ok=True)
materials={}

def lin(c):
    s=c/255
    return s/12.92 if s<.04045 else pow((s+.055)/1.055,2.4)

def coat(tone):
    if tone not in materials:
        m=bpy.data.materials.new(name='Glaze '+tone)
        m.diffuse_color=(*[lin(q) for q in bytes.fromhex(tone[:6])],1)
        materials[tone]=m
    return materials[tone]

class Cut:
    def __init__(self):
        self.vertices=[];self.faces=[];self.tints=[];self.slots=[]
    def point(self,x,y,z):
        i=len(self.vertices)
        self.vertices.append((x,y,z))
        return i
    def face(self,points,color):
        if color not in self.slots:
            self.slots.append(color)
        self.faces.append(points)
        self.tints.append(self.slots.index(color))
    def shell(self,rings,palette):
        last=None
        for edge in rings:
            if last:
                k=palette.pop(0)
                for i,u in enumerate(edge):
                    v=(i+1)%len(edge)
                    self.face((last[i],last[v],edge[v],u),k[i%len(k)])
            last=edge
    def model(self,name):
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(self.vertices,[],self.faces)
        for key in self.slots:mesh.materials.append(coat(key))
        for f,i in zip(mesh.polygons,self.tints):f.material_index=i
        mesh.update()
        assert not mesh.validate(verbose=True),name
        obj=bpy.data.objects.new(name,mesh)
        bpy.context.scene.collection.objects.link(obj)
        obj['palette']=' '.join(self.slots)
        return obj

def crystal(kind):
    c=Cut()
    if kind=='Slag':
        rings=[(.186,0,0),(.227,.085,.023),(.211,.13,.021),(.19,.616,.093),(.157,.721,.161),(.115,.797,.18),(.008,.94,.19)]
        ramp=['fff2a1ff','ff9928d5','f0411398','7813270f','33183300','21203a00','10162800','52415403']
        colors=['0102020','1211102','4345336','3233321','6745675','7544675']
        cut=[-.066,-.012,.03,.096,.043,-.055,-.099]
    elif kind=='IceBlade':
        rings=[(.14,0,0),(.179,.128,0),(.176,.204,0),(.165,.659,.042),(.157,.677,.045),(.073,.841,.077),(.002,1,.118)]
        ramp=['eeffffff','a9edffff','68d4ffee','298feebb','1162b777','14308032','28419438','0574c898']
        colors=['424575','323465','132475','010232','120173','011132']
        cut=[-.046,.011,.078,.099,-.059,-.141]
    else:
        rings=[(.242,0,0),(.214,.083,0),(.157,.651,.036),(.011,1,.131)]
        ramp=['defeffff','60daffff','1088ded4','084ba78a','1c4ba153']
        colors=['21432','02342','01021']
        cut=[-.113,.057,.127,-.093,-.064]
    n=len(cut);sides=[]
    for j,(r,h,x) in enumerate(rings):
        edge=[]
        for i in range(n):
            angle=tau*i/n-1.81
            z=h+cut[i] if .56<h<.78 else h
            edge.append(c.point(x+r*cos(angle),r*sin(angle)*.838,z))
        sides.append(edge)
    c.shell(sides,[[ramp[int(k)] for k in s] for s in colors])
    c.face(sides[0][::-1],ramp[4])
    c.face(sides[-1],ramp[1])
    return c.model(kind)

def leaf(husk=False):
    c=Cut()
    if husk:
        # Pivot against the core of a spore. The cutting lip curls back.
        profiles=[(0,.037,.025,0,0),(.22,.195,.079,0,.074),(.48,.246,.115,.008,.103),(.71,.176,.089,.057,.046),(.87,.094,.052,.09,-.061),(1,.006,.008,.12,-.189)]
        paint=['17122400','38224a01','0e152000','49385905','8265a412','a1d71f95','dcff5cfc','23302d02','758b180c']
        fields=['7502227780','6811227781','6513027721','5134327721','5344327771']
    else:
        profiles=[(0,.011,.009,0,0),(.193,.128,.057,-.076,.038),(.439,.226,.069,-.064,.083),(.687,.203,.067,.017,.05),(.9,.091,.042,.041,-.027),(1,.004,.004,.031,-.108)]
        paint=['dcffefff','6effc7ed','2de4a9cf','14ad9585','08788335','ffbc3dca','ffefa4f7','5fd29aaf','a9e97ac9']
        fields=['6817060128','6713051231','0523042331','0212041341','0112030130']
    edges=[]
    for z,w,d,x,y in profiles:
        ring=[]
        for q,p in [(-1,0),(-.83,-.27),(-.23,-.83),(0,-1),(.71,-.51),(.96,-.12),(1,0),(.6,.5),(0,.86),(-.82,.29)]:
            ring.append(c.point(x+q*w,y+p*d,z+.047*q*w))
        edges.append(ring)
    c.shell(edges,[[paint[int(k)] for k in s] for s in fields])
    c.face(edges[0][::-1],paint[1]);c.face(edges[-1],paint[0])
    # Gilt or acid vein stands proud of the dark face.
    v=[]
    for j,(z,w,d,x,y) in enumerate(profiles[:-1]):
        k=x-w*(.1+.44*(j/4)**2)
        p0=y-d*(1.1-.44*(j/4)**2)
        w*=.094 if j!=4 else .012
        v.append([c.point(k-w,p0,z),c.point(k,p0-.009,z),c.point(k+w,p0,z)])
    for a,b in zip(v,v[1:]):
        c.face((a[0],a[1],b[1],b[0]),paint[5])
        c.face((a[1],a[2],b[2],b[1]),paint[6])
    return c.model('Husk' if husk else 'Leaf')

def drop():
    c=Cut()
    seq=[(.065,.004,0),(.269,.108,0),(.318,.305,0),(.233,.532,.007),(.082,.812,-.063),(.009,1,-.159)]
    paint=['27321a06','568b0999','8cca09b6','eaff57ee','ffffc3ff','b2fb0cca','769d1188']
    fields=['2232110','5332101','2545211','2535126','3335212']
    rings=[[c.point(r*cos(tau*i/7-1.914)+x,r*sin(tau*i/7-1.914),z) for i in range(7)] for r,z,x in seq]
    c.shell(rings,[[paint[int(k)] for k in s] for s in fields])
    c.face(rings[0][::-1],paint[2]);c.face(rings[-1],paint[3])
    return c.model('Nectar')


def sign():
    c=Cut()
    # Medicine cross with a stepped bevel and tiny clipped corners.
    coords=[]
    for i in range(4):
        for x,z in [(.33,.33),(.33,.825),(.198,.957),(-.198,.957),(-.33,.825)]:
            angle=i*pi/2
            coords.append((x*cos(angle)-z*sin(angle),x*sin(angle)+z*cos(angle)))
    loops=[]
    for radius,y in [(.87,.094),(1,.047),(1,-.047),(.926,-.104),(.83,-.102),(.595,-.17)]:
        loops.append([c.point(x*radius,y,z*radius) for x,z in coords])
    c.shell(loops,[['eab2323a'],['b3742022'],['fff8b6ff','fed85c9b','ffcd3582','ffa71698','cc742180'],
                   ['be770d67'],['fff3a8ef','ffeb61f4','ffe96af7','ffe571ff','fff68eff']])
    c.face(loops[0][::-1],'ffed72ff')
    c.face(loops[-1],'fffbcfff')
    return c.model('Aid')

def export(figures):
    data=bytearray(struct.pack('<III',0x11464D58,len(figures),1))
    for obj in figures:
        mesh=obj.data
        mesh.calc_loop_triangles()
        colors=[bytes.fromhex(k) for k in obj['palette'].split()]
        indices=[];verts={};palette=[]
        for tri in mesh.loop_triangles:
            for v in tri.vertices:
                color=colors[tri.material_index]
                if (v,color) not in verts:
                    verts[v,color]=len(verts)
                    x,y,z=mesh.vertices[v].co
                    # Right hand Z up -> Unity left hand Y up. Face culling is
                    # off so even a curved seed wing can be viewed from behind.
                    palette.append(struct.pack('<3f4s',x,z,-y,color))
                indices.append(verts[v,color])
        assert len(indices)%3==0 and 0<len(verts)<500
        name=obj.name.encode('ascii')
        data.extend(struct.pack('<B',len(name))+name)
        data.extend(struct.pack('<HH',len(verts),len(indices)))
        data.extend(b''.join(palette))
        data.extend(struct.pack('<'+'H'*len(indices),*indices))
        print('WORKSHOP FIGURE',obj.name,len(verts),len(indices)//3,flush=True)
    (ROOT/'Unity'/'Assets'/'Resources'/'Look'/'Figures.bytes').write_bytes(data)

def stage(figures):
    scene=bpy.context.scene
    scene.render.fps=60
    scene.frame_start=0;scene.frame_end=91
    for i,o in enumerate(figures):
        o.location=V(((i-3)*1.48,0,.07 if i!=6 else .528))
        if i==6:o.scale*=.48
        if i<3 or i==5:o.rotation_euler.z=-.42
    for j in range(4):
        for i in range([15,8,7,9][j]):
            axis=tau*i/[15,8,7,9][j]
            t=[i%2,3,5,4][j]
            copy=figures[t].copy();scene.collection.objects.link(copy)
            copy.rotation_mode='QUATERNION'
            base=V(((j-1.5)*2.5,-.4,-1.69))
            d=V((sin(axis),-cos(axis),0))
            delay=0 if j in (1,2) else (i*3)%11
            keysets=[
                [(0,0,.12),(11,.99,.32),(18,.85,.41),(58,.815,.43),(78,0,.47)],
                [(0,.25,-.065),(9,.59,.78),(17,.985,1.42),(32,.755,1.72),(53,.04,2.1),(75,0,2.2)],
                [(0,0,.08),(8,.7,.39),(18,.999,1.05),(36,.875,1.15),(75,.8,1.096),(91,0,.64)],
                [(0,0,.099),(5,.86,.49),(11,.71,.66),(27,.24,.89),(39,0,1.05)]
            ]
            for frame,l,a in keysets[j]:
                copy.location=base+d*([(.535 if i%2 else .26),.072,.053,.34][j])
                copy.rotation_quaternion=Q((0,0,1),axis)@Q((1,0,0),a+(i%3)*.125)@Q((0,0,1),pi if j in (1,2) else 0)
                copy.scale=V((l,l,l*(.89+.209*sin(17.37*i))))
                for attr in ['rotation_quaternion','location','scale']:
                    copy.keyframe_insert(data_path=attr,frame=frame+delay)
    for i,s in [(0,'Удар'),(6,'Выброс'),(17,'Спора'),(24,'Раскол'),(34,'Венец'),(58,'Оттепель'),(88,'Осадок')]:
        scene.timeline_markers.new(s,frame=i)
    scene.frame_set(17)
    cam=bpy.data.cameras.new('Грани')
    eye=bpy.data.objects.new('Проверка',cam)
    cam.type='ORTHO';cam.ortho_scale=10.72
    scene.collection.objects.link(eye)
    scene.camera=eye
    eye.location=(0,-8,3.54)
    eye.rotation_euler=(V((0,0,-.335))-eye.location).to_track_quat('-Z','Y').to_euler()
    scene.world=bpy.data.worlds.new('Ночной зал')
    scene.world.color=(.005,.009,.021)
    scene.render.engine='BLENDER_WORKBENCH'
    scene.display.shading.color_type='MATERIAL'
    scene.display.shading.light='FLAT'
    scene.display.shading.show_specular_highlight=False
    scene.display.shading.background_type='WORLD'
    scene.view_settings.view_transform='Standard'
    scene.render.resolution_x=1620;scene.render.resolution_y=602
    scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG'
    scene.render.filepath=str(OUT/'Figures.png')
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            space=area.spaces.active;space.overlay.show_overlays=False
            space.shading.light='FLAT';space.shading.color_type='MATERIAL'
            space.region_3d.view_perspective='CAMERA'

def main():
    read_guides()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version=0
    bpy.context.preferences.filepaths.file_preview_type='NONE'
    items=[crystal('IceBlade'),crystal('Rime'),drop(),leaf(True),crystal('Slag'),leaf(),sign()]
    stage(items)
    from fragments11 import shards
    fragments=shards(Cut)
    for j,o in enumerate(fragments):
        o.location=V(((j-1)*1.64,.35,1.19))
        o.rotation_euler.z=-.42
        o.rotation_euler.y=.61
        o.scale*=.79
    items.extend(fragments)
    bpy.context.scene.render.resolution_y=809
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Figures.blend'),compress=True)
    bpy.ops.render.render(write_still=True)
    export(items)

if __name__=='__main__':main()
