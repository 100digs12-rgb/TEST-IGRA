"""Обновляет только таблицы переноса в Unity. Файлы полигона открываются для чтения."""
import json
from FireSound import table as fire_sounds
from pathlib import Path

root = Path(__file__).resolve().parents[1]
src = root / 'Blender' / 'База' / 'Config'
dst = root / 'Unity' / 'Assets' / 'Resources' / 'Data'

def read(name):
    return json.loads((src / (name + '.json')).read_text(encoding='utf-8-sig'))

def write(name, data):
    (dst / (name + '.json')).write_text(json.dumps(data, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')

layout = read('layout')
layout.pop('stations')
for group in ('zones','sizes','press'):
    layout[group].pop('Small')
layout['zones']['Large'][1] = layout['zones']['Bench'][1]
layout['sizes']['Forge'][2] = .781
layout['sizes']['Large'] = [3.92, 1.28, 1.993]
layout['press']['Large'] = [1.61, -0.481, 0.422, 0.475, 28, 112, 0.278, 0.739, 0.143, -1.38]
layout['sizes']['Chest'] = [2.85, 1.42, .83]
boxes = [b for b in read('colliders') if b['name'] != 'Small']
for b in boxes:
    if b['name'] in ('Chest','Forge'):
        b['size'] = layout['sizes'][b['name']]
        b['center'][2] = layout['lower'] + b['size'][2] * .5
    if b['name'] == 'Large':
        b['center'][1] = layout['zones']['Large'][1]
        b['size'] = layout['sizes']['Large']
        b['center'][2] = layout['zones']['Large'][2] + b['size'][2] * .5
write('Layout',layout)
write('Barriers',boxes)
r = read('rules')
for key in ('start','attack_damage','gem_price','forge','test_notes'):
    r.pop(key)
r['durations_s'].pop('Small')
r['potion'].pop('price')
r['relic']['price'] = [500,300,150]
r['relic'].pop('refund')
r['forge'] = dict(chance=60, bonus=[3,2,1], cost=[1,1,2,2], stepLevels=10)
r['teams'] += ['ffaf18','ff66da','89acff','f1f8ff','008c77','ff692a']
r['colors'] += ['Янтарь','Фуксия','Барвинок','Снег','Нефрит','Мандарин']
write('Rules',r)
write('staffs',read('staffs'))
sounds = read('audio')
sounds.pop('route')
sounds['events']={k:v for k,v in sounds['events'].items() if Path(v['wav']).stem not in ['08-Кристалл','09-Реликвия','leverSmall','shatter']}
sounds['events'].update(fire_sounds())
write('Sounds',sounds)
# The scene lighting profiles are tuned in Unity, outside the Blender table.
lighting = read('lighting')
profiles = json.loads((dst / 'Lighting.json').read_text(encoding='utf-8-sig'))
for name in ('inn', 'factory'):
    lighting[name] = profiles[name]
write('Lighting', lighting)
