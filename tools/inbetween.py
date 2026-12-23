"""
In-between frames for pixel art: a drawing is bent so that its landmarks (paws, nose, hip...) land where they are
wanted, and sampled again on its own pixel grid, so every new frame stays crisp pixel art with no blending.
A transition bends the first drawing towards the second and, half way, swaps to the second one bent back.
"""
import numpy as np
from PIL import Image


def warp(art, src, dst, stiff=1.0):
    """art: h x w x 4. src, dst: landmark positions (x, y). Moving least squares, similarity transforms."""
    h, w = art.shape[:2]
    p, q = np.asarray(dst, float), np.asarray(src, float)          # looks up where each new pixel came from
    ys, xs = np.mgrid[:h, :w]
    v = np.stack([xs.ravel() + .5, ys.ravel() + .5], 1)
    d2 = ((v[:, None] - p[None]) ** 2).sum(2) + 1e-3
    k = 1 / d2 ** stiff
    k /= k.sum(1, keepdims=True)
    pc, qc = k @ p, k @ q
    ph, qh = p[None] - pc[:, None], q[None] - qc[:, None]
    mu = (k * (ph ** 2).sum(2)).sum(1) + 1e-9
    a = (k * (ph * qh).sum(2)).sum(1) / mu
    b = (k * (ph[..., 0] * qh[..., 1] - ph[..., 1] * qh[..., 0])).sum(1) / mu
    r = v - pc
    at = np.stack([a * r[:, 0] - b * r[:, 1], b * r[:, 0] + a * r[:, 1]], 1) + qc
    x, y = np.floor(at[:, 0]).astype(int), np.floor(at[:, 1]).astype(int)
    ok = (x >= 0) & (x < w) & (y >= 0) & (y < h)
    out = np.zeros((h * w, 4), np.uint8)
    out[ok] = art[y[ok], x[ok]]
    return tidy(out.reshape(h, w, 4))


def tidy(art):
    """Drops single pixels that bending tore off."""
    solid = np.pad(art[..., 3] > 0, 1)
    near = sum(np.roll(solid, s, a) for s in (1, -1) for a in (0, 1))[1:-1, 1:-1]
    art[(near == 0)] = 0
    return art


def ease(t):
    return t * t * (3 - 2 * t)


def between(a, la, b, lb, count, curve=ease, swap=0.5, keep=()):
    """`count` frames strictly between drawing a and drawing b. keep: pairs (base, tip) that must not stretch."""
    la, lb = np.asarray(la, float), np.asarray(lb, float)
    frames = []
    for i in range(1, count + 1):
        t = curve(i / (count + 1))
        now = la + (lb - la) * t
        own = la if t < swap else lb
        for base, tip in keep:
            arm = now[tip] - now[base]
            now[tip] = now[base] + arm * np.linalg.norm(own[tip] - own[base]) / max(np.linalg.norm(arm), 1e-6)
        frames.append(warp(a, la, now) if t < swap else warp(b, lb, now))
    return frames


def write(project, name, frames_file, animations, block=1, cols=12):
    """All frames on one grid sheet, each art pixel drawn block x block, and the SpriteFrames that plays them."""
    every, spans = [], []
    for key, (frames, fps, loop) in animations.items():
        spans.append((key, len(every), len(frames), fps, loop)); every += frames
    h, w = every[0].shape[:2]
    sheet = np.zeros((-(-len(every) // cols) * h, cols * w, 4), np.uint8)
    for i, f in enumerate(every): sheet[i // cols * h:i // cols * h + h, i % cols * w:i % cols * w + w] = f
    image = Image.fromarray(sheet, 'RGBA').resize((sheet.shape[1] * block, sheet.shape[0] * block), Image.NEAREST)
    image.save(project / f'assets/sprites/boss/{name}.png')
    out = ['[gd_resource type="SpriteFrames" format=3]\n', f'[ext_resource type="Texture2D" path="res://assets/sprites/boss/{name}.png" id="0"]\n']
    out += [f'[sub_resource type="AtlasTexture" id="f{i}"]\natlas = ExtResource("0")\nregion = Rect2({i % cols * w * block}, {i // cols * h * block}, {w * block}, {h * block})\n' for i in range(len(every))]
    anims = ['{\n"frames": [' + ', '.join(f'{{\n"duration": 1.0,\n"texture": SubResource("f{i}")\n}}' for i in range(at, at + n))
             + f'],\n"loop": {str(loop).lower()},\n"name": &"{key}",\n"speed": {float(fps)}\n}}' for key, at, n, fps, loop in spans]
    (project / frames_file).write_text('\n'.join(out) + '\n[resource]\nanimations = [' + ', '.join(anims) + ']\n')
    print(name, len(every), 'frames', w * block, 'x', h * block, 'sheet', image.size)
