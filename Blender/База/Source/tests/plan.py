"""Create a self-contained, offline two-floor guide from routes actually walked."""
from pathlib import Path
import sys,json
from html import escape
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from game.data import L,BASE,ZONES,SIZES
folder=BASE/'Review'
D=json.loads((folder/'routes.json').read_text(encoding='utf8'))
rows=list(D['stations'].items())
def point(p):
    x,y,*_=p
    return f'{225+21*x:.2f} {391-21*y:.2f}'
def pin(p,i,active=False):
    a,b=point(p).split()
    return f'<g transform="translate({a} {b})" class="{"chosen" if active else "pin"}"><circle r="8.6"/><text y="3.9" text-anchor="middle">{i:02d}</text></g>'
def map_svg(lower):
    s=[f'<svg viewBox="0 0 450 555" role="img" aria-label="{"Арсенал и тир" if lower else "Зал и кабина"}">']
    outline='M-9.6 -6.5V6.5H-4.5V17.4H4.5V6.5H9.6V-6.5Z' if lower else 'M-9.6 -6.5V6.5H-.77V10.7H3.27V6.5H9.6V-6.5Z'
    s.append('<g transform="translate(225 391) scale(21 -21)">')
    s.append(f'<path d="{outline}" fill="{"#1d3343" if lower else "#402729"}" stroke="{"#53a7af" if lower else "#c38957"}" stroke-width=".08"/>')
    if lower:
        s.append('<path d="M-4.5 6.5H-2.5 M2.5 6.5H4.5" stroke="#76b6b5" stroke-width=".48"/>')
    for key,(x,y,z,angle) in ZONES.items():
        if (z<0)!=lower or key in ('Lift','Carpet','Chef','Bench','Relics'):continue
        w,d,_=SIZES[key]
        s.append(f'<rect transform="translate({x} {y}) rotate({angle})" x="{-w/2}" y="{-d/2}" width="{w}" height="{d}" rx=".083" fill="{"#276577" if lower else "#994b37"}" stroke="{"#9cdad0" if lower else "#f2ae67"}" stroke-width=".05"/>')
    cut='M-7.55 -6.5H-.55V-2.38H-2.75V-4.3H-7.55Z' if lower else 'M-7.55 -6.5H-.55V-4.3H-7.55Z'
    s.append(f'<path d="{cut}" fill="#795435" stroke="#bf955f" stroke-width=".075"/>')
    for k in range(1,17):s.append(f'<path d="M{-7.55+.3*k} -6.5v2.2" stroke="#b48b62" stroke-width=".055"/>')
    if lower:
        for k in range(6):s.append(f'<path d="M-2.75 {-4.3+.32*k}h2.2" stroke="#b48b62" stroke-width=".055"/>')
    if not lower:
        for x,y,z in D['hall']['centres']:s.append(f'<circle cx="{x}" cy="{y}" r=".36" stroke="#c1f7e3" stroke-width=".055" fill="#2f6561"/>')
    s.append('</g>')
    if lower:
        s.append('<text x="225" y="62" text-anchor="middle" class="area">ТИР</text><text x="18" y="41" class="title">−4,4 м</text>')
    else:
        s.append('<text x="18" y="41" class="title">0 м</text><text x="225" y="84" text-anchor="middle" class="area">10 МЕСТ В ЗАЛЕ</text><text x="225" y="107" text-anchor="middle" class="sub">Два ряда по пять, свободный проход 3,58 м</text>')
    for i,(name,rec) in enumerate(rows,1):
        p=rec['path'][-1]
        if (p[2]<0)==lower:s.append(pin(p,i))
    for i,(name,rec) in enumerate(rows,1):
        path=rec['path']
        pivot=next((k for k,p in enumerate(path) if p[2]<0),None)
        if lower and pivot is None:continue
        clip=path[pivot:] if lower else path[:pivot+1] if pivot is not None else path
        line=' '.join(point(p) for p in clip)
        s.append(f'<g class="overlay via{i}">')
        if len(clip)>1:
            for color,width in [('#130f19',6),('#ffdf84',3)]:
                s.append(f'<polyline points="{line}" fill="none" stroke="{color}" stroke-width="{width}" stroke-linejoin="round" stroke-linecap="round"/>')
        if not lower:s.append(pin(path[0],1))
        if (path[-1][2]<0)==lower:s.append(pin(path[-1],i,True))
        if pivot is not None:
            s.append(f'<g transform="translate({point(path[pivot])})"><path d="M0 -7L7 0 0 7 -7 0Z" fill="#ffdf84" stroke="#13131d" stroke-width="2"/></g>')
        s.append('</g>')
    s.append('</svg>')
    return ''.join(s)
controls=[];links=[];rules=[];cards=[]
for i,(name,rec) in enumerate(rows,1):
    controls.append(f'<input type="radio" name="point" id="r{i}" {"checked" if name=="Ковка" else ""}>')
    seconds=f"{rec['times_s'][0]:.2f}".replace('.',',')
    links.append(f'<label for="r{i}"><b>{i:02d}</b>{escape(name)}<span>{seconds} с</span></label>')
    rules.append(f'#r{i}:checked~.board .via{i}{{display:block}} #r{i}:checked~.board [for=r{i}]{{background:#ffdf84;color:#251525}} #r{i}:focus-visible~.board [for=r{i}]{{outline:2px solid #fff;outline-offset:2px}}')
    cards.append(f'<div class="overlay via{i}"><strong>{i:02d} · {escape(name)}</strong> &nbsp; {seconds} с пешком</div>')
html="""<!doctype html><html lang="ru"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Пешком по базе · Два этажа</title>
<style>
*{box-sizing:border-box}body{background:#14131c;color:#f8eedb;font:16px/1.45 "Segoe UI",sans-serif;max-width:1450px;margin:auto;padding:2rem 3vw 5rem}
a{color:#93e5de;text-underline-offset:.2em}nav,footer{display:flex;gap:1.6em;flex-wrap:wrap;font-size:.95em}nav strong{margin-right:auto;letter-spacing:.11em}
h1,h2,.title{font:normal clamp(2.2rem,4vw,4.35rem)/1.15 Georgia,serif;color:#ffcf80;margin:2.4rem 0 .4em}
h2{font-size:1.55rem;margin:0 0 .75rem}p{color:#cec0ba;max-width:88ch}
input{position:absolute;width:1px;height:1px;opacity:0}
.board{display:grid;grid-template-columns:16.5rem 1fr 1fr;gap:1.6rem;margin:2rem 0}
.overlay{display:none}.summary{color:#ffdf84;font-size:1.15rem;min-height:2em}
label{cursor:pointer;display:grid;grid-template-columns:2em 1fr auto;align-items:center;gap:.22em;padding:.35em .52em;margin-bottom:.18rem;border-radius:.28em;font-variant-numeric:tabular-nums;line-height:1.15}
label:hover{background:#493237}label b,label span{font-size:.87em;opacity:.82}
svg{display:block;width:100%;background:#1d1924;border:1px solid #493638;border-radius:.4em}
.pin circle,.chosen circle{fill:#151420;stroke:#e5ca9c;stroke-width:1.25}
.pin text,.chosen text{font:600 10.6px "Segoe UI",sans-serif;fill:#fff0d4}
.chosen circle{fill:#ffdf84;stroke:#241321;stroke-width:2}.chosen text{fill:#27121b}
.title{font-size:25px;fill:#ffcf80}.area,.sub{font:600 14px "Segoe UI",sans-serif;fill:#bdede1;letter-spacing:.12em}.sub{font:14px "Segoe UI";letter-spacing:0;fill:#d7c6ba}
aside{padding-top:.7em;color:#d4c2b9}footer{margin-top:2rem;border-top:1px solid #544437;padding-top:1em}
@media(max-width:980px){.board{grid-template-columns:1fr 1fr;gap:1em}.list{grid-column:1/-1;columns:2}label{break-inside:avoid}}
@media(max-width:660px){.board{grid-template-columns:1fr}.list{columns:1}body{padding:1.2em}}
""" + ''.join(rules) + """</style></head>
<body><nav><strong>БАЗА &nbsp; / &nbsp; ПРОХОДЫ</strong><a href="Обзор.html">Обзор</a><a href="Маршрут.mp4">Видео обхода</a><a href="../README.md">Управление</a></nav>
<h1>Пешком от старта</h1>
<p>Выберите пункт слева или переключайтесь стрелками. Золотая линия показывает проверенный путь. Ромб соединяет марши лестницы. Номера соответствуют позициям меню F1 → «К локации» на схеме.</p>
""" + ''.join(controls) + '<main class="board"><section class="list">' + ''.join(links) + '</section><section><h2>Главный зал</h2>' + map_svg(False) + '<aside>Зелёные кружки обозначают места для десяти игроков с диаметром коллайдера 72 см. В игровом сеансе один Искатель.</aside></section><section><h2>Арсенал и стрельбище</h2>' + map_svg(True) + '<aside class="summary" aria-live="polite">' + ''.join(cards) + """</aside></section></main>
<p>Время измерено при скорости 3 м/с, без остановок и спринта. Контроллер прошёл маршруты при 30, 60 и 120 кадрах в секунду. Мебель отмечена по габаритам, повороты маршрутов округлены к сетке 20 см.</p>
<footer><a href="routes.json">Координаты и результаты</a><a href="Модели.html">Галерея моделей</a><a href="../Отчёт.md">Отчёт</a></footer>
</body></html>"""
(folder/'Проходы.html').write_text(html,encoding='utf8')
print('Station options:',len(rows))
