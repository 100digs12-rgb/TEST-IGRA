"""One local player. The simulation owns every item exactly once."""
from math import sin, cos, radians, hypot, dist, pi
from random import Random
from game.data import *
from game.player import Player
from game.economy import Economy, odds, item_name, machine
from game import physics
from game.target import aim,near
from game.space import in_range, barrier

class Game(Economy):
    def __init__(self,seed=None):
        self.random=Random(seed)
        self.p=Player()
        self.now=self.acc=self.combo_left=self.charge=self.attack_delay=0.
        self.combo=1
        self.targets=[[0,0.],[0,0.]]
        self.menu=self.action=self.seated=self.selection=self.force=None
        self.tab=self.scroll=0
        self.color=self.p.team
        self.occupied=[];self.taken=[]
        self.busy=False
        self.events=[];self.drops=[]
        self.message='';self.note=self.flash=self.lid=self.stash=self.stride=0.
        self.tray=None;self.ally_hp=0.
        self.pending=False
        self.practice=None
        self.stock()
    def notify(self,msg):
        self.message=msg;self.note=1.86
        return False
    def signal(self,name,at=None,**data):
        self.events.append(dict(name=name,at=at,time=self.now,**data))
    def drain(self):
        out,self.events=self.events,[]
        return out
    def begin(self,name,**extra):
        if self.action:return False
        self.action=dict(name=name,t=0.,duration=T[name],**extra)
        return True
    @property
    def pulling(self):
        return next((key for key,v in self.machines.items() if v['running'] and v['t']<T[key]+.14 and near(self.p,key,4.41)),None)
    @property
    def concealed(self):
        if self.practice:return True
        return self.seated is not None or bool(self.pulling) or (self.action is not None and self.action['name'] not in ('drink','pour'))
    @property
    def motion_locked(self):
        return self.seated is not None or bool(self.pulling) or (self.action and self.action['name'] not in ('drink','pour','place','close'))
    def near_small(self):
        return near(self.p,'Small',R['press_radius_m'])
    def open_menu(self,name):
        self.menu=name
        self.tab=self.scroll=0
        self.selection=None
        self.color=self.p.team
        self.pending=False
        self.signal('menu')
    def close_menu(self):
        if self.menu=='chest':
            self.begin('close')
            self.signal('latch',world('Chest'))
        self.menu=None
        self.selection=None
        self.pending=False
    def home(self):
        self.practice=None
        if self.action and self.action['name'] not in ('sit','stand','close'):return self.notify('Дождитесь окончания действия')
        self.p.warp(L['start'])
        self.p.energy=self.p.maximum;self.p.tired=False
        self.pending=False
        self.menu=self.seated=self.action=None
        self.lid=0.
        return True
    def seat_start(self,i):
        if i in self.occupied or self.seated is not None or not self.p.ground:return False
        p=self.p
        zone,dx=seat(i)
        self.seated=i
        self.sit_yaw=radians(ZONES[zone][3])
        self.signal('seat',world(zone,dx,0,.4))
        return self.begin('sit',start=[p.x,p.y,p.z,p.yaw,p.pitch],end=[*world(zone,dx,-.419,.016),self.sit_yaw,-.084])
    def rise(self):
        if self.seated is None or self.action:return False
        p=self.p
        zone,dx=seat(self.seated)
        self.signal('seat',world(zone,dx,0,.4))
        return self.begin('stand',start=[p.x,p.y,p.z,p.yaw,p.pitch],end=[*world(zone,dx,-1.03),p.yaw,p.pitch])
    def look(self,dx,dy):
        if self.menu or self.pulling or self.action and self.action['name'] in ('sit','stand','closet','forge','revive','auto'):return
        p=self.p
        p.yaw=wrap(p.yaw+dx)
        if self.seated is not None:
            v=radians(R['sit_limit_deg'])
            p.yaw=self.sit_yaw+cap(wrap(p.yaw-self.sit_yaw),-v,v)
        p.pitch=cap(p.pitch+dy,-1.42,1.305)
    def interact(self,target,place_near=False):
        if self.menu or self.action:return False
        if self.seated is not None:return self.rise()
        if not target:return False
        cmd,arg=target.cmd,target.arg
        if cmd=='seat':return self.seat_start(arg)
        if cmd=='closet':
            if self.busy:return self.notify('Занято')
            self.open_menu('closet')
        elif cmd=='lift':return False
        elif cmd=='chest':
            self.signal('latch',world('Chest'))
            return self.begin('open')
        elif cmd=='forge':
            self.open_menu('forge')
            slots=self.blank_slots()
            if slots:self.selection=self.active if self.active in slots else slots[0]
        elif cmd in ('potion','soup','relic'):return self.buy(cmd,arg)
        elif cmd=='ready':return self.pull(self.ready,arg)
        elif cmd=='shelf':
            key,i=arg
            if place_near and self.shelf_accepts(key):
                return self.place_shelf(key,grid(key,i))
            if self.shelves[key][i]:return self.pull(self.shelves[key],i)
            return self.place_shelf(key,grid(key,i))
        elif cmd=='drop':
            if 0<=arg<len(self.drops) and self.give(self.drops[arg]['item']):
                self.drops.pop(arg)
                return True
            return False
        elif cmd=='press':return self.put_press(arg)
        elif cmd=='withdraw':return self.withdraw(arg)
        elif cmd=='lever':return self.pull_lever(arg)
        elif cmd=='arcade':
            if self.tray:
                self.signal('switch',world('Arcade'))
                return self.begin('revive')
            if self.held and self.held['kind']=='soul':
                self.signal('tray',world('Arcade'))
                return self.begin('insert',item=self.inv[self.active].pop())
            return self.notify('Тестовую душу можно получить на панели')
        else:return False
        return True
    def hit(self,target):
        if self.attack_delay>1e-8 or not in_range(self.p.x,self.p.y,self.p.z):return False
        self.attack_delay=.183
        self.signal('swing')
        if not target or target.cmd!='hit':return False
        amount=R['attack_damage']
        d=self.targets[target.arg]
        d[0]=amount+(d[0] if d[1]>1e-8 else 0)
        d[1]=R['damage_s']
        self.combo+=1;self.combo_left=R['combo_s']
        v=front(self.p.yaw,self.p.pitch)
        pos=tuple(x+u*target.range for x,u in zip(eye(self.p),v))
        self.signal('strike',pos,target=target.arg)
        return True
    def use(self):
        if not self.held:return False
        item=self.held
        if item['kind']=='soup':
            self.signal('slurp')
            return self.begin('drink',item=self.inv[self.active].pop())
        if item['kind']=='potion':
            i=item['i']
            if self.p.buffs[i]>=R['potion']['cap'][i]:return self.notify('Достигнут предел улучшения')
            self.signal('cork')
            return self.begin('pour',item=self.inv[self.active].pop())
        return False
    def press(self,code,place_near=False):
        if code=='panel' and self.menu is None:
            self.open_menu('panel');return True
        if self.menu:return False
        if code=='camera':self.p.first=not self.p.first;return True
        if code=='home':return self.home()
        if self.practice:return self.practice.press(self,code)
        if self.pulling:return False
        if self.seated is not None:
            if code in ('forward','back','left','right','jump','interact'):return self.rise()
            return False
        if code=='jump' and not self.motion_locked:self.pending=True;return True
        if self.action:return False
        if code=='interact':return self.interact(aim(self),place_near)
        if code=='attack':return self.hit(aim(self))
        if code=='use':return self.use()
        if code=='drop' and self.held:
            if not physics.toss(self,self.held,cancel_in_tight_space=True):return False
            self.inv[self.active].pop()
            self.signal('release')
            return True
        if code.startswith('slot'):
            self.active=int(code[-1]);self.signal('select');return True
        if code.startswith('gem'):return self.put_press('Small',int(code[-1]))
        return False
    def menu_click(self,cmd,k=None):
        name=self.menu
        if not name:return False
        if cmd=='close':self.close_menu();return True
        if cmd=='tab' and name in ('closet','chest'):
            self.tab=k;self.scroll=0;self.selection=None;self.signal('select')
            return True
        if name=='closet':
            if cmd=='base':self.selection=None;self.color=self.p.team
            elif cmd=='color' and k not in self.taken:self.color=k
            elif cmd=='wear' and self.color not in self.taken and not self.busy:
                self.close_menu()
                self.signal('closet',world('Closet',0,-.64,1.58))
                return self.begin('closet',color=self.color,frompos=[self.p.x,self.p.y,self.p.z,self.p.yaw,self.p.pitch])
            else:return False
        elif name=='chest':
            if cmd=='plus':return self.expand(self.tab)
            if cmd in ('stored','carried'):self.selection=[cmd,k]
            elif cmd=='take' and self.selection and self.selection[0]=='stored':
                return self.locker_take(self.tab,self.selection[1])
            elif cmd=='put' and self.selection and self.selection[0]=='carried':
                return self.locker_put(self.selection[1])
            else:return False
        elif name=='forge':
            if cmd=='smith' and k in self.blank_slots():self.selection=k
            elif cmd=='upgrade':return self.start_forge(self.selection,k)
            else:return False
        else:return False
        self.signal('select')
        return True

    def tick_action(self):
        d=self.action
        if not d:return
        p=self.p
        k=d['name'];t0=d['t']
        t=d['t']=min(d['duration'],t0+STEP)
        u=t/d['duration']
        end=u>=1-1e-8
        def crossed(s):return t0+1e-8<s<=t+1e-8
        if k in ('sit','stand'):
            a,b=d['start'],d['end']
            p.x,p.y,p.z=between(a,b,smooth(u))[:3]
            p.yaw=a[3]+wrap(b[3]-a[3])*smooth(u)
            p.pitch=mix(a[4],b[4],smooth(u))
            if k=='stand' and end:self.seated=None
        elif k=='closet':
            a=d['frompos']
            v=phase(t,.387,1.08)*(1-phase(t,2.184,2.795))
            p.x,p.y,p.z=between(a,world('Closet',0,-.139,.341),v)[:3]
            p.yaw=a[3]+wrap(pi-a[3])*phase(t,0,.387)
            p.pitch=mix(a[4],-.147,phase(t,0,.458))
            if crossed(EVENTS['color']):p.team=d['color']
            if end:p.x,p.y,p.z=a[:3]
        elif k=='place' and end:
            self.shelves[d['key']][d['index']]=d['item']
            self.signal('place',world(d['key'],*grid(d['key'],d['index'])))
        elif k=='open':
            self.lid=phase(t,.08,.571)
            if crossed(.156):self.signal('chest',world('Chest'))
            if end:self.open_menu('chest')
        elif k=='close':self.lid=1-phase(t,0,T['close'])
        elif k=='forge':
            if crossed(EVENTS['break']):
                i=d['item']['i']
                self.delta(-1,i)
                self.signal('break',world('Forge',-.956,-.418,1.116),index=i)
            for s in EVENTS['hit']:
                if crossed(s):self.strike(d)
        elif k=='drink' and end:
            p.hp=min(p.maxhp,p.hp+R['soup']['heal'][d['item']['i']])
            self.signal('gulp',index=d['item']['i'])
        elif k=='pour':
            if crossed(.494):self.signal('splash')
            if crossed(1.043):
                j=d['item']['i']
                p.buffs[j]+=1
                self.notify(R['potion']['names'][j]+'   +1')
            if end:
                f=front(p.yaw)
                self.signal('glass',(p.x+f[0]*.86,p.y+f[1]*.86,p.z+.05))
        elif k=='insert' and end:self.tray=d['item']
        elif k=='revive':
            if crossed(EVENTS['needle']):
                before=p.hp
                p.hp=before*(1-R['revive']['sacrifice'])
                self.ally_hp=before*R['revive']['restore']
                self.tray=None
                self.signal('resurrect',world('Arcade',0,-.81,1.51))
            if end:self.notify('Союзник воскрес   ·   '+format(self.ally_hp,'.2f').rstrip('0').rstrip('.')+' HP')
        elif k=='auto' and end:
            self.tray=None
            self.drops=[d for d in self.drops if d['item']['kind']!='soul']
            p.hp=R['revive']['all_dead_hp']
            p.warp([*world('Arcade',0,-1.92),180,0])
            self.notify('Аппарат вернул вас к жизни   ·   1 HP')
        if end:self.action=None

    def death(self):
        self.practice=None
        if self.seated is not None:
            k,x=seat(self.seated)
            self.p.x,self.p.y,self.p.z=world(k,x,-1.03)
            self.seated=None
        for slot in self.inv:
            while slot:physics.toss(self,slot.pop())
        physics.toss(self,self.item('soul'))
        self.signal('resurrect',world('Arcade',0,-.75,1.12))
        self.begin('auto')
    def tick(self,keys):
        self.now+=STEP
        p=self.p
        self.note=max(0,self.note-STEP);self.flash=max(0,self.flash-STEP)
        self.attack_delay=max(0,self.attack_delay-STEP)
        self.charge=min(1.,self.charge+self.combo*STEP/R['charge_s'])
        self.combo_left=max(0,self.combo_left-STEP)
        if self.combo_left<1e-8:self.combo=1
        for d in self.targets:
            d[1]=max(0,d[1]-STEP)
            if d[1]<1e-8:d[0]=0
        locked=self.motion_locked
        ground=p.ground
        if self.practice and self.practice.owner.channel:
            keys=set(keys)-{'sprint','jump'}
            self.pending=False
        p.tick(set() if locked or self.menu else keys,self.pending and not locked and not self.menu,locked)
        if self.practice:
            if in_range(p.x,p.y,p.z):self.practice.tick(self,keys)
            else:self.practice=None
        self.pending=False
        if p.ground and not ground:self.signal('stepStone' if p.z<H+.11 else 'stepWood',force=.98)
        if not locked and p.ground:
            self.stride+=p.speed*STEP
            if self.stride>.819+.178*p.run-.246*p.low:
                self.stride=0.
                self.signal('stepStone' if p.z<H+.11 else 'stepWood',force=(1-.8*p.low)*(.65+.25*p.run))
        self.economic_tick()
        self.tick_action()
        if p.hp<=0 and not self.action:self.death()
        if self.drops:physics.step(self)
    def advance(self,dt,keys=(),follow=None):
        if self.menu in ('panel','controls','tour'):return
        self.acc+=dt
        while self.acc>=STEP-1e-10:
            self.tick(keys)
            if follow:follow.tick(self.p)
            self.acc-=STEP
    def owned(self):
        for slots in [self.inv,self.chest]:
            for slot in slots:yield from slot
        for space in (self.ready,*self.shelves.values(),[self.tray]):
            yield from (it for it in space if it)
        for obj in [self.action,self.service,*self.machines.values(),*self.drops]:
            if obj and obj.get('item'):yield obj['item']
    def validate(self):
        ids=[it['id'] for it in self.owned()]
        assert len(ids)==len(set(ids)), 'duplicate item'
        assert self.coins>=0 and min(self.gems)>=0 and min(self.soup)>=0
        assert len(self.inv)==3 and len(self.ready)==9 and len(self.vials)==10
        assert len(self.shelves['Stores'])==30 and len(self.shelves['Relics'])==10
        for items in self.inv:
            if len(items)>1:
                assert len(items)<=R['soup_stack']
                assert all(it['kind']=='soup' and it['i']==items[0]['i'] for it in items)
        for i,arr in enumerate(self.chest):
            assert len(arr)<=self.capacity[i] and all(it['i']==i and it['kind']=='blank' for it in arr)
        assert sum(self.chances)==100 and min(self.chances)>=0
        assert 0<=self.p.energy<=self.p.maximum+.001
        return True
