"""Temporary range session. No real inventory, health, combo or charge writes."""
from game.combat import Battle, Unit, Staff, C, S, ULT
from game.data import eye, front, world, H, R, STEP
from game.space import wall_range, Box
from game.target import aim


def solid(origin, direction, length):
    return wall_range(origin, direction, length, ('Target0', 'Target1'))


class Practice:
    def __init__(self, g):
        self.staff = Staff('fire', 0, ULT)
        self.previous = None
        self.owner = Unit('player', eye(g.p), 50, charge=1)
        self.ally = Unit('player', (0, 12.5, H+1.35), 25)
        self.targets = [Unit('dummy', world('Target'+str(i), 0, 0, 1.11)) for i in range(2)]
        self.battle = Battle([self.owner, self.ally, *self.targets], solid)
        self.damage = [[0, 0.], [0, 0.]]
        self.flash = None

    def trace(self, g, reach, ultimate):
        origin = eye(g.p)
        v = front(g.p.yaw, g.p.pitch)
        length = solid(origin, v, reach)
        t = aim(g)
        target = None
        if t and t.cmd == 'hit' and t.range <= length:
            length, target = t.range, self.targets[t.arg]
        if not ultimate:
            x,y,z = self.ally.pos
            hit = Box('Ally', x,y,.64,.64,z-.32,z+.32).ray(origin, v, length)
            if hit is not None:
                length, target = hit, self.ally
        return target, tuple(x + length*d for x,d in zip(origin,v))

    def press(self, g, code):
        if code == 'interact':
            g.practice = None
            g.notify('Испытание завершено')
            return True
        if self.owner.channel:
            return False
        if code == 'jump':
            g.pending = True
            return True
        if code == 'drop':
            staff, previous = self.staff, self.previous
            self.__init__(g)
            self.staff, self.previous = staff, previous
            g.notify('Мишени сброшены · Заряд 100%')
            return True
        if code in ('attack', 'use'):
            ult = code == 'use'
            if ult and self.staff.level < ULT:
                if self.staff.cursed:return g.notify('Проклятый посох без ультимейта')
                return g.notify('Ультимейт откроется на уровне '+str(ULT))
            if ult and self.owner.charge < 1:
                return g.notify('Заряд ещё не полон')
            if self.battle.start(self.owner, self.staff, lambda r,u: self.trace(g,r,u), ult):
                g.signal('swing')
                return True
            return False
        if self.owner.cast:
            return False
        if code == 'gem0':
            if self.staff.cursed:
                self.staff, self.previous = self.previous, None
            else:
                self.previous, self.staff = self.staff, Staff('fire', cursed=True)
            return True
        if not code.startswith('slot') or self.staff.cursed:
            return False
        w = self.staff
        schools, levels = list(S), C['levels']
        if code == 'slot0':
            self.staff = Staff(schools[(schools.index(w.school)+1)%len(schools)], w.rarity, w.level)
        elif code == 'slot1':
            self.staff = Staff(w.school, (w.rarity+1)%len(C['rarities']), w.level)
        elif code == 'slot2':
            self.staff = Staff(w.school, w.rarity, levels[(levels.index(w.level)+1)%len(levels)])
        g.signal('select')
        return True

    def tick(self, g, keys):
        self.owner.pos = eye(g.p)
        # A fresh pool of virtual monster HP makes life steal measurable on the far target.
        far = self.targets[1]
        far.kind = 'training' if self.staff.school == 'heal' else 'dummy'
        far.hp = far.maximum = 10000
        for d in self.damage:
            d[1] = max(0, d[1]-STEP)
            if d[1] < 1e-8:
                d[0] = 0
        if 'attack' in keys and not g.menu:
            self.press(g, 'attack')
        self.battle.tick()
        for kind, owner, target, value in self.battle.drain():
            if kind == 'damage':
                i = self.targets.index(target)
                d = self.damage[i]
                d[0] = round(d[0]+value, 4)
                d[1] = R['damage_s']
                g.signal('strike', target.pos, target=i)
            elif kind == 'impact':
                self.flash = (target, g.now, R['gems'][self.staff.rarity])
