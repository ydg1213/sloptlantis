"""Puts frames of any size on one sheet and writes the SpriteFrames resource that cuts them out again."""
import numpy as np
from PIL import Image


def pack(project, picture, resource, frames, spans, wide=4096, whole=()):
    """picture, resource: paths inside the project. frames: RGBA arrays. spans: (name, first, count, fps, loop).
    Empty margins are left out and given back by the atlas textures, except in the animations named in whole."""
    keep = {i for name, at, n, _, _ in spans if name in whole for i in range(at, at + n)}; boxes = []
    for i, f in enumerate(frames):
        ys, xs = np.nonzero(f[..., 3]); full = i in keep or not len(xs)
        boxes.append((0, 0, f.shape[1], f.shape[0]) if full else (int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1))
    order = sorted(range(len(frames)), key=lambda i: boxes[i][1] - boxes[i][3]); spots = {}; x = y = row = 0
    for i in order:
        x0, y0, x1, y1 = boxes[i]; w, h = x1 - x0 + 2, y1 - y0 + 2
        if x + w > wide: x, y, row = 0, y + row, 0
        spots[i] = (x, y); x += w; row = max(row, h)
    sheet = np.zeros((y + row, wide, 4), np.uint8)
    out = ['[gd_resource type="SpriteFrames" format=3]\n', f'[ext_resource type="Texture2D" path="res://{picture}" id="0"]\n']
    for i, f in enumerate(frames):
        x0, y0, x1, y1 = boxes[i]; x, y = spots[i]; w, h = x1 - x0, y1 - y0; sheet[y:y + h, x:x + w] = f[y0:y1, x0:x1]
        margin = '' if (w, h) == (f.shape[1], f.shape[0]) else f'margin = Rect2({x0}, {y0}, {f.shape[1] - w}, {f.shape[0] - h})\n'
        out.append(f'[sub_resource type="AtlasTexture" id="f{i}"]\natlas = ExtResource("0")\nregion = Rect2({x}, {y}, {w}, {h})\n{margin}')
    Image.fromarray(sheet).save(project / picture)
    anims = ['{\n"frames": [' + ', '.join(f'{{\n"duration": 1.0,\n"texture": SubResource("f{i}")\n}}' for i in range(at, at + n)) + f'],\n"loop": {str(loop).lower()},\n"name": &"{key}",\n"speed": {float(fps)}\n}}' for key, at, n, fps, loop in spans]
    (project / resource).write_text('\n'.join(out) + '\n[resource]\nanimations = [' + ', '.join(anims) + ']\n')
    print(picture, len(frames), 'frames, sheet', wide, 'x', sheet.shape[0])
