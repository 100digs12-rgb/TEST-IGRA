"""Mux the QA camera and manual Unity stereo mix using Blender 5.3's local encoder."""
import bpy
import sys
import wave
from pathlib import Path

root = Path(__file__).resolve().parents[1]
folder = root / 'QA' / 'Work' / sys.argv[sys.argv.index('--') + 1]
with wave.open(str(folder / 'Gameplay.wav')) as sound:
    total = round(30 * sound.getnframes() / sound.getframerate())
    assert sound.getnchannels() in (1, 2) and sound.getsampwidth() == 2

files = [folder / 'Frames' / f'{i:04d}.jpg' for i in range(total)]
assert total > 30 and all(f.exists() for f in files)
scene = bpy.context.scene
scene.frame_start, scene.frame_end = 1, total
scene.view_settings.view_transform = 'Standard'
settings = scene.render
settings.fps = 30
settings.fps_base = 1
settings.resolution_percentage = 100
settings.resolution_x, settings.resolution_y = bpy.data.images.load(str(files[0])).size
settings.use_sequencer = True
settings.image_settings.media_type = 'VIDEO'
settings.image_settings.file_format = 'FFMPEG'
settings.ffmpeg.format = 'MPEG4'
settings.ffmpeg.codec = 'H264'
settings.ffmpeg.constant_rate_factor = 'HIGH'
settings.ffmpeg.audio_codec = 'AAC'
settings.ffmpeg.audio_bitrate = 192
settings.ffmpeg.audio_mixrate = 48000
settings.ffmpeg.audio_channels = 'STEREO'
output = folder / 'Gameplay.mp4'
settings.filepath = str(output)
strips = scene.sequence_editor_create().strips
img = strips.new_image('Игра', str(files[0]), 1, 1)
for frame in files[1:]:
    img.elements.append(frame.name)
img.frame_final_duration = total
track = strips.new_sound('Игра · стерео', str(folder / 'Gameplay.wav'), 2, 1)
assert abs(track.frame_final_duration - total) <= 1
bpy.ops.render.render(animation=True)
clip = bpy.data.movieclips.load(str(output))
assert clip.frame_duration == total and clip.fps == 30
print('Gameplay', tuple(clip.size), clip.frame_duration, clip.fps, output, flush=True)
