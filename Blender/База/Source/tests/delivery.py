"""Audit local links and package contents. No writes outside Review."""
import ast,sys,hashlib,json,re,wave,struct
from html.parser import HTMLParser
from pathlib import Path
from urllib.parse import unquote
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from game.data import BASE,ROOT,R,read
from blueprints import check_docs,records
from game.save import store
D=BASE/'Review'
U=BASE/'UnityExport'
A=ROOT/'Концепт'/'ТЕСТ-Игра'
def read_json(p):return json.loads(p.read_text(encoding='utf8'))
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def png(p):
    data=p.read_bytes()
    assert data.startswith(b'\x89PNG\r\n\x1a\n') and b'IEND' in data[-18:],p
    return struct.unpack('>II',data[16:24])
def same(a,b):
    assert a.is_file() and b.is_file() and digest(a)==digest(b),(a,b)
class Links(HTMLParser):
    def __init__(self):
        super().__init__();self.ids=set();self.links=[];self.stamps=[];self.video=''
    def handle_starttag(self,tag,attrs):
        a=dict(attrs)
        if 'id' in a:self.ids.add(a['id'])
        for k in ('href','src','poster'):
            if k in a:self.links.append(a[k])
        if tag=='video':self.video=a['src']
        if tag=='button' and 'data-second' in a:self.stamps.append((self.video,float(a['data-second'])))
def local_links(path):
    s=path.read_text(encoding='utf8')
    data=Links()
    if path.suffix=='.html':
        data.feed(s)
        for movie,sec in data.stamps:
            doc=read_json((path.parent/movie).with_suffix('.json'))
            assert 0<=sec<doc['frames']/doc['fps'],(movie,sec)
    else:data.links=re.findall(r'\]\(([^)]+)\)',s)
    for link in data.links:
        raw,_,fragment=link.partition('#')
        if not raw:
            assert fragment in data.ids,link
            continue
        dest=(path.parent/unquote(raw.strip('<>'))).resolve()
        assert dest.is_relative_to(ROOT) and (dest.exists() or dest==D/'delivery.json'),(path,link)
    return dict(local=len(data.links),chapter_buttons=len(data.stamps))
def main():
    check_docs()
    stats={}
    for f in (BASE/'Source').rglob('*.py'):
        compile(f.read_text(encoding='utf8'),str(f),'exec')
    for f in [BASE/'Start.cmd',BASE/'База.blend',BASE/'Полигон.blend',BASE/'Библиотека.blend',BASE/'Animations'/'Клипы.blend']:
        assert f.is_file() and f.stat().st_size>100
    stats['models']=len(read_json(U/'Config'/'modules.json'))
    assert stats['models']==63==len(list((U/'Models').glob('*.fbx')))
    assert len(records)==33 and len(read_json(D/'append.json'))==62
    for name in read_json(D/'dimensions.json'):
        assert png(D/'Models'/(name+'.png'))==(2000,400)
        assert png(D/'Models'/'Angles'/(name+'.png'))==(1200,400)
    stats['model_views']=8*stats['models']
    stats['FBX']=len(list(U.rglob('*.fbx')))
    assert stats['FBX']==96
    imported=read_json(D/'roundtrip.json')
    assert not imported['failed'] and len(imported['models'])==64 and len(imported['clips'])==32
    texture_links=set()
    for model in (U/'Models').glob('*.fbx'):
        refs=set(re.findall(rb'\.\.\\Textures\\(?:Albedo|Refit3)\\[a-zA-Z0-9._ -]+\.png',model.read_bytes()))
        assert refs,model
        for r in refs:
            texture_links.add(r)
            assert (model.parent/r.decode()).is_file(),r
    stats['fbx_relative_images']=len(texture_links)
    for k,v in read_json(U/'Config'/'material_slots.json').items():
        assert v['textures'] and all((U/tex).exists() for tex in v['textures']),k
    for k in ('Textures','UI','Audio','Config','Animations'):
        for src in (BASE/k).rglob('*'):
            if src.is_file() and src.suffix.lower() in ('.png','.wav','.json','.fbx'):
                same(src,U/src.relative_to(BASE))
    materials=read_json(BASE/'Textures'/'mapping.json')
    for k in materials:
        for folder in ('Albedo','Emission','Opacity'):
            assert png(BASE/'Textures'/folder/(k+'.png'))==(96,96)
    stats['tile_sets']=len(materials)
    assert (BASE/'Textures'/'Irradiance.bin').stat().st_size>10000
    ui=ast.parse((BASE/'Source'/'ui'/'assets.py').read_text(encoding='utf8'))
    files=next(ast.literal_eval(n.value) for n in ui.body if isinstance(n,ast.Assign) and getattr(n.targets[0],'id',None)=='SOURCES')
    for k,name in files.items():same(A/'Референсы'/name,BASE/'UI'/(k+'.png'))
    stats['original_ui']=len(files)
    stats['inventory_icons']=len(read_json(BASE/'UI'/'icons.json'))
    assert png(BASE/'UI'/'Icons.png')==(960,960)
    stats['approved']=stats['test_wav']=0
    sounds=read_json(D/'audio.json')
    for key,cfg in read('audio')['events'].items():
        f=BASE/'Audio'/cfg['wav']
        assert digest(f)==sounds[key]['sha256'],key
        with wave.open(str(f),'rb') as wav:
            assert wav.getframerate()==48000 and wav.getsampwidth()==2
            if key=='closet':assert wav.getnframes()==3*48000
        if cfg['approved']:
            source=A/'Аудио'
            if key.startswith('crush'):source=source/'Прессы-04'/'Слои'
            same(f,source/f.name)
        stats['approved' if cfg['approved'] else 'test_wav']+=1
    assert stats['approved']==5 and stats['test_wav']==39
    checks=read_json(D/'HUD'/'results.json')
    for r in checks:
        assert png(D/'HUD'/r['file'])==(r['width'],r['height'])
        assert r['hp']==10000 and r['energy']==10000
    stats['hud_targets']=sum(r['hit_tests'] for r in checks)
    assert len(checks)==21 and stats['hud_targets']==384
    window=read_json(D/'InputCheck'/'window.json')
    assert window['passed'] and not window['runtime'] and 'Relaunch' in window['tests']
    assert window['entrypoint']=='boot.py' and window['opened']=='Полигон.blend' and window['local_temp']
    stats['window_events']=len(window['tests'])
    stats['window_frames']=window['frame_count']
    assert stats['window_events']>=20 and stats['window_frames']>100
    assert all(png(D/'InputCheck'/(k+'.png'))==(1280,800) for k in window['captures'])
    stats['visibility']=len(read_json(D/'Perf'/'culling.json'))
    assert all(a['different']==0 for a in read_json(D/'Perf'/'culling.json').values())
    stats['sha256']={s:digest(BASE/s) for s in ('Start.cmd','База.blend','Библиотека.blend',
                    'Полигон.blend','Animations/Клипы.blend','Animations/Просмотр.blend')}
    for k in ('art','library','game','clips'):
        scene=read_json(D/('check-'+k+'.json'))
        assert not scene['missing'] and scene['metres']==1 and scene['modules']==62
    topology=read_json(D/'check-library.json')['total']
    assert all(v==0 for k,v in topology.items() if k not in ('triangles','shells')),topology
    stats['mesh_checks']=topology
    stats['colliders']=len(read_json(U/'Config'/'physics_boxes.json'))
    assert stats['colliders']==103
    served=read_json(D/'service.json')
    assert len(served)==11 and all(not row['violations'] and row['grip'][0]<.025 for row in served.values())
    stats['service_frames']=sum(row['frames'] for row in served.values())
    fixtures=read_json(D/'interfaces.json')
    stats['fixture_pairs']=fixtures['fixtures']['pairs']
    stats['shelf_tests']=sum(fixtures[k]['checks'] for k in ('Stores','Relics'))
    assert stats['shelf_tests']==270 and stats['fixture_pairs']==231
    assert not fixtures['Stores']['obstructions'] and not fixtures['Relics']['obstructions']
    assert set(fixtures['fixtures']['contacts'])=={'Carpet / Sofa','Carpet / ChairL',
        'Carpet / ChairR','Carpet / Table','Bench / Small','Bench / Large'}
    contacts=read_json(D/'contacts.json')
    assert len(contacts['Seats'])==5 and len(contacts['Forge']['seconds'])==3
    assert contacts['Closet']['duration_s']==3 and contacts['Chest']['rear_clearance_m']>.08
    if '--assets' not in sys.argv:
        videos=read_json(D/'Video'/'decoded.json')
        assert len(videos)==3
        stats['frames']=sum(rec['frames'] for rec in videos.values())
        stats['decoded_stills']=sum(len(rec['times']) for rec in videos.values())
        assert stats['decoded_stills']==48 and all(v['channels']==2 and v['audio_hz']==48000 for v in videos.values())
        stats['links']={path.name:local_links(path) for path in [BASE/'Карточки.md',BASE/'README.md',
            BASE/'Отчёт.md',D/'Обзор.html',D/'Модели.html',D/'Движения.html',D/'Проходы.html']}
        paths=read_json(D/'routes.json')
        assert paths['fps']==[30,60,120] and len(paths['hall']['centres'])==10
        assert len(paths['stations'])==18
        assert all(len(set(row['times_s']))==1 and max(row['arrival_error_m'])<.055 for row in paths['stations'].values())
        stats['station_runs']=len(paths['stations'])*len(paths['fps'])
        movement=read_json(D/'movement.json')
        assert len(movement['trials'])==2*len(paths['stations']) and movement['steps']>200000
        stats['movement_steps']=movement['steps']
        stats['movement_m']=movement['horizontal_m']
        guide=(D/'Проходы.html').read_text(encoding='utf8')
        for i in range(1,len(paths['stations'])+1):
            assert guide.count(f'id="r{i}"')==1 and guide.count(f'for="r{i}"')==1 and guide.count(f'class="overlay via{i}"')>=2
        preview=read_json(D/'Clips'/'index.json')
        assert len(preview)==32 and all(r['marker']<=r['checked']<=r['end'] for r in preview)
        assert (BASE/'Animations'/'Просмотр.blend').stat().st_size>10000
        stats['links']['UnityExport']=local_links(U/'README.md')
        route=read_json(D/'Маршрут.json')
        trail=json.loads(re.search(r'const trail=(\[.*\])',(D/'Обзор.html').read_text(encoding='utf8'))[1])
        assert trail[1:]==route['trail']
        stats['route_waypoints']=len(trail)
        store(D/'delivery.json',stats)
        assert read_json(D/'delivery.json')==stats
    print(json.dumps(stats,ensure_ascii=False))
if __name__=='__main__':main()
