import math
import sys
import unittest
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from game.combat import Battle, Staff, Unit, S, C, ticks
from game.controls import Controller
from game.testing import Game, scenario
from game.save import snapshot, restore
from game.data import eye, STEP


def advance(battle, seconds):
    for _ in range(ticks(seconds)):
        battle.tick()


def player(x=0, hp=100, maximum=100):
    return Unit('player', (x, 0, 0), hp, maximum, charge=1)


def shot(battle, staff, target, ult=False):
    owner = battle.players[0]
    assert battle.start(owner, staff, lambda r, u: (target, target.pos), ult)
    advance(battle, .5 if ult else staff.interval)


class CombatTests(unittest.TestCase):
    def test_matrix(self):
        for school in S:
            for rarity in range(4):
                for level in C['levels']:
                    with self.subTest(school=school, rarity=rarity, level=level):
                        p = player(hp=25)
                        m = Unit('heavy', (3,0,0), 5000, 5000)
                        b = Battle([p,m])
                        w = Staff(school,rarity,level)
                        shot(b,w,m)
                        self.assertAlmostEqual(m.hp,5000-w.damage)
                        self.assertEqual(p.combo,2)
                        self.assertEqual(b.start(p,w,lambda r,u:(m,m.pos),True),level>=20)
                        if level >= 20:
                            advance(b,2)
                            self.assertEqual(p.combo,2 if school=='heal' else 3)
                            self.assertLess(p.charge,.1)
                            self.assertFalse(p.channel)
                        else:
                            self.assertEqual(p.charge,1)

    def test_heal_and_overkill(self):
        for i in range(4):
            p, ally = player(hp=50), player(1,100,1000)
            m = Unit('light',(2,0,0),1)
            b = Battle([p,ally,m])
            w = Staff('heal',i)
            shot(b,w,ally)
            self.assertEqual(ally.hp,100+[23,35,47,60][i])
            self.assertEqual(p.combo,1)
            shot(b,w,m)
            self.assertAlmostEqual(p.hp,50+[.1,.15,.2,.3][i])
            self.assertEqual(p.combo,2)
            shot(b,Staff('rage'),ally)
            self.assertEqual(ally.hp,100+[23,35,47,60][i])

    def test_healing_priority(self):
        team = [player(0,20),player(2,300,1000),player(4,100,5000)]
        b = Battle(team)
        b.start(team[0],Staff('heal',0,20),ultimate=True)
        advance(b,3)
        self.assertEqual([team.index(t)+1 for k,_,t,_ in b.events if k=='spirit'],[3,1,2,3,3])
        self.assertEqual([u.hp for u in team],[25,350,850])

    def test_interrupted_channel_and_retarget(self):
        p, a, other = player(), player(9,5), player(12,40)
        b = Battle([p,a,other],lambda *args:0)
        b.start(p,Staff('heal',0,20),ultimate=True)
        advance(b,.3)
        self.assertGreater(b.spirits[0].pos[0],2)
        p.interrupt(1)
        p.hp = 0
        a.hp = 100
        advance(b,3)
        self.assertEqual(other.hp,45)
        self.assertEqual(len([v for v in b.events if v[0]=='spirit']),1)
        self.assertLess(p.charge,.1)

    def test_full_team_and_flight(self):
        team = [player(0)] + [player(25,1) for i in range(9)]
        p = team[0]
        b = Battle(team)
        b.start(p,Staff('heal',3,20),ultimate=True)
        advance(b,2-STEP)
        self.assertTrue(p.channel)
        self.assertEqual(p.cast.sent,17)
        b.tick()
        self.assertFalse(p.channel)
        self.assertEqual(len([e for e in b.events if e[0]=='spirit']),18)
        advance(b,3)
        self.assertEqual([u.hp for u in team[1:]],[25]*9)

    def test_fire_and_poison(self):
        for school,doses,count in [('fire',1,3),('poison',3,5)]:
            p,m = player(), Unit('heavy',(3,0,0),10000,10000)
            b = Battle([p,m])
            for i in range(4):
                shot(b,Staff(school,3,30),m)
            e = m.effects[p,school]
            self.assertEqual(e.doses,doses)
            self.assertLess(m.hp,10000-4*126.4)
            self.assertEqual(p.combo,5)
            hp = m.hp
            # One periodic hit already landed during recovery after the fourth shot.
            self.assertEqual(e.remaining,count-1)
            advance(b,count)
            self.assertFalse(m.effects)
            self.assertAlmostEqual(hp-m.hp,doses*(count-1)*e.damage)
            self.assertEqual(p.combo,1 if count==5 else 5)

    def test_freeze_and_immunity(self):
        p,m = player(),Unit('medium',(1,0,0),2000,2000)
        b = Battle([p,m])
        for i in range(3):
            shot(b,Staff('frost',0,30),m)
        self.assertEqual(m.speed_factor,0)
        advance(b,5)
        shot(b,Staff('frost',0,30),m,True)
        self.assertAlmostEqual(m.speed_factor,.65)
        advance(b,10)
        self.assertEqual(m.immunity,0)

    def test_boss_room(self):
        p,m = player(),Unit('boss',(1,0,0),1000,1000,True)
        b = Battle([p,m])
        shot(b,Staff('fire',0,20),m)
        self.assertEqual((m.hp,p.combo),(1000,1))
        p.arena = True
        shot(b,Staff('fire',0,20),m)
        p.arena = False
        hp = m.hp
        advance(b,4)
        self.assertEqual(m.hp,hp)
        p.arena = True
        shot(b,Staff('frost',0,20),m,True)
        self.assertEqual(m.speed_factor,.85)

    def test_wave_combo_and_block(self):
        p = player()
        units = [Unit(k,(x,0,0),1000,1000,attacking=True,attack_s=2)
                 for k,x in zip(['light','medium','heavy','light'],[3,6,9,9.1])]
        b = Battle([p,*units])
        shot(b,Staff('fire',0,20),units[0],True)
        self.assertEqual(p.combo,2)
        for u,ratio,x in zip(units,[1,1,.4,0],[6,7.5,9.3,9.1]):
            self.assertAlmostEqual(u.hp,1000-110.4*ratio)
            self.assertAlmostEqual(u.pos[0],x)
        self.assertEqual([u.wait for u in units],[ticks(2),ticks(2),0,0])
        self.assertTrue(units[2].attacking)
        advance(b,5)
        self.assertEqual(p.combo,1)

    def test_one_charge_across_switches(self):
        p = player()
        p.charge = 0
        m = Unit('dummy',(1,0,0))
        b = Battle([p,m])
        advance(b,120)
        self.assertEqual(p.charge,1)
        for i in range(40):
            shot(b,Staff('rage',3),m)
        self.assertEqual(p.combo,41)
        shot(b,Staff('fire',0,20),m,True)
        self.assertEqual(p.combo,42)
        self.assertFalse(b.start(p,Staff('rage',0,30),lambda r,u:(m,m.pos),True))


class PracticeTests(unittest.TestCase):
    def begin(self):
        g = Game(1)
        g.press('panel')
        self.assertTrue(scenario(g,'staffs'))
        return g

    def test_isolated_save_and_exit(self):
        g = self.begin()
        before = snapshot(g)
        self.assertTrue(g.press('attack'))
        g.advance(.31)
        self.assertAlmostEqual(g.practice.damage[0][0],27.6)
        self.assertEqual(g.combo,1)
        saved = snapshot(g)
        self.assertNotIn('practice',saved['state'])
        self.assertIsNone(restore(saved).practice)
        self.assertEqual(before['state']['inv'],saved['state']['inv'])
        self.assertTrue(g.press('interact'))
        self.assertIsNone(g.practice)

    def test_controller_and_frames(self):
        results = []
        for fps in (30,60,144):
            g = self.begin()
            c = Controller(g)
            c.feed(c.prefs['bindings']['attack'],True)
            for _ in range(6*fps):
                c.advance(1/fps)
            c.feed(c.prefs['bindings']['attack'],False)
            results.append((g.practice.owner.combo,g.practice.owner.charge,g.practice.damage[0][0]))
        self.assertEqual(results[0][0],6)
        self.assertEqual(results,[results[0]]*3)

    def test_practice_switches_and_ally(self):
        g = self.begin()
        p = g.practice
        g.press('gem0')
        self.assertEqual(p.staff.damage,12)
        self.assertFalse(g.press('use'))
        g.press('gem0')
        for _ in range(4):
            g.press('slot0')
        self.assertEqual(p.staff.school,'heal')
        g.press('slot1')
        g.press('slot2')
        self.assertEqual(p.staff,Staff('heal',1,30))
        for t in (p.ally,p.targets[1]):
            x,y,z = [a-b for a,b in zip(t.pos,eye(g.p))]
            g.p.yaw = math.atan2(x,-y)
            g.p.pitch = math.atan2(z,math.hypot(x,y))
            g.press('attack')
            g.advance(1)
        self.assertEqual(p.ally.hp,33)
        self.assertGreater(p.owner.hp,50)
        self.assertTrue(g.press('use'))
        self.assertFalse(g.press('jump'))
        self.assertFalse(g.press('slot1'))
        g.advance(2.5)
        self.assertFalse(p.owner.channel)
        self.assertGreater(p.ally.hp,33)
        g.press('drop')
        self.assertEqual(p.owner.charge,1)
        g.home()
        self.assertIsNone(g.practice)
