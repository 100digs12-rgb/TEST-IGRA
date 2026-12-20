"""Fixed-step combat. World queries (aim, solid walls) belong to the caller."""
from dataclasses import dataclass, field
from math import dist
from game.data import read, R, STEP, between, mix, smooth

C = read('staffs')
S = C['schools']
FIRST, TRAINED, ULT, MASTER = C['levels']


def ticks(seconds):
    return round(seconds / STEP)


@dataclass(frozen=True)
class Staff:
    school: str
    rarity: int = 0
    level: int = FIRST
    cursed: bool = False

    def __post_init__(self):
        if self.school not in S or self.rarity not in range(len(C['power'])) or not FIRST <= self.level <= MASTER:
            raise ValueError('Недопустимый посох')
        if self.cursed and (self.school, self.rarity, self.level) != ('fire', 0, FIRST):
            raise ValueError('Проклятие доступно только стартовому посоху')

    @property
    def power(self):
        if self.cursed:
            return C['starter']['damage']
        return C['power'][self.rarity] * (1 + C['growth'] * (self.level - FIRST))

    @property
    def damage(self):
        data = S[self.school]
        if self.school == 'heal':
            return self.power * data['direct'][self.rarity]
        if self.school == 'rage' and self.level >= TRAINED:
            return self.power * data['master' if self.level >= MASTER else 'trained']
        return self.power * data['direct']

    @property
    def interval(self):
        return C['starter']['interval_s'] if self.cursed else C['interval_s'][self.rarity]

    @property
    def reach(self):
        if self.cursed:
            return C['starter']['range_m']
        extra = 0
        if self.school == 'heal' and self.level >= TRAINED:
            extra = S['heal']['bonus_m'][int(self.level >= MASTER)]
        return R['attack_range_m'] + extra


@dataclass(eq=False)
class Unit:
    kind: str  # player, dummy, light, medium, heavy, boss
    pos: tuple
    hp: float = 100
    maximum: float = 100
    arena: bool = False
    charge: float = 0
    combo: int = 1
    streak: int = 0
    wait: int = 0
    cast: object = None
    blocked: int = 0
    attacking: bool = False
    attack_s: float = 1
    slow: int = 0
    cold: int = 0
    frozen: int = 0
    immunity: int = 0
    effects: dict = field(default_factory=dict)

    @property
    def speed_factor(self):
        if self.frozen or self.blocked:
            return 0
        if not self.slow:
            return 1
        return 1 - S['frost']['boss_slow' if self.kind == 'boss' else 'slow']

    @property
    def channel(self):
        return self.cast is not None and self.cast.ultimate and self.cast.staff.school == 'heal'

    def interrupt(self, seconds):
        self.cast = None
        self.blocked = max(self.blocked, ticks(seconds))


@dataclass
class Cast:
    staff: Staff
    ultimate: bool
    aim: object
    start: int
    count: int = 0
    sent: int = 0
    visited: set = field(default_factory=set)


@dataclass
class Spirit:
    owner: Unit
    cast: Cast
    pos: tuple
    target: Unit
    start: int


@dataclass
class Effect:
    owner: Unit
    damage: float
    remaining: int
    next_tick: int
    doses: int


class Battle:
    def __init__(self, units, wall=None):
        self.units = units
        self.players = [u for u in units if u.kind == 'player']
        self.wall = wall or (lambda origin, direction, length: length)
        self.time = 0
        self.spirits = []
        self.events = []

    def drain(self):
        events, self.events = self.events, []
        return events

    def start(self, owner, staff, aim=None, ultimate=False):
        """aim(reach_m, pass_allies) returns the first unit and impact point at release."""
        if owner.hp <= 0 or owner.blocked or owner.cast or owner.wait:
            return False
        if ultimate and (staff.level < ULT or owner.charge < 1):
            return False
        channel = ultimate and staff.school == 'heal'
        if not channel and aim is None:
            return False
        if ultimate:
            owner.charge = 0
        owner.cast = cast = Cast(staff, ultimate, aim, self.time)
        if channel:
            cast.count = len(self.players) + S['heal']['extra'][staff.rarity]
            self.release(owner, cast)
        else:
            owner.wait = ticks(C['ultimate_s'] if ultimate else staff.interval)
        return True

    def choose(self, origin, cast):
        r = cast.staff.rarity
        candidates = []
        for i, u in enumerate(self.players):
            if not 0 < u.hp < u.maximum or dist(origin, u.pos) > S['heal']['radius_m'][r]:
                continue
            predicted = u.hp / u.maximum + sum(S['heal']['spirit'][s.cast.staff.rarity]
                                              for s in self.spirits if s.target is u)
            if predicted < 1 - 1e-10:
                candidates.append((u in cast.visited, predicted, i, u))
        if candidates:
            target = min(candidates)[-1]
            cast.visited.add(target)
            return target

    def release(self, owner, cast):
        target = self.choose(owner.pos, cast)
        cast.sent += 1
        self.events.append(('spirit', owner, target, cast.sent))
        if target:
            self.spirits.append(Spirit(owner, cast, owner.pos, target, self.time))
        if cast.sent == cast.count:
            owner.cast = None

    def fly(self):
        data = S['heal']
        for s in self.spirits[:]:
            if not 0 < s.target.hp < s.target.maximum:
                s.target = self.choose(s.pos, s.cast)
                if not s.target:
                    self.spirits.remove(s)
                    continue
            d = dist(s.pos, s.target.pos)
            age = (self.time - s.start) * STEP
            speed = mix(*data['speed_m_s'], smooth(age / data['accel_s']))
            step = STEP * speed * (0.65 + 0.35 * smooth(d / data['brake_m']))
            if d <= step:
                self.spirits.remove(s)
                self.heal(s.owner, s.target, data['spirit'][s.cast.staff.rarity] * s.target.maximum)
            else:
                s.pos = between(s.pos, s.target.pos, step / d)

    def heal(self, owner, u, amount):
        if 0 < u.hp < u.maximum and amount > 0:
            actual = min(amount, u.maximum - u.hp)
            u.hp += actual
            self.events.append(('heal', owner, u, actual))

    def damage(self, owner, u, amount):
        if u.hp <= 0 or u.kind == 'player' or (u.kind == 'boss' and not (owner.arena and u.arena)):
            return 0
        if u.kind != 'dummy':
            amount = min(u.hp, amount)
            u.hp -= amount
            if u.hp <= 0:
                u.effects.clear()
        self.events.append(('damage', owner, u, amount))
        return amount

    def apply(self, owner, u, staff, ultimate):
        school = staff.school
        data = S[school]
        if school == 'heal':
            return
        if staff.level < TRAINED:
            return
        if school in ('fire', 'poison'):
            # Refresh duration without postponing the next tick under rapid fire.
            key = (owner, school)
            old = u.effects.get(key)
            cap = data.get('cap', 1)
            doses = cap if ultimate else min(cap, 1 + (old.doses if old else 0))
            power = staff.power * data['tick'][int(staff.level >= MASTER)]
            due = old.next_tick if old else self.time + ticks(1)
            u.effects[key] = Effect(owner, power, data['ticks'], due, doses)
        elif school == 'frost':
            u.slow = ticks(data['slow_s'])
            if u.kind == 'boss' or u.immunity:
                return
            if staff.level >= MASTER:
                u.cold += 1
            if ultimate or u.cold >= data['hits']:
                u.frozen = ticks(data['freeze_s'])
                u.immunity = u.frozen + ticks(data['immune_s'])
                u.attacking = False
                u.cold = 0

    def push(self, u, center, owner):
        length = S['fire']['push_m'].get(u.kind, 0)
        if not length:
            return
        x, y = u.pos[:2]
        dx, dy = x - center[0], y - center[1]
        if not dx and not dy:
            dx, dy = x - owner.pos[0], y - owner.pos[1]
        mag = (dx*dx + dy*dy)**0.5 or 1
        direction = (dx/mag, dy/mag, 0)
        shift = self.wall(u.pos, direction, length)
        u.pos = tuple(v + shift*d for v, d in zip(u.pos, direction))
        if u.attacking and u.kind != 'heavy':
            u.attacking = False
            u.wait = ticks(u.attack_s)

    def impact(self, owner, cast):
        staff = cast.staff
        data = S[staff.school]
        target, point = cast.aim(staff.reach, cast.ultimate)
        if dist(owner.pos, point) > staff.reach + 1e-6:
            return
        self.events.append(('impact', owner, point, staff.school))
        if not cast.ultimate and target and target.kind == 'player':
            if staff.school == 'heal' and target is not owner:
                r = staff.rarity
                self.heal(owner, target, data['flat'][r] + data['percent'][r] * target.maximum)
            return
        area = cast.ultimate and data['radius_m'] > 0
        hit = False
        for u in self.units if area else [target]:
            if not u or u.kind == 'player' or u.hp <= 0:
                continue
            amount = staff.damage
            outer = False
            if cast.ultimate:
                amount = staff.power * data['burst']
                if area:
                    d = dist(point, u.pos)
                    if d > data['radius_m']:
                        if d > data.get('wave_m', 0):
                            continue
                        outer = True
                        amount *= data['wave']
                    if d > 0:
                        direction = tuple((b-a)/d for a, b in zip(point, u.pos))
                        if self.wall(point, direction, d) < d - 1e-6:
                            continue
            dealt = self.damage(owner, u, amount)
            if not dealt:
                continue
            hit = True
            if staff.school == 'heal' and u.kind != 'dummy':
                self.heal(owner, owner, dealt * data['drain'][staff.rarity])
            if u.hp > 0:
                if not outer:
                    self.apply(owner, u, staff, cast.ultimate)
                if cast.ultimate and staff.school == 'fire':
                    self.push(u, point, owner)
        if hit:
            owner.combo += 1
            owner.streak = ticks(R['combo_s'])

    def tick(self):
        self.time += 1
        for u in self.units:
            if u.hp <= 0:
                u.cast = None
                u.effects.clear()
                continue
            if u.kind == 'player':
                charge = u.charge + u.combo * STEP / R['charge_s']
                u.charge = 1 if charge >= 1 - 1e-10 else charge
            if u.streak:
                u.streak -= 1
                if not u.streak:
                    u.combo = 1
            for key in ('wait', 'blocked', 'slow', 'frozen', 'immunity'):
                if getattr(u, key):
                    setattr(u, key, getattr(u, key) - 1)
            if not u.slow:
                u.cold = 0
            for key, e in list(u.effects.items()):
                if self.time >= e.next_tick:
                    self.damage(e.owner, u, e.damage * e.doses)
                    if u.hp <= 0:
                        break
                    e.next_tick += ticks(1)
                    e.remaining -= 1
                    if not e.remaining:
                        del u.effects[key]
        for u in self.players:
            cast = u.cast
            if not cast or u.hp <= 0:
                continue
            age = self.time - cast.start
            if u.channel:
                if age * (cast.count - 1) >= ticks(S['heal']['channel_s']) * cast.sent:
                    self.release(u, cast)
            elif age >= ticks(C['ultimate_s'] if cast.ultimate else cast.staff.interval*C['windup_fraction']):
                self.impact(u, cast)
                u.cast = None
        self.fly()
