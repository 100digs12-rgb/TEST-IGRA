"""Original fire-staff foley and magic made entirely from noise and oscillators.
Run with NumPy 2.3.4 (also in Blender 5.3's Python). All time values are seconds.
"""
from pathlib import Path
import json
import wave
import numpy as np

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / 'Unity' / 'Assets' / 'Resources'
OUT = ASSETS / 'Sound'
REVIEW = ROOT / 'QA' / 'Work'
RATE = 48000
PI = np.pi
# name: gain at 1.75 m, rolloff radius (m), random pitch spread
MIX = {
    'coalBed': (.32, 7, 0), 'staffCloth': (.50, 8, .048),
    'jetIgnite': (.69, 15, .035), 'jetFlow': (.59, 17, 0),
    'jetScorch': (.49, 12, 0), 'jetEnd': (.54, 13, .046),
    'solarPull': (.63, 16, 0), 'solarLaunch': (.73, 21, .021),
    'fireRupture': (.89, 24, .025), 'fireCyclone': (.89, 26, .018),
    'fireSickles': (.92, 28, 0), 'firePhoenix': (.95, 31, .012)
}
LOOPS = {'coalBed', 'jetFlow', 'jetScorch'}

def table():
    return {name: dict(wav='Sound/'+name+'.wav', bus=1, gain=g, radius_m=r,
                       pitch_variation=p, approved=False) for name, (g, r, p) in MIX.items()}

class Sound:
    def __init__(self, seconds, seed):
        self.t = np.arange(round(seconds*RATE)) / RATE
        self.f = np.fft.rfftfreq(len(self.t), 1/RATE)
        self.r = np.random.default_rng(seed)
        self.data = np.zeros(len(self.t))

    def band(self, low, high, slope=0):
        """Independent periodic, band-limited textures with smooth spectral shoulders."""
        f = np.maximum(1, self.f)
        mask = (f/low)**slope / np.sqrt((1+(low/f)**6)*(1+(f/high)**8))
        mask[0] = 0
        y = np.fft.irfft(np.fft.rfft(self.r.normal(size=len(self.t))) * mask, n=len(self.t))
        return y / np.std(y)

    def air(self, speed=1):
        breath = np.tanh(.57*self.band(.6*speed, 4*speed))
        chatter = np.tanh(.53*self.band(7*speed, 29*speed))
        curl = np.tanh(self.band(31*speed, 105*speed))
        return (self.band(69, 268, -.45)*(.55+.16*breath)
                + self.band(224, 924, -.28)*(.32+.12*chatter)
                + self.band(980, 4100, -.38)*(.078+.049*curl))*(1+.31*breath+.23*chatter)

    def tone(self, hz):
        return np.sin(2*PI*np.cumsum(hz+self.t*0)/RATE)

    def bloom(self, start, rise, decay):
        u = np.maximum(0, self.t-start)
        return (1-np.exp(-u/rise))*np.exp(-u/decay)

    def pulse(self, centre, width):
        return np.exp(-.5*((self.t-centre)/width)**2)

    def pops(self, count, level=1, scale=1):
        # Paired transients: the grain bursts then throws off a small dry spark.
        for _ in range(count):
            offset = self.r.integers(len(self.t))
            size = self.r.lognormal(-.2,.43)*scale
            amp = level*self.r.uniform(.19,1)**1.5
            for n in range(1+int(self.r.random()<.54)):
                t = np.arange(round(RATE*.049*size))/RATE
                hz = self.r.uniform(480, 2500)/size
                a = np.exp(-t/(.0031*size)) * np.sin(2*PI*hz*(t+.0011*(1-np.exp(-730*t))))
                grain = self.r.normal(size=len(t))
                a += (.62*grain+.36*np.roll(grain,1))*np.exp(-t/(.00155*size))
                a += .24*np.sin(2*PI*hz*2.18*t)*np.exp(-t/(.005*size))
                i = (offset+np.arange(len(a))) % len(self.t)
                self.data[i] += amp*a*(1-np.exp(-8400*t))
                offset += round(self.r.uniform(.004, .024)*RATE)
                amp *= .38

    def thump(self, start, gain, base, tail):
        t = np.maximum(self.t-start,0)
        low = self.tone(base+152*np.exp(-56*t)+32*np.exp(-9*t))
        weight = low+.42*self.tone(1.48*base+120*np.exp(-26*t))
        self.data += gain*(weight+.85*self.band(41,145))*self.bloom(start,.0035,tail)
        self.data += gain*(1.15*self.band(178,780,-.44)+.35*self.band(810,4900,-.55))*self.bloom(start,.0008,.038)

    def silk(self, centre, width, gain, edge):
        t = self.t
        flit = self.pulse(centre, width)
        self.data += gain*(.64*self.band(164,810,-.4)+.48*self.band(734,edge,-.25))*flit
        self.data += gain*.38*self.band(1200,edge*1.6)*self.pulse(centre+.01,width*.56)
        self.data += gain*.73*self.tone(604*edge/4100-272*np.tanh((t-centre)/width))*flit

    def brass(self, start, freq, gain, decay):
        for i,k in enumerate([1,1.497,2.008,3.126,4.173,6.508]):
            self.data += gain/(1+.53*i)*self.bloom(start,.003+(.005*i),decay/(1+i*.32))*self.tone(
                freq*k*(1+.009*np.sin(2*PI*(4.1+.2*i)*self.t)))

    def finish(self, name, rms, tail=.1):
        raw = self.data
        # All processing is circular for loops, including the DC filter.
        f = self.f
        raw = np.fft.irfft(np.fft.rfft(raw)*(1-np.exp(-(f/38)**4))*np.exp(-(f/14500)**6),n=len(raw))
        if name not in LOOPS:
            raw *= np.sin(np.clip(self.t/.0015,0,1)*PI/2)**2
            raw *= np.sin(np.clip((self.t[-1]-self.t)/tail,0,1)*PI/2)**2
        scale = np.sqrt(np.mean(raw**2))
        soft = np.tanh(raw/scale*rms*1.47)
        y = soft * min(.77/np.max(np.abs(soft)),rms/np.std(soft))
        save(OUT/(name+'.wav'),y)
        if name in LOOPS:
            edge = abs(y[-1]-y[0])
            assert edge < 3.8*np.std(np.diff(y)),(name,edge)
        else:
            assert y[0]==y[-1]==0
        print(f'{name:16s} {len(y)/RATE:.3f} s, peak {db(np.max(np.abs(y))):5.1f}, RMS {db(np.std(y)):5.1f} dBFS')
        return y

def db(value):
    return 20*np.log10(max(1e-10,value))

def save(path,y):
    with wave.open(str(path),'wb') as w:
        w.setparams((1,2,RATE,0,'NONE','not compressed'))
        w.writeframes(np.rint(y*32767).astype('<i2').tobytes())

def generate():
    OUT.mkdir(exist_ok=True)
    sounds = {}
    def store(name,s,rms=.126,tail=.1):
        sounds[name] = s.finish(name,rms,tail)

    # Dry coals, airy movement above the rim, then the continuous torch.
    s = Sound(6.72, 511)
    s.data = .28*s.air(.76)+.17*s.band(510,2230,-.55)*(1+.36*np.tanh(s.band(2,14)))
    s.data += .041*s.band(3300,6500)
    s.pops(246,1.47,1.03)
    s.pops(34,2.18,2.1)
    store('coalBed',s,.114)
    s = Sound(.334, 512)
    s.data = (.39*s.band(566,2260,-.72)+.22*s.band(160,562))*(s.pulse(.041,.023)+1.2*s.pulse(.129,.034))
    s.data *= 1+.43*np.tanh(s.band(23,110))
    s.silk(.244,.044,.77,2040)
    s.thump(.055,.25,128,.035)
    store('staffCloth',s,.128,.045)
    s = Sound(.495, 513)
    s.thump(0,1.19,64,.082)
    s.data += s.air(2)*s.bloom(0,.01,.129)*2.1
    s.data += s.band(1100,6000,-.24)*s.bloom(.009,.004,.087)*.44
    s.pops(31,.48)
    store('jetIgnite',s,.147,.122)
    s = Sound(4.32,514)
    s.data = s.air(1.46)+.34*s.band(52,121)+.28*s.band(492,1750,-.28)
    s.data += .22*s.band(2000,7200,-.5)*(1+.42*np.tanh(s.band(2,25)))
    s.pops(200,1.1,.83)
    store('jetFlow',s,.175)
    s = Sound(2.88,515)
    s.data = .24*s.band(300,970)+.15*s.band(1200,6700,-.19)*(1+.5*np.tanh(s.band(7,21)))
    s.pops(230,1.52,.62)
    store('jetScorch',s,.129)
    s = Sound(.52,516)
    s.pops(18,.75)
    s.data += s.air(1.34)+.18*s.band(1160,4500)
    s.data *= s.bloom(0,.003,.121)
    s.data += .36*s.tone(73+113*np.exp(-s.t*29))*s.bloom(.018,.012,.075)
    store('jetEnd',s,.105,.15)

    # A shared wind-up with a clean cutoff at the release frame.
    s = Sound(.5, 517)
    t = s.t
    s.data = (s.air(1.7)+.21*s.band(1050,3900))*(.21+2.6*t**1.4)
    s.data += (.54*s.tone(138+712*t*t)+.18*s.tone(274+1450*t*t))*(.31+t)
    s.silk(.431,.05,.79,3650)
    s.brass(.013,368,.27,.25)
    store('solarPull',s,.147,.019)
    s = Sound(.245,518)
    s.silk(.038,.031,1.36,4450)
    s.thump(0,1.21,96,.058)
    s.data += .45*s.band(1100,4800)*s.bloom(0,.001,.038)
    store('solarLaunch',s,.16,.069)

    # Common. A short pressure wave with woody embers raining behind it.
    s = Sound(1.05,519)
    s.thump(0,1.74,53,.147)
    s.thump(.092,.54,74,.16)
    s.data += s.air(1.1)*s.bloom(0,.006,.244)*2.18
    s.pops(53,1.57,1.58)
    s.data *= np.exp(-s.t*.87)
    store('fireRupture',s,.138,.169)

    # Rare. Vortex with increasing rotation rate and moving wind resonances.
    s = Sound(1.42,520)
    t = s.t
    s.pops(87,.93)
    theta = 2*PI*(2.08*t+1.23*t*t)
    wind = (1+.41*np.cos(theta)+.15*np.sin(theta*2))*(s.air(1.32)+.37*s.band(380,1600,-.7))
    whistle = s.tone(219+141*t+44*np.sin(theta)+s.band(14,32)*7)
    s.data += wind+.31*whistle+.14*s.band(2330,4800)
    s.data *= s.bloom(0,.071,1.24)
    s.thump(0,.99,65,.123)
    s.silk(.94,.104,.37,2890)
    store('fireCyclone',s,.15,.41)

    # Epic. The two cutting edges have different resonance, 9 frames apart.
    s = Sound(1.64,521)
    s.pops(78,.97)
    s.data *= s.bloom(.12,.052,.68)
    for start,hz,edge,amp in [(0,553,5010,1),(.15,738,3670,1.19)]:
        s.thump(start,.71*amp,86,.086)
        s.silk(start+.039,.031,1.18*amp,edge)
        s.brass(start+.013,hz,.38*amp,.31)
    s.thump(.195,1.04,49,.24)
    s.data += s.air(.86)*s.bloom(.179,.024,.38)*1.32
    s.brass(.209,276,.15,.56)
    store('fireSickles',s,.14,.29)

    # Legendary. Solar chord, a bent, breathy call and two broad wing strokes.
    s = Sound(2.10,522)
    t = s.t
    s.pops(131,.87,1.36)
    s.data *= s.bloom(.04,.04,1.54)
    s.thump(0,1.46,47,.22)
    s.data += s.air(.88)*s.bloom(0,.029,.84)
    for start,hz in [(.016,147),(.079,220),(.155,369.99),(.26,587.33)]:
        s.brass(start,hz,.26,1.02)
    for start,width,gain in [(.27,.094,1),(.78,.139,.82),(1.284,.151,.48)]:
        s.data += (s.air(1.12)+.26*s.band(740,2790,-.61))*s.pulse(start,width)*gain
        s.thump(start+.021,.44*gain,62,.13)
    curve = np.interp(t,[0,.15,.29,.492,.67,.95,1.32,2.1],[470,569,941,1191,975,840,533,300])
    curve += 28*np.sin(t*46)+9*s.band(2,31)
    call = .46*s.tone(curve)+.15*s.tone(curve*2.013)+.09*s.tone(curve*2.986)+.24*s.band(890,2640,-.4)
    s.data += call*s.bloom(.069,.129,.69)*(.96+.22*np.sin(78*t))
    store('firePhoenix',s,.162,.377)
    return sounds

def preview(sounds):
    REVIEW.mkdir(exist_ok=True,parents=True)
    master=np.zeros(RATE*17)
    def play(key,at,gain=1,length=None):
        data=sounds[key]
        n=round(RATE*length) if length else len(data)
        y=np.resize(data,n)*gain*MIX[key][0]
        if key in LOOPS:
            fade=np.sin(np.linspace(0,PI/2,1200))**2
            y[:len(fade)]*=fade
            y[-len(fade):]*=fade[::-1]
        a=round(at*RATE)
        master[a:a+n]+=y
    play('coalBed',0,.88,16.7)
    play('staffCloth',1.72)
    play('jetIgnite',2.053)
    play('jetFlow',2.053,1,2.375)
    play('jetScorch',2.762,.79,1.197)
    play('jetEnd',4.428)
    for n,key in enumerate(list(MIX)[-4:]):
        at=[5.15,7.36,9.97,12.99][n]
        play('solarPull',at)
        play('solarLaunch',at+.50)
        play(key,at+.60)
    print(f'Preview peak before mastering: {db(np.max(np.abs(master))):.2f} dBFS')
    save(REVIEW/'FirePreview.wav',master*.87/np.max(np.abs(master)))

if __name__=='__main__':
    data=ASSETS/'Data'/'Sounds.json'
    cfg=json.loads(data.read_text(encoding='utf-8-sig'))
    cfg['events'].update(table())
    preview(generate())
    data.write_text(json.dumps(cfg,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
