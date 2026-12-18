"""Black-box gameplay, edges, save/load, view consistency. No Blender required."""
import sys,unittest,json,tempfile,time
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from game.session import *
from game.space import *
from game.economy import payout
from game.target import points
from game.save import snapshot,restore,save_game,load_game
from game.testing import scenario
from game.actions import served
from walk import routes
from math import atan2,dist

def go(g,title):
    p=g.p
    loc=L['stations'][title]
    p.warp(loc)
    assert not barrier(p.x,p.y,p.z,1.86),title
    return aim(g)
def aim_at(g,pos):
    x,y,z=eye(g.p)
    a,b,c=pos
    g.p.yaw=atan2(a-x,y-b)
    g.p.pitch=atan2(c-z,hypot(a-x,b-y))
    return aim(g)
def remake(g):
    return restore(json.loads(json.dumps(snapshot(g))))

class Mechanics(unittest.TestCase):
    def setUp(self):
        self.g=Game(83)
    def tearDown(self):
        self.g.validate()

    def test_walk(self):
        for fps in (30,60,120):
            dt,hp=routes(fps)
            self.assertAlmostEqual(dt,31.35,places=3);self.assertEqual(hp,100)
    def test_space(self):
        g=self.g
        for title in L['stations']:
            t=go(g,title)
            if title not in ('Камин','Старт','Лестница','Подвал'):self.assertIsNotNone(t,title)
        p=g.p
        for x in range(5):
            for y in range(2):self.assertIsNone(barrier(-.38+x*.81,-.44+y*.85,0,1.86))
        go(g,'Кабина')
        for _ in range(60):
            self.assertFalse(g.press('interact'));g.advance(.1)
        self.assertIsNone(g.action);self.assertEqual(g.lid,0)
        p.yaw=pi
        g.advance(3,{'forward','sprint'})
        self.assertLessEqual(abs(p.x-LIFT),CAB)
        self.assertGreater(p.y,HD)
    def test_stamina(self):
        p=self.g.p;p.energy=10
        p.advance(1,{'sprint','forward'})
        self.assertAlmostEqual(p.energy,0,places=5)
        self.assertTrue(p.tired)
        p.advance(1.9,{'sprint'})
        self.assertAlmostEqual(p.energy,0)
        p.advance(1.1,set())
        self.assertAlmostEqual(p.energy,5,delta=.05)
        p.advance(1.,{'forward'})
        self.assertAlmostEqual(p.energy,8,delta=.05)
        p.advance(1.,set())
        self.assertFalse(p.tired)
    def test_jump(self):
        for fps in (30,60,120):
            p=Player();p.pending=True
            a=[]
            for _ in range(fps):p.advance(1/fps,set());a.append(p.z)
            self.assertAlmostEqual(max(a),1,delta=.003)
            self.assertAlmostEqual(p.energy,90)
            self.assertTrue(p.ground)
        p.energy=100;p.buffs[3]=1
        p.advance(.442,(),True);p.advance(.36,(),True);p.advance(.03,(),True)
        self.assertAlmostEqual(p.energy,80)
        self.assertGreater(p.z,1.94)
    def test_seats(self):
        g=self.g
        g.give(g.item('potion',0))
        for i in range(5):
            k,x=seat(i)
            outside=world(k,x,-1.03)
            g.p.warp([*outside,0,0])
            self.assertIsNone(barrier(*outside,1.86))
            t=aim_at(g,world(k,x,-.119,.61))
            self.assertEqual((t.cmd,t.arg),('seat',i))
            g.occupied=[i]
            self.assertFalse(g.press('interact'))
            g.occupied=[]
            self.assertTrue(g.press('interact'));self.assertTrue(g.concealed)
            g.advance(T['sit']+STEP)
            self.assertEqual(g.seated,i)
            g.look(1.7,-.3)
            self.assertAlmostEqual(wrap(g.p.yaw-g.sit_yaw),radians(85))
            g.look(-3.1,.2)
            self.assertAlmostEqual(wrap(g.p.yaw-g.sit_yaw),radians(-85))
            self.assertTrue(g.press(['interact','jump','forward','right','back'][i]))
            g.advance(T['stand']+STEP);self.assertFalse(g.concealed)
            self.assertEqual(g.held['id'],11)
            self.assertIsNone(g.seated);self.assertAlmostEqual(g.p.z,0)
    def test_wardrobe_timing(self):
        for fps in (30,60,120):
            g=Game(12);go(g,'Шкаф')
            g.busy=True
            self.assertFalse(g.press('interact'));self.assertIsNone(g.menu)
            g.busy=False;self.assertTrue(g.press('interact'))
            g.taken=[2];self.assertFalse(g.menu_click('color',2))
            self.assertTrue(g.menu_click('color',3));self.assertTrue(g.menu_click('wear'))
            for _ in range(fps):g.advance(1/fps)
            self.assertEqual(g.p.team,0)
            for _ in range(fps*2-1):g.advance(1/fps)
            self.assertEqual(g.p.team,3)
            self.assertTrue(g.action)
            g.advance(1/fps)
            self.assertIsNone(g.action)
            self.assertEqual(len([s for s in g.events if s['name']=='closet']),1)
            self.assertAlmostEqual(g.p.y,3.81)
    def test_soup(self):
        g=self.g;go(g,'Лавка')
        for i in range(3):
            for j in range(3):
                x=L['soup_x'][i]
                t=aim_at(g,world('Soup',x,.164,1.12))
                self.assertEqual((t.cmd,t.arg),('soup',i))
                self.assertTrue(g.press('interact'))
                self.assertFalse(g.buy('soup',i))
                g.advance(T['serve']+STEP)
                self.assertTrue(g.ready[i])
                t=aim_at(g,world('Soup',*served(i)))
                self.assertEqual((t.cmd,t.arg),('ready',i))
                self.assertTrue(g.press('interact'))
            self.assertFalse(g.buy('soup',i))
        self.assertEqual(g.price['soup'],[13,28,53])
        self.assertEqual([len(s) for s in g.inv],[3]*3)
        g.p.hp=40;g.active=0;g.press('use')
        g.advance(.983,{'forward'});self.assertEqual(g.p.hp,40)
        g.advance(.02);self.assertEqual(g.p.hp,65)
        g.restock();self.assertEqual(g.price['soup'][0],13)
    def test_stack_limit(self):
        g=self.g
        for i in range(15):self.assertTrue(g.give(g.item('soup',0)))
        self.assertFalse(g.give(g.item('soup',0)))
        self.assertEqual([len(a) for a in g.inv],[5]*3)
    def test_potions(self):
        g=self.g
        g.restock(True);g.coins=2500
        for idx in range(10):
            i=g.vials[idx]
            g.p.warp([5.29,-2.16-L['vials_x'][idx],0,90,-7])
            t=aim_at(g,world('Vials',L['vials_x'][idx],-.066,1.244))
            self.assertEqual((t.cmd,t.arg),('potion',idx))
            self.assertTrue(g.press('interact'))
            self.assertIsNone(g.vials[idx])
            self.assertFalse(g.buy('potion',idx))
            self.assertEqual(g.held['i'],i)
            old=g.p.buffs[i];g.press('use');g.advance(T['pour'])
            self.assertEqual(g.p.buffs[i],old+1)
        self.assertEqual(g.price['potion'],[j+10 for j in R['potion']['price']])
        self.assertEqual(g.p.maxhp,120);self.assertEqual(g.p.maximum,120)

    def test_shelf_full(self):
        g=self.g
        for j in range(30):
            x,y,z=grid('Stores',j)
            g.p.warp([7.035,.77-x,H,90,0])
            self.assertTrue(g.give(g.item('soup',2)))
            t=aim_at(g,world('Stores',x,y,z+.223))
            self.assertEqual(t.arg,('Stores',j))
            self.assertTrue(g.press('interact'));g.advance(T['place']+STEP)
            self.assertTrue(g.shelves['Stores'][j])
        g.give(g.item('potion',0))
        self.assertFalse(g.place_shelf('Stores',grid('Stores',0)))
        self.assertTrue(g.pull(g.shelves['Stores'],17))
        old=g.shelves['Stores'][0]['id']
        g.active=0
        self.assertTrue(g.place_shelf('Stores',grid('Stores',0)))
        g.advance(.48)
        self.assertEqual(g.shelves['Stores'][0]['id'],old)
        self.assertEqual(g.shelves['Stores'][17]['kind'],'potion')
        for i in range(30):
            for j in range(i):
                self.assertGreater(dist(grid('Stores',i),grid('Stores',j)),2*max(L['radii']))
    def test_ledger(self):
        g=self.g;go(g,'Сундук')
        self.assertTrue(g.press('interact'))
        g.advance(.44)
        self.assertIsNone(g.menu)
        g.advance(.45);self.assertEqual(g.menu,'chest')
        g.menu_click('tab',1)
        g.coins=100
        self.assertTrue(g.menu_click('plus'))
        self.assertEqual((g.capacity,g.expand_price(1),g.coins),([5,6,5,5],125,0))
        g.drain()
        self.assertFalse(g.menu_click('plus'))
        self.assertEqual([it['name'] for it in g.drain()],['refuse'])
        self.assertFalse(g.buy('soup',0))
        self.assertEqual(g.price['soup'],[10,25,50])
        self.assertEqual(g.soup,[3,3,3])
        self.assertEqual([it['name'] for it in g.drain()],['refuse'])
        g.inv[1].append(g.item('potion'))
        g.inv[2].append(g.item('blank',3))
        item=g.chest[1][0];item['levels']=[3,2]
        g.menu_click('stored',0);g.menu_click('take')
        self.assertEqual(g.blank_slots(),[0,2])
        self.assertEqual(g.inv[0][-1],item)
        g.menu_click('stored',0);self.assertFalse(g.menu_click('take'))
        self.assertGreater(g.flash,0)
        self.assertTrue(g.selection)
        g.menu_click('tab',2);g.menu_click('carried',0)
        self.assertTrue(g.menu_click('put'))
        self.assertEqual(g.chest[1][-1],item)
        self.assertEqual(g.blank_slots(),[2])
        g.close_menu();g.advance(.6)
        self.assertEqual(g.lid,0)
    def test_press_commit(self):
        g=self.g;go(g,'Малый пресс')
        coins=g.coins
        for i in range(4):
            self.assertTrue(g.press('gem'+str(i)))
            self.assertFalse(g.pull_lever('Small'))
            g.advance(.43)
            self.assertEqual(g.machines['Small']['amount'],R['gem_price'][i])
            t=aim_at(g,world('Small',0,0,.54))
            self.assertEqual(t.cmd,'withdraw')
            self.assertTrue(g.press('interact'))
            go(g,'Подвал');g.advance(.1)
            self.assertEqual(g.gems,R['start']['crystals'] if i==0 else old_gems)
            go(g,'Малый пресс');g.press('gem'+str(i));g.advance(.51)
            x,z,l,*rest=L['press']['Small']
            t=aim_at(g,world('Small',x,-.159,z+l))
            self.assertEqual(t.cmd,'lever')
            self.assertTrue(g.press('interact'))
            self.assertFalse(g.pull_lever('Small'));self.assertFalse(g.withdraw('Small'))
            go(g,'Подвал')
            g.advance(.9917);self.assertEqual(g.coins,coins)
            g.advance(.009);coins+=R['gem_price'][i]
            self.assertEqual(g.coins,coins)
            self.assertEqual(remake(g).coins,g.coins)
            g.advance(1.0);self.assertEqual(g.coins,coins)
            old_gems=g.gems.copy()
            go(g,'Малый пресс')
        g.press('gem1');go(g,'Подвал');g.advance(.5);self.assertEqual(g.gems,old_gems)
    def test_press_relic_weapon(self):
        g=self.g;go(g,'Малый пресс')
        for i in range(3):
            g.charms=i
            self.assertTrue(g.buy('relic',i))
            self.assertEqual(payout(g.held),R['relic']['price'][i]//2)
            self.assertTrue(g.put_press('Small'));g.advance(.4)
            self.assertTrue(g.withdraw('Small'))
            self.assertTrue(g.put_press('Small'));g.advance(.4)
            self.assertTrue(g.pull_lever('Small'))
            g.advance(2)
        go(g,'Большой пресс')
        g.give(g.item('blank',2,levels=(3,2)))
        self.assertTrue(g.press('interact'))
        self.assertEqual(g.machines['Large']['amount'],375)
        g.advance(.5)
        x,z,l,*_=L['press']['Large']
        self.assertEqual(aim_at(g,world('Large',x,-.159,z+l)).cmd,'lever')
        self.assertTrue(g.press('interact'))
        coins=g.coins
        g.advance(1.91);self.assertEqual(g.coins,coins)
        h=remake(g);g.advance(.1);h.advance(.1)
        self.assertEqual(h.coins,g.coins);self.assertEqual(g.coins,coins+375)
        g.advance(2.);self.assertFalse(g.machines['Large']['running'])
    def test_odds(self):
        g=self.g
        for case,expected in [([],[60,10,30]),([0],[63,10,27]),([1],[63,7,30]),([2],[60,9,31]),([0,1,2],[66,6,28]),([0,2],[63,9,28]),([1]*4,[70,0,30]),([2]*10,[60,0,40])]:
            self.assertEqual(odds([g.item('relic',i) for i in case]),expected)
        for i in range(11):
            for j in range(11-i):
                for k in range(11-i-j):
                    its=[g.item('relic',n) for n in [0]*i+[1]*j+[2]*k]
                    a=odds(its)
                    self.assertEqual(sum(a),100);self.assertGreaterEqual(min(a),0)
                    self.assertEqual(odds(its[::-1]),a)
        go(g,'Реликвии')
        for j in range(10):
            g.give(g.item('relic',j%3))
            x,y,z=grid('Relics',j)
            t=aim_at(g,world('Relics',x,y,z+.231))
            self.assertEqual(t.arg,('Relics',j))
            self.assertTrue(g.press('interact'))
            g.advance(.39)
        self.assertEqual(g.chances,[81,0,19])
    def test_forge(self):
        for roll,result in [(1,0),(60,0),(61,1),(70,1),(71,2),(100,2)]:
            for fps in [30,60,120]:
                g=Game(3);go(g,'Ковка')
                g.give(g.item('blank',2,levels=[2,2]))
                self.assertTrue(g.press('interact'));g.force=roll
                self.assertTrue(g.menu_click('upgrade',1))
                g.shelves['Relics'][0]=g.item('relic',0)
                for _ in range(round(4.5*fps)):g.advance(1/fps)
                self.assertEqual(g.gems[2],R['start']['crystals'][2]-1)
                self.assertEqual(len([s for s in g.events if s['name']=='hammer']),3)
                self.assertEqual([s['outcome'] for s in g.events if s['name']=='outcome'],[result])
                if result==1:self.assertIsNone(g.held)
                else:self.assertEqual(g.held['levels'],[2,3 if result==0 else 2])
                g.validate()

    def test_dummy(self):
        g=self.g;go(g,'Стрельбище')
        start=g.charge
        for i in [0,1,0]:
            t=aim_at(g,world('Target'+str(i),0,0,1.1))
            self.assertEqual(t.arg,i)
            self.assertTrue(g.press('attack'))
            g.advance(.35)
        self.assertEqual(g.combo,4)
        self.assertEqual([d[0] for d in g.targets],[60,30])
        self.assertGreater(g.charge,start)
        g.advance(.65);self.assertEqual(g.targets[0][0],0)
        self.assertTrue(g.press('attack'));self.assertEqual(g.targets[0][0],30)
        g.advance(5.);self.assertEqual(g.combo,1)
        go(g,'Подвал')
        self.assertFalse(g.press('attack'));self.assertFalse(g.targets[1][0])
        g.advance(120.);self.assertEqual(g.charge,1.)
    def test_revive(self):
        g=self.g;go(g,'Аппарат');g.p.hp=40
        g.give(g.item('soul'))
        self.assertTrue(g.press('interact'));g.advance(.7)
        self.assertTrue(g.tray);self.assertIsNone(g.held)
        self.assertTrue(g.press('interact'));g.advance(.39)
        self.assertEqual(g.p.hp,40)
        g.advance(2)
        self.assertAlmostEqual(g.ally_hp,4);self.assertAlmostEqual(g.p.hp,30)
        self.assertIsNone(g.tray)
        go(g,'Старт')
        g.give(g.item('blank',3))
        g.open_menu('panel');self.assertTrue(scenario(g,'die'))
        g.advance(4.)
        self.assertEqual(g.p.hp,1)
        self.assertEqual(len(g.drops),1)
        self.assertEqual(g.drops[0]['item']['kind'],'blank')
    def test_drop_checkpoint(self):
        g=self.g;g.give(g.item('potion',3))
        g.press('drop')
        g.advance(.21)
        with tempfile.TemporaryDirectory(dir=BASE/'Review') as d:
            filename=Path(d)/'save.json'
            save_game(g,filename)
            h=load_game(filename)
        g.advance(1.71);h.advance(1.71)
        self.assertEqual(h.drops,g.drops)
        self.assertTrue(g.drops[0]['rest'])
        x,y,z=g.drops[0]['pos']
        self.assertEqual(z,0)
        self.assertEqual(aim_at(g,(x,y,z+.08)).cmd,'drop')
        self.assertTrue(g.press('interact'));self.assertEqual(g.held['i'],3)
        self.assertFalse(g.drops)
    def test_concurrent_simulation(self):
        g=self.g;go(g,'Малый пресс');g.press('gem3');g.advance(.5)
        g.pull_lever('Small')
        g.buy('soup',2)
        g.give(g.item('blank',0));g.start_forge(g.active,0)
        for step in range(12):
            g.advance(.4);g=remake(g)
        self.assertEqual(g.coins,R['start']['doubloons']+100-50)
        self.assertIsNotNone(g.ready[2])
        self.assertEqual(g.gems,[11,8,6,3])
        g.validate()
