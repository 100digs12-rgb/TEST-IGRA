"""Practice overlays use the same projection and remappable inputs as the base HUD."""
from game.combat import C, S, ULT
from game.data import R, STEP, cap
from ui.canvas import DUSK, IVORY


def overlay(a):
    p = a.g.practice
    w = p.staff
    data = S[w.school]
    color = R['gems'][w.rarity]
    x, y = a.w/2, a.h-108
    key = lambda name: '['+a.c.key(name)+'] '
    a.box(x-380, y, 760, 92, DUSK, .89, 10)
    title = (key('slot0') + data['name'] + '     ' + key('slot1') + C['rarities'][w.rarity]
             + '     ' + key('slot2') + 'Ур. ' + str(w.level))
    if w.cursed:
        title = 'Проклятый посох     '+key('gem0')+'Вернуться к выбору'
    else:
        title += '     '+key('gem0')+'Стартовый'
    a.box(x-380, y+12, 4, 68, color)
    a.text(title, x, y+19, 20, IVORY, face='bold', width=725)
    ult = data['ultimate'] if w.level >= ULT else 'Откроется на ур. '+str(ULT)
    if w.cursed:ult = 'Без ультимейта'
    a.text(key('attack') + f'Выстрел  {w.damage:g}  /  {w.interval:g} с      ' + key('use') + ult,
           x, y+48, 17, IVORY, width=725)
    a.text(key('drop')+'Сброс и полный заряд       '+key('interact')+'Завершить испытание',
           x, y+74, 16, '9be8df', width=725)
    if p.owner.channel:
        progress = (p.battle.time-p.owner.cast.start)*STEP/data['channel_s']
        label = 'Призыв духов'
    else:
        progress = 1-cap(p.owner.wait*STEP/w.interval)
        label = 'Испытание посохов'
    a.box(x-130, 23, 260, 42, DUSK, .84, 6)
    a.text(label, x, 42, 17, IVORY)
    if progress:
        a.box(x-124, 58, 248*progress, 3, color)

    def project(pos):
        pt = a.v.project(pos, a.w, a.h)
        if pt and 0 < pt[0] < a.w and 0 < pt[1] < a.h:
            return pt[0], a.h-pt[1]

    green = '82ffcf'
    pt = project(p.ally.pos)
    if pt:
        u,v = pt
        a.glow(u,v,70,70,green,.44)
        a.arc(u,v,16,2,green,.95)
        a.line(u-8,v,u+8,v,4,green)
        a.line(u,v-8,u,v+8,4,green)
        a.text(f'Союзник  {p.ally.hp:g} / {p.ally.maximum:g}',u,v-32,16,green)
    for s in p.battle.spirits:
        pt = project(s.pos)
        if pt:
            a.glow(*pt,42,42,green,.7)
            a.disc(*pt,5,green)
    if p.flash:
        pos, t, tint = p.flash
        pt = project(pos)
        alpha = 1-cap((a.g.now-t)/.24)
        if pt and alpha:
            a.arc(*pt,6+22*(1-alpha),2,tint,alpha)
            a.glow(*pt,68,68,tint,alpha*.65)
    for target in p.targets:
        tags = []
        if target.kind == 'training':tags.append('Вампиризм')
        if target.frozen:
            tags.append(f'Лёд  {target.frozen*STEP:.1f} с')
        elif target.slow:
            tags.append('Замедление')
        elif target.immunity:
            tags.append(f'Защита от льда  {target.immunity*STEP:.1f} с')
        for (_,school), effect in target.effects.items():
            text = 'Горение' if school=='fire' else 'Яд ×'+str(effect.doses)
            tags.append(text+' · '+str(effect.remaining))
        pt = project(target.pos)
        if tags and pt:
            a.text('   '.join(tags),pt[0],pt[1]+35,16,'ffda89',width=300)
