import math,unittest
from pathlib import Path
from motion import Player
for name in ['settings.py','animate.py']:
    exec(Path(__file__).with_name(name).read_text(encoding='utf8'))

class TestSecondaries(unittest.TestCase):
    def play(self,fps):
        p=Player()
        p.follow=Follow()
        samples=[]
        for j in range(4*fps):
            if j==fps:p.yaw=1.2
            keys={'W','SHIFT'} if j<fps else set()
            p.advance(1/fps,keys,j==fps)
            for name,q in p.follow.x.items():
                self.assertLessEqual(abs(q),SPRINGS[name][2])
            if (j+1)*2%fps==0:samples.append([*p.follow.x.values(),p.z,p.energy,p.y])
        return samples
    def test_rates(self):
        for fps in [24,30,60,144]:
            self.assertEqual(self.play(fps),self.play(120))
    def test_damping(self):
        q=self.play(60)
        self.assertGreater(max(map(abs,q[1][:-3])),.005)
        self.assertGreater(max(map(abs,q[3][:-3])),.005)
        self.assertLess(max(map(abs,q[-1][:-3])),.0001)
    def test_clip_ranges(self):
        for mode in range(7):
            for j in range(289):
                phase,*values=preview_state(mode,j/24)
                self.assertTrue(all(math.isfinite(x) and abs(x)<=1.00001 for x in values))
if __name__=='__main__':unittest.main()
