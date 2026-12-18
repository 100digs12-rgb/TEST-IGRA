"""Additional interaction, input state and collision regressions."""
import sys,math,unittest,tempfile,json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from game.data import L,R,BASE,T,world,eye,grid
from game.controls import Controller
from game.session import Game
from game.save import restore,snapshot
from game.target import aim
from game.physics import pads,blocked,coin_tracks
from game.space import HW,H,barrier
from game.actions import served,chef_service
from test_game import aim_at,go,remake
from view.audio import gains,attenuation

class Angles(unittest.TestCase):
    def test_bowl_arrival_and_release(self):
        for i in range(3):
            for stock in range(3):
                for row in range(3-stock):
                    slot=i+3*row
                    def service(t):
                        return chef_service(t,i,stock,slot)
                    initial=service(0)[1]
                    self.assertLess(math.dist(initial,(L['soup_x'][i]+.30,
                        L['bowl_rows_y'][-1]-1.19,1.022+stock*L['radii'][i]*.724)),1e-6)
                    a,b,c=served(slot)
                    finish=(a+.3,b-1.19,c)
                    for fps in (30,60,120):
                        prev=None
                        for k in range(math.ceil(T['serve']*fps)+1):
                            t=k/fps
                            body,p,held,_=service(t)
                            self.assertGreaterEqual(p[2],1.019)
                            self.assertGreater(body[1],-.14)
                            if t>=3.302:
                                self.assertLess(math.dist(finish,p),1.e-6)
                            if prev:self.assertLess(math.dist(prev,p)*fps,9.25)
                            prev=p
                    dt=.001
                    for t in (3.02,3.16,3.27):
                        acceleration=(service(t+dt)[1][2]-2*service(t)[1][2]+service(t-dt)[1][2])/dt**2
                        self.assertAlmostEqual(acceleration,-9.81,places=4)
                    self.assertEqual(service(T['serve'])[2],0.)

    def test_long_item(self):
        for fps in [30,60,120]:
            for angle in range(0,360,15):
                g=Game(37)
                g.p.warp([9.19,-4.25,H,angle,0])
                self.assertIsNone(barrier(g.p.x,g.p.y,g.p.z,1.86))
                g.give(g.item('blank',3))
                self.assertTrue(g.press('drop'))
                self.assertFalse(g.held)
                for j in range(2*fps):
                    g.advance(1/fps)
                    if j==fps//4:g=remake(g)
                    body=g.drops[0]
                    self.assertFalse(blocked(body,body['pos'],pads(body)))
                    x,y,z=body['pos'];a=body['yaw']
                    self.assertLessEqual(x+.59*abs(math.cos(a))+.105*abs(math.sin(a)),HW+.001)
                self.assertTrue(body['rest'])
                # The basement has a clear path for the ray at both ends.
                g.p.warp([x-1.42,y,H,90,-32])
                self.assertIsNone(barrier(g.p.x,g.p.y,g.p.z,1.86))
                for s in (-1,1):
                    hit=aim_at(g,(x+s*.469*math.cos(a),y+s*.469*math.sin(a),z+.076))
                    self.assertTrue(hit and hit.cmd=='drop',(angle,s))
                self.assertTrue(g.press('interact'));self.assertEqual(g.held['i'],3)
                g.validate()
    def test_slots(self):
        for key in ('Припасы','Реликвии'):
            g=Game(81)
            t=go(g,key)
            zone,j=t.arg
            g.shelves[zone][j]=old=g.item('relic' if zone=='Relics' else 'soup')
            it=g.item('relic' if zone=='Relics' else 'potion',2)
            g.give(it)
            c=Controller(g,BASE/'Review')
            self.assertIn('[Shift+E]',c.hint(aim(g))[1])
            c.feed('LEFT_SHIFT',True);c.feed('E',True);c.feed('E',False)
            c.feed('LEFT_SHIFT',False);c.advance(.43)
            self.assertIs(g.shelves[zone][j],old)
            ls=g.shelves[zone]
            x=grid(zone,j)
            self.assertAlmostEqual(math.dist(grid(zone,ls.index(it)),x),min(math.dist(grid(zone,i),x) for i in range(len(ls)) if i!=j))
            self.assertTrue(g.press('interact'))
            self.assertIs(g.held,old)
            g.validate()
    def test_occupied_hint_uses_live_input_map(self):
        g=Game(37)
        c=Controller(g,BASE/'Review')
        c.prefs['bindings'].update(interact='K',sprint='ALT',panel='F2')
        self.assertIn('F2',c.hint(go(g,'Аппарат'))[1])
        for key in ('Припасы','Реликвии'):
            zone,j=go(g,key).arg
            kind='relic' if zone=='Relics' else 'soup'
            g.shelves[zone][j]=g.item(kind,2)
            g.give(g.item(kind,0))
            label,txt=c.hint(aim(g))
            self.assertEqual(label,'K')
            self.assertIn('[Alt+K]',txt)
    def test_no_soup_overlap(self):
        g=Game(11);g.coins=2500
        for i in range(3):
            for _ in range(3):
                self.assertTrue(g.buy('soup',i));g.advance(T['serve']+.05)
        for j in range(9):
            self.assertTrue(g.ready[j])
            for i in range(j):
                gap=math.dist(served(i),served(j))-L['radii'][i%3]-L['radii'][j%3]
                self.assertGreaterEqual(gap,.007)
        for i in range(3):
            g.p.warp([5.7,1.98-L['soup_x'][i],0,90,0])
            hits=set()
            for angle in range(-40,10):
                g.p.pitch=math.radians(angle)
                t=aim(g)
                if t and t.cmd=='ready':hits.add(t.arg)
            self.assertEqual(hits,{i,i+3,i+6})
        self.assertFalse(g.restock())
        for j in range(9):self.assertTrue(g.pull(g.ready,j))
        self.assertTrue(g.restock());g.validate()
    def test_relic_trade(self):
        g=Game(11);g.coins=4600
        g.p.warp([5.5,-2.16-L['relic_x'],0,90,-7])
        for i in range(3):
            g.charms=i
            a=aim_at(g,world('Vials',L['relic_x'],-.066,1.28))
            self.assertEqual(a.cmd,'relic')
            price=g.price['relic'][i];balance=g.coins
            self.assertTrue(g.press('interact'))
            self.assertEqual(g.held['paid'],price)
            self.assertEqual(g.coins,balance-price)
            self.assertIsNone(g.charms)
        g.charms=0
        self.assertFalse(g.press('interact'))
        self.assertEqual(g.charms,0);g.validate()
    def test_coin_tray(self):
        for seed in (12,201,791):
            for coin in coin_tracks(seed):
                self.assertTrue(all(-.18<=x<=.18 and -.657<=y<=-.45 and z>=.067 for x,y,z,v in coin))
                self.assertAlmostEqual(coin[-1][2],.067)
                self.assertAlmostEqual(coin[-1][3],0.)
    def test_audio_space(self):
        g=Game();p=g.p
        p.warp([0,0,0,0,0])
        x,y,z=eye(p)
        for sign in (-1,1):
            level,dirn=gains(p,(-sign*4,0,z),12)
            self.assertAlmostEqual(dirn[0],sign)
            self.assertTrue(0<level<1)
        self.assertEqual(attenuation(14.,14.),0.)
        self.assertEqual(attenuation(1.,14.),1.)
        self.assertTrue(all(attenuation(i*.1,14.)>=attenuation((i+1)*.1,14.) for i in range(180)))

class Controls(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory(dir=BASE/'Review')
        self.root=Path(self.temp.name)
        self.c=Controller(Game(27),self.root)
    def tearDown(self):
        self.c.game.validate()
        self.temp.cleanup()
    def tap(self,key):
        self.c.feed(key,True);self.c.feed(key,False)
    def test_drag_close(self):
        c=self.c;g=c.game
        go(g,'Шкаф')
        self.tap('E');self.assertEqual(c.menu,'closet')
        pos=(g.p.x,g.p.y,g.p.z,g.p.yaw)
        c.feed('W',True);c.feed('LEFTMOUSE',True,('rotate',None))
        c.move(67,30);self.assertGreater(c.turn,1)
        c.advance(1.);self.assertEqual(pos,(g.p.x,g.p.y,g.p.z,g.p.yaw))
        c.feed('LEFTMOUSE',False);self.tap('ESC');c.advance(.36)
        self.assertEqual(pos,(g.p.x,g.p.y,g.p.z,g.p.yaw))
        self.assertFalse(c.menu);self.assertFalse(g.action)
        c.feed('W',False);self.tap('E');self.assertEqual(c.menu,'closet')
    def test_rebind_and_persist(self):
        c=self.c;g=c.game
        self.tap('F1');c.click('controls');c.click('toggle','duck_toggle')
        c.click('remap','duck');self.tap('K')
        c.click('remap','interact');self.tap('V')
        self.assertEqual(c.key('camera'),'E');self.assertEqual(c.key('interact'),'V')
        c.click('volume',(2,-1));self.tap('ESC');self.tap('ESC')
        c=Controller(g,self.root)
        self.assertEqual(c.prefs['volume'][2],.51)
        self.assertTrue(c.prefs['duck_toggle'])
        c.feed('K',True);c.feed('K',False);c.advance(.37)
        self.assertAlmostEqual(g.p.low,1.)
        c.feed('K',True);c.advance(.32);self.assertAlmostEqual(g.p.low,0.)
        go(g,'Шкаф');c.feed('V',True)
        self.assertEqual(c.menu,'closet')
    def test_hold_once_and_save(self):
        c=self.c;g=c.game
        go(g,'Сундук');self.tap('E');c.advance(1.)
        for _ in range(20):c.feed('LEFTMOUSE',True,('plus',None))
        self.assertEqual(g.capacity[0],6)
        c.feed('LEFTMOUSE',False);self.tap('ESC');c.advance(1.)
        go(g,'Шкаф');self.tap('E')
        c.click('color',3);c.click('wear');c.advance(.91);self.tap('F5')
        self.tap('F1');stamp=g.now;c.advance(4.)
        self.assertEqual(stamp,g.now);self.tap('F1')
        c.advance(2.15);self.assertEqual(g.p.team,3)
        self.tap('F9')
        self.assertEqual(c.game.p.team,0);self.assertEqual(c.game.action['name'],'closet')
        c.advance(2.15);self.assertEqual(c.game.p.team,3)
    def test_no_money_and_locker(self):
        c=self.c;g=c.game;go(g,'Сундук')
        self.tap('E');c.advance(.86);g.coins=0
        g.drain()
        c.click('plus')
        self.assertEqual([it['name'] for it in g.drain()],['refuse'])
        self.assertEqual(g.capacity[0],5)
        g.coins=100000
        for _ in range(33):c.click('plus')
        self.assertEqual(g.capacity[0],38)
        for _ in range(25):c.wheel(1)
        self.assertEqual(g.scroll,6)
        c.click('tab',1);self.assertEqual(g.scroll,0)
        self.assertEqual(g.capacity[1],5)
    def test_damaged_checkpoint_does_not_replace_live_game(self):
        c=self.c;g=c.game
        self.tap('F5')
        doc=json.loads(c.path.read_text(encoding='utf8'))
        self.assertIn('sha256',doc)
        doc['state']['coins']+=1
        c.path.write_text(json.dumps(doc),encoding='utf8')
        self.tap('F9')
        self.assertIs(g,c.game)
        self.assertIn('Не удалось',g.message)
        for field,value in [('p',None),('active',-1),('acc',1.e17),('gems',[]),('seated',5)]:
            data=snapshot(g)
            data['state'][field]=value
            c.path.write_text(json.dumps(data),encoding='utf8')
            self.tap('F9')
            self.assertIs(g,c.game)
        c.path.write_text('{"schema":1,"player":',encoding='utf8')
        self.tap('F9')
        self.assertIs(g,c.game)
        self.tap('F5');self.tap('F9')
        self.assertIsNot(g,c.game)
        self.assertTrue(c.game.validate())
    def test_first_click_after_pause(self):
        c=self.c;g=c.game;go(g,'Стрельбище')
        c.pause=True
        self.tap('LEFTMOUSE')
        self.assertFalse(c.pause);self.assertEqual(g.combo,1)
        self.tap('LEFTMOUSE');self.assertEqual(g.combo,2)
if __name__=='__main__':unittest.main()
