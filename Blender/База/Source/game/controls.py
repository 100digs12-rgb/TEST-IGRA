"""Input map without bpy. Menus and world never receive the same click."""
from copy import deepcopy
from math import ceil
import json
from game.data import L,INPUT,R,cap
from game.save import save_game,load_game,store,SAVE
from game.session import Game
from game.testing import scenario
NAMES={
    'forward':'Вперёд','back':'Назад','left':'Влево','right':'Вправо',
    'interact':'Действие','jump':'Прыжок','sprint':'Спринт','duck':'Присесть',
    'camera':'Камера','home':'На старт','attack':'Удар','use':'Применить','drop':'Бросить',
    'panel':'Панель теста','save':'Сохранить','load':'Загрузить','close':'Закрыть',
    **{'slot'+str(i):'Слот '+str(i+1) for i in range(3)},
    **{'gem'+str(i):'Кристалл '+str(i+1) for i in range(4)}}
LABELS={'SPACE':'Пробел','LEFTMOUSE':'ЛКМ','RIGHTMOUSE':'ПКМ','MIDDLEMOUSE':'СКМ',
    'BACK_SPACE':'Back','RET':'Enter','UP_ARROW':'↑','DOWN_ARROW':'↓','LEFT_ARROW':'←','RIGHT_ARROW':'→',
    'SHIFT':'Shift','CTRL':'Ctrl','ESC':'Esc','TAB':'Tab','ALT':'Alt','DEL':'Del','PAGE_UP':'PgUp','PAGE_DOWN':'PgDn'}
LABELS.update({k:str(i) for i,k in enumerate('ZERO ONE TWO THREE FOUR FIVE SIX SEVEN EIGHT NINE'.split())})
MOTION=('forward','back','left','right','jump','sprint','duck')
def physical(key):
    if key.startswith(('LEFT_','RIGHT_')) and key[5:] in ('SHIFT','CTRL','ALT'):return key[5:]
    if key.startswith('RIGHT_') and key[6:] in ('SHIFT','CTRL','ALT'):return key[6:]
    return key
def legal(key):
    return key in LABELS or len(key)==1 and key.isalpha() or key.startswith('F') and key[1:].isdigit() or key in {
        'HOME','END','INSERT','SEMI_COLON','EQUAL','COMMA','PERIOD','SLASH','MINUS','LEFT_BRACKET','RIGHT_BRACKET','BACK_SLASH','QUOTE','ACCENT_GRAVE','BUTTON4MOUSE','BUTTON5MOUSE'} or key.startswith('NUMPAD_')
def labels(prefs,code):
    key=prefs['bindings'][code]
    return LABELS.get(key,key.replace('NUMPAD_','Num '))
def preferences(path):
    defaults=deepcopy(INPUT)
    try:
        p=json.loads(path.read_text(encoding='utf8'))
        bind=p['bindings']
        assert set(bind)==set(NAMES) and len(set(bind.values()))==len(NAMES)
        assert all(legal(k) for k in bind.values())
        assert len(p['volume'])==3 and all(0<=v<=1 for v in p['volume'])
        assert .0004<=p['sensitivity']<=.012
        assert type(p['sprint_toggle'])==type(p['duck_toggle'])==bool
        defaults.update({k:p[k] for k in INPUT})
    except (OSError,ValueError,TypeError,KeyError,AttributeError,AssertionError):pass
    return defaults

class Controller:
    def __init__(self,game=None,folder=SAVE):
        self.game=game or Game()
        self.path=folder/'playtest.json'
        self.pref_path=folder/'controls.json'
        self.prefs=preferences(self.pref_path)
        self.down=set()
        self.keys=set()
        self.waiting=None
        self.quit=False
        self.pointer=(-1,-1)
        self.turn=0.
        self.hover=None
        self.drag=False
        self.pause=False
        self.generation=0
        self.dirty=False
        self.quality=1
    def key(self,code):return labels(self.prefs,code)
    def hint(self,target):
        key=self.key('attack' if target.cmd=='hit' else 'interact')
        txt=target.label.replace('F1',self.key('panel'))
        if target.cmd=='shelf' and txt.startswith('Забрать') and self.game.shelf_accepts(target.where):
            txt+='     ['+self.key('sprint')+'+'+key+'] Поставить рядом'
        if target.cmd=='lift' or txt.startswith(('Возьмите','Выберите','Нужна','Занято','Готовится')):key=''
        return key,txt
    @property
    def menu(self):return self.game.menu
    def keymap(self):
        return {v:k for k,v in self.prefs['bindings'].items()}
    def flush(self):
        if self.dirty:
            try:store(self.pref_path,self.prefs);self.dirty=False
            except OSError:self.game.notify('Не удалось записать настройки')
    def transition(self):
        self.keys.clear();self.waiting=None;self.drag=False;self.hover=None
        self.game.pending=False
        self.flush()
    def move(self,dx,dy):
        if self.pause:return
        if self.menu:
            if self.drag and self.menu=='closet':self.turn+=dx*.017
            return
        scale=self.prefs['sensitivity']
        self.game.look(-dx*scale,dy*scale)
    def rebind(self,key):
        if key=='ESC':
            self.waiting=None
            return
        if not legal(key):return
        cfg=self.prefs['bindings']
        other=self.keymap().get(key)
        if other:cfg[other]=cfg[self.waiting]
        cfg[self.waiting]=key
        self.waiting=None;self.dirty=True
        self.game.signal('select')
    def checkpoint(self,cmd):
        try:
            if cmd=='save':
                save_game(self.game,self.path)
                self.game.notify('Сеанс сохранён')
            else:
                self.game=load_game(self.path)
                self.generation+=1
                self.game.notify('Сеанс восстановлен')
                self.transition()
            self.game.signal('select')
        except FileNotFoundError:self.game.notify('Сохранений пока нет')
        except (OSError,AssertionError,ValueError,TypeError,KeyError,IndexError):
            self.game.notify('Не удалось прочитать или записать сеанс')
    def escape(self):
        if self.waiting:self.waiting=None
        elif self.menu in ('controls','tour'):self.game.open_menu('panel')
        elif self.menu:self.game.close_menu()
        else:self.quit=True
        self.transition()
    def wheel(self,direction):
        g=self.game
        if g.menu=='chest':
            rows=ceil((g.capacity[g.tab]+1)/5)
            g.scroll=cap(g.scroll+direction,0,max(0,rows-2))
    def hover_at(self,hit):
        if hit!=self.hover:
            self.hover=hit
            if hit and hit[0]!='rotate' and self.menu:self.game.signal('hover')
    def click(self,cmd,k=None):
        g=self.game
        before=g.menu
        if not before:return False
        if cmd=='close':self.escape();return True
        if cmd=='rotate':
            self.drag=True
            return True
        if cmd in ('panel','controls','tour'):
            g.open_menu(cmd)
        elif cmd=='scroll':self.wheel(k)
        elif cmd in ('save','load'):self.checkpoint(cmd)
        elif cmd=='remap':
            self.waiting=k
        elif cmd=='quality':
            self.quality=1-self.quality;g.signal('select')
        elif cmd in ('volume','sensitivity','toggle','defaults'):
            p=self.prefs
            if cmd=='volume':
                i,s=k
                p['volume'][i]=round(cap(p['volume'][i]+s*.05),2)
            elif cmd=='sensitivity':p['sensitivity']=round(cap(p['sensitivity']+.0002*k,.0004,.012),4)
            elif cmd=='toggle':p[k]=not p[k]
            else:self.prefs=deepcopy(INPUT)
            self.dirty=True;g.signal('select')
        elif before in ('panel','tour','controls'):
            if scenario(g,cmd,k):
                g.signal('select')
                if cmd=='fresh':self.generation+=1
        else:
            g.menu_click(cmd,k)
        if self.menu!=before:self.transition()
        return True
    def feed(self,key,pressed,hit=None):
        key=physical(key)
        code=self.keymap().get(key)
        if not pressed:
            self.down.discard(key)
            if key=='LEFTMOUSE':self.drag=False
            if code and not self.prefs.get(code+'_toggle',False):self.keys.discard(code)
            return
        if key in self.down:return
        self.down.add(key)
        if self.pause:
            self.pause=False;self.transition()
            return
        if self.waiting:
            self.rebind(key)
            return
        if self.menu and key=='LEFTMOUSE':
            if hit:self.click(*hit)
            return
        if code=='close' or key=='ESC' and self.menu:
            self.escape()
            return
        if self.menu:
            if code=='panel' and self.menu in ('panel','tour','controls'):
                self.game.close_menu();self.transition()
            elif code in ('save','load') and self.menu=='panel':self.checkpoint(code)
            return
        if code is None:return
        if self.game.practice and code=='attack':self.keys.add(code)
        if code in ('save','load'):
            self.checkpoint(code)
            return
        if code in MOTION:
            if self.prefs.get(code+'_toggle',False):self.keys.symmetric_difference_update([code])
            else:self.keys.add(code)
        self.game.press(code,place_near=self.prefs['bindings']['sprint'] in self.down)
        if self.menu:self.transition()
    def advance(self,seconds,follow=None):
        if self.pause:return
        menu=self.menu
        if menu in ('controls','panel','tour'):
            self.game.note=max(0,self.game.note-seconds)
            self.game.flash=max(0,self.game.flash-seconds)
        if menu=='closet' and not self.drag:self.turn+=seconds*.53
        elif menu!='closet':self.turn=0.
        self.game.advance(seconds,self.keys,follow)
        if menu!=self.menu:self.transition()
