"""One authority for inventory ownership, item values and the team purse."""
from game.data import L, R, T, EVENTS, ZONES, STEP, world, grid, cap
from game.actions import served
from math import dist

def item_name(item):
    if not item:return 'Свободно'
    k,i=item['kind'],item['i']
    if k in ('relic','soup','potion'):return R[k]['names'][i]
    if k=='blank':return 'Заготовка'
    if k=='soul':return 'Душа'
    return 'Кристалл'

def odds(items):
    counts=[sum(1 for it in items if it and it['i']==i) for i in range(3)]
    p,d,u=R['forge']['basis']
    a,b,c=[n*v for n,v in zip(counts,R['forge']['moves'])]
    a=min(u,a);b=min(d,b);c=min(d-b,c)
    return [p+a+b,d-b-c,u-a+c]

def payout(item):
    if not item:return 0
    k,i=item['kind'],item['i']
    if k=='blank':return R['blank_price'][i]+sum(item['levels'])*R['blank_level'][i]
    if k=='relic':return int(item['paid']*R[k]['refund'])
    if k=='gem':return R['gem_price'][i]
    raise ValueError(k)

def machine():
    return dict(item=None,running=False,age=0.,t=0.,amount=0,paid=False)

class Economy:
    def stock(self):
        self.coins=R['start']['doubloons']
        self.gems=R['start']['crystals'].copy()
        self.uid=0
        self.inv=[[],[],[]]
        self.active=0
        self.price={k:R[k]['price'].copy() for k in ('soup','potion','relic')}
        self.ready=[None]*9
        self.service=None
        self.chef_react=0.
        self.shelves={k:[None]*(v[0]*v[1]) for k,v in L['slots'].items()}
        self.chest=[[self.item('blank',i) for _ in range(n)] for i,n in enumerate(R['start']['blanks'])]
        self.capacity=[R['locker']['slots']]*4
        self.machines={k:machine() for k in ('Small','Large')}
        self.restock()
    def item(self,kind,i=0,paid=0,levels=(0,0)):
        self.uid+=1
        return dict(kind=kind,i=i,id=self.uid,paid=paid,levels=list(levels))
    def restock(self,test=False):
        if self.service:return False
        if any(self.ready[6:]):return self.notify('Заберите порции с заднего ряда')
        self.soup=[R['soup']['stock']]*3
        self.vials=[j%5 if test else self.random.randrange(len(R['potion']['names'])) for j in range(len(L['vials_x']))]
        roll=self.random.randrange(100)//R['relic']['chance_each']
        self.charms=roll if roll<3 else None
        return True
    @property
    def held(self):return self.inv[self.active][-1] if self.inv[self.active] else None
    @property
    def chances(self):return odds(self.shelves['Relics'])
    def blank_slots(self):
        return [i for i,slot in enumerate(self.inv) if slot and slot[-1]['kind']=='blank']
    def room(self,kind,i=0):
        if kind=='soup':
            for n,slot in enumerate(self.inv):
                if slot and slot[-1]['kind']==kind and slot[-1]['i']==i and len(slot)<R['soup_stack']:return n
        return next((n for n,slot in enumerate(self.inv) if not slot),None)
    def give(self,item,select=True):
        slot=self.room(item['kind'],item['i'])
        if slot is None:return self.full()
        self.inv[slot].append(item)
        if select:self.active=slot
        self.signal('pickup')
        return True
    def full(self):
        self.signal('full')
        self.flash=T['refuse']
        if not self.menu:self.notify('Нет свободного слота')
        return False
    def delta(self,v,index=-1):
        if index==-1:
            assert self.coins+v>=0
            self.coins+=v
        else:
            assert self.gems[index]+v>=0
            self.gems[index]+=v
        self.signal('delta',index=index,value=v)
    def pay(self,price):
        if self.coins<price:
            self.signal('refuse')
            return False
        self.delta(-price)
        self.signal('purchase')
        return True

    def buy(self,kind,idx):
        if kind=='soup':
            if self.service or not self.soup[idx]:return False
            slots=[j for j in range(idx,len(self.ready),3) if not self.ready[j]]
            if not slots:return self.notify('Заберите готовую порцию')
            i=idx
        elif kind=='potion':
            i=self.vials[idx]
        elif kind=='relic':i=self.charms
        else:return False
        if i is None:return False
        price=self.price[kind][i]
        if self.coins<price:
            self.chef_react=-T['buy']
            return self.pay(price)
        if kind!='soup' and self.room(kind,i) is None:return self.full()
        if not self.pay(price):return False
        it=self.item(kind,i,price)
        self.price[kind][i]+=R[kind].get('step',0)
        self.chef_react=T['buy']
        if kind=='soup':
            self.soup[i]-=1
            self.service=dict(t=0.,i=i,stock=self.soup[i],slot=slots[0],item=it)
            self.signal('bowl',world('Soup',L['soup_x'][i],0,1.1))
        else:
            if kind=='potion':self.vials[idx]=None
            else:self.charms=None
            self.give(it)
        return True

    def expand_price(self,i):
        values=R['locker']
        return values['base'][i]+values['step']*(self.capacity[i]-values['slots'])
    def expand(self,i):
        if not self.pay(self.expand_price(i)):return False
        self.capacity[i]+=1
        return True
    def locker_take(self,i,j):
        if not 0<=j<len(self.chest[i]):return False
        if not self.give(self.chest[i][j]):return False
        self.chest[i].pop(j)
        self.selection=None
        return True
    def locker_put(self,n):
        if n not in self.blank_slots():return False
        i=self.inv[n][-1]['i']
        if len(self.chest[i])>=self.capacity[i]:return self.full()
        self.chest[i].append(self.inv[n].pop())
        self.selection=None
        self.signal('bowl')
        return True

    def shelf_accepts(self,key):
        return bool(self.held and self.held['kind'] in (('potion','soup') if key=='Stores' else ('relic',)))
    def place_shelf(self,key,at):
        it=self.held
        if self.action or not self.shelf_accepts(key):return False
        lst=self.shelves[key]
        options=[(dist(grid(key,j),at),j) for j,v in enumerate(lst) if not v]
        if not options:return self.notify('Полка заполнена')
        index=min(options)[1]
        return self.begin('place',key=key,index=index,item=self.inv[self.active].pop())
    def pull(self,slotlist,j):
        if slotlist[j] and self.give(slotlist[j]):
            slotlist[j]=None
            return True
        return False

    def put_press(self,key,gem=None):
        d=self.machines[key]
        if d['item'] or d['running'] or self.action:return False
        if gem is not None:
            if key!='Small' or not self.near_small() or not self.gems[gem]:return False
            self.delta(-1,gem)
            it=self.item('gem',gem)
        else:
            kind='relic' if key=='Small' else 'blank'
            if not self.held or self.held['kind']!=kind:return False
            it=self.inv[self.active].pop()
        d.update(item=it,amount=payout(it),age=0.,paid=False,t=0.)
        self.signal('place',world(key,0,0,.4))
        self.signal('reel',world(key,0,0,.4))
        return True

    def withdraw(self,key):
        d=self.machines[key]
        if d['running'] or not d['item']:return False
        it=d['item']
        if it['kind']=='gem':self.delta(1,it['i'])
        elif not self.give(it):return False
        self.machines[key]=machine()
        self.signal('release',world(key))
        return True
    def pull_lever(self,key):
        d=self.machines[key]
        if d['running'] or not d['item'] or d['age']<T['place']:return False
        d.update(t=0.,running=True)
        self.signal('lever'+key,world(key))
        return True

    def start_forge(self,n,stat):
        if self.action or n not in self.blank_slots() or stat not in (0,1):return False
        v=self.inv[n][-1]
        if not self.gems[v['i']]:return self.notify('Нужен кристалл той же редкости')
        self.active=n
        self.close_menu()
        return self.begin('forge',slot=n,param=stat,roll=None,chances=self.chances[:],hits=0,item=self.inv[n].pop())
    def strike(self,d):
        d['hits']+=1
        self.signal('hammer',world('Forge',.852,0,1.55),index=d['hits'])
        if d['hits']!=3:return
        assert d['roll'] is None
        j=self.random.randint(1,100)
        p,q,_=d['chances']
        if self.force is not None:
            j=self.force
            self.force=None
        d['roll']=j
        result=0 if j<=p else 1 if j<=p+q else 2
        d['result']=result
        it=d['item']
        if result==0:it['levels'][d['param']]+=1
        if result!=1:self.inv[d['slot']].append(it)
        d['item']=None
        msg=['Успех! Урон '+('ультимейта' if d['param'] else 'удара')+' повышен','Оружие разрушено','Без изменений'][result]
        self.signal('outcome',world('Forge',.852,0,1.73),outcome=result,text=msg,index=it['i'])
    def economic_tick(self):
        self.chef_react-=cap(self.chef_react,-STEP,STEP)
        if self.service:
            j=self.service
            j['t']+=STEP
            if j['t']-STEP<EVENTS['fill']<=j['t']:self.signal('ladle',world('Pot',0,0,1.04))
            if j['t']>=T['serve']-1e-8:
                self.ready[j['slot']]=j['item']
                self.signal('bowl',world('Soup',*served(j['slot'])))
                self.service=None
        for key,d in self.machines.items():
            if d['item']:
                d['age']+=STEP
                if d['item']['kind']=='gem' and not d['running'] and not self.near_small():
                    self.withdraw(key)
                    continue
            if not d['running']:continue
            d['t']+=STEP
            if d['t']>=T[key]-1e-8 and not d['paid']:
                d['paid']=True
                it=d['item']
                self.signal('crush',world(key,0,0,.46),kind=it['kind'],index=it['i'],amount=d['amount'])
                self.delta(d['amount'])
                d['item']=None
                self.signal('coins',world(key,0,-.572,.21),key=key,amount=d['amount'])
            if d['t']>=T[key]+T['return_press']-1e-8:
                self.machines[key]=machine()
                self.signal('release',world(key))
