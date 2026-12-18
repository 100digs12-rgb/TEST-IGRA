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
WEAR_TONES=('ec9a1a','d87a22','bf5e26')
WEAR_STRENGTH=.39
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
