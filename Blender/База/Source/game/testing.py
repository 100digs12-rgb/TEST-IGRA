"""Explicit debug commands for the one-player playtest. No disk or network side effects."""
from game.data import L, R
from game.economy import machine
from game.session import Game
from game.space import barrier
from game import physics
from game.practice import Practice

def scenario(g,cmd,k=None):
    if g.menu not in ('panel','tour','controls'):return False
    if cmd=='fresh':
        g.__init__()
        return True
    if cmd in ('warp','staffs'):
        if g.action or g.seated is not None:return g.notify('Сначала завершите действие или встаньте')
        goal=L['stations']['Стрельбище' if cmd=='staffs' else k]
        if barrier(*goal[:3],R['body_m'][0]):return g.notify('Точка недоступна')
        g.p.warp(goal)
        g.practice=Practice(g) if cmd=='staffs' else None
        g.close_menu()
        return True
    if cmd=='seat':
        if k==g.seated:return False
        if k in g.occupied:g.occupied.remove(k)
        else:g.occupied.append(k)
    elif cmd=='busy':g.busy=not g.busy
    elif cmd=='lock_color':
        if k!=g.p.team:
            if k in g.taken:g.taken.remove(k)
            else:g.taken.append(k)
    elif cmd=='fund':
        g.delta(2500)
        for j in range(4):g.delta(12,j)
    elif cmd=='broke':g.delta(-g.coins)
    elif cmd=='hp':g.p.hp=40
    elif cmd=='max':
        b=g.p.buffs
        b[0]=b[1]=0 if b[0]==R['potion']['cap'][0] else R['potion']['cap'][0]
        g.p.hp=g.p.maxhp;g.p.energy=g.p.maximum
    elif cmd=='refill':
        if not g.restock(True):return False
    elif cmd=='offer':g.charms=k
    elif cmd=='forced':
        # The next roll is set to the first point in the requested nonempty interval.
        if g.chances[k]==0:return g.notify('Вероятность этого исхода сейчас 0%')
        g.force=sum(g.chances[:k])+1
    elif g.action or g.seated is not None:return g.notify('Сначала завершите действие или встаньте')
    elif cmd=='blank':
        return g.give(g.item('blank',k,levels=[3,2] if k==2 else [0,0]))
    elif cmd=='soul':return g.give(g.item('soul'))
    elif cmd=='charm':return g.give(g.item('relic',k,R['relic']['price'][k]))
    elif cmd=='die':
        g.close_menu()
        g.p.hp=0;g.death()
    elif cmd=='clear':
        # Preserve the three slots' contents as recoverable physical objects.
        for arr in g.inv:
            while arr:physics.toss(g,arr.pop())
    elif cmd=='shelf':
        if not any(g.shelves['Stores']):
            g.shelves['Stores']=[g.item('soup',2) for _ in range(30)]
        else:
            g.shelves['Stores']=[None]*30
    elif cmd=='reset':
        for name,d in list(g.machines.items()):
            if d['item'] and not g.withdraw(name):
                if not d['paid']:
                    if d['item']['kind']=='gem':g.delta(1,d['item']['i'])
                    else:physics.toss(g,d['item'])
            g.machines[name]=machine()
        if g.service:
            j=g.service;g.ready[j['slot']]=j['item'];g.service=None
        if g.tray:physics.toss(g,g.tray);g.tray=None
        g.lid=0.;g.busy=False;g.occupied.clear();g.taken.clear();g.force=None
        g.targets=[[0,0.],[0,0.]]
        g.combo=1;g.combo_left=0.
    else:return False
    return True
