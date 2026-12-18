"""Non-destructive blockout for inspection through Blender MCP."""
import bpy, sys, json
from pathlib import Path
src=Path(__file__).resolve().parent
if str(src) not in sys.path:sys.path.insert(0,str(src))
from game.space import *
from game.data import BASE
from blueprints import check_docs
check_docs()
scene=bpy.data.scenes.new('V00 • Планировка')
scene.unit_settings.system='METRIC'
def block(name,x,y,z,w,d,h,angle=0,col=(.55,.18,.06)):
    data=bpy.data.meshes.new(name)
    data.from_pydata([(i*w/2,j*d/2,k*h/2) for k in (-1,1) for j in (-1,1) for i in (-1,1)],[],[(2,3,1,0),(4,5,7,6),(0,1,5,4),(1,3,7,5),(3,2,6,7),(2,0,4,6)])
    obj=bpy.data.objects.new(name,data)
    scene.collection.objects.link(obj)
    obj.location=(x,y,z)
    obj.rotation_euler.z=radians(angle)
    obj.color=(*col,1)
    return obj
for box in BOXES:
    check_docs()
    info=box.record()
    node=block(box.name,*info['center'],*info['size'],box.angle,(.15,.23,.38) if box.bottom<-.35 else (.59,.28,.10))
    if box.name in ('Ceiling','Range roof','Lift roof'):node.hide_viewport=True
block('Подвал',0,0,H-.1,HW*2,HD*2,.2)
block('Тир',0,(END+HD)/2,H-.1,RW*2,END-HD,.2)
block('Кабина',LIFT,HD+DEPTH/2,-.1,CAB*2,DEPTH,.2)
for i,n in enumerate(ST['steps']):
    for j in range(n):
        pos=(TOP+(j+.5)*RUN/n,SY,-j*ST['rise']) if i==0 else ((LX+RX)/2,TURN+(j+.5)*SHORT/n,LAND-j*ST['rise'])
        size=(RUN/n,SW) if not i else (SW,SHORT/n)
        block('Ступень',pos[0],pos[1],pos[2]-.1,*size,.2)
block('Площадка',(LX+RX)/2,SY,LAND-.1,SW,SW,.2)
for i in range(10):
    block('Место '+str(i+1),-.38+(i%5)*.81,-.44+i//5*.85,.93,.72,.72,1.86,0,(.07,.59,.63))
dest=BASE/'Versions'/'V00-Проходы.blend'
if not dest.exists():bpy.data.libraries.write(str(dest),{scene},fake_user=True,compress=True)
result={'blocks':len(scene.objects),'name':scene.name,'bytes':dest.stat().st_size}
