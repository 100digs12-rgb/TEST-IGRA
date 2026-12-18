import unittest
from motion import Player,STEP

class Tests(unittest.TestCase):
    def test_rates(self):
        for fps in (24,30,60,144):
            for keys,speed in [({'W'},3),({'W','SHIFT'},6),({'W','CTRL'},1.5)]:
                p=Player()
                for _ in range(fps): p.advance(1/fps,keys)
                self.assertAlmostEqual(5-p.y,speed)
                self.assertAlmostEqual(p.energy,90 if speed==6 else 100)
    def test_jump(self):
        p=Player()
        heights=[]
        for i in range(144):
            p.advance(STEP,set(),i in [0,25])
            heights.append(p.z)
        self.assertAlmostEqual(max(heights),1,places=3)
        self.assertEqual(p.z,0)
        self.assertEqual(p.energy,90)
    def test_tunnel(self):
        p=Player()
        p.x=4
        p.advance(3,{'W'})
        self.assertGreater(p.y,-1)
        p.advance(1,{'W','CTRL'})
        p.advance(.8,{'W'})
        self.assertEqual(p.low,1)
        p.advance(3,{'W'})
        self.assertEqual(p.low,0)
    def test_block(self):
        p=Player()
        p.advance(5,{'W'})
        self.assertGreater(p.y,-6.675)
        p.advance(.48,{'W'},True)
        p.advance(.47,set())
        self.assertAlmostEqual(p.z,.7)
        p.advance(5,{'W'})
        self.assertAlmostEqual(p.z,0)
        self.assertAlmostEqual(p.y,-14.64)
    def test_energy(self):
        p=Player()
        for i in range(10): p.advance(1,{'W' if i%2==0 else 'S','SHIFT'})
        self.assertTrue(p.tired)
        p.advance(1,set(),True)
        self.assertEqual(p.energy,0)
        self.assertTrue(p.ground)
        p.advance(2,{'W'})
        self.assertAlmostEqual(p.energy,3,delta=.05)
        p.advance(1.5,set())
        self.assertFalse(p.tired)
        self.assertAlmostEqual(p.energy,10.5,delta=.05)
    def test_axes(self):
        p=Player()
        p.advance(1,{'D','W'})
        self.assertLess(p.x,0)
        self.assertAlmostEqual(p.x**2+(p.y-5)**2,9)
if __name__=='__main__': unittest.main()
