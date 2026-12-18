PALETTE=[
 ('Canvas','ffb31a','cloth'),('Worn','f5a415','scuff'),('Sun','ffc344','cloth'),
 ('Gold','ffb81d','cloth'),('Ochre','dc8210','cloth'),('Piping','975016','seam'),
 ('Trim','53314f','leather'),('Strap','43223e','leather'),('Plum','663256','leather'),
 ('Violet','89476a','leather'),('Boot','38283d','rubber'),('Sole','20192d','rubber'),
 ('Ink','190f20','rubber'),('Steel','bea68e','metal'),('Pewter','65718b','metal'),
 ('Brass','df9951','metal'),('Snow','fefffc','glass'),('Petrol','145b73','glass'),
 ('Team','19ebea','accent'),('Leather','372142','leather'),('Grime','78393b','scuff'),
 ('Complexion','e18853','face'),('Raven','21131e','skin'),('WarmShadow','813926','skin'),('Skin','e58550','skin'),('Under','c05d3a','skin'),('Freckle','b93926','skin'),
 ('Nose','d5512d','skin'),('Pearl','fff1ce','skin'),('Iris','4e2326','skin'),
 ('Smile','20111b','skin'),('Lip','461922','skin'),('Tongue','e75856','skin'),
 ('Amber','ef9e10','cloth'),('Burnt','83401e','leather'),('Rose','f58153','skin'),('Wine','351634','rubber'),
 ('Aqua','159393','accent_low'),('Tint','11bbbb','accent_mid'),('Deep','154555','accent_deep'),
 ('Hair','301722','hair'),('Curl','442325','hair'),('Lock','5c3025','hair')]

# The eight UV bands are shared by all garment panels, including the knee inserts.
FABRIC_SHADE=(.635,.69,.748,.815,.876,.946,1.,1.054)
# Hand-cut stencils. Each character spans about 8 mm on the cloth.
WEAR_TONES=('e6901f','ac583c','733950','45253f')
WEAR_STRENGTH=.90
CLOTH_MARKS={
    'Knee':(1.0,[
        '   11      1   ',
        '   22   1221   ',
        '  12222112222  ',
        ' 12233222 122  ',
        ' 123333211 12  ',
        ' 1233333332211 ',
        ' 2333443333321 ',
        '12333443342322 ',
        '12334444443332 ',
        '  2344444443331',
        ' 1233344443321 ',
        '  12333343321  ',
        '   12 133322  1',
        '  111222221    ',
        '     111 11    ']),
    'Brush':(.85,[
        '      11  ',
        '     1211 ',
        '   112231 ',
        '  1223311 ',
        '  12332   ',
        ' 12322 11 ',
        ' 1221  1  ',
        ' 21       ']),
    'Edge':(.72,[
        '      111  ',
        '   1122211 ',
        '  122311  1',
        ' 1221      ',
        '111        ']),
    'Nick':(.7,['  11',' 122',' 21 '])
}
# Stamp, lateral and vertical location, flip and strength in the local panel UV.
WEAR_LAYOUT={
    'Knee.L':[('Knee',1,1,1,.96),('Nick',-11,-12,1,.85),('Nick',14,16,-1,.87),('Brush',-16,15,1,.65)],
    'Knee.R':[('Knee',0,-2,-1,.94),('Brush',-16,13,-1,.72),('Brush',10,-14,-1,.59),('Nick',14,12,1,.7)],
    'Cuff.L':[('Brush',12,1,-1,1.),('Nick',6,8,1,.77),('Edge',-10,6,1,.55)],
    'Cuff.R':[('Brush',11,4,1,.97),('Nick',5,-3,-1,.9),('Edge',-10,5,-1,.56)],
    'Waist':[('Brush',25,6,1,.96),('Nick',15,8,1,.86),('Edge',-25,5,1,.68)],
    'Back':[('Brush',-18,5,1,.87),('Nick',-7,8,1,.92),('Edge',19,7,1,.58)],
    'Temple.L':[('Edge',-3,0,-1,.65),('Nick',4,-5,1,.78)],
    'Temple.R':[('Edge',1,-1,1,.96),('Nick',-7,5,-1,.77)],
    'Nape':[('Brush',-9,6,-1,.59),('Nick',4,8,-1,.78)],
    'Flap':[('Nick',6,0,-1,.76),('Nick',-7,3,1,.59)],
    'Heel.L':[('Edge',0,1,1,.56)],
    'Heel.R':[('Brush',0,0,-1,.46)]
}
CONTACT_DEPTH=2.55
SHADING_BLEND=.4
RENDER_SAMPLES='32'
SIDES=[(1,'L'),(-1,'R')]
DIGITS=['Thumb','Index','Middle','Ring','Little']
# Natural frequency (rad/s), damping ratio, angular limit (rad), amplitude (rad).
SPRINGS={
 'Hood':(16,.73,.11,.056),'Goggles':(24,.84,.008,.003),'Bangs':(19,.58,.23,.16),
 'Zip':(18,.47,.42,.34),'Bag':(13,.59,.22,.15),'Breast':(20,.8,.07,.045),
 'StrapL':(24,.82,.05,.024),'StrapR':(24,.82,.05,.024),
 'CurlsL':(14,.64,.19,.16),'CurlsR':(15,.66,.19,.16),
 'PocketL':(19,.64,.14,.088),'PocketR':(19,.64,.14,.088)}
# Half squat: pelvis drop, shift backwards (metres), torso pitch (radians).
DUCK_DROP,DUCK_SHIFT,DUCK_LEAN=.25,.196,.925
# Pitch in world space, swing amplitude, abduction, elbow flexion in radians.
RUN_ARMS=(.54,.99,.49,1.48)
LOW_ARMS=(-.694,.078,.452,1.25)
RUN_SHOULDER=.073  # metres, lateral shoulder clearance for the harness
RUN_FORWARD=.046  # metres, pelvis ahead of the support foot
RUN_PITCH=.424    # radians
BLENDS=['BlinkL','BlinkR','BrowL','BrowR','Frown','CheekL','CheekR','SmileL','SmileR',
 'Seal','JawOpen','Wide','Round','Pucker','Upper','Lower','Sad','TongueUp','TongueOut','Squint']
MOODS={
 'Joy':dict(SmileL=1,SmileR=1,CheekL=1,CheekR=1,Squint=.47,JawOpen=.32,Wide=.6),
 'Fear':dict(BrowL=1,BrowR=1,Sad=1,Wide=.65,JawOpen=.66,Lower=.9),
 'Anger':dict(Frown=1,Squint=.51,Sad=.76,Wide=.46,Upper=.9),
 'Surprise':dict(BrowL=1,BrowR=1,Round=.8,JawOpen=.93,Pucker=.55),
 'Tired':dict(BlinkL=.56,BlinkR=.58,Sad=.55,JawOpen=.25,BrowL=.4),
 'Focus':dict(Frown=.62,BrowR=.48,Squint=.42,SmileR=.69)}
VISEMES={
 'MBP':dict(Seal=1),'AA':dict(JawOpen=1,Lower=.65),
 'EE':dict(Wide=1,JawOpen=.18,Upper=.5),'OO':dict(Round=1,JawOpen=.5,Pucker=.76),
 'UU':dict(Round=.94,Pucker=1,JawOpen=.22),'FV':dict(Lower=-.55,Upper=.37),
 'L':dict(TongueUp=1,JawOpen=.55),'TH':dict(TongueOut=.98,JawOpen=.4),
 'SH':dict(Pucker=.75,Wide=.25,Upper=.53),'REST':{}}
CLIPS=('01 Idle','02 Walk','03 Sprint','04 Crouch','05 Jump','06 Face','07 Motion')
