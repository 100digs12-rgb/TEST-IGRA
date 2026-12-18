# Искатель • Blender 5.3

**Искатель.blend** открывает отдельную редактируемую модель с камерой и скелетом. Для просмотра выберите Solid → Texture → Flat. Включите оверлеи через кнопку Overlays в заголовке 3D-вида, если хотите видеть кости. Для просмотра анимации выберите скелет Seeker и нужный клип в Action Editor.

**Start.cmd** открывает полигон Seeker.blend. Нажмите N в 3D-виде, выберите «Искатель» → «Начать тест». Клавиши приведены в [инструкции полигона](../README.md). Для импорта коллекции персонажа в другой проект используйте File → Append → Character.blend → Collection. Клипам соответствует раздел Action. Base.blend служит входом для сборки.

В turnaround.png представлены четыре вида реальной сетки в ортографической проекции. В костюме использованы два встроенных листа проекта. Базовый персонаж показан без рации. Лицо имеет статичное выражение. Детали закреплены за отдельными костями. При крупном приближении на некоторых стыках одежды заметны границы текстур.

## Воспроизведение и проверка

Для повторной сборки скопируйте Base.blend, fit.py, compare.py и model_scene.py в новую соседнюю папку внутри Blender/Искатель. Выполните в этой папке

```powershell
$blender = 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
& $blender --gpu-backend opengl -b Base.blend --python-exit-code 1 --python fit.py -- save
& $blender --gpu-backend opengl -b --factory-startup --python-exit-code 1 --python model_scene.py
```

Первая команда читает листы из папки концепта и создаёт библиотеку, полигон и изображения. Вторая собирает отдельную сцену с моделью. Без аргумента save первая команда обновляет только рендеры и сравнивает анфас с голубым Искателем на листе цветов. Метрика IoU оценивает отношение площади пересечения двух масок к площади их объединения. Маску рисунка получаем по порогу яркости, маску рендера — по прозрачности. Этот замер приблизительный и не оценивает сходство текстур и остальных ракурсов.

В каталоге Studio для проверки готовых файлов выполните

```powershell
$blender = 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
& $blender -b Искатель.blend --python-exit-code 1 --python check_model.py
& $blender -b Seeker.blend --python-exit-code 1 --python check_model.py
& $blender -b Seeker.blend --python-exit-code 1 --python-text control.py --python verify.py
& 'C:/Program Files/Blender Foundation/Blender 5.3/5.3/python/bin/python.exe' -B test_motion.py
& $blender --gpu-backend opengl --enable-event-simulate Seeker.blend --python-exit-code 1 --python-text control.py --python test_ui.py
```
