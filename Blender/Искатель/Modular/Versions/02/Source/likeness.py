"""Read only. Compare orthographic masks and colour error on the two concept sheets.
Never called by build.py. Neither concept sheet is assigned to an object or material.
"""
import bpy
import sys,json
import numpy as np
from pathlib import Path
src=Path(__file__).resolve().parent
root=next(p for p in src.parents if (p/'PIPELINE.md').exists())
art=root/'Концепт'/'ТЕСТ-Игра'/'Референсы'/'Скины'
old=src.parent/'Versions'/'01'/'Review'
now=src.parent/'Review'
if 'trial' in sys.argv:now=now/'TrialFace'/'Review'
def pixels(path):
    img=bpy.data.images.load(str(path))
    w,h=img.size
    buf=np.empty(w*h*4,dtype=np.float32)
    img.pixels.foreach_get(buf)
    bpy.data.images.remove(img)
    return np.round(buf.reshape(h,w,4)[::-1,:,:3]*255)
colours=pixels(art/'Искатель-цвета-игроков.png')
hero=pixels(art/'Искатель.png')
def sample(data,x,y,s,width=150,lo=17,hi=482):
    v,u=np.mgrid[lo:hi,-width:width]
    return data[(y+(v+.5)*s).astype(int),(x+(u+.5)*s).astype(int)]
ref=sample(hero,395,24-17*839/465,839/465,95)
blue=sample(colours,240,0,1)
def chart(im):
    x=im.shape[1]//2
    for y in range(63,142,2):
        def letter(c):
            r,g,b=c
            if r>202 and g>190 and b>154:return '*'
            if r<63 and g<48:return '#'
            if r<102 and g<55:return '+'
            if r>189 and g>88:return ' '
            if r>130 and g<80:return 'v'
            return '.'
        print(y,''.join(letter(a) for a in im[y-17,x-46:x+46]))
def log(rgb,label):
    def region(l,t,r,b):return rgb[t-17:b-17,150+l:150+r]
    print(label)
    for name,l,t,r,b in [('eyes',-38,90,38,109),('teeth',-16,114,26,130),('brows',-38,74,38,92),('cheek',23,109,37,120),('chin',-14,129,14,137),('forehead',-8,83,8,98)]:
        a=region(l,t,r,b)
        white=a.min(axis=2)>154
        dark=a.max(axis=2)<74
        print(name,'white',white.sum(),'dark',dark.sum(),'median',np.median(a,axis=(0,1)).astype(int))
if 'inspect' in sys.argv:
    chart(ref);chart(blue)
    log(blue,'colour');log(sample(hero,395,24-17*839/465,839/465,145)[..., :],'T pose')
def evaluate(folder):
    front=sample(pixels(folder/'front.png'),255,400+(.924-482/252)*800/2.06,800/(252*2.06))
    side=sample(pixels(folder/'side.png')[:,::-1],255,400+(.924-482/252)*800/2.06,800/(252*2.06),95)
    back=sample(pixels(folder/'back.png'),255,400+(.924-482/252)*800/2.06,800/(252*2.06))
    profile=sample(hero,1590,24-17*839/465,839/465,95)
    def score(a,b):
        err=np.mean(abs(a-b))
        def mask_iou(x,y):return round(float((x&y).sum()/max(1,(x|y).sum())),4)
        return {'rgb_mae':round(float(err),2),'dark_IoU':mask_iou(a.max(2)<78,b.max(2)<78),'ivory_IoU':mask_iou((a.min(2)>152)&(a[:,:,0]>200),(b.min(2)>152)&(b[:,:,0]>200))}
    if 'inspect' in sys.argv:chart(front);log(front,folder.name)
    res={}
    if 'body' in sys.argv:
        for y in [20,30,44,59,71,79,91,110,134,141,151,161,175,195,207,229,254,269,282,296,305,314,322,340,355,369,390,404,420,439,454,475]:
            def bounds(im):
                mask=im[y-17].min(axis=1)<124
                return (np.flatnonzero(mask[1:]!=mask[:-1])-149).tolist()
            print(y,bounds(blue),bounds(front))
    for name,l,t,r,b in [('face',-39,72,39,139),('eyes',-37,88,37,110),('mouth',-15,115,26,131),('brows',-37,74,37,91),('nose',-9,102,9,117)]:
        res[name]=score(front[t-17:b-17,150+l:150+r],ref[t-17:b-17,95+l:95+r])
    for name,model,target in [('front',front,blue),('back',back,sample(colours,240,505,1)),('profile',side,profile)]:
        m=model.min(axis=2)<124
        n=target.min(axis=2)<124
        res[name]={'silhouette_IoU':round(float((m&n).sum()/(m|n).sum()),4),
          'head_mae':round(float(np.mean(abs(model[:128]-target[:128]))),2),
          'body_mae':round(float(np.mean(abs(model[128:]-target[128:]))),2)}
    return res
prior=evaluate(old)
print('PREVIOUS',prior)
if 'before' not in sys.argv:
    actual=evaluate(now)
    print('CURRENT',actual)
    (now/'likeness.json').write_text(json.dumps({'previous':prior,'current':actual},indent=2))
