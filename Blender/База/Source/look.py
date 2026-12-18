"""Camera inspection at a fixed eye height. For batch invocation only."""
import sys,bpy
from pathlib import Path
src=Path(__file__).resolve().parent
sys.path.insert(0,str(src))
from studio import *
from game.data import L,front,H
from game.space import HD
S=bpy.context.scene
VIEWS={
    'hall':((.13,-4.07,1.52),(-1.48,5.86,1.39),15.5),
    'hallBack':((1.22,5.47,1.55),(-1.15,-3,1.7),15),
    'upper':((-8.96,-5.51,1.55),(-1.87,-5.4,-1.98),19),
    'landing':((-1.85,-5.51,-1.66),(-2.01,-1.95,-3.35),18),
    'stairs':((-1.08,1.68,-2.79),(-3.3,-4.17,-2.36),19),
    'vault':((-.59,-2.96,-2.84),(0,6.32,-2.79),15.85),
    'vaultBack':((0,5.47,-2.79),(-.39,-5,-2.79),15.5),
    'range':((.28,5.42,-2.74),(0,14,-3),19),
    'fire':((-5.29,-1.97,1.71),(-6.25,4.52,1.09),20),
    'sofa':((-6.19,4.44,1.57),(-6.2,.64,.65),20),
    'chair':((-6.23,1.04,1.12),(-8.27,2.77,.67),33),
    'shop':((1.17,.23,1.53),(7.13,-.11,1.31),19),
    'food':((4.04,2.63,1.59),(7.33,2.25,1.24),25),
    'chef':((5.08,2.3,1.79),(8.3,2.24,1.62),45),
    'chefbody':((4.38,2.26,1.23),(8.32,2.28,1.131),32),
    'chefrear':((11.97,2.24,1.34),(8.32,2.28,1.112),30),
    'chefside':((8.37,-1.47,1.28),(8.32,2.28,1.107),30),
    'vial':((4.34,-2,1.62),(7.12,-2.27,1.04),17),
    'wardrobe':((-1.96,2.22,1.39),(-2.92,5.87,1.54),19),
    'open':((-3.52,2.08,1.53),(-2.97,5.81,1.45),19),
    'arcade':((4.07,2.7,1.53),(5.07,5.84,1.24),22),
    'lift':((1.25,-.53,1.62),(1.25,6.36,2.1),26),
    'cabin':((1.25,6.35,1.55),(1.25,10,1.5),17),
    'dial':((1.31,9.92,1.56),(1.31,6.6,1.87),17),
    'press':((-4.56,-.1,-2.93),(-8.57,.14,-3.11),24),
    'forge':((-5.72,2.5,-2.9),(-5.77,5.8,-3.07),22),
    'stores':((5.13,.77,-2.9),(9.02,.77,-3.26),24),
    'chest':((6.56,2.63,-2.86),(5.6,5.53,-3.69),26),
}
def shots(names,folder='Stage',w=860):
    out=BASE/'Review'/folder
    out.mkdir(exist_ok=True,parents=True)
    S.render.resolution_x=w;S.render.resolution_y=int(w*9/16);S.render.resolution_percentage=100
    S.render.threads_mode='FIXED';S.render.threads=3
    S.render.image_settings.file_format='PNG'
    for name in names:
        if name=='open':
            for o in S.objects:
                if o.name.startswith('Closet.Carcass.Door') and 'Ring' not in o.name and o.type=='EMPTY':
                    o.rotation_euler.z=1.94 if 'DoorR' in o.name else -1.94
                if o.name.startswith('Closet.Carcass.Tongue') and o.type=='EMPTY':o.scale.y=1
        if name in VIEWS:camera(S,*VIEWS[name])
        else:raise KeyError(name)
        S.render.filepath=str(out/(name+'.png'))
        bpy.ops.render.render(write_still=True)
if __name__=='__main__':
    args=sys.argv[sys.argv.index('--')+1:]
    if 'lit' in args:
        args.remove('lit')
        S.render.engine='CYCLES'
        S.cycles.samples=6
        S.cycles.use_denoising=True
    else:
        S.render.engine='BLENDER_WORKBENCH'
        S.display.render_aa='FXAA'
    if 'clay' in args:
        S.display.shading.color_type='SINGLE';args.remove('clay')
    shots(args[1:],args[0])
