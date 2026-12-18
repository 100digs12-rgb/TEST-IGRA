"""Approved source art. Images are copied byte for byte and sampled at draw time."""
from pathlib import Path
import bpy
import shutil
from game.data import ROOT,BASE,read
REF=ROOT/'Концепт'/'ТЕСТ-Игра'/'Референсы'
UI=BASE/'UI'
SOURCES={
    'Closet':'Меню-гардероба-вкладки.png',
    'Chest':'Подвал/Меню-оружейной.png',
    'Gems':'Кристаллы.png',
    'Locked0':'Скины/Монстрик.png','Locked1':'Скины/Робот.png',
    'Locked2':'Скины/Мистическое-существо.png','Locked3':'Скины/Король-джекпотов.png'}
def path_for(id):
    return UI/(id+'.png')
def copy():
    UI.mkdir(exist_ok=True)
    for name,src in SOURCES.items():
        dest=path_for(name)
        if not dest.exists() or dest.read_bytes()!=(REF/src).read_bytes():shutil.copyfile(REF/src,dest)
def image(name):
    key='UI.'+name
    im=bpy.data.images.get(key)
    if im is None:
        im=bpy.data.images.load(str(path_for(name)),check_existing=True)
        im.name=key
    return im
def pack():
    copy()
    for name in [*SOURCES,'Icons']:
        if path_for(name).exists():
            im=image(name);im.pack();im.use_fake_user=True
