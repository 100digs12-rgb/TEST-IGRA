"""Reopen the native preview, check markers, objects and selected action frames."""
import bpy,sys,json
from pathlib import Path
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from game.data import BASE
from export import save_json
import numpy as np
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view
S=bpy.context.scene
O=S.objects
assert bpy.app.background and S.name=='База • Просмотр движений'
out=BASE/'Review'/'Clips'
out.mkdir(exist_ok=True)
clips=json.loads((BASE/'Animations'/'clips.json').read_text(encoding='utf8'))['clips']
args=sys.argv[sys.argv.index('--')+1:]
assert S.render.fps==60 and len(S.timeline_markers)==len(clips)
S.render.resolution_x=576;S.render.resolution_y=324
S.render.resolution_percentage=100
S.render.image_settings.file_format='PNG'
S.render.engine='BLENDER_WORKBENCH'
S.display.render_aa='FXAA'
choose={'Closet_Blink':.745,'Closet_Change':.189,'Chest_Open':.88,'Chest_Close':.67,
    'Arcade_Insert':.85,'Arcade_Revive':.42,'Arcade_Recall':.37,'Forge_Upgrade':2.78/4.15,
    'Small_Press':.471,'Large_Press':.65,'Seeker_Jump':.439,'Seeker_Stand':.81,
    'Chef_Serve0':.27,'Chef_Serve1':.563,'Chef_Serve2':.814}
report=[]
for row in clips:
    title=row['file'][:-4]
    if args and title not in args:continue
    for f in (row['start'],(row['start']+row['end'])//2,row['end']):
        S.frame_set(f)
        assert S.camera.name=='Показ.'+title,(title,f,S.camera.name)
        assert all(np.isfinite(np.array(O[n].matrix_world)).all() for n in row['parts'])
        if row['model']=='Seeker':
            for joint in ('BootL','BootR','Head'):
                b=O['Seeker'].pose.bones[joint]
                p=O['Seeker'].matrix_world@b.head
                p.z+=.368 if joint=='Head' else -.197
                x,y,z=world_to_camera_view(S,S.camera,p)
                assert 0.<x<1. and 0.<y<1. and z>0,(title,joint,f,x,y,z)
    frame=row['start']+round((row['end']-row['start'])*choose.get(title,.523))
    S.frame_set(frame)
    if row['model']=='Seeker':
        ref=O['Seeker'].matrix_world@Vector((0.,0.,1.02))
        a=world_to_camera_view(S,S.camera,ref)
        assert 0<a.x<1 and 0<a.y<1 and a.z>0,(title,a)
    S.render.filepath=str(out/(title+'.png'))
    assert 'FINISHED' in bpy.ops.render.render(write_still=True)
    assert Path(S.render.filepath).stat().st_size>6400,title
    report.append(dict(name=title,marker=row['start'],end=row['end'],checked=frame))
    print('FRAME',frame,title,flush=True)
def guide(rows):
    labels=['Глаза и моргание','Смена цвета','Механизмы лифта','Крышка открывается','Крышка закрывается',
        'Вложение души','Воскрешение союзника','Возвращение игрока','Ковка','Малые барабаны',
        'Малый пресс','Большие барабаны','Большой пресс','Пламя и свечи','Половник',
        'Ожидание','Встреча','Покупка','Отказ','Переход между прилавками','Малая порция','Средняя порция',
        'Большая порция','Покой','Шаг','Бег','Вприсядку','Прыжок','Посадка','На диване','Подъём','Заготовка в руках']
    assert len(labels)==len(rows)
    content=['''<!doctype html><html lang="ru"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
    <title>Движения · Таверна и арсенал</title>
    <style>body{background:#14131c;color:#f9ecd4;margin:0 auto 6em;padding:3vw;max-width:1500px;font:17px/1.53 Segoe UI,sans-serif}
    h1,h2{font:normal clamp(34px,4vw,70px)/1.12 Georgia,serif;color:#ffcf80;margin:.6em 0 .35em}h2{font-size:30px}
    p{color:#d8cab8;max-width:86ch}a{color:#91ede1}a:hover{color:white}nav{display:flex;flex-wrap:wrap;gap:1em}
    section{margin:2em 0;border-top:1px solid #554238}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(345px,100%),1fr));gap:1.55em}
    figure{margin:0}img{display:block;width:100%;border-radius:5px;margin-bottom:.6em}
    strong{color:#ffcf80;font-variant-numeric:tabular-nums}small{display:block;color:#b9a79c}a img:hover{outline:2px solid #ffcf80}
    </style><nav id="top"><a href="Обзор.html">Обзор</a><a href="#gear">Механизмы</a><a href="#cook">Повар</a>
    <a href="#player">Искатель</a><a href="#rest">Т-поза и детали</a><a href="Модели.html">Все модели</a></nav>
    <h1>32 движения в Blender</h1>
    <p>Откройте <a href="../Animations/Просмотр.blend">Просмотр.blend</a> и нажмите пробел. На каждом маркере камера меняется сама.
    Для покадровой проверки введите номер кадра на нижней шкале и используйте стрелки влево и вправо. Частота 60 кадров в секунду.</p>
    <p>Здесь показана геометрия в Workbench. Игровое освещение, цифры на табло, эффекты и звуки доступны в
    <a href="Обзор.html">видеозаписях полигона</a>. Чистые дорожки NLA собраны в <a href="../Animations/Клипы.blend">Клипы.blend</a>.</p>''']
    for start,last,key,title in [(0,15,'gear','Механизмы и очаг'),(15,23,'cook','Повар'),(23,32,'player','Искатель Refit3')]:
        content.append(f'<section id="{key}"><h2>{title}</h2><div class="grid">')
        for i in range(start,last):
            r=rows[i];k=r['name'];n=labels[i]
            content.append(f'''<figure><a href="Clips/{k}.png"><img loading="lazy" src="Clips/{k}.png" alt="{n}"></a>
            <figcaption><strong>{r['marker']}–{r['end']}</strong> &nbsp; {n}
            <small>Кадр {r['checked']} &nbsp; · &nbsp; <a href="../Animations/{k}.fbx">{k}.fbx</a></small></figcaption></figure>''')
        content.append('</div></section>')
    content.append('''<section id="rest"><h2>Повар в Т-позе</h2>
    <p>Слева направо — фасад, профиль, спина. Высота с колпаком 2,24 м. Размах рук 2,54 м.
    <a href="../../../Концепт/ТЕСТ-Игра/Референсы/Лавка/Торговец-Т-поза.png">Основной рисунок</a> ·
    <a href="Clips/T-silhouette.png">Силуэт</a></p><a href="Clips/T-pose.png"><img src="Clips/T-pose.png" alt="Три вида повара в Т-позе"></a>
    <h2>Кисть, лицо и фартук</h2><a href="Clips/Cook-details.png"><img src="Clips/Cook-details.png" alt="Пальцы, челюсть и пояс"></a></section>
    <a href="#top">Наверх</a></html>''')
    (out.parent/'Движения.html').write_text('\n'.join(content),encoding='utf8')
if not args:
    save_json(out/'index.json',report)
    guide(report)
print('PREVIEW CHECK',len(report),flush=True)
