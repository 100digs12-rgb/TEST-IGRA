"""Render inventory icons from the game meshes using the actual Blender GPU view."""
import bpy,sys,gpu,numpy as np,json
from math import *
from pathlib import Path
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from view.gpu_tools import camera,Target,preserve_state
from game.data import L,BASE
from ui.assets import copy,UI
from models.surface import png
from game.session import Game
def portrait_camera(sample,turn=0.):
    kind=sample[:-1]
    j=int(sample[-1])
    radius=L['radii'][j%3]
    center,span,pitch={
        'blank':(.07,1.34,.529),'bowl':(.42*radius,2.38*radius,.514),
        'soup':(.46*radius,2.38*radius,.663),'potion':(.211,.52,.085),
        'relic':(.238,.552,.125),'soul':(0,.363,.19),'coin':(0,.112,1.064),
        'gem':(0,.311,.219)}[kind]
    yaw=turn+(.473 if kind=='blank' else .141)
    dist=2.44*span
    pos=(sin(yaw)*dist*cos(pitch),-cos(yaw)*dist*cos(pitch),center+dist*sin(pitch))
    return camera(pos,(0,0,center)),2*atan(span*.5/dist)
def render():
    copy()
    if bpy.app.background:gpu.init()
    from view.render import Renderer
    v=Renderer(bpy.context.scene)
    g=Game(0)
    arr=np.zeros((5*192,5*192,4),'uint8')
    screen=Target(192,192,'RGBA8')
    layout={}
    for name in sorted(v.geo.samples):
        if name[:-1] not in ('blank','potion','gem','relic','soup','coin','soul'):continue
        i=len(layout);x=i%5*192;y=i//5*192
        with preserve_state():
            with screen.draw():
                v.draw(g,192,192,override=portrait_camera(name),portrait=name)
            arr[y:y+192,x:x+192]=screen.pixels()
        layout[name]=[x/960,y/960,.2,.2]
    png(UI/'Icons.png',arr)
    (UI/'icons.json').write_text(json.dumps(layout,indent=2),encoding='utf8')
    print('Icons',len(layout))
if __name__=='__main__':render()
