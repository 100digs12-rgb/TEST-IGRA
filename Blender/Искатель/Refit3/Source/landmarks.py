"""Measure profile, gloves, wear against the artist's sheet without modifying artwork."""
import bpy,numpy as np,json
from pathlib import Path
src=Path(__file__).resolve().parent
root=next(p for p in src.parents if (p/'PIPELINE.md').exists())
def read_pixels(path):
    im=bpy.data.images.load(str(path),check_existing=False)
    w,h=im.size
    data=np.empty(h*w*4,dtype=np.float32)
    im.pixels.foreach_get(data)
    bpy.data.images.remove(im)
    return data.reshape(h,w,4)[::-1,:,:3]*255
concept=read_pixels(root/'Концепт'/'ТЕСТ-Игра'/'Референсы'/'Скины'/'Искатель.png')
def mask(a):
    return (np.ptp(a,axis=2)>28)|(np.mean(a,axis=2)<145)
def evaluate(folder):
    a=read_pixels(folder/'Pattern.png')
    assert a.shape==concept.shape
    # Pixel distances along the rightmost contour include brow, nose, lips and chin.
    def contour(im):
        return 1750-1-mask(im[145:244,1658:1750])[:,::-1].argmax(axis=1)
    def score(l,t,r,b):
        lhs,rhs=[mask(img[t:b,l:r]) for img in (a,concept)]
        return round(float((lhs&rhs).sum()/(lhs|rhs).sum()),4)
    def fabric(img):
        area=img[610:706,279:517]
        return (area[:,:,0]<163)&(area[:,:,1]<105)&mask(area)
    def fraction(img):
        return round(float(fabric(img).mean()),4)
    return dict(profile_mean_error_px=round(float(abs(contour(a)-contour(concept)).mean()),2),
                left_glove_IoU=score(30,264,172,371),right_glove_IoU=score(613,264,739,371),
                dark_knee_fraction=fraction(a),concept_dark_knee_fraction=fraction(concept))
results={key:evaluate(src.parent.parent/key/'Review') for key in ('Refit','Refit2','Refit3')}
print(results)
(src.parent/'Review'/'Landmarks.json').write_text(json.dumps(results,indent=2),encoding='utf8')
