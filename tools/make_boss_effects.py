"""
Pixel art of what the bosses throw: waves, geysers, beams, shots, rings, wind, flames, ice. Two art pixels are one pixel of the world
(ring: one). Writes effects.png and EffectFrames.tres. Animations ending in _body are grey and take their colour in the game.
Usage: python3 -I make_boss_effects.py <project> [preview.png]
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi
from sheet import pack

RAMP = {k: np.array([[int(h[i:i + 2], 16) for i in (0, 2, 4)] for h in v.split()], np.uint8) for k, v in dict(
    water='0b1440 14306e 1f5cb4 38a0e6 8fe0ff f4ffff', soul='170f46 32247e 5a48c8 8c86f4 c4ccff ffffff', fire='3a0b1c 7e1a1e cc3f1e f4842a ffcc58 fffbe0',
    dust='20182a 44333e 70564e 9c7e66 c8ac88 f2e2c4', grey='2c2c2c 585858 8c8c8c c4c4c4 ececec ffffff', ice='122448 2c5088 5c92c8 98cdee d2f2ff ffffff').items()}
TAU = 2 * np.pi


def noise(h, w, size, seed):
    """Soft noise from 0 to 1 that repeats at its borders."""
    a = ndi.gaussian_filter(np.random.default_rng(seed).normal(size=(h, w)), size, mode='wrap'); return (a - a.min()) / (a.max() - a.min())


def field(w, h): y, x = np.mgrid[:h, :w] + .5; return x - w / 2, y                                     # x from the middle, y from the top


def tones(level, ramp, inside=None):
    """Paint with the ramp where level is above 0; 1 is the brightest."""
    inside = level > 0 if inside is None else inside; out = np.zeros((*level.shape, 4), np.uint8)
    out[inside, :3] = RAMP[ramp][np.clip((level * 6).astype(int), 0, 5)][inside]; out[inside, 3] = 255; return out


def rimmed(a, colour):
    solid = a[..., 3] > 0; near = ndi.binary_dilation(solid) & ~solid; a[near] = (*colour, 255); return a


def drops(a, points, ramp):
    for x, y, r in points:
        yy, xx = np.mgrid[:a.shape[0], :a.shape[1]] + .5; d = np.hypot(xx - x, yy - y); a[d < r + 1] = (*RAMP[ramp][1], 255); a[d < r] = (*RAMP[ramp][4], 255); a[d < r * .4] = (*RAMP[ramp][5], 255)
    return a


def wave(ramp, i, n=8):
    """A breaker that runs to the right. Its foot is the lowest row."""
    w, h = 84, 60; t = TAU * i / n; k = 4; im = Image.new('L', (w * k, h * k)); s = lambda p: [(x * 2 * k + w * k / 2 - 6 * k, (h - 2 + y * 2) * k) for x, y in p]
    a, b = 1.2 * np.sin(t), 1.2 * np.cos(t); from make_core import curve
    top = [(-19, 0), (-13, -5 + a * .4), (-7, -12 + b * .5), (0, -20 + a), (7, -23.5 + a), (13, -21 + b), (15.5, -15 + b)]; under = [(12, -17.5 + b), (7, -17 + a), (4.5, -12), (5, -6), (9, -2), (14, 0)]
    ImageDraw.Draw(im).polygon(s(np.concatenate([curve(top), curve(under)])), fill=255); solid = np.array(im.resize((w, h), Image.BOX)) > 127
    x, y = field(w, h); deep = ndi.distance_transform_edt(np.pad(solid, ((0, 1), (0, 0)), 'edge'))[:h]; flow = noise(64, 64, 2.2, 3); u = ((x * .55 + y * .9).astype(int) + i * 8) % 64; v = ((x * .8 - y * .5) * .8).astype(int) % 64
    level = .82 - np.minimum(deep, 13) * .045 - (y / h) * .16 + (flow[v, u] - .5) * .62; level = np.where(deep < 1.6, .95, level); level = np.where((deep < 3.4) & (y < h * .6), np.maximum(level, .72), level)
    out = rimmed(tones(np.clip(level, .02, .99), ramp, solid), RAMP[ramp][0]); r = np.random.default_rng(11)
    return drops(out, [(w / 2 - 6 + 2 * (q[0] * 34 - 14) - 14 * ((i / n + q[2]) % 1), h - 34 - 20 * np.sin(((i / n + q[2]) % 1) * np.pi) - q[1] * 6, 1 + 1.4 * q[1]) for q in r.random((8, 3))], ramp)


def boil(ramp, i, n=12):
    """The ground stirs before a geyser. Grows from first to last."""
    w, h = 72, 36; t = (i + 1) / n; x, y = field(w, h); up = h - 2 - y; f = noise(48, 48, 2, 5); flow = f[(y + i * 5).astype(int) % 48, (x + 40).astype(int) % 48]
    half = 10 + 17 * t; mound = (2 + 9 * t ** 1.5) * np.clip(1 - (x / half) ** 2, 0, 1) + (flow - .45) * 11 * t * (np.abs(x) < half); solid = (up >= 0) & (up < mound)
    out = rimmed(tones(np.clip(.35 + .6 * up / np.maximum(mound, 1) + (flow - .5) * .5, .05, .99), ramp, solid), RAMP[ramp][0])
    rough = 2.2 * np.sin(x * .55) + 1.3 * np.sin(x * 1.27 + 1); line = (np.abs(y - (h - 4) - rough * .5) < 1.3 * (1 - (x / 30) ** 2) + .4) & (np.abs(x) < 9 + 20 * t); out[line] = (*((255, 236, 240) if i % 2 else (255, 96, 120)), 255)
    r = np.random.default_rng(6); return drops(out, [(w / 2 + (q[0] - .5) * 2 * half, h - 5 - 26 * t * ((i / 6 + q[1]) % 1), .8 + 1.5 * q[2]) for q in r.random((int(3 + 7 * t), 3))], ramp)


def geyser(ramp, i, n=14):
    """The column bursts, stands and falls apart. The first 9 frames hurt."""
    w, h = 104, 212; x, y = field(w, h); up = h - 2 - y; t = i / n; tall = 168 * [.55, .95, 1.08, 1.04, 1, 1.02, 1, .99, .97, .86, .7, .5, .3, .14][i]; thin = [1, 1, 1, 1, 1, 1, 1, 1, .96, .85, .7, .55, .4, .3][i]
    f, g = noise(64, 64, (6, 1.6), 7), noise(64, 64, 2.4, 8); stream = f[(y + i * 21).astype(int) % 64, (x + 64).astype(int) % 64]; rough = g[(y + i * 17).astype(int) % 64, (x * .8 + 64).astype(int) % 64]
    r = np.clip(up / tall, 0, 1); half = (17 + 6 * np.exp(-up / 9.) * 1.6 + 13 * np.clip((r - .74) / .26, 0, 1) ** 1.5 + (rough - .5) * 9) * thin; head = tall - (x / 26.) ** 2 * 20 + (rough - .5) * 26
    solid = (up >= 0) & (up < head) & (np.abs(x) < half); edge = np.abs(x) / np.maximum(half, 1); level = .95 - edge ** 1.6 * .62 + (stream - .5) * .95 + .12 * np.clip((r - .8) * 5, 0, 1); level = np.where(edge > .86, .42, level)
    if i > 9: solid &= rough > (i - 9) * .1 + .12
    lab, m = ndi.label(solid); size = ndi.sum(solid, lab, range(m + 1)); solid &= size[lab] > 6
    out = rimmed(tones(np.clip(level, .08, .99), ramp, solid), RAMP[ramp][0]); q = np.random.default_rng(9).random((16, 4)); s = i / n
    out = drops(out, [(w / 2 + (a - .5) * 2 * (16 + 34 * s), h - 6 - min(tall, 176) * (.8 + .22 * b) + 150 * max(0, s * (.6 + c) - .25) ** 1.4, 1 + 2 * d * (1 - s)) for a, b, c, d in q], ramp)
    return drops(out, [(w / 2 + (1 if a > .5 else -1) * (14 + 60 * s * (.4 + b)), h - 4 - 60 * np.sin(np.pi * min(1, s * 1.5 + .05)) * (.3 + c * .7), 1 + 1.8 * d) for a, b, c, d in q[:10] if s < .62], ramp)


def beam(ramp, i, n=6):
    """A piece of the ray, 96 long, that joins itself. The middle rows are the hot core."""
    w, h = 96, 56; y, x = np.mgrid[:h, :w] + .5; y -= h / 2; f, g = noise(48, w, (1.4, 6), 2), noise(48, w, (2, 5), 4); s = i * w // n; a = f[(y + 28).astype(int) % 48, (x - s).astype(int) % w]; b = g[(y + 28).astype(int) % 48, (x - 2 * s).astype(int) % w]
    half = 15 + 1.5 * np.sin(TAU * (x / w * 2 - i / n * 2)) + (b - .5) * 11; edge = np.abs(y) / half; level = 1.12 - edge ** 1.5 * .95 + (a - .5) * .55; out = tones(np.clip(level, .05, .99), ramp, edge < 1); wisp = (edge >= 1) & (edge < 1.7) & (a > .62)
    out[wisp] = (*RAMP[ramp][2], 255); return out


def flash(ramp, i, n=4, r=44):
    """Where the ray leaves the eye."""
    w = 2 * r + 8; x, y = field(w, w); y -= w / 2; a = np.arctan2(y, x); d = np.hypot(x, y); spin = i * .7; far = r * (.42 + .2 * np.abs(np.cos(a * 4 + spin)) ** 6 + .32 * np.abs(np.cos(a * 2.5 - spin)) ** 10 + .05 * (i % 2))
    return tones(np.clip(1.25 - d / far * 1.15, .1, .99), ramp, d < far)


def charge(ramp, i, n=8):
    """Light gathers in the eye."""
    w = 72; x, y = field(w, w); y -= w / 2; d = np.hypot(x, y); r = 7 + 2.4 * np.sin(TAU * i / n); a = np.arctan2(y, x); out = tones(np.clip(1.3 - d / r, .1, .99), ramp, d < r)
    for k in range(9):
        t = (i / n + k * .37) % 1; far = 33 * (1 - t) + 5; b = k * 2.4 + t * .9; line = (np.abs(np.angle(np.exp(1j * (a - b)))) * d < 1.1) & (d > far) & (d < far + 7 * (1 - t) + 2); out[line] = (*RAMP[ramp][5 if t > .6 else 4], 255)
    return out


def splashdown(ramp, i, n=6):
    """The ray eats into the floor."""
    w, h = 120, 60; x, y = field(w, h); up = h - 2 - y; f = noise(64, 64, 2.2, 12); a = f[(y + i * 9).astype(int) % 64, (np.abs(x) - i * 11).astype(int) % 64]; tall = 34 * np.exp(-np.abs(x) / 15) + 13 * np.exp(-((np.abs(x) - 38) / 13) ** 2) + (a - .45) * 26 * np.exp(-(x / 44) ** 2)
    out = rimmed(tones(np.clip(1.05 - up / np.maximum(tall, 1) * .7 - np.abs(x) / 110 + (a - .5) * .5, .05, .99), ramp, (up >= 0) & (up < tall)), RAMP[ramp][0]); q = np.random.default_rng(3).random((9, 3)); g = lambda c: (i / n + c) % 1
    return drops(out, [(w / 2 + (a_ - .5) * 2 * (12 + 46 * g(c)), h - 5 - 46 * np.sin(np.pi * g(c)) * (.4 + .6 * b), 1.4) for a_, b, c in q], ramp)


def shot(i, light, n=6):
    """A drop that flies to the right, round in front, torn behind. light: only the gleam on it."""
    w, h = 72, 32; x, y = field(w, h); x -= 14; y -= h / 2; f = noise(48, 48, 1.8, 15); a = f[(y + 20).astype(int) % 48, (x + i * 8).astype(int) % 48]
    back = np.clip(-x / 40, 0, 1); half = np.where(x > 0, np.sqrt(np.maximum(121 - x * x, 0)), 11 * (1 - back) ** .8 + (a - .5) * 13 * back ** .6 * (1 - back)); solid = np.abs(y) < half
    if light:
        out = np.zeros((h, w, 4), np.uint8); out[(np.hypot((x - 1) * .8, y + 4) < 3.4) | ((np.abs(y + 6.4 - .004 * (x + 6) ** 2) < 1) & (x < -2) & (x > -18))] = 255; return out
    level = .62 - (y / 11) * .3 - np.hypot(x, y) / 60 + (a - .5) * .5; level = np.where(np.hypot(x - 2, y - 2) < 5, level + .16, level); return rimmed(tones(np.clip(level, .05, .8), 'grey', solid), (36, 36, 36))


def burst(i, n=6):
    """A drop breaks on something. The foot of the splash is the middle of the picture."""
    w = 72; x, y = field(w, w); y -= w / 2; t = (i + .6) / n; a = np.arctan2(y, x); d = np.hypot(x, y); far = 30 * t ** .5 * (.62 + .38 * np.abs(np.cos(a * 3.5 + 1)) ** 2); inner = far * np.clip(t * 1.25 - .1, 0, .96)
    out = rimmed(tones(np.clip(1 - (d - inner) / np.maximum(far - inner, 1) * .7, .1, .99), 'grey', (d < far) & (d >= inner)), (36, 36, 36)); q = np.random.default_rng(8).random((8, 2)); return drops(out, [(36 + np.cos(b * TAU) * 34 * t ** .6, 36 + np.sin(b * TAU) * 34 * t ** .6 + 8 * t * t, 2.6 * (1 - t) + .4) for b, _ in q], 'grey')


def ring(i, n=11):
    """A ring of force. One pixel is one pixel of the world; it ends 170 wide."""
    w = 348; x, y = field(w, w); y -= w / 2; t = (i + 1) / n; r = 168 * (1 - (1 - t) ** 3); d, a = np.hypot(x, y), np.arctan2(y, x); f = noise(24, 360, (2, 7), 21); b = f[(d * .3).astype(int) % 24, (np.degrees(a) + 180 + i * 5).astype(int) % 360]
    thick = 15 * (1 - t) ** .8 + 1.5; off = d - r + (b - .5) * 12; level = 1 - np.abs(off + thick * .3) / thick; solid = (np.abs(off) < thick * .6) & (b > t * 1.05 - .42); out = tones(np.clip(level * 1.1, .3, .99), 'grey', solid)
    if i < 3: out[d < (26, 13, 5)[i] + (52, 74, 60)[i] * np.abs(np.cos(a * 4 + .4)) ** 40] = 255
    return out


def ram(i, n=6):
    """Wind parted by a charging shoulder; its foremost point is at the right border."""
    w, h = 80, 112; x, y = field(w, h); y -= h / 2; back = 38 - x; f = noise(48, 64, (1, 5), 30); a = f[(y + 56).astype(int) % 48, (x + i * 64 // n * -1).astype(int) % 64]; edge = np.abs(y) / 54; curve_ = 44 * edge ** 2
    out = np.zeros((h, w, 4), np.uint8)
    for far, thick, tone in ((26, 3.2, 2), (13, 4, 3), (0, 6.5, 5)):
        size = 1 - far / 70; e = np.abs(y) / (54 * size); off = back - far - 44 * size * e ** 2; solid = (e < 1) & (off > 0) & (off < thick * (1 - e ** 1.5) + 1.2) & (a > .25 + e * .3 - (far == 0) * .2); out[solid] = (*RAMP['grey'][tone], 255)
    streak = (back > curve_ + 6) & (edge < .95) & (a > .8); out[streak & (out[..., 3] == 0)] = (*RAMP['grey'][2], 255); return out


def steam(i, n=8):
    """Hot water rushing up, 64 high, joins itself above and below."""
    w, h = 72, 64; x, y = field(w, h); f, g = noise(h, 96, (5, 2.4), 41), noise(h, 96, 2.6, 42); s = i * h // n; a = f[(y + s).astype(int) % h, (x + 40).astype(int)]; b = g[(y + 2 * s).astype(int) % h, (x + 40).astype(int)]
    half = 31 + (b - .5) * 9; edge = np.abs(x) / half; level = .74 - edge ** 3 * .4 + (a - .5) * .9; out = tones(np.clip(level, .1, .99), 'fire', edge < 1); out[edge < 1, 3] = 235
    for q in np.random.default_rng(43).random((11, 3)):
        cx, cy, r = (q[0] - .5) * 50, (q[1] * h - s * (1 + (q[2] > .5))) % h, 2 + q[2] * 3.4
        for wrap in (-h, 0, h): d = np.hypot(x - cx, y - cy - wrap); out[(d < r) & (d > r - 1.3)] = (255, 252, 236, 255); out[np.hypot(x - cx + r * .35, y - cy - wrap + r * .35) < 1] = 255
    return out


def simmer(i, n=8):
    """A few bubbles that show where the column will rise. Joins itself above and below."""
    w, h = 72, 64; x, y = field(w, h); out = np.zeros((h, w, 4), np.uint8)
    for k, q in enumerate(np.random.default_rng(47).random((9, 3))):
        cx, cy, r = (q[0] - .5) * 60 + 2 * np.sin(TAU * i / n + k), (q[1] * h - i * h / n) % h, 1.4 + q[2] * 2.6
        for wrap in (-h, 0, h): d = np.hypot(x - cx, y - cy - wrap); out[(d < r + .8) & (d >= r - .6)] = (255, 122, 110, 255); out[np.hypot(x - cx + r * .4, y - cy - wrap + r * .4) < .8] = 255
    return out


def whirl(i, n=10):
    """A low whirlwind full of snow."""
    w, h = 92, 100; x, y = field(w, h); up = h - 2 - y; r = up / (h - 8); out = np.zeros((h, w, 4), np.uint8); f = noise(48, 90, (1.2, 6), 51); lean = 5 * np.sin(TAU * i / n - r * 3.5); half = (7 + 30 * np.clip(r, 0, 1) ** .8) * (1 + .06 * np.sin(up * .9)); u = (x - lean) / half; ok = (np.abs(u) < 1) & (up >= 0) & (r < .98)
    front = np.arcsin(np.clip(u, -1, 1)); a = f[(up * .9).astype(int) % 48, (front * 28 + up * .7 - i * 90 / n + 90).astype(int) % 90]; b = f[(up * .9 + 20).astype(int) % 48, (-front * 28 + up * .7 - i * 90 / n + 200).astype(int) % 90]
    level = np.where(a > .5, .45 + a * .6, .1 + b * .5) - np.abs(u) ** 4 * .2; solid = ok & ((a > .42) | (b > .5)); out = rimmed(tones(np.clip(level, .05, .99), 'ice', solid), RAMP['ice'][0])
    q = np.random.default_rng(52).random((14, 3)); return drops(out, [(w / 2 + np.sin(TAU * (i / n + a_) ) * (12 + 30 * b), h - 6 - (h - 14) * ((b + (i / n) * (1 if c > .5 else 0)) % 1), .7 + 1.3 * c) for a_, b, c in q], 'ice')


def ember(i, n=8):
    """A lump of fire flying to the right."""
    w, h = 88, 44; x, y = field(w, h); x -= 20; y -= h / 2; f = noise(48, 64, (1.6, 3), 61); a = f[(y + 24).astype(int) % 48, (x + i * 8).astype(int) % 64]; back = np.clip(-x / 56, 0, 1); half = np.where(x > 0, np.sqrt(np.maximum(196 - x * x, 0)), 14 * (1 - back) + (a - .42) * 20 * back ** .5 * (1 - back) ** .4)
    out = rimmed(tones(np.clip(1.15 - np.hypot(np.maximum(x, x * .35), y) / 18 + (a - .5) * .5, .1, .99), 'fire', np.abs(y) < half), RAMP['fire'][0]); rock = np.hypot(x - 2, y) + (noise(h, w, 1.6, 62) - .5) * 5 < 7.5; out[rock & (noise(h, w, 1.1, 63) > .42)] = (*RAMP['fire'][0], 255); return out


def wisp(i, n=5):
    """One tongue of soul fire, from its birth to its end."""
    w, h = 24, 36; x, y = field(w, h); t = i / (n - 1); up = h - 4 - y; tall = [16, 28, 26, 18, 8][i]; r = up / tall; half = [7, 8, 6, 4, 2][i] * np.clip(1.25 * np.sqrt(np.clip(r + .12, 0, 1)) * (1 - np.clip(r, 0, 1) ** 1.4), 0, 1); bow = 2.4 * np.sin(r * 3 + i * 1.7) * r
    return tones(np.clip(1.15 - np.abs(x - bow) / np.maximum(half, .5) * .6 - r * .35 - t * .35, .2, .99), 'water', (np.abs(x - bow) < half) & (up > -3))


def chain(kind):
    w, h = 22, 14; im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); c = lambda t: (*t, 255)
    if kind: d.rounded_rectangle((3, 3, 18, 10), 3, fill=c((22, 16, 34))); d.rounded_rectangle((4, 4, 17, 9), 2, fill=c((112, 98, 116))); d.line((5, 5, 15, 5), fill=c((206, 196, 200))); d.line((6, 8, 16, 8), fill=c((66, 54, 80)))
    else: d.rounded_rectangle((0, 0, 21, 13), 6, fill=c((22, 16, 34))); d.rounded_rectangle((1, 1, 20, 12), 5, fill=c((132, 118, 132))); d.rounded_rectangle((5, 4, 16, 9), 2, fill=c((22, 16, 34))); d.rectangle((6, 5, 15, 8), fill=(0, 0, 0, 0)); d.line((4, 2, 16, 2), fill=c((226, 216, 216))); d.line((5, 11, 17, 11), fill=c((78, 64, 92)))
    return np.array(im)


def spark(i, n=6):
    """Light and dust on the crest of the running chain."""
    w = 80; x, y = field(w, w); y -= w / 2; out = np.zeros((w, w, 4), np.uint8)
    for k, q in enumerate(np.random.default_rng(71).random((13, 3))):
        t = (i / n + q[0]) % 1; a = -np.pi * (.08 + .84 * q[1]); at = np.array((np.cos(a), np.sin(a))) * (10 + 28 * t); end = at * (1 - .28 * (1 - t)); u = np.clip(((x - end[0]) * (at - end)[0] + (y - end[1]) * (at - end)[1]) / max(((at - end) ** 2).sum(), 1), 0, 1); d = np.hypot(x - end[0] - u * (at - end)[0], y - end[1] - u * (at - end)[1]); out[d < 1.7 * (1 - t) + .4] = (*RAMP['ice'][5 if t < .4 else 4 if t < .7 else 3], 255)
    return out


def iceberg():
    w = 84; x, y = field(w, w); y -= w / 2; a = np.arctan2(y, x); points = np.array([(np.cos(b) * r, np.sin(b) * r) for b, r in zip(np.linspace(0, TAU, 11)[:-1] + .2, (38, 34, 39, 35, 38, 33, 39, 36, 34, 38))]); im = Image.new('L', (w, w)); ImageDraw.Draw(im).polygon([tuple(p + w / 2) for p in points], fill=255); solid = np.array(im) > 0
    seeds = np.array([(-16, -18), (8, -22), (22, -4), (-24, 6), (-2, 0), (14, 18), (-10, 22), (26, 16)], float); d = np.hypot(x[..., None] - seeds[:, 0], y[..., None] - seeds[:, 1]); o = np.sort(d, 2); near = d.argmin(2); tone = np.array((.78, .9, .62, .6, .74, .44, .36, .5))[near] + (noise(w, w, 3, 81) - .5) * .12
    tone = np.where(o[..., 1] - o[..., 0] < 1.6, .95, tone); tone = np.where((np.abs(x + y + 14) < 3) | (np.abs(x + y + 5) < 1), np.minimum(tone + .22, .99), tone); return rimmed(tones(np.clip(tone, .05, .99), 'ice', solid), RAMP['ice'][0])


def everything():
    out = {f'wave_{r}': ([wave(r, i) for i in range(8)], 14, True) for r in ('water', 'soul', 'fire', 'dust')}
    out['boil'] = [boil('soul', i) for i in range(12)], 20, False; out['geyser'] = [geyser('soul', i) for i in range(14)], 25, False
    for r, name in (('water', 'beam'), ('fire', 'jet')):
        out[name] = [beam(r, i) for i in range(6)], 24, True; out[name + '_flash'] = [flash(r, i) for i in range(4)], 20, True; out[name + '_charge'] = [charge(r, i) for i in range(8)], 16, True; out[name + '_floor'] = [splashdown(r, i) for i in range(6)], 20, True
    out['shot_body'] = [shot(i, False) for i in range(6)], 14, True; out['shot_gleam'] = [shot(i, True) for i in range(1)], 14, True; out['burst_body'] = [burst(i) for i in range(6)], 20, False
    out['ring_body'] = [ring(i) for i in range(11)], 20, False; out['ram_body'] = [ram(i) for i in range(6)], 24, True; out['steam'] = [steam(i) for i in range(8)], 20, True; out['simmer'] = [simmer(i) for i in range(8)], 12, True
    out['whirl'] = [whirl(i) for i in range(10)], 20, True; out['ember'] = [ember(i) for i in range(8)], 18, True; out['chain'] = [chain(0), chain(1)], 1, False; out['spark'] = [spark(i) for i in range(6)], 18, True; out['iceberg'] = [iceberg()], 1, False
    return out


if __name__ == '__main__':
    project = Path(sys.argv[1]); art = everything()
    if len(sys.argv) > 2:
        S = Image.new('RGBA', (2000, 1500), (62, 72, 104, 255)); x = y = row = 0
        for name, (frames, _, _) in art.items():
            pick = frames if len(frames) < 7 else frames[::3 if frames[0].shape[1] > 200 else 2]
            for f in pick:
                im = Image.fromarray(f)
                if x + im.width > 2000: x, y, row = 0, y + row + 4, 0
                S.alpha_composite(im, (x, y)); x += im.width + 4; row = max(row, im.height)
        S.convert('RGB').save(sys.argv[2]); sys.exit()
    wisps = np.concatenate([wisp(i) for i in range(5)], 1); Image.fromarray(wisps).save(project / 'assets/sprites/boss/soul_wisp.png')
    frames, spans = [], []
    for name, (pictures, fps, loop) in art.items(): spans.append((name, len(frames), len(pictures), fps, loop)); frames += pictures
    pack(project, 'assets/sprites/boss/effects.png', 'scenes/boss/EffectFrames.tres', frames, spans, 2048, ('beam', 'jet', 'steam', 'simmer'))
