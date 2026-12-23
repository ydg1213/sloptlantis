"""
Glitch effects of the horned bear, made from its own drawings so the pixels and colours match.
  python3 tools/make_glitch.py <project>     (after make_bear.py)
bear_glitch.png: horns growing, the bear breaking up, the bear forming again. glitch_fx.png: falling crystal, ground
crystals. glitch_bits.png: grains. Every pixel is either solid or empty.
"""
import re
import sys
from pathlib import Path

import numpy as np
from PIL import Image

from inbetween import write

INK, DEEP, TEAL, CYAN, PALE = (22, 14, 48), (22, 92, 130), (32, 176, 196), (72, 236, 240), (232, 252, 255)
GREEN, LIME, PINK, VIOLET = (62, 214, 128), (170, 250, 120), (240, 120, 226), (122, 60, 190)
COLD = (DEEP, TEAL, CYAN, PALE)
WARM = ((24, 104, 84), GREEN, LIME, (244, 255, 226))


def frames(project, sheet, resource, name):
    """The frames of one animation, one array pixel per art pixel."""
    text = (project / f'scenes/boss/{resource}.tres').read_text()
    where = dict(re.findall(r'id="(f\d+)"\]\natlas = [^\n]*\nregion = Rect2\(([^)]*)\)', text))
    block = text[:text.index(f'"name": &"{name}"')]
    image = np.array(Image.open(project / f'assets/sprites/boss/{sheet}.png').convert('RGBA'))
    out = []
    for i in re.findall(r'SubResource\("(f\d+)"\)', block[block.rindex('"frames"'):]):
        x, y, w, h = (int(float(v)) for v in where[i].split(','))
        out.append(image[y:y + h:2, x:x + w:2])
    return out


def paint(art, color):
    out = art.copy()
    out[..., :3][art[..., 3] > 0] = color
    return out


def over(below, above):
    out = below.copy()
    solid = above[..., 3] > 0
    out[solid] = above[solid]
    return out


def shift(art, dx, dy=0):
    out = np.zeros_like(art)
    h, w = art.shape[:2]
    out[max(0, dy):h + min(0, dy), max(0, dx):w + min(0, dx)] = art[max(0, -dy):h + min(0, -dy), max(0, -dx):w + min(0, -dx)]
    return out


def tear(art, rng, reach, chance=.6):
    """Bands of rows slide sideways, up to `reach` pixels."""
    out, y = art.copy(), 0
    while y < len(art):
        tall = int(rng.integers(1, 6))
        if rng.random() < chance:
            out[y:y + tall] = shift(art[y:y + tall], int(rng.integers(-reach, reach + 1)))
        y += tall
    return out


def split(art, apart):
    """The colours come apart: cyan on one side, pink on the other."""
    return over(over(shift(paint(art, CYAN), -apart), shift(paint(art, PINK), apart)), art)


def crumble(art, rng, left, cell=(6, 3)):
    """Only the share `left` of the cells is still there."""
    h, w = art.shape[:2]
    keep = rng.random((h // cell[1] + 1, w // cell[0] + 1)) < left
    keep = np.kron(keep, np.ones((cell[1], cell[0]), bool))[:h, :w]
    out = art.copy()
    out[~keep] = 0
    return out


def hologram(art):
    """The drawing in glitch colours, by brightness."""
    light = art[..., :3].astype(float) @ (.3, .59, .11)
    out = art.copy()
    for low, color in ((0, INK), (45, DEEP), (80, TEAL), (125, CYAN), (185, PALE)):
        out[(art[..., 3] > 0) & (light >= low), :3] = color
    return out


def bits(art, rng, box, count):
    x0, y0, x1, y1 = box
    for _ in range(count):
        x, y, w = int(rng.integers(x0, x1)), int(rng.integers(y0, y1)), int(rng.integers(1, 5))
        art[y:y + 1 + (w < 3), x:x + w] = (*(CYAN, PALE, PINK, LIME)[int(rng.integers(4))], 255)
    return art


def horns(calm, horned):
    """What the horned drawing has and the plain one has not, above the brow."""
    different = (np.abs(horned.astype(int) - calm.astype(int)).sum(2) > 40) & (horned[..., 3] > 0)
    ys, xs = np.nonzero(horned[..., 3])
    r, g, b = (horned[..., i].astype(int) for i in range(3))
    bright = different & (np.maximum(g, b) > r + 25)
    bright[ys.min() + 21:] = False
    bright[:, :xs[ys < ys.min() + 8].min() - 1] = False              # leaves and moss on the back
    near = bright.copy()
    for a in (0, 1):
        for s in (-1, 1): near |= np.roll(bright, s, a)
    out = horned.copy()
    out[~(near & different)] = 0
    return out


def growing(horn, rng, count):
    ys, xs = np.nonzero(horn[..., 3])
    top, base, left, right = ys.min(), ys.max() + 1, xs.min(), xs.max()
    out = []
    for i in range(count):
        t = i / (count - 1)
        grown = np.clip((t - .22) / .63, 0, 1) ** .8
        now = horn.copy()
        now[:int(round(base - (base - top) * grown))] = 0
        if t < .92:
            now = split(tear(paint(now, PALE) if i % 3 == 1 else now, rng, int(2 + 5 * (1 - t))), 1 + (i % 2) * (t < .7))
        out.append(bits(now, rng, (left - 6, int(base - (base - top) * grown) - 7, right + 6, base - 1), 9 if t < .92 else 3))
    return out


def vanishing(bear, rng, count):
    out = []
    for i in range(count):
        t = (i + 1) / count
        now = hologram(bear) if i % 2 or t > .6 else bear
        now = crumble(split(tear(now, rng, int(2 + 20 * t), .5 + .5 * t), 1 + int(2 * t)), rng, 1 - t ** 1.6)
        out.append(bits(now, rng, (30, 25, 115, 90), int(4 + 8 * t)))
    return out


def forming(bear, rng, count):
    """The outline is there from the first frame: it is the warning."""
    solid = np.pad(bear[..., 3] > 0, 1)
    inside = solid[1:-1, 1:-1] & solid[:-2, 1:-1] & solid[2:, 1:-1] & solid[1:-1, :-2] & solid[1:-1, 2:]
    line = paint(bear, CYAN)
    line[inside] = 0
    out = []
    for i in range(count):
        t = i / (count - 1)
        body = crumble(hologram(bear), rng, .12 + .8 * t)
        now = over(body, paint(line, PALE) if i % 2 else line)
        now = split(tear(now, rng, int(9 - 7 * t), .55 - .3 * t), 1)
        out.append(bits(now, rng, (30, 35, 115, 92), int(8 - 4 * t)))
    return out


def crystal(art, base, tip, wide, colors, loose=False):
    """A six-sided crystal from base to tip: lit on the left, dark on the right, outlined. loose: pointed at both ends."""
    (bx, by), (tx, ty) = base, tip
    axis = np.array([tx - bx, ty - by], float)
    long = np.hypot(*axis)
    ys, xs = np.mgrid[:art.shape[0], :art.shape[1]]
    along = ((xs - bx) * axis[0] + (ys - by) * axis[1]) / long ** 2
    side = ((xs - bx) * -axis[1] + (ys - by) * axis[0]) / long
    half = wide * np.minimum(1, (1 - along) / .42)
    if loose: half = np.minimum(half, wide * np.maximum(.25, along / .22))
    body = (along >= 0) & (along <= 1) & (np.abs(side) <= half)
    rim = body.copy()
    for a in (0, 1):
        for s in (-1, 1): rim |= shift(body[..., None], *((0, s) if a == 0 else (s, 0)))[..., 0]
    art[rim] = (*INK, 255)
    dark, mid, light, white = colors
    lit = side * (1 if axis[1] < 0 else -1)
    art[body] = (*mid, 255)
    art[body & (lit > half * .3)] = (*dark, 255)
    art[body & (lit < -half * .1)] = (*light, 255)
    art[body & (lit < -half * .1) & (along > .62)] = (*white, 255)
    return art


def falling(colors, rng, count):
    out = []
    for i in range(count):
        art = crystal(np.zeros((32, 32, 4), np.uint8), (17, 5), (15, 30), 3.4, colors, True)
        crystal(art, (20, 17), (22, 7), 1.6, colors, True)       # a broken-off branch, like the horns
        art = tear(art, rng, 3 if i % 3 == 0 else 1, .5)
        if i % 3 == 0: art = split(art, 1)
        for k in range(4):                                       # crumbs left behind above it
            y = 7 - k * 2 - i % 2
            if y >= 0: art[y, int(rng.integers(12, 20)):][:int(rng.integers(1, 4))] = (*(colors[2], PALE, PINK)[k % 3], 255)
        out.append(art)
    return out


def running(rng, count):
    """Crystals breaking out of the ground, leaning the way they run (right). Row 31 is the ground."""
    out = []
    for i in range(count):
        beat = np.sin(2 * np.pi * i / count + np.array([0, 2.1, 4.2]))
        art = np.zeros((32, 40, 4), np.uint8)
        crystal(art, (11, 32), (13, 17 - 2 * beat[0]), 2.6, WARM)
        crystal(art, (28, 32), (35, 17 - 2 * beat[1]), 2.6, WARM)
        crystal(art, (19, 32), (24, 7 - 2 * beat[2]), 3.8, COLD)
        art = tear(art, rng, 2, .35)
        if i % 3 == 0: art = split(art, 1)
        out.append(bits(art, rng, (4, 12, 34, 30), 4))
    return out


def grains():
    art = np.zeros((9, 36, 4), np.uint8)
    for i, (w, h, color) in enumerate(((3, 3, CYAN), (7, 2, PINK), (2, 5, LIME), (5, 5, PALE))):
        x, y = i * 9 + (9 - w) // 2, (9 - h) // 2
        art[y - 1:y + h + 1, x - 1:x + w + 1] = (*INK, 255)
        art[y:y + h, x:x + w] = (*color, 255)
    art[3, 30:32] = art[5, 33:35] = (*CYAN, 255)
    return art


if __name__ == '__main__':
    project = Path(sys.argv[1])
    rng = np.random.default_rng(5)
    get = lambda horned, pose: frames(project, *(('bear_horned_moves', 'HornedBearFrames') if horned else ('bear_moves', 'BearFrames')), pose)
    write(project, 'bear_glitch', 'scenes/boss/BearGlitchFrames.tres', {
        'horns': (growing(horns(get(False, 'roar')[0], get(True, 'roar')[0]), rng, 14), 15, False),
        'vanish': (vanishing(get(True, 'roar')[0], rng, 8), 24, False),
        'form': (forming(get(True, 'slam')[-1], rng, 12), 17, False)}, 2, 6)
    write(project, 'glitch_fx', 'scenes/boss/GlitchFrames.tres', {
        'shard_cold': (falling(COLD, rng, 6), 14, True), 'shard_warm': (falling(WARM, rng, 6), 14, True)}, 1, 6)
    write(project, 'glitch_wave', 'scenes/boss/GlitchWaveFrames.tres', {'wave': (running(rng, 6), 14, True)}, 1, 6)
    Image.fromarray(grains(), 'RGBA').save(project / 'assets/sprites/boss/glitch_bits.png')
