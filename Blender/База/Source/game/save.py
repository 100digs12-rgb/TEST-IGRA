"""Portable explicit checkpoints with atomic replacement. Never serialize bpy data."""
import json, os, hashlib, math
from game.data import BASE,R,STEP,T
from game.session import Game
SAVE=BASE/'Session'
TRANSIENT={'p','random','events','note','message','flash','selection','tab','scroll','menu','pending','practice'}

def store(path,value):
    path.parent.mkdir(parents=True,exist_ok=True)
    temp=path.with_suffix('.tmp')
    temp.write_text(json.dumps(value,ensure_ascii=False,allow_nan=False,indent=2),encoding='utf8')
    os.replace(temp,path)

def snapshot(g):
    g.validate()
    state={k:v for k,v in vars(g).items() if k not in TRANSIENT}
    # A menu and the mouse capture never come back on load.
    if g.menu=='chest':state['lid']=0.
    player=vars(g.p).copy()
    player['pending']=False
    return dict(schema=R['version'],state=state,player=player,rng=g.random.getstate())

def check(ok):
    if not ok:raise ValueError('Неверные данные сеанса')

def valid_fields(value,sample,extra=()):
    check(isinstance(value,dict) and set(sample)<=set(value)<=set(sample).union(extra))
    for k,target in sample.items():
        item=value[k]
        if type(target) is bool:check(type(item) is bool)
        elif type(target) in (float,int):check(type(item) in (int,float) and math.isfinite(item))
        elif isinstance(target,list):check(isinstance(item,list))
        elif isinstance(target,dict):valid_fields(item,target)

def restore(data):
    if not isinstance(data,dict) or data.get('schema')!=R['version']:raise ValueError('Несовместимая версия')
    g=Game(0)
    expected=snapshot(g)
    if set(data)!=set(expected):raise ValueError('Неполное сохранение')
    valid_fields(data['state'],expected['state'],{'sit_yaw'})
    valid_fields(data['player'],expected['player'])
    g.__dict__.update(data['state'])
    g.p.__dict__.update(data['player'])
    check(-1.e-8<=g.acc<STEP+1.e-8 and g.active in range(3) and g.p.team in range(4))
    check(len(g.gems)==len(g.chest)==len(g.capacity)==4 and len(g.soup)==3)
    check(len(g.p.buffs)==5 and all(type(v) is int and 0<=v<=m for v,m in zip(g.p.buffs,R['potion']['cap'])))
    check(g.seated is None or g.seated in range(5) and math.isfinite(g.sit_yaw))
    check(g.charms is None or g.charms in range(3))
    check(all(v is None or v in range(5) for v in g.vials))
    check(all(len(v)==len(R[key]['price']) for key,v in g.price.items()))
    check(len(g.targets)==2 and all(len(d)==2 for d in g.targets))
    if g.action is not None:
        action=g.action
        check(action['name'] in ('sit','stand','open','close','place','closet','forge','auto','insert','revive','drink','pour'))
        check(0<=action['t']<=action['duration']==T[action['name']])
    kinds={'soup':3,'potion':5,'relic':3,'gem':4,'soul':1,'blank':4}
    for item in g.owned():
        check(1<=item['id']<=g.uid and item['i'] in range(kinds[item['kind']]))
        check(len(item['levels'])==2 and all(type(v) is int and v>=0 for v in item['levels']))
    k,vals,last=data['rng']
    g.random.setstate((k,tuple(vals),last))
    g.validate()
    return g

def checksum(data):
    return hashlib.sha256(json.dumps(data,sort_keys=True,allow_nan=False,separators=(',',':')).encode()).hexdigest()

def save_game(g,path=SAVE/'playtest.json'):
    data=snapshot(g)
    data['sha256']=checksum(data)
    store(path,data)

def load_game(path=SAVE/'playtest.json'):
    try:
        data=json.loads(path.read_text(encoding='utf8'))
        check(isinstance(data,dict))
        signature=data.pop('sha256',None)
        if signature is not None:check(signature==checksum(data))
        return restore(data)
    except (AttributeError,IndexError,KeyError,TypeError,OverflowError,RecursionError,AssertionError) as e:
        raise ValueError('Повреждено сохранение') from e
