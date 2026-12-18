import numpy as np
def pixels(img):
    w,h=img.size
    buf=np.empty(w*h*4,dtype=np.float32)
    img.pixels.foreach_get(buf)
    return buf.reshape(h,w,4)[::-1]
photo=pixels(pages[0][0].node_tree.nodes.active.image)
source=photo[:482,100:380,:3]
reference=(source.min(axis=2)<.49)
for y in range(len(reference)):
    row=reference[y]
    # Tiny bright glints inside the edge belong to the goggles and hardware.
    for x in range(1,len(row)-1):
        if not row[x] and row[max(x-4,0):x].any() and row[x:x+5].any():row[x]=True
actual=pixels(bpy.data.images.load(str(D/'isolated.png')))
col=np.clip((255+(np.arange(280)-139.5)*400/252).astype(int),0,509)
rows=np.clip((400-((482-np.arange(482)-.5)/252-.928)*400).astype(int),0,799)
sample=actual[rows[:,None],col]
mask=sample[:,:,3]>.5
for label,y0,y1 in [('total',17,482),('hood',17,145),('uniform',145,291),('legs',291,420),('boots',420,482)]:
    a=mask[y0:y1]
    b=reference[y0:y1]
    print(label,'IoU',round((a&b).sum()/(a|b).sum(),4),'area',round(a.sum()/b.sum(),3))
for y in (22,48,70,95,111,135,166,206,230,260,280,310,341,370,392,425,453,474):
    def edges(r):return (np.nonzero(r[1:]!=r[:-1])[0]-139).tolist()
    print(y,edges(reference[y]),edges(mask[y]))
