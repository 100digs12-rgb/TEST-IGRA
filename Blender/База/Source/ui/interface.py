"""The active view and input share the same hit rectangles."""
from math import *
import gpu
from game.data import cap
from ui.canvas import Canvas,DUSK,IVORY
from ui import menus,hud,panels
from view.gpu_tools import preserve_state

class Interface(Canvas):
    def __init__(self):
        super().__init__()
        self.history=[]
    def events(self,events):
        self.history.extend(it for it in events if it['name'] in ('outcome','delta'))
    def paint(self,c,v,w,h):
        self.begin(c,v,w,h)
        g=c.game
        self.history=[it for it in self.history if 0<=g.now-it['time']<2.11]
        if g.menu:
            self.box(0,0,self.w,self.h,'080616',.728)
            method={'panel':panels.panel,'controls':panels.controls,'tour':panels.tour,
                'closet':menus.closet,'chest':menus.chest,'forge':menus.forge}[g.menu]
            method(self)
            if self.preview:
                x,y,p,q=self.preview
                x,y=self.place(x,y)
                p,q=p*self.zoom,q*self.zoom
                self.preview=(x,y,p,q)
            self.absolute()
            if g.note:
                self.box(self.w*.5-248,self.h-44,496,40,DUSK,.87,10)
                self.text(g.message,self.w*.5,self.h-23,17,IVORY,width=474)
        else:hud.draw(self)
        self.draw()
        if self.preview:
            x,y,p,q=[round(n*self.scale) for n in self.preview]
            a,b,_,_=gpu.state.viewport_get()
            v.turn=c.turn
            v.draw(g,p,q,portrait=True,offset=(x+a,b+h-y-q))
        if c.pause:
            self.box(0,0,self.w,self.h,DUSK,.83)
            self.text('Пауза',self.w*.5,self.h*.48,34,IVORY,face='title')
            self.text('Нажмите любую клавишу для продолжения',self.w*.5,self.h*.56,19,IVORY)
            self.draw()
