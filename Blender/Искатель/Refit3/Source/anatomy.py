section='Тело'
bone('Hip',(0,280,0))
bone('Chest',(0,245,0),'Hip')
bone('Head',(0,149,6),'Chest')
waist=between('Chest','Hip',lambda x,y,d:(y-209)/27)
neck=between('Head','Chest',lambda x,y,d:(y-134)/28)
loft('Neck',[(115,0,4,18,18),(131,0,4,19,19),(142,0,2,19,20),(155,0,0,21,21),(168,0,0,24,22)],'Skin','Chest',weights=neck)
loft('Trunk',[(151,0,1,18,20),(161,0,0,34,24),(173,0,1,43,26),(186,0,0,42,28),(207,0,0,36,29),
 (221,0,0,33,27),(241,0,0,32,27),(257,0,0,34,27),(275,0,0,42,30),(286,0,0,38,27),(296,0,0,14,16)],'Skin','Chest',20,.85,weights=waist)
def legs(s):
    def weight(x,y,d):
        if y<333:return between('Hip','Thigh'+s,lambda a,v,c:(v-267)/34)(x,y,d)
        if y>421:return between('Shin'+s,'Boot'+s,lambda a,v,c:(v-429)/27)(x,y,d)
        return between('Thigh'+s,'Shin'+s,lambda a,v,c:(v-350)/38)(x,y,d)
    return weight
def arms(s):
    def weight(x,y,d):
        x-=ARM_X if x>0 else -ARM_X
        y-=ARM_Y
        if y<202:return between('Chest','Arm'+s,lambda a,v,c:clamp((abs(a)-30)/20)+clamp((v-178)/17))(x,y,d)
        if y>255:return between('Sleeve'+s,'Hand'+s,lambda a,v,c:(v-264)/15)(x,y,d)
        return between('Arm'+s,'Sleeve'+s,lambda a,v,c:(v-209)/35)(x,y,d)
    return weight
for i,s in SIDES:
    for label,x,y,end,parent in AXES:bone(label+s,(i*x,y,0),parent if parent in ('Chest','Hip') else parent+s,(i*x,end,0))
    bone('Toe'+s,(i*39,471,26),'Boot'+s,category='Digits')
    def axis(name,x,profile,w,b):
        loft(name+'.'+s,[(y,x*i,d,r,r*.984) for y,r,d in profile],'Skin',b+s,14,.93,weights=w)
    axis('Humerus',52,[(165,8,0),(174,13,0),(187,13.4,1),(210,12,1),(225,12,0),(235,9,0)],arms(s),'Arm')
    axis('Forearm',52,[(217,10,0),(225,13,0),(235,15,0),(248,14,1),(265,10,1),(279,9,0)],arms(s),'Sleeve')
    axis('Femur',32,[(275,12,1),(289,17,0),(304,20,2),(325,21,1),(347,17,1),(363,16,1),(374,12,0)],lambda x,y,d:trouser_weights(x,y,d),'Thigh')
    axis('Calf',32,[(360,12,0),(370,16,0),(391,18,-3),(404,16,-3),(417,12,-2),(442,11,0),(463,11,1)],legs(s),'Shin')
    blob('Patella.'+s,(i*32,368,8),(14,13,11),'Skin','Shin'+s,12,weights=legs(s))
    loft('Bare foot.'+s,[(447,i*35,4,9,8),(454,i*36,7,12,16),(459,i*38,11,15,24),(461.5,i*38,11,15,24)],'Skin','Boot'+s,16,.73)
