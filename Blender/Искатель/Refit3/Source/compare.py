"""Silhouette-only measurements. Reads reference files after the model has been saved."""
from pathlib import Path
import numpy as np
import bpy
import json
D=Path(bpy.data.filepath).parent
OUT=D/'Review'
source=Path(__file__).resolve().parents[4]/'Концепт'/'ТЕСТ-Игра'/'Референсы'/'Скины'
def image(path):
    img=bpy.data.images.load(str(path))
    w,h=img.size
    data=np.empty(h*w*4,dtype=np.float32)
    img.pixels.foreach_get(data)
    bpy.data.images.remove(img)
    return data.reshape(h,w,4)[::-1]
ref=image(source/'Искатель-цвета-игроков.png')
profile=image(source/'Искатель.png')
def compare(file,im,cy,cx,height,halfwidth):
    actual=image(OUT/(file+'.png'))
    y,x=np.mgrid[0:466,-halfwidth:halfwidth]
    a=im[(cy+y*height/466).astype(int),(cx+x*height/466).astype(int),:3].min(axis=2)<.49
    for end in (1,2,3):
        a[:,end:-end]|=a[:,:-end*2]&a[:,end*2:]
    u=(255+(x+.5)*800/2.06/252).astype(int)
    v=(400-( (466-y-.5)/252-.925 )*800/2.06).astype(int)
    b=actual[v,u,3]>.5
    def iou(m,n):return round(float((m&n).sum()/(m|n).sum()),4)
    return {'silhouette':iou(a,b),'hood':iou(a[:129],b[:129]),'body':iou(a[129:276],b[129:276]),'legs':iou(a[276:],b[276:])}
results={'front':compare('isolated',ref,17,240,465,143),
         'back':compare('isolated_back',ref,522,240,466,143),
         'side':compare('isolated_side',profile,24,1590,839,97)}
print('Reference silhouette IoU',results)
(OUT/'comparison.json').write_text(json.dumps(results,indent=2))
