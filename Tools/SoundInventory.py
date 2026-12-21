"""Сверка PCM-оригиналов с копиями проекта и воспроизводимый отчёт."""
from array import array
from pathlib import Path
from math import log10, sqrt
from wave import open as wav
import sys
from FireSound import table as fire_sounds

root=Path(__file__).resolve().parents[1]
src=root/'Концепт'/'ТЕСТ-Игра'/'Аудио'
old=root/'Blender'/'База'/'Audio'
bundle=root/'Unity'/'Assets'/'Resources'/'Sound'
approved={
    'closet':'Живой-гардероб-v2.wav', 'refuse':'Нехватка-дублонов.wav',
    'crush':'Прессы-04/Слои/10-Оружие.wav', 'departure':'Лифт-конферансье-без-приветствия.wav',
    'return':'Лифт-возвращение-на-базу.wav',
}
ignored={'leverSmall','shatter'}
rows=['# Звук первой версии', '',
      'Все файлы проекта проверены побайтово до импорта Unity. Исходные дорожки хранятся в [папке автора](../Концепт/ТЕСТ-Игра/Аудио) и [аудиотеке полигона](../Blender/База/Audio). Копии экспорта не считаются отдельными дорожками. В таблице приведены амплитуды оригиналов до изменения громкости в игре. Единица измерения — дБ относительно полной цифровой шкалы.', '',
      '## Утверждённые записи', '']
header=['| Файл в Resources/Sound | Источник | Секунды | Каналы | Пик, дБ | RMS, дБ |','|---|---|---:|---:|---:|---:|']

def metrics(path):
    with wav(str(path),'rb') as f:
        assert f.getframerate()==48000 and f.getsampwidth()==2, path
        seconds=f.getnframes()/f.getframerate()
        data=array('h',f.readframes(f.getnframes()))
        if sys.byteorder=='big': data.byteswap()
        rms=sqrt(sum(v*v for v in data)/len(data))/32768
        peak=max(map(abs,data))/32768
        assert peak>0 and rms>0
        return f'{seconds:.3f} | {f.getnchannels()} | {20*log10(peak):.1f} | {20*log10(rms):.1f}'

names=set()
def check(key,source):
    out=bundle/(key+'.wav')
    assert out.read_bytes()==source.read_bytes(), out
    names.add(out.name)
    rows.append(f'| `{out.name}` | {source.name} | {metrics(source)} |')
rows+=header
for key,name in approved.items(): check(key,src/name)
rows+=['','## Рабочие звуки полигона','']+header
for p in sorted((old/'Test').glob('*.wav')):
    if p.stem not in ignored: check(p.stem,p)
rows+=['','## Рабочий синтез посохов огня','',
       'Сухие монофонические источники. [Параметры и генератор](../Tools/FireSound.py) используют NumPy 2.3.4. Для пересборки выполните `python Tools/FireSound.py`. Петли углей, струи и контакта построены из периодических шумовых полос с круговой обработкой. Статус звуков тестовый.','']+header
for key in fire_sounds():
    file=bundle/(key+'.wav')
    names.add(file.name)
    rows.append(f'| `{file.name}` | Синтез | {metrics(file)} |')
assert names=={p.name for p in bundle.glob('*.wav')}
for key in ('closet','refuse','crush'):
    orig=src/approved[key]
    assert (old/'Approved'/orig.name).read_bytes()==orig.read_bytes()
rows+=['',f'В составе игры {len(approved)} утверждённых и {len(names)-len(approved)} временных записей с частотой 48 кГц, PCM 16 бит. Звуки старого малого пресса, кристаллов и разборки реликвий исключены вместе с прежними механиками. Остальные рабочие эффекты и музыка создаются непосредственно в игре. Для повторной сверки из корня проекта запустите `python Tools/SoundInventory.py`.','']
(root/'QA'/'Аудио.md').write_text('\n'.join(rows),encoding='utf-8')
print(f'OK | {len(approved)} approved originals + {len(names)-len(approved)} placeholders | 48 kHz, 16 bit')
