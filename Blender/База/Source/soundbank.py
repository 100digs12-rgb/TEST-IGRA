"""Original prototype Foley synthesis. Only five approved WAVs are copied.
Usage: python Source/soundbank.py (NumPy is bundled with Blender).
"""
from pathlib import Path
import numpy as np
from math import *
import wave,json,shutil,hashlib
from game.data import ROOT,BASE,read,T
CFG=read('audio')
RATE=CFG['sample_rate']
TAU=2*pi
AUDIO=BASE/'Audio'
REF=ROOT/'Концепт'/'ТЕСТ-Игра'/'Аудио'
def sha(f):return hashlib.sha256(f.read_bytes()).hexdigest()

class Clip:
    def __init__(self,length,seed):
        self.body=np.zeros(round(length*RATE))
        self.length=length
        self.rng=np.random.default_rng(seed)
    def u(self,a,b):return self.rng.uniform(a,b)
    def region(self,x,duration):
        start=max(0,round(RATE*x))
        arr=self.body[start:start+round(RATE*duration)]
        return arr,np.arange(len(arr))/RATE
    def tone(self,x,hz,vol,duration,fall=6.,toward=None,attack=.002,warble=0.,harm=.05):
        buf,t=self.region(x,duration)
        freq=np.full_like(t,hz)
        if toward:freq=hz+(toward-hz)*np.minimum(1,t/duration)**.74
        if warble:freq+=hz*warble*np.sin(t*84+sin(x))
        envelope=np.minimum(1,t/attack)*np.exp(-fall*t/duration)*np.minimum(1,180*(duration-t))
        phase=TAU*np.cumsum(freq)/RATE
        buf+=vol*envelope*(np.sin(phase)+harm*np.sin(phase*2.013))
    def grain(self,x,src,vol,duration,fall=5.,attack=.002,cutoff=0):
        arr,t=self.region(x,duration)
        def band(f):
            v=max(2,round(duration*min(48000,f)))
            return np.interp(t,np.linspace(0,duration,v),self.rng.normal(size=v))
        noise=band(src)
        if cutoff:
            n=max(2,round(RATE/cutoff))
            low=np.cumsum(np.pad(noise,(n,0)))
            noise-=(low[n:]-low[:-n])/n
        ramp=np.minimum(1,t/attack)*np.minimum(1,240*(duration-t))*np.exp(-fall*t/duration)
        arr+=noise*vol*ramp
    def wood(self,x,pitch=1,vol=1):
        for f,v,d in [(79,.36,.33),(164,.155,.14),(303,.193,.14),(628,.076,.067),(1839,.067,.042)]:
            self.tone(x,f*pitch,v*vol,d,7.,.82*f*pitch,harm=.089)
        self.grain(x,4300,.225*vol,.087,7.)
        self.grain(x+.012,1164,.115*vol,.214,5.5)
    def metal(self,x,pitch=1,vol=1,duration=.539):
        for f,v,d in [(746,.21,.76),(1093,.18,.64),(1395,.16,.54),(1864,.208,1.),(3184,.116,.56),(4088,.041,.423)]:
            self.tone(x,f*pitch,vol*v,d*duration,5.673,attack=.0003,harm=.017)
        self.grain(x,15800,.21*vol,.049,8.,.0004)
    def creak(self,x,duration=.42,pitch=1,vol=1):
        self.grain(x,636,vol*.207,duration,2.,.09)
        for k in range(3):
            f=(197+3*k)*pitch*(k+1)
            self.tone(x+k*.013,f,vol*.113/(k+1),duration,1.98,.61*f,.054,.096,.325)
        for t in np.arange(x,x+.95*duration,.033):
            self.wood(t,self.u(2.61,3.636)*pitch,.102*vol)
    def drip(self,x,pitch=1,vol=1):
        self.tone(x,313*pitch,.255*vol,.146,4.,1050*pitch,.005,.009,.08)
        self.grain(x,6600,.087*vol,.105,4.4)
    def bubbles(self,x,duration,density,vol=1):
        for i in range(round(duration*density)):
            self.drip(x+self.u(.0,duration),self.u(.326,1.71),vol*self.u(.21,.98))
    def chime(self,notes,step=.082,decay=.458,vol=.321):
        for j,hz in enumerate(notes):
            self.tone(j*step,hz,vol,decay,6.,attack=.003,harm=.177)
            self.tone(j*step,hz*2.391,vol*.29,decay*.61,6.,attack=.002,harm=.012)
    def tail(self,amount=.119):
        dry=self.body.copy()
        for i in range(9):
            off=round((.014+i*.0127+self.u(0,.006))*RATE)
            self.body[off:]+=dry[:-off]*amount*exp(-i*.251)
    def save(self,path,loop=False):
        if loop:
            n=round(.188*RATE)
            w=np.linspace(0,1,n)
            self.body[:n]=self.body[-n:]*(1-w)+self.body[:n]*w
            self.body=self.body[:-n]
        else:
            self.tail()
            n=min(len(self.body)//5,round(.023*RATE))
            self.body[-n:]*=np.linspace(1.,0.,n)
        self.body-=self.body.mean()
        pcm=np.tanh(self.body*1.15)
        peak=np.max(abs(pcm))
        assert peak>.008
        arr=np.rint(pcm*(.42 if loop else .677)/peak*32767).astype('<i2')
        with wave.open(str(path),'wb') as f:
            f.setframerate(RATE);f.setsampwidth(2);f.setnchannels(1)
            f.writeframes(arr.tobytes())

def create(name):
    seed=int.from_bytes(hashlib.sha256(name.encode('ascii')).digest()[:4],'little')
    time={'room':12.,'lift':6.,'pot':8.,'fire':9.2,'leverLarge':T['Large'],'leverSmall':T['Small'],'stepStone':.444,'stepWood':.45,
        'swing':.261,'chest':.82,'slurp':.951,'resurrect':1.847,'ladle':.869,'hover':.107,'select':.259,'coins':.926,'success':1.438}
    v=Clip(time.get(name,.768)+(.188 if name in CFG['loops'] else 0.),seed)
    u=v.u
    if name=='fire':
        v.grain(0,247,.152,v.length,0.,.004)
        v.grain(0,4953,.057,v.length,0.,.012)
        for j in range(219):
            x=u(.024,v.length-.091)
            v.grain(x,u(1203,17721),u(.031,.357),u(.016,.143),8.,.0005)
            if j%5==1:v.wood(x,u(1.47,2.4),u(.079,.357))
    elif name=='room':
        v.grain(0,167,.08,v.length,0.)
        v.grain(0,2591,.012,v.length,0.)
        for k in range(4):v.creak(u(.3,10.96),u(.45,.932),u(.37,.579),u(.29,.592))
        for f in (49.,67.,99.):
            v.tone(0,f,.059,v.length,0.,toward=f+.69,attack=.041,warble=.001)
    elif name=='pot':
        v.bubbles(.04,v.length-.2,16,.91)
        v.grain(0,490,.143,v.length,0.)
        v.grain(0,8684,.026,v.length,0.)
    elif name=='lift':
        v.grain(0,184,.096,v.length,.0)
        for j in range(17):
            t=.043+j*.352
            v.wood(t,.77,.45)
            v.metal(t+.04,.418,.257,.231)
            v.grain(t,1256,.074,.26,6.,.017)
    elif name.startswith('step'):
        if name=='stepWood':
            v.wood(0.,.875,.68);v.wood(.083,1.094,.32)
            v.creak(.039,.168,1.66,.214)
        else:
            v.grain(0,14154,.33,.15,8.,.00075)
            v.grain(.052,5608,.184,.131,5.,.01)
            v.grain(.007,775,.388,.253,7.)
            v.tone(.002,111,.26,.229,5.,58)
            for i in range(12):v.grain(u(.04,.16),u(1900,10900),.11,.032,5.)
    elif name in ('latch','switch','tray','bowl','seat','pickup','place','release','land_item','full','strike'):
        if name=='full':
            v.tone(0,155,.53,.224,5.,72);v.wood(.023,.759,.416)
        elif name=='latch':
            v.metal(0,.49,.904,.191);v.metal(.116,1.,.51,.3)
        elif name=='switch':
            v.wood(.0,1.67,.6);v.chime([309,412,616],.057,.267)
        elif name=='seat':
            v.grain(.002,318,.34,.471,3.78,.036)
            v.creak(.081,.442,.73,.695)
            v.wood(.034,.49,.41)
        elif name=='tray':
            v.grain(0,1714,.21,.33,1.,.044);v.metal(.23,.379,.871,.341);v.wood(.22,1.44,.669)
        elif name=='release':
            v.creak(0,.306,1.172,.623);v.metal(.241,.52,.62,.234)
        elif name=='strike':
            v.wood(.003,1.7,.91);v.wood(.021,.692,.64)
            for t in [.0,.014,.036,.209,.258]:v.grain(t,12577,.254*exp(-t*9),.056,4.,.0003)
        else:
            v.wood(.0,1.913 if name=='bowl' else 1.07,.75)
            if name in ('place','pickup','bowl'):v.metal(.054,1.408 if name!='bowl' else .68,.34,.423)
            if name=='land_item':v.wood(.137,1.81,.281)
    elif name=='chest':
        v.creak(0,.488,.83)
        v.wood(.413,.74,.62)
        v.metal(.447,.531,.48,.276)
        v.chime([524,788,1046],.15,.428,.121)
    elif name.startswith('lever'):
        slow=name=='leverLarge'
        for i in range(13 if slow else 8):
            t=(i/(13 if slow else 8))**(.72 if slow else 1.)
            pitch=.573 if slow else .879
            v.wood(v.length*t,pitch,.623);v.metal(v.length*t+.014,.466*pitch,.535,.129)
        v.grain(.0,531,.19,v.length,.3,.071)
        v.creak(0,v.length,.559 if slow else .833,1.04)
        if slow:v.grain(.782,1341,.12,.868,2.,.199)
        v.wood(v.length-.067,.519,1.)
    elif name=='reel':
        for k in range(17):
            x=.542*(k/17)**1.318
            v.metal(x,.679,.332,.058)
            v.wood(x,1.882,.284)
    elif name=='coins':
        for j in range(11):
            v.metal(u(.001,.573),u(1.19,1.958),u(.44,1),u(.182,.538))
    elif name=='hammer':
        v.wood(.0,.944,1.14);v.metal(.001,.726,1.33,.79);v.metal(.007,1.503,.523,.397)
    elif name in ('glass','break','shatter'):
        v.grain(0,19523,.551,.18,7.88)
        v.wood(.011,.651 if name=='shatter' else 2.039,.882)
        for i in range(18):
            v.metal(u(.0,.42),u(.344,1.54) if name=='shatter' else u(1.33,2.69),u(.1,.76),u(.109,.462))
    elif name in ('resurrect','success','steady','menu','hover','select','purchase'):
        notes,step,duration={
            'resurrect':([184,276,370,488,740,835,1110],.139,1.121),
            'success':([392,588,785,988,1176],.084,.876),
            'steady':([313,418,313],.092,.448),
            'menu':([329,492],.056,.306),'hover':([837],.05,.093),
            'select':([660,880],.049,.183),'purchase':([784,988,1318],.05,.43)}[name]
        v.chime(notes,step,duration)
        if name in ('success','resurrect'):v.grain(.0,2253,.077,1.,1.62,.21)
        if name=='purchase':v.metal(.002,1.239,.38,.406)
    elif name=='swing':
        v.grain(0.,1871,.338,.224,3.481,.078);v.grain(.03,8553,.057,.18,3.,.061)
    elif name=='ladle':
        v.grain(0.,2341,.099,.711,3.23,.116)
        v.bubbles(.019,.514,34,1.021);v.wood(.552,1.947,.649)
    elif name=='slurp':
        v.bubbles(.007,.235,23,.46)
        v.grain(.271,1912,.245,.512,1.15,.078)
        v.bubbles(.337,.396,38,1.116)
        v.tone(.297,263,.148,.454,2.1,658,.04,.127)
    elif name=='gulp':
        v.tone(.0,289,.467,.19,4.,96,.01,.03)
        v.drip(.071,.455);v.grain(.007,867,.169,.2)
    elif name=='cork':
        v.tone(.01,262,.69,.113,4.83,1342)
        v.grain(.012,3367,.308,.085)
        v.metal(.06,1.624,.309,.431)
    elif name=='splash':
        v.grain(0,8674,.166,.681,3.,.138);v.bubbles(.011,.548,47)
    else:raise KeyError(name)
    return v

def main():
    (AUDIO/'Test').mkdir(exist_ok=True,parents=True)
    (AUDIO/'Approved').mkdir(exist_ok=True)
    table={}
    for name,cfg in CFG['events'].items():
        path=AUDIO/cfg['wav']
        if cfg['approved']:
            src=(REF/'Прессы-04'/'Слои' if name.startswith('crush') else REF)/path.name
            if not path.exists() or sha(src)!=sha(path):shutil.copyfile(src,path)
            assert sha(src)==sha(path)
        else:create(name).save(path,name in CFG['loops'])
        with wave.open(str(path),'rb') as f:
            length=f.getnframes()/f.getframerate()
            samples=np.frombuffer(f.readframes(f.getnframes()),'<i2').astype('f')/32768
            peak=float(np.max(np.abs(samples)))
            rms=float(np.sqrt(np.mean(samples*samples)))
            assert f.getframerate()==RATE and rms>1e-4
            table[name]=dict(path=cfg['wav'],approval=cfg['approved'],seconds=length,channels=f.getnchannels(),
                sha256=sha(path),peak=round(peak,5),rms=round(rms,5))
    assert table['closet']['seconds']==T['closet']
    (BASE/'Review'/'audio.json').write_text(json.dumps(table,ensure_ascii=False,indent=2),encoding='utf8')
    print(len(table),'WAVs, 5 approved byte-identical, duration',sum(r['seconds'] for r in table.values()))
if __name__=='__main__':main()
