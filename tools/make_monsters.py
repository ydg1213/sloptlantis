"""
Draws the 24 monsters of zones 2 to 5 and writes their pictures and animations.
Usage: python3 -I make_monsters.py <project_dir> [--preview <png>] [names ...]
Writes assets/sprites/creatures/<Name>.png (rows: move, warn, attack) and scenes/enemies/frames/<Name>.tres.
Every monster is a function f(p, mode, t): p is the pen (origin in the middle of the body, y down, x towards the front),
mode is move / warn / attack and t runs from 0 to 1 through the animation. Loops must match at t = 0 and 1.
"""
import sys
from math import sin, cos, pi, tau, hypot
from multiprocessing import Pool
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
from PIL import Image, ImageDraw
import pixelkit as pk
from pixelkit import Art, RAMPS, LINE, ZOOM
from make_enemies import MONSTERS

pk.BIG = 4
FRAMES = {'move': (8, 10, True), 'warn': (4, 12, False), 'attack': (6, 16, True)}        # count, frames per second, loop
WHITE, INK = (255, 255, 255), (30, 20, 50)


def ramp(name, text): RAMPS[name] = np.array([[int(h[i:i + 2], 16) for i in (0, 2, 4)] for h in text.split()])


for _n, _t in {
    'rust': '5a1f1a 8e3a22 c05a30 e08848 f4b878 ffe6b8', 'plank': '3a2220 5c3828 845434 a87446 cc9a60 ecc890', 'black': '14121f 241f34 3a3450 5a5474 8a86a4 c4c2d8',
    'gull': '6a7290 98a2bc c4cedc e6ecf2 fafcff ffffff', 'beak': '8a3a10 c46a18 f09a28 ffc850 ffe898 fffbe0', 'spook': '24505a 3a7e84 5cb0a8 8cd8c6 c2f2e0 f4fff8',
    'puff': '7a4a12 b87a1c e8b030 fcd458 ffec98 fffbe0', 'cream': '8a6a5a b89880 dcc4a4 f4e4c4 fff6e0 ffffff', 'octo': '4a1840 7a2a58 b04472 d86c8e f49cae ffd4d4',
    'shark': '1e2c4a 324a72 4c6e9a 7296bc a2c0da d8eaf6', 'lava': '7a1408 c03010 f06818 ffa82c ffdc60 fffbc8', 'rock': '1e1822 342a34 50424c 705e66 988488 c8b8b4',
    'ember': '3a1020 641a2c 942c34 c84a3c f07c4c ffbc84', 'worm': '701024 a81c34 dc3844 fa6a5e ffa48c ffe0cc', 'tube': '5a4a50 88767a b8a8a0 dcd0c0 f4ecdc ffffff',
    'shrimp': '8a2c30 c4503f f08058 ffac84 ffd4b4 fff4e4', 'sulfur': '6a5a10 a08c1c d4c034 f0e060 faf49c fffee0', 'pengu': '10183a 1e2c58 324678 50689c 809ac4 c0d4ec',
    'ice': '2c5a94 4c8cc8 78bce6 aae0f8 dcf6ff ffffff', 'hide': '3a2024 5e3632 865246 aa7460 cc9c84 ecccb4', 'squid': '34407c 5464ac 8094d4 acbef0 d4e0fc ffffff',
    'whale': '26406c 3e6296 6088ba 8cb0d6 bcd6ec eef8ff', 'stone': '282640 423f60 625f84 8886a8 b2b2cc e0e2f0', 'moss': '183c38 24604e 3a8a62 62b47a 98dc98 d8f8c8',
    'scorp': '2c1444 4c226c 743a98 9e5cc0 c88ee0 f0ccfa', 'deep': '10122e 1e2350 323a74 4e5a98 7a88c0 b4c2e4', 'abyss': '2a145e 4a2694 7240c8 9e68ea cca0fc f4dcff',
    'lancer': '103828 1c5c40 30865a 54ae78 8cd4a0 ccf4cc', 'flame': 'b04010 e87820 ffb030 ffdc60 fff4b0 ffffff', 'cyan': '0c5a78 1490b0 30c8dc 7cf0f0 c8fffc ffffff'}.items(): ramp(_n, _t)


class Pen:
    """Draws on an Art in body coordinates, moved by (dx, dy) and turned by `turn` radians round the middle."""
    def __init__(self, hw, hh, floor=None):
        self.c = Art(hw * 2, hh * 2); self.ox, self.oy = hw, hh; self.dx = self.dy = self.turn = 0.; self.floor = floor
        self.sx = self.sy = 1.

    def at(self, x, y):
        x, y = x * self.sx, y * self.sy; s, k = sin(self.turn), cos(self.turn)
        return self.ox + self.dx + x * k - y * s, self.oy + self.dy + x * s + y * k

    # masks
    def e(self, x, y, rx, ry, turn=0.):
        s, k = sin(turn), cos(turn)
        return self.c.poly(*[self.at(x + rx * cos(a) * k - ry * sin(a) * s, y + rx * cos(a) * s + ry * sin(a) * k) for a in np.linspace(0, tau, 40, endpoint=False)])

    def p(self, *pts): return self.c.poly(*[self.at(*q) for q in pts])

    def blob(self, *pts): return self.p(*smooth(pts, True))

    def tube(self, widths, *pts):
        """A smooth limb through pts; widths = its thickness at the start and at the end (or more places between)."""
        q = smooth(pts, False, 10); w = np.interp(np.linspace(0, 1, len(q)), np.linspace(0, 1, len(widths)), widths)
        def draw(d, s):
            for (x, y), r in zip(q, w / 2):
                X, Y = self.at(x, y); d.ellipse([(X - r) * s, (Y - r) * s, (X + r) * s, (Y + r) * s], fill=255)
        return self.c.mask(draw)

    # paint
    def solid(self, m, name, round_=4., lift=0., rim=True): self.c.solid(m, name, round_, lift, rim)

    def flat(self, m, colour): self.c.flat(m, RAMPS[colour[0]][colour[1]] if isinstance(colour[0], str) else colour)

    def on(self, base, m, colour): self.flat(base & m, colour)

    def eye(self, x, y, r=1.7, tall=1.35, look=.3, angry=False):
        self.flat(self.e(x, y, r, r * tall), INK); X, Y = self.at(x - .35 * r, y - .6 * r * tall); self.c.dot(X, Y)
        if angry: self.flat(self.tube((1.1, 1.1), (x - r * 1.5, y - r * tall * 1.6), (x + r * 1.4, y - r * tall * .75)), INK)

    def glow_eye(self, x, y, r=1.6, name='cyan'): self.flat(self.e(x, y, r + .8, r + .8), (name, 2)); self.flat(self.e(x, y, r, r), (name, 4))

    def legs(self, spots, t, name, length, stride=4., lift=4., width=(3.4, 2.4), dark=0., foot=None, gait=(0, .5)):
        """Walking legs from hips (x, y) down to the floor. gait: where in the step each leg is."""
        for i, (x, y) in enumerate(spots):
            a = tau * (t + gait[i % len(gait)]); fx, fy = x + stride * cos(a), self.floor - self.dy - 1.2 - max(0, sin(a)) * lift
            m = self.tube(width, (x, y), ((x + fx) / 2 + 1.5, (y + fy) / 2), (fx, fy)); self.solid(m, name, 2, dark)
            if foot: self.solid(self.e(fx + 1, fy, 2.6, 1.6), foot, 2, dark)


def smooth(pts, closed, n=6):
    P = np.array(pts, float)
    if len(P) == 2: return [tuple(P[0] + (P[1] - P[0]) * k) for k in np.linspace(0, 1, 24)]
    Q = np.vstack([P[-1:], P, P[:2]]) if closed else np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]])
    out = []
    for i in range(1, len(Q) - 2):
        a, b, c, d = Q[i - 1:i + 3]
        for k in np.linspace(0, 1, n, endpoint=False): out.append(tuple(.5 * (2 * b + (c - a) * k + (2 * a - 5 * b + 4 * c - d) * k * k + (3 * b - a - 3 * c + d) * k ** 3)))
    return out if closed else out + [tuple(P[-1])]


def W(t, off=0., n=1): return sin(tau * (n * t + off))


# ================ zone 2, shipwreck coast ================
def HermitPirate(p, m, t):
    p.dy = -abs(W(t)) * 1.2
    p.legs([(4, 8), (11, 8), (17, 8)], t + .5, 'rust', 8, 3, 3, dark=-1, gait=(0, .33, .66))
    p.solid(p.blob((2, 2), (12, -1), (20, 3), (20, 10), (10, 13), (1, 11)), 'rust', 5)
    b = p.blob((-23, -4), (-19, -17), (-4, -20), (6, -14), (8, 2), (4, 13), (-10, 15), (-21, 9)); p.solid(b, 'plank', 9, -.1)      # a barrel for a shell
    for x in (-15, -8, -1): p.on(b, p.tube((1, 1), (x - 2, -20), (x - 4, -2), (x - 1, 16)), ('plank', 1))
    for x in (-19, 1): p.solid(b & p.tube((3.4, 3.4), (x, -20), (x - 3, -2), (x + 1, 16)), 'gold', 2, .1, False)
    p.solid(p.e(-9, -3, 4.6, 4.4), 'bone', 4, .3); p.flat(p.e(-10.8, -3.6, 1.2, 1.4) | p.e(-7.2, -3.6, 1.2, 1.4), INK); p.solid(p.p((-11, 0), (-7, 0), (-7.6, 3), (-10.4, 3)), 'bone', 2, .3, False)
    p.legs([(7, 10), (13, 10), (18, 9)], t, 'rust', 8, 3, 3, gait=(0, .33, .66))
    for x, s in ((12, 0), (17, .2)):
        y = -6 + W(t, s) * .7; p.solid(p.tube((2, 2), (x, 2), (x + 1, y + 2)), 'rust', 1.5); p.solid(p.e(x + 1.2, y, 2.4, 2.8), 'gull', 2, .5); p.flat(p.e(x + 2, y + .2, 1.1, 1.6), INK)
    p.solid(p.blob((6, -8), (9, -14), (15, -17), (21, -13), (24, -8), (15, -10)), 'black', 4, .2); p.flat(p.e(15, -12.5, 1.6, 1.4), WHITE)       # the hat
    c = 9 + W(t, .25) * 1.2; p.solid(p.blob((17, c - 2), (22, c - 5), (27, c - 3), (24, c), (27, c + 2), (21, c + 3)), 'rust', 3, .4)


def Gull(p, m, t):
    f = W(t) if m == 'move' else (-1 + .3 * t if m == 'warn' else .25 * W(t)); p.dy = f * 2 if m == 'move' else 0
    if m == 'attack': p.turn = .12
    p.solid(p.blob((-11, -1), (-20, -4), (-22, 0), (-19, 3), (-11, 3)), 'gull', 3, -1)
    def wing(x, dark, big):
        if m == 'attack': q = [(x + 4, -2), (x - 4, -9), (x - 18, -13 + f * 2), (x - 12, -6), (x - 6, 1)]
        else: q = [(x + 5, -2), (x + 3, -8 + f * 10), (x - 7, -6 + f * 19), (x - 13, -3 + f * 21), (x - 9, 1 + f * 8), (x - 6, 1)]
        w = p.blob(*q); p.solid(w, 'gull', 3, dark); tip = p.e(q[-3][0] if m != 'attack' else x - 18, q[-3][1] if m != 'attack' else -12, 6, 5); p.on(w, tip, ('black', 2 if dark > -.8 else 1))
    wing(4, -1.3, 1)
    p.solid(p.blob((-12, 0), (-4, -6), (8, -6), (15, -1), (10, 6), (-3, 7)), 'gull', 6, .1)
    p.solid(p.e(14, -5, 6, 5.6), 'gull', 5, .3)
    o = 1.6 if m != 'move' else 0
    p.solid(p.p((18, -7 - o * .4), (27, -5 - o * .6), (26, -2.6 - o * .4), (18, -3.4)), 'beak', 2, .3)
    if o: p.solid(p.p((18, -3), (25, 0), (18, -.6)), 'beak', 1.5, -.6)
    p.flat(p.tube((1.2, 1.2), (9, -9), (19, -5.6)), INK); p.flat(p.e(15.6, -6, 2.3, 2.2), INK)                 # eye patch
    p.flat(p.tube((1.4, 1.4), (-1, 6), (-6, 9), (-9, 8.5)), ('beak', 2)); wing(1, .3, 1)


def GhostSailor(p, m, t):
    p.dy = W(t) * 1.6
    e = [(x, 22 + 3.4 * W(t, x / 17) - (abs(x) * .22)) for x in (15, 9.5, 4, -2, -8, -14)]
    hem = [(q[0], q[1] - (5 if i % 2 else 0)) for i, q in enumerate(e)]
    p.solid(p.tube((5, 3.4), (-9, 3), (-15, 8 + W(t) * 2), (-17, 13 + W(t, .1) * 2)), 'spook', 3, -.8)
    b = p.blob((-13, -2), (-12, -13), (-1, -18), (11, -13), (14, -1), *hem); p.solid(b, 'spook', 9, .2)
    p.solid(b & p.blob((-13, 1), (0, 5), (14, 0), (13, 5), (4, 9), (2, 15), (-2, 9), (-13, 6)), 'navy', 3, .3); p.solid(p.e(2, 7, 2, 2), 'gold', 2, .5)
    p.flat(p.e(3, -5, 2.4, 3.4) | p.e(10, -5, 2.1, 3.2), INK); p.c.dot(*p.at(3, -6.4)); p.c.dot(*p.at(9.8, -6.4)); p.flat(p.e(7, 1.6, 1.8, 1.4 + .6 * W(t)), INK)
    p.solid(p.blob((-13, -14), (-10, -23), (4, -25), (13, -21), (12, -14), (0, -17)), 'gull', 5, .3); p.solid(p.blob((-14, -13), (0, -17), (14, -13), (13, -10), (0, -13.6), (-13, -10)), 'navy', 2, .3)
    a = 5 + W(t, .15) * 1.6                                          # an old anchor on its arm
    p.solid(p.tube((5, 3.6), (5, 5), (13, 8), (18, a)), 'spook', 3, .3)
    p.solid(p.tube((2.2, 2.2), (19, a - 6), (19, a + 11)) | p.tube((2.4, 3, 2.4), (12.5, a + 6), (19, a + 12), (25.5, a + 6)) | p.tube((2, 2), (15.5, a - 2), (22.5, a - 2)), 'steel', 1.6, .2)


def Puffer(p, m, t):
    big = m == 'attack'; k = 1.62 if big else 1 + (.12 * t if m == 'warn' else .03 * W(t)); p.dy = W(t) * 1.2
    p.sx = p.sy = k; rx, ry = (17, 16) if big else (16, 12)
    sway = W(t, 0, 2) * 2
    p.solid(p.blob((-rx + 2, 0), (-rx - 7, -6 + sway), (-rx - 5, sway * .5), (-rx - 7, 6 + sway)), 'puff', 3, -.4)
    for a in np.arange(0, tau, tau / (16 if big else 13)):
        n = 7 if big else 3.4 + (1.5 * t if m == 'warn' else 0); x, y = cos(a), sin(a)
        if x > .8 and not big: continue
        p.solid(p.p(((rx + n) * x, (ry + n) * y), ((rx - 2) * cos(a + .16), (ry - 2) * sin(a + .16)), ((rx - 2) * cos(a - .16), (ry - 2) * sin(a - .16))), 'cream', 2, .3)
    b = p.e(0, 0, rx, ry); p.solid(b, 'puff', 9, .1); p.solid(b & p.e(1, ry * .75, rx * 1.05, ry * .8), 'cream', 6, .3, False)
    for x, y, r in ((-8, -7, 2.6), (-1, -9, 2), (-11, -1, 1.8), (-4, -3.4, 1.5)): p.on(b, p.e(x, y, r, r * .8), ('puff', 1))
    p.solid(p.blob((-3, 1), (-9, -1 + sway), (-10, 5 + sway), (-4, 5)), 'puff', 2, .5)
    p.solid(p.e(8.5, -4, 3.6, 3.8), 'gull', 3, .6); p.flat(p.e(9.6, -3.8, 1.7, 2.3), INK); p.c.dot(*p.at(9, -5))
    if big or m == 'warn': p.flat(p.tube((1.2, 1.2), (4.6, -9), (12, -6.6)), INK)
    p.solid(p.e(rx - 1.6, 1.4, 2.2, 1.8 if not big else 2.6), 'coral', 2, .3); p.flat(p.e(rx - .8, 1.4, .9, .8 if not big else 1.5), INK)


def tentacles(p, name, spots, t, length, sway=3., width=(4.4, 1.8), lift=0., curl=0.):
    for i, (x, y, d) in enumerate(spots):
        w = lambda k: sway * k * W(t, i * .21 - k * .45)
        p.solid(p.tube(width, (x, y), (x + d * .4 + w(.5), y + length * .4), (x + d * .8 + w(.8), y + length * .75), (x + d + w(1) + curl, y + length)), name, 3, lift)


def OctoGunner(p, m, t):
    back = {'move': 0, 'warn': 3 * t, 'attack': -4 * (1 - t)}[m]; p.dy = W(t) * 1.4; p.dx = -back * .3
    tentacles(p, 'octo', [(-11, 5, -8), (-2, 7, -2), (7, 7, 4)], t + .5, 14, 3, (5, 2), -1)
    b = p.blob((-15, 2), (-19, -11), (-10, -22), (3, -21), (12, -12), (13, 0), (10, 9), (-9, 9)); p.solid(b, 'octo', 10, .1)
    for x, y, r in ((-12, -13, 2.4), (-6, -17, 1.8), (-13, -6, 1.6)): p.on(b, p.e(x, y, r, r), ('octo', 4))
    p.solid(b & p.blob((-18, -13), (-8, -13), (13, -12), (13, -17), (-4, -25), (-20, -18)), 'coral', 4, .1); p.solid(p.blob((-16, -14), (-24, -17 + W(t) * 2), (-23, -11 + W(t) * 2)), 'coral', 2, 0)      # bandana
    for x, y in ((-10, -17), (-2, -19), (5, -16)): p.on(b, p.e(x, y, 1.1, 1.1), WHITE)
    tentacles(p, 'octo', [(-7, 7, -6), (3, 8, 1)], t, 13, 3, (5.4, 2), .2)
    p.solid(p.e(5, -6, 4, 4.2), 'gull', 3, .6); p.flat(p.e(6.6, -5.6, 1.9, 2.5), INK); p.c.dot(*p.at(6, -7)); p.flat(p.tube((1.4, 1.4), (0, -11.5), (9.4, -9)), INK)
    x = 6 - back; g = p.blob((x - 3, -1), (x + 4, -2), (x + 18, -1.4), (x + 18, 7.4), (x + 4, 8), (x - 3, 7)); p.solid(g, 'black', 4, .3)        # the cannon
    for k in (3, 15.5): p.solid(p.tube((3, 3), (x + k, -2.4), (x + k, 8.4)), 'gold', 1.6, .2)
    p.flat(p.e(x + 18, 3, 1.8, 3.4), INK)
    p.solid(p.tube((5, 4), (-2, 8), (3, 11), (x + 8, 9)), 'octo', 3, .4)
    if m == 'attack' and t < .5: r = 5 - t * 6; p.solid(p.e(x + 23, 3, r + 2, r), 'flame', 3, .8)
    if m == 'warn': p.solid(p.e(x - 2, -4, 1.4 + t, 1.4 + t), 'flame', 1.5, .8)


def ReefShark(p, m, t):
    s = W(t) * (3 if m != 'attack' else 4.5); o = {'move': 0, 'warn': 3.5 * t, 'attack': 4.2}[m]; p.dy = W(t, .2) * .8
    p.solid(p.blob((-28, -1 + s * .3), (-40, -14 + s), (-37, -2 + s), (-41, 8 + s), (-29, 3 + s * .3)), 'shark', 3, -.2)
    p.solid(p.blob((-8, 6), (-17, 15), (-3, 9)), 'shark', 3, -1.1)
    b = p.blob((-33, 1 + s * .6), (-20, -6 + s * .2), (0, -12), (20, -11), (35, -5), (38, -1), (30, 5), (12, 11), (-8, 9), (-24, 5 + s * .3)); p.solid(b, 'shark', 9, 0)
    p.solid(b & p.blob((-30, 5), (0, 4), (20, 3), (39, 0), (30, 12), (0, 16), (-24, 10)), 'gull', 5, .1, False)
    p.solid(p.blob((-4, -10), (-10, -22), (6, -11)), 'shark', 3, .1)
    p.solid(p.blob((4, 5), (-4, 17 + W(t, .3)), (12, 8)), 'shark', 3, .3)
    for x in (11, 14, 17): p.flat(p.tube((1, 1), (x, -5), (x - 1, 0), (x, 3)), ('shark', 0))
    if o:
        p.flat(p.blob((21, 2), (37, -1), (35, 2 + o), (25, 5 + o)), ('worm', 0)); p.solid(p.blob((20, 4), (27, 6 + o), (35, 3 + o), (31, 8 + o), (20, 10)), 'gull', 3, 0)
        for x in (24, 28, 32): p.flat(p.p((x - 1.6, 1.5 - (x - 24) * .16), (x + 1.6, 1.2 - (x - 24) * .16), (x, 5)), WHITE)
    else: p.flat(p.tube((1.1, 1.1), (21, 4), (29, 3.4), (36, .8)), ('shark', 0))
    p.eye(26, -4, 1.7, 1.2, angry=True)
    p.flat(p.tube((1, 1), (-14, -5), (-4, 1)) | p.tube((1, 1), (-12, 0), (-10, -5)) | p.tube((1, 1), (-7, 2), (-5, -3)), ('shark', 4))          # an old scar


# ================ zone 3, volcano ================
def Salamander(p, m, t):
    run = m == 'attack'; p.dy = (3 * t if m == 'warn' else -abs(W(t)) * (2 if run else .8)); s = W(t) * 3; T = t * (2 if run else 1) % 1
    p.legs([(-11, 2), (14, 2)], T + .5, 'fire', 8, 8 if run else 6, 4, (5, 3.4), -1.4)
    tail = [(-14, -1), (-26, -2), (-33, -8 + s), (-31, -16 + s)]; p.solid(p.tube((11, 7, 4, 2.4), *tail), 'fire', 5, -.1)
    f = 1 + .25 * W(t, .3, 2) + (.4 if m != 'move' else 0); x, y = tail[-1]; p.solid(p.blob((x - 4 * f, y), (x - 4 * f, y - 6 * f), (x - 1, y - 11 * f), (x + 1, y - 6 * f), (x + 5 * f, y - 7 * f), (x + 3 * f, y + 1)), 'flame', 3, .5)
    b = p.blob((-20, 0), (-10, -8), (8, -9), (18, -5), (18, 5), (4, 9), (-13, 7)); p.solid(b, 'fire', 7, 0); p.solid(b & p.blob((-22, -10), (20, -12), (15, -3), (2, -2), (-12, -1), (-22, 0)), 'rock', 4, .1, False)
    for x in (-13, -5, 3, 11): p.solid(p.p((x - 3, -7), (x, -13.5 - (2 if m != 'move' else 0)), (x + 3.4, -7)), 'lava', 2, .4)
    for q in (((-14, -2), (-9, -5), (-6, -2)), ((0, -3), (4, -6), (8, -3))): p.on(b, p.tube((1.2, 1.2), *q), ('lava', 3))
    o = {'move': 0, 'warn': 3 * t, 'attack': 4}[m]
    if o: p.solid(p.blob((16, 3), (24, 4 + o), (31, 3 + o), (28, 7 + o), (17, 8)), 'fire', 3, -.3); p.flat(p.blob((19, 2), (31, 1), (30, 3 + o), (22, 4 + o)), ('lava', 4))
    h = p.blob((12, -6), (20, -11), (29, -8), (34, -2), (31, 3), (20, 5), (12, 3)); p.solid(h, 'fire', 6, .3); p.on(h, p.blob((12, -12), (28, -12), (22, -7), (12, -5)), ('rock', 2))
    p.eye(25, -4.4, 1.9, 1.3, angry=m != 'move'); p.c.dot(*p.at(31.5, -2.4), INK)
    p.legs([(-7, 4), (11, 4)], T, 'fire', 8, 8 if run else 6, 4, (5.4, 3.6), .2)


def bat_wing(p, side, f, t, name, lift):
    """f from -1 (up) to 1 (down)"""
    s = side; q = [(s * 5, -3), (s * 12, -9 + f * 9), (s * 22, -13 + f * 15), (s * 29, -7 + f * 19), (s * 23, -3 + f * 15), (s * 20, 5 + f * 11), (s * 15, 1 + f * 9), (s * 11, 6 + f * 5), (s * 6, 3)]
    w = p.p(*q); p.solid(w, name, 3, lift)
    for a in (3, 5): p.on(w, p.tube((1, 1), q[1], q[a]), (name, 0))
    p.on(w, p.tube((1.3, 1.3), q[3], q[4]) | p.tube((1.3, 1.3), q[4], q[5]) | p.tube((1.3, 1.3), q[5], q[6]) | p.tube((1.3, 1.3), q[6], q[7]), ('lava', 3))


def CinderBat(p, m, t):
    f = {'move': W(t, 0, 2), 'warn': -1 + .2 * W(t, 0, 2), 'attack': -.35 + .25 * W(t, 0, 2)}[m]; p.dy = -f * 1.8
    bat_wing(p, -1, f, t, 'ember', -.4); bat_wing(p, 1, f, t, 'ember', -.1)
    for s in (-1, 1): p.solid(p.p((s * 2, -7), (s * 8, -17), (s * 9, -6)), 'ember', 2, .1); p.flat(p.p((s * 4.6, -8), (s * 7, -13), (s * 7.4, -7.6)), ('lava', 2))
    p.solid(p.e(0, 0, 10.5, 9.8), 'ember', 8, .2); p.solid(p.e(1, 5, 6, 4.4), 'lava', 4, .1, False)
    for x in (-3, 5): p.glow_eye(x, -2.6, 1.7, 'flame'); p.flat(p.e(x + .5, -2.4, .7, 1.4), INK)
    if m == 'move': p.flat(p.tube((1, 1), (-2, 2.6), (1, 3.8), (4, 2.6)), INK)
    else: p.flat(p.e(1, 4, 4, 2.8), INK)
    for x in (-1.4, 3.4): p.flat(p.p((x - 1.1, 2.4), (x + 1.1, 2.4), (x, 5.6)), WHITE)
    for s in (-1, 1): p.flat(p.tube((1.6, 1.2), (s * 3, 9), (s * 3.6, 12)), ('ember', 1))


def MagmaSnail(p, m, t):
    k = W(t) * 1.6; g = {'move': .2 + .1 * W(t), 'warn': .3 + .6 * t, 'attack': 1 - t * .5}[m]; F = p.floor
    p.solid(p.blob((-24, F - 1), (-16, F - 8), (4, F - 9), (16, F - 11), (22 + k, F - 6), (24 + k, F - 1), (0, F)), 'hide', 4, .2)
    n = p.blob((9, F - 5), (13, F - 17), (19 + k * .5, F - 20), (25 + k * .5, F - 15), (24 + k * .5, F - 8), (18, F - 4)); p.solid(n, 'hide', 5, .4)
    for x, s in ((18, 0), (23, .2)): y = F - 29 + W(t, s); p.solid(p.tube((2, 1.8), (x + k * .4, F - 18), (x + 1 + k * .5, y)), 'hide', 1.5, .3); p.solid(p.e(x + 1.4 + k * .5, y, 2.2, 2.4), 'flame', 2, .3); p.flat(p.e(x + 2 + k * .5, y, .9, 1.3), INK)
    p.flat(p.tube((1, 1), (19 + k * .5, F - 11), (24 + k * .5, F - 11.4)), ('hide', 0))
    b = p.blob((-21, F - 6), (-19, F - 17), (-11, F - 30), (-7, F - 33), (3, F - 33), (6, F - 29), (13, F - 16), (13, F - 6), (-4, F - 4)); p.solid(b, 'rock', 9, .1)      # a small volcano
    for q in (((-6, -32), (-9, -24), (-5, -18), (-8, -11)), ((1, -32), (3, -23), (8, -18), (6, -11)), ((-14, -20), (-16, -13))): p.on(b, p.tube((1 + g * 1.6, 1 + g), *[(x, F + y) for x, y in q]), ('lava', 3 if g > .5 else 2))
    p.solid(p.e(-2, F - 33, 6.4, 2.4 + g), 'lava', 3, .3 + g)
    if m == 'attack': p.solid(p.blob((-6, F - 33), (-6 - t * 2, F - 41 + t * 4), (-2, F - 48 + t * 8), (3 + t * 2, F - 41 + t * 4), (2, F - 33)), 'flame', 4, .6)
    elif m == 'warn': p.solid(p.e(-2, F - 35 - 2 * t, 3 + 2 * t, 2 + 2 * t), 'flame', 3, .5)
    else: y = (t * 2) % 1; p.solid(p.e(-3 + y * 2, F - 38 - y * 7, 2.2 - y * 1.4, 2.2 - y * 1.4), 'rock', 2, .8)


def TubeWorm(p, m, t):
    F = p.floor; out = {'move': 1 + .06 * W(t), 'warn': 1 - .6 * t, 'attack': 1.25 - .1 * t}[m]; y = F - 30 + (1 - out) * 10; s = W(t) * 1.6
    n = 7
    for i in list(range(0, n, 2)) + list(range(1, n, 2)):               # the feathery plume
        a = (-pi / 2) + (i - 3) * (.36 if m != 'warn' else .36 - .2 * t) * (1.2 if m == 'attack' else 1); L = 20 * out * (1 - abs(i - 3) * .07)
        x1, y1 = cos(a) * L + s * 1.2, y + sin(a) * L
        p.solid(p.tube((4, 5.4, 2.6), (0, y + 4), (cos(a) * L * .55 + s * .4, y + sin(a) * L * .6), (x1, y1)), 'worm', 2.6, -.5 if i % 2 == 0 else .3)
        p.flat(p.e(x1, y1, 1, 1), ('worm', 4))
    p.solid(p.e(s * .2, y + 3, 7.6, 7), 'worm', 6, .4)
    for x in (.6, 5): p.eye(x + s * .2, y + 2, 1.4, 1.4, angry=m != 'move')
    if m == 'attack': p.flat(p.e(3.4, y + 6.4, 2.2, 1.8), INK); p.solid(p.e(9, y + 4, 3 - 2 * t, 3 - 2 * t), 'flame', 2, .7)
    else: p.flat(p.tube((1, 1), (1.6, y + 6), (5, y + 6)), INK)
    b = p.blob((-9, F - 26), (0, F - 24.5), (9, F - 26), (8.6, F - 14), (11, F - 1), (-11, F - 1), (-8.6, F - 14)); p.solid(b, 'tube', 6, 0)
    for k in (-19, -13, -7): p.on(b, p.tube((1.1, 1.1), (-11, F + k - 1), (0, F + k + 1), (11, F + k - 1)), ('tube', 1))
    p.solid(p.blob((-10.6, F - 27), (0, F - 29), (10.6, F - 27), (10, F - 23), (0, F - 22), (-10, F - 23)), 'tube', 3, .4)
    p.solid(p.e(-9, F - 2, 5, 3) | p.e(8, F - 2, 6, 3.4), 'rock', 3, .3)


def VentShrimp(p, m, t):
    curl = {'move': 1 + .08 * W(t), 'warn': 1.25, 'attack': .45}[m]; p.dy = W(t) * 1; k = W(t, 0, 2)
    for i in range(5): x = -8 + i * 4.4; p.solid(p.tube((2, 1.2), (x, 5), (x - 2 + k * 1.6 * (1 if i % 2 else -1), 12 + (i % 2))), 'shrimp', 1.5, -.9)
    seg = [(-3 - 5.2 * i, -2 + curl * (i * i) * .85) for i in range(5)]
    x, y = seg[-1]; p.solid(p.blob((x + 1, y - 2), (x - 6, y + 1), (x - 5, y + 8), (x + 2, y + 5)), 'coral', 2, .2)
    for i in range(4, -1, -1): p.solid(p.e(*seg[i], 5, 7.4 - i * .8, -.25 * i * curl), 'shrimp', 4, .1 + (i % 2) * .25)
    h = p.blob((-5, -8), (6, -9), (15, -4), (21, -2), (12, 5), (-4, 6)); p.solid(h, 'shrimp', 6, .3); p.on(h, p.blob((-2, -8), (4, -7), (3, -2), (-3, -3)), ('lava', 3))
    for d in (0, 3): p.flat(p.tube((1.1, .9), (15, -3 + d), (24, -10 + d * 3 + k), (30, -8 + d * 4 + k * 2)), ('shrimp', 1))
    p.eye(11, -3.6, 1.9, 1.3, angry=m != 'move')
    r = {'move': 0, 'warn': -4 * t, 'attack': 7}[m]; o = 2.6 if m == 'warn' else .4                    # the snapping claw
    p.solid(p.tube((3, 3), (7, 4), (12 + r * .5, 8), (16 + r, 6)), 'shrimp', 2, .2); p.solid(p.blob((15 + r, 6), (18 + r, 2 - o * .5), (26 + r, 2.6 - o), (19 + r, 6)), 'coral', 2.4, .4); p.solid(p.blob((15 + r, 6), (19 + r, 6), (25 + r, 6 + o), (18 + r, 10)), 'coral', 2.4, .1)


def bell(p, t, rx, top, low, squash=.1):
    """Jellyfish umbrella that opens and closes. Returns its mask and the current half width."""
    k = 1 + squash * W(t); R = rx * k; H = 1 - squash * .8 * W(t)
    return p.blob((-R, low), (-R * .96, low + (top - low) * .5 * H), (-R * .55, low + (top - low) * .93 * H), (0, low + (top - low) * 1.02 * H), (R * .55, low + (top - low) * .93 * H), (R * .96, low + (top - low) * .5 * H), (R, low), (R * .5, low + 3), (0, low + 1.4), (-R * .5, low + 3)), R


def SulfurJelly(p, m, t):
    p.dy = W(t, .25) * 1.6
    tentacles(p, 'sulfur', [(-14, 1, -3), (-5, 2, -1), (5, 2, 1), (14, 1, 3)], t, 24, 3, (3, 1.4), -.9)
    tentacles(p, 'cream', [(-6, 2, -1), (0, 3, 0), (6, 2, 1)], t + .3, 15, 2.4, (5, 2.6), .1)
    b, R = bell(p, t, 20, -23, 2); p.solid(b, 'sulfur', 10, .2)
    for x, y, r in ((-9, -13, 3.2), (3, -17, 2.4), (12, -9, 2.6), (-2, -8, 1.8), (-14, -4, 2)): p.solid(b & p.e(x, y, r, r * .85), 'puff', 2, -.3)
    for x in (-3, 6): p.eye(x, -3.6, 1.7, 1.4)
    p.flat(p.tube((1, 1), (0, .2), (1.6, 1), (3.4, .2)), INK)
    for i in range(2): y = (t + i * .5) % 1; p.solid(p.e(-16 + i * 30 + W(y) * 2, -18 - y * 9, 2 - y, 2 - y), 'sulfur', 1.5, .6)


# ================ zone 4, glacier ================
def SlidePenguin(p, m, t):
    F = p.floor
    if m == 'attack':                                                # on its belly
        y = F - 10 + abs(W(t)) * .6
        for d, l in ((-3, -1), (3, .2)): p.solid(p.e(-22, y + 3 + d, 5, 2.4, -.3), 'beak', 2, l)
        b = p.blob((-21, y), (-12, y - 9), (6, y - 9), (17, y - 4), (17, y + 6), (4, y + 9), (-14, y + 8)); p.solid(b, 'pengu', 8, .1); p.solid(b & p.blob((-18, y + 4), (0, y + 3), (18, y + 1), (18, y + 12), (-14, y + 12)), 'gull', 4, .3, False)
        p.solid(p.blob((0, y - 5), (-12, y - 13 + W(t, 0, 2)), (-17, y - 9 + W(t, 0, 2)), (-3, y)), 'pengu', 2, .5)
        p.solid(p.e(18, y - 5, 9, 8.4), 'pengu', 7, .2); p.solid(p.e(21, y - 3, 5.4, 5.6), 'gull', 4, .4, False); p.solid(p.p((25, y - 5), (33, y - 2), (25, y)), 'beak', 2, .3); p.eye(21.5, y - 5, 1.6, 1.4, angry=True)
        p.solid(p.blob((8, y - 1), (13, y + 4), (11, y + 7), (5, y + 2)), 'coral', 2, .3)
        for i in range(3): k = (t + i / 3) % 1; p.solid(p.e(-20 - k * 10, F - 3 - k * 8, 2.6 - 2 * k, 2.6 - 2 * k), 'ice', 2, .6)
        return
    k = W(t); p.turn = k * .07 if m == 'move' else 0; p.dx = -4 * t if m == 'warn' else 0; low = 4 * t if m == 'warn' else 0
    for x, s, l in ((-5, 0, -.6), (5, .5, .2)): p.solid(p.blob((x - 4, F - 3 - max(0, W(t, s)) * 3), (x + 1, F - 6 - max(0, W(t, s)) * 3), (x + 7, F - 2.4 - max(0, W(t, s)) * 3), (x, F - 1 - max(0, W(t, s)) * 3)), 'beak', 2, l)
    p.solid(p.blob((-10, -4 + low), (-19, 6 + low - k * 2), (-17, 10 + low - k * 2), (-9, 6 + low)), 'pengu', 2, -1)
    b = p.blob((-12, 14), (-13, 0 + low), (-8, -12 + low), (6, -12 + low), (13, 0 + low), (13, 13), (0, 18)); p.solid(b, 'pengu', 9, 0); p.solid(b & p.e(5, 7 + low * .4, 10.5, 12), 'gull', 7, .2, False)
    p.solid(p.e(2, -14 + low, 10.6, 9.8), 'pengu', 8, .2); p.solid(p.e(6, -12 + low, 6.4, 6.4), 'gull', 5, .4, False)
    p.solid(p.p((11, -14 + low), (19, -11 + low), (11, -9 + low)), 'beak', 2, .3); p.eye(6, -14 + low, 1.7, 1.5, angry=m == 'warn')
    p.solid(p.blob((-10, -5 + low), (2, -3 + low), (13, -5 + low), (12, -1 + low), (2, 1 + low), (-10, -1 + low)), 'coral', 2, .3); p.solid(p.blob((-8, -3 + low), (-16, 1 + low + k), (-14, 6 + low + k), (-7, 1 + low)), 'coral', 2, 0)
    p.solid(p.blob((-6, 0 + low), (-13, 8 + low + k * 2), (-10, 12 + low + k * 2), (-2, 6 + low)), 'pengu', 2, .5)


def crystal(p, x, y, a, L, w, name='ice', lift=.2):
    q = lambda d, s: (x + cos(a) * d - sin(a) * s, y + sin(a) * d + cos(a) * s); p.solid(p.p(q(0, -w * .6), q(L * .6, -w), q(L, 0), q(L * .6, w), q(0, w * .6)), name, 3, lift); p.flat(p.tube((.9, .9), q(L * .2, 0), q(L * .8, 0)), (name, 5))


def FrostSprite(p, m, t):
    p.dy = W(t) * 1.6; out = {'move': 0, 'warn': 4 * t, 'attack': 6 * (1 - t)}[m]; spin = t * tau / 6
    for i in range(6): crystal(p, 0, 0, spin + i * tau / 6, 21 + out + (0 if i % 2 else -3 * 0), 3.8, lift=-.2)
    for i in range(6): a = spin + (i + .5) * tau / 6; p.solid(p.e(cos(a) * 12, sin(a) * 12, 3, 3), 'sky', 2.4, .3)
    p.solid(p.e(0, 0, 10.6, 10.2), 'ice', 8, .2)
    for x in (-1, 6): p.eye(x, -1, 1.7, 1.5, angry=m != 'move')
    p.flat(p.e(2.6, 4, 1.8, 1.8) if m == 'attack' else p.tube((1, 1), (.8, 3.4), (2.6, 4.2), (4.4, 3.4)), INK)
    for x in (-4.6, 9): p.flat(p.e(x, 2.4, 1.4, .8), ('coral', 4))


def Walrus(p, m, t):
    run = m == 'attack'; F = p.floor; p.dy = -abs(W(t)) * (2.4 if run else 1) + (0 if m != 'warn' else 0); u = {'move': 0, 'warn': -6 * t, 'attack': 3}[m]; k = W(t) * 2
    p.solid(p.blob((-34, F - 5), (-44, F - 11 + k), (-46, F - 5 + k), (-42, F - 1), (-32, F - 1)), 'hide', 3, -.3)
    p.solid(p.blob((8, F - 12), (4 + k * 1.6, F - 2 - p.dy), (14 + k * 1.6, F - 1 - p.dy), (18, F - 8)), 'hide', 3, -1.3)
    b = p.blob((-37, F - 3), (-34, F - 16), (-20, F - 32), (0, F - 41), (18, F - 42 + u * .5), (26, F - 26), (22, F - 7), (6, F - 2)); p.solid(b, 'hide', 13, 0)
    for q in (((-22, -22), (-17, -14), (-20, -7)), ((-10, -28), (-5, -18), (-9, -9))): p.on(b, p.tube((1.2, 1.2), *[(x, F + y) for x, y in q]), ('hide', 1))
    h = p.blob((10, F - 42 + u), (18, F - 51 + u), (30, F - 49 + u), (37, F - 40 + u), (35, F - 31 + u), (22, F - 28 + u), (11, F - 33 + u)); p.solid(h, 'hide', 8, .3)
    for x in (25, 33): p.solid(p.tube((3.6, 3, 1.4), (x, F - 32 + u), (x + 1 + (2 if run else 0), F - 22 + u), (x - 1 + (5 if run else 0), F - 12 + u)), 'bone', 2, .4)
    for x in (26, 34): p.solid(p.e(x, F - 35 + u, 5.4, 4.6), 'cream', 4, .1)
    p.solid(p.e(31, F - 40 + u, 3, 2.2), 'black', 2, .2)
    for x, y in ((24, -35), (27, -33.6), (33, -35), (36, -33.6)): p.c.dot(*p.at(x, F + y + u), INK)
    p.eye(24, F - 43 + u, 1.8, 1.3, angry=m != 'move'); p.eye(33.6, F - 43.6 + u, 1.5, 1.3)
    p.solid(p.blob((2, F - 14), (-5 - k * 1.8, F - 3 - p.dy), (6 - k * 1.8, F - 1 - p.dy), (13, F - 10)), 'hide', 4, .4)
    p.solid(p.blob((12, F - 51 + u), (18, F - 58 + u), (27, F - 56 + u), (31, F - 49 + u), (20, F - 49 + u)), 'ice', 4, .3)            # snow on its head


def IceSquid(p, m, t):
    k = {'move': W(t), 'warn': -1.2 * t, 'attack': 1.2 - t}[m]; p.dy = -k * 1.6; y = -k
    for x in (-9, -4.5, 0, 4.5, 9): s = W(t, x * .05) * 2; p.solid(p.tube((4, 1.8), (x, 6), (x * (1.25 - k * .2) + s * .5, 15 + k * 2), (x * (1.2 - k * .3) + s, 25 + k * 4)), 'squid', 2.4, -.7 if abs(x) in (4.5,) else -.1)
    for s in (-1, 1): p.solid(p.blob((s * 6, -20 + y), (s * 17, -17 + y + k * 1.4), (s * 15, -8 + y), (s * 6, -9 + y)), 'ice', 3, .1 if s > 0 else -.4)
    b = p.blob((0, -30 + y), (8, -21 + y), (11 - k * .7, -8), (10, 4), (0, 9), (-10, 4), (-11 + k * .7, -8), (-8, -21 + y)); p.solid(b, 'squid', 8, .1)
    for x, yy, r in ((-4, -18, 1.8), (2, -14, 1.4), (-6, -10, 1.4)): p.on(b, p.e(x, yy, r, r), ('ice', 3))
    for x in (-3.6, 5.4): p.solid(p.e(x, 0, 3.8, 4), 'gull', 3, .6); p.flat(p.e(x + .9, .3, 1.7, 2.3), INK); p.c.dot(*p.at(x + .2, -1))
    if m != 'move': p.flat(p.tube((1.2, 1.2), (-7, -5), (0, -3)) | p.tube((1.2, 1.2), (9, -5), (3, -3)), INK)
    crystal(p, -6, -22 + y, -2.2, 9, 2.4); crystal(p, 5, -23 + y, -1.0, 9, 2.4)
    if m == 'attack': p.solid(p.e(1, 9, 3 - 2 * t, 3 - 2 * t), 'sky', 2, .5)


def Narwhal(p, m, t):
    s = W(t) * (3.4 if m != 'attack' else 5); p.dy = W(t, .25); lean = {'move': 0, 'warn': -5 * t, 'attack': 2}[m]; p.dx = lean
    p.solid(p.blob((-34, 0 + s * .5), (-46, -10 + s), (-49, -4 + s * 1.2), (-43, 1 + s), (-49, 5 + s * 1.2), (-44, 9 + s), (-34, 4 + s * .5)), 'whale', 3, -.1)
    p.solid(p.blob((4, 8), (-2, 18 + W(t, .3)), (10, 12)), 'whale', 3, -1.2)
    a = (30, -4); tip = (62, -15); horn = p.p((a[0] - 1, a[1] - 3.4), tip, (a[0] + 1, a[1] + 3)); p.solid(horn, 'bone', 3, .3)
    for i in range(1, 7): q = i / 7.4; x, y = a[0] + (tip[0] - a[0]) * q, a[1] + (tip[1] - a[1]) * q; p.on(horn, p.tube((1, 1), (x - 1.8, y - 4), (x + 1.4, y + 4)), ('bone', 1))
    b = p.blob((-38, 2 + s * .5), (-22, -9 + s * .1), (0, -15), (20, -14), (34, -6), (35, 4), (24, 12), (2, 15), (-20, 9 + s * .1)); p.solid(b, 'whale', 11, 0)
    p.solid(b & p.blob((-30, 8), (0, 6), (22, 4), (37, 4), (28, 17), (0, 20)), 'gull', 6, .1, False)
    for x, y, r in ((-14, -7, 2.4), (-5, -11, 1.8), (3, -7, 1.6), (-22, -3, 1.6), (-9, -2, 1.3), (10, -11, 1.4)): p.on(b, p.e(x, y, r, r * .8), ('whale', 1))
    p.eye(25, -2, 1.8, 1.3, angry=m != 'move'); p.flat(p.tube((1.1, 1.1), (26, 5), (31, 5.4), (35, 3)), ('whale', 0))
    p.solid(p.blob((9, 7), (2, 18 + W(t)), (9, 19 + W(t)), (18, 9)), 'whale', 3, .4)


def IceJelly(p, m, t):
    p.dy = W(t, .25) * 1.8
    for x in (-15, -8, 0, 8, 15): L = 20 - abs(x) * .4 + W(t, x * .04) * 2; p.solid(p.p((x - 2.6, 1), (x + 2.6, 1), (x + W(t, x * .03) * 1.6, L)), 'ice', 2, -.4 if x in (-8, 8) else .1)
    b, R = bell(p, t, 19, -21, 3); p.solid(b, 'cyan', 10, -.2)
    for x, a, L in ((-12, -2.2, 11), (12, -.95, 11), (-5, -1.8, 14), (5, -1.3, 14), (0, -pi / 2, 17)): crystal(p, x * (R / 19), -13 - (12 - abs(x)) * .5, a, L, 3)
    p.on(b, p.tube((1.4, 1.4), (-R, 1), (-R * .5, 3), (0, 1.6), (R * .5, 3), (R, 1)), ('cyan', 4))
    for x in (-3, 6): p.eye(x, -5, 1.8, 1.4)
    p.flat(p.tube((1, 1), (0, -.8), (1.6, 0), (3.4, -.8)), INK)


# ================ zone 5, abyssal temple ================
def StoneGuard(p, m, t):
    F = p.floor; run = m == 'attack'; T = t * (2 if run else 1) % 1; p.dy = -abs(W(T)) * 1.4 + (2 * t if m == 'warn' else 0); lean = {'move': 0, 'warn': -2 * t, 'attack': 4}[m]
    def leg(x, ph, l):
        a = tau * (T + ph); fx, fy = x + 7 * cos(a), F - max(0, sin(a)) * 4 - p.dy
        p.solid(p.p((x - 4.4, F - 18), (x + 4.4, F - 18), (fx + 4.6, fy - 4), (fx - 4.6, fy - 4)), 'stone', 3, l); p.solid(p.p((fx - 5.6, fy - 6), (fx + 6.6, fy - 6), (fx + 7.4, fy - 1), (fx - 5.6, fy - 1)), 'stone', 2, l + .1)
    leg(5, .5, -1.1)
    p.solid(p.tube((7, 6), (9 + lean, -9), (13 + lean, 0), (12 + lean, 7)), 'stone', 3, -1.1)
    leg(-5, 0, 0)
    b = p.p((-15 + lean * .6, -14), (13 + lean * .6, -14), (11, 10), (8, 15), (-10, 15), (-13, 10)); p.solid(b, 'stone', 6, 0)
    p.solid(b & p.p((-14, 6), (13, 6), (12, 11), (-13, 11)), 'gold', 2, 0, False)
    p.on(b, p.tube((1.1, 1.1), (-11, -8), (-6, -3), (-8, 3)), ('stone', 1)); g = ('cyan', 3 if m == 'move' else 4)
    x = 1 + lean * .4; p.flat(p.p((x, -9), (x + 5, -3), (x, 3), (x - 5, -3)) & ~p.p((x, -6), (x + 2.6, -3), (x, 0), (x - 2.6, -3)), g)
    h = p.p((-9 + lean, -29), (9 + lean, -29), (12 + lean, -24), (11 + lean, -13), (-9 + lean, -13), (-11 + lean, -23)); p.solid(h, 'stone', 5, .3)
    for d in (-1, 1): p.solid(p.p((d * 8 + lean, -28), (d * 15 + lean, -36), (d * 13 + lean, -23)), 'stone', 3, .1 if d > 0 else -.4)
    p.flat(p.p((-3 + lean, -23), (11 + lean, -23), (10.6 + lean, -18), (-2 + lean, -18)), INK)
    for e in (1, 7): p.flat(p.e(e + lean, -20.6, 1.8, 1.4), g)
    p.solid(p.blob((-11 + lean, -28), (-4 + lean, -32), (3 + lean, -29), (-3 + lean, -26), (-9 + lean, -23)), 'moss', 3, .2); p.solid(p.blob((-16 + lean * .6, -13), (-10 + lean * .6, -16), (-5, -13), (-11, -9)), 'moss', 2.4, .1)
    p.solid(p.e(-13 + lean * .6, -9, 6.4, 6), 'stone', 5, .4); a = W(T) * 3; p.solid(p.tube((7, 7), (-14 + lean * .6, -5), (-16 - a, 4), (-13 - a, 10)), 'stone', 3, .3); p.solid(p.e(-12.5 - a, 11, 4.8, 4.4), 'stone', 4, .5)


def LostLantern(p, m, t):
    p.dy = W(t) * 1.8; s = W(t, .2) * 1.6; g = {'move': .15 * W(t, 0, 2), 'warn': .2 + .5 * t, 'attack': .8 - .5 * t}[m]
    for x, d in ((-5, 0), (4, .3)): p.solid(p.tube((3.4, 1.6), (x, 14), (x - 3 + s, 21), (x - 5 + W(t, d) * 3, 29)), 'coral', 2, -.3)
    p.solid(p.tube((2, 2), (-6, -17), (-3, -24), (4, -24), (6, -17)), 'gold', 1.5)
    glass = p.blob((-10, -10), (10, -10), (13, 1), (9, 12), (-9, 12), (-13, 1)); p.flat(glass, ('flame', 0)); p.solid(glass, 'flame', 8, -.9 + g * .6)
    f = 1 + g * .5; p.solid(p.blob((-7 * f, 8), (-7 * f, 0), (-3, -4 * f), (0 + s * .6, -12 * f), (4, -4 * f), (7 * f, 0), (7 * f, 8), (0, 11)), 'flame', 5, .9, False)
    for x in (-1.6, 5): p.eye(x, 1.6, 1.6, 1.5, angry=m != 'move')
    p.flat(p.e(1.8, 6, 2, 1.8) if m == 'attack' else p.tube((1, 1), (.4, 5.6), (1.8, 6.2), (3.2, 5.6)), INK)
    for x in (-11, 11): p.solid(p.tube((2.2, 2.2, 2.2), (x * .85, -11), (x * 1.18, 1), (x * .8, 13)), 'gold', 1.6, .1)
    p.solid(p.p((-13, -10), (13, -10), (8, -17), (-8, -17)), 'gold', 3, .2); p.solid(p.p((-10, 12), (10, 12), (12, 16), (-12, 16)), 'gold', 2, 0); p.solid(p.e(0, -13.4, 2.2, 2), 'cyan', 2, .4)


def TempleScorpion(p, m, t):
    F = p.floor; air = m == 'attack'; low = 2.4 * t if m == 'warn' else 0; p.dy = low - (0 if air or m == 'warn' else abs(W(t)) * .8); T = t
    for spots, l, g in (([(-9, 3), (-3, 4), (3, 4)], -1.2, .5), ):
        if air: [p.solid(p.tube((2.6, 1.6), (x, 3), (x - 5, 9), (x - 9, 12)), 'scorp', 2, l) for x, _ in spots]
        else: p.legs(spots, T + g, 'scorp', 8, 3, 3, (2.8, 1.8), l, gait=(0, .4, .7))
    w = {'move': W(t) * 1.4, 'warn': -5 * t, 'attack': 8}[m]
    tail = [(-14, 0), (-25, -5), (-27, -18), (-18 + w * .5, -27), (-7 + w, -27 + max(0, w) * .5)]
    q = smooth(tail, False, 8); pick = [q[i] for i in np.linspace(0, len(q) - 1, 8).astype(int)]
    for i, (x, y) in enumerate(pick[:-1]): r = 5.2 - i * .3; p.solid(p.e(x, y, r, r), 'scorp', 4, (i % 2) * .3)
    x, y = pick[-1]; p.solid(p.e(x, y, 4.4, 4), 'gold', 3, .1); p.solid(p.p((x + 1, y - 3), (x + 9, y + 5), (x + 1, y + 3.4)), 'gold', 2, .5)
    for i in range(4, -1, -1): p.solid(p.e(-14 + i * 5.4, -1, 6, 7.4 - abs(i - 2) * .5), 'scorp', 5, (i % 2) * .3)
    h = p.blob((6, -6), (14, -8), (21, -4), (21, 4), (12, 7), (5, 5)); p.solid(h, 'scorp', 6, .3); p.solid(h & p.p((9, -9), (15, -9), (13, -3), (10, -3)), 'gold', 2, .2, False)
    for e in (15, 19.4): p.glow_eye(e, -1.6, 1.1, 'cyan')
    o = {'move': 1.4 + W(t), 'warn': 4, 'attack': 1}[m]; r = 4 if air else 0
    for d, l in ((-4, -.9), (2, .3)):
        p.solid(p.tube((3.4, 3), (14, 4 + d), (22 + r, 6 + d), (25 + r, 1 + d)), 'scorp', 2, l); p.solid(p.blob((22 + r, 2 + d), (24 + r, -5 - o * .4 + d), (34 + r, -5 - o + d), (29 + r, -1 + d)), 'scorp', 3, l + .2); p.solid(p.blob((23 + r, 2 + d), (29 + r, 0 + d), (34 + r, o * .4 + d), (27 + r, 5 + d)), 'scorp', 3, l)
    if air: [p.solid(p.tube((3, 1.8), (x, 5), (x - 4, 10), (x - 8, 14)), 'scorp', 2, .2) for x in (-9, -2, 5)]
    else: p.legs([(-10, 5), (-3, 6), (4, 6)], T, 'scorp', 8, 3, 3, (3, 2), .2, gait=(0, .4, .7))


def Angler(p, m, t):
    s = W(t) * 3; o = {'move': 5 + W(t), 'warn': 6 + 7 * t, 'attack': 15 - 7 * abs(W(t))}[m]; p.dy = W(t, .25)
    p.solid(p.blob((-26, 0), (-39, -13 + s), (-35, 0 + s), (-39, 12 + s), (-26, 5)), 'deep', 3, -.1)
    p.solid(p.blob((-14, -17), (-10, -29), (0, -26), (4, -20)), 'deep', 3, -.4)
    b = p.blob((-30, 2), (-22, -14), (-4, -23), (14, -20), (26, -8), (24, 4), (18, 18), (-2, 22), (-20, 14)); p.solid(b, 'deep', 13, 0)
    for x, y, r in ((-14, -9, 2), (-6, -15, 1.6), (-18, 1, 1.6), (-8, 8, 2), (-13, 13, 1.4)): p.on(b, p.e(x, y, r, r), ('cyan', 2))
    y0 = -2 - o * .22; y1 = 3 + o * .75                                     # the mouth
    p.solid(p.blob((0, y1 - 1), (14, y1 + 5), (30, y1 - 2), (28, y1 + 6), (12, y1 + 10), (-2, y1 + 4)), 'deep', 4, .1)
    p.flat(p.blob((-2, 3), (8, y0), (29, y0 + 1), (31, y1 - 1), (12, y1 + 4)), ('octo', 0)); p.solid(p.blob((4, y1 - 1), (14, y1 - 3), (22, y1 + 1), (12, y1 + 3)), 'octo', 3, .2, False)
    p.solid(p.blob((-1, 1), (8, y0 - 5), (22, y0 - 6), (31, y0 - 1), (28, y0 + 2), (10, y0 + 2)), 'deep', 3, .3)
    for i, x in enumerate((5, 11, 17, 23, 28)): n = 5 if i % 2 else 7; p.solid(p.p((x - 2.2, y0 + 1), (x + 2.2, y0 + 1), (x + .6, y0 + 1 + n)), 'bone', 2, .7)
    for i, x in enumerate((8, 14, 20, 26)): n = 7 if i % 2 else 5; p.solid(p.p((x - 2.2, y1 + 3), (x + 2.2, y1 + 3), (x + .8, y1 + 3 - n)), 'bone', 2, .6)
    p.solid(p.e(13, -12, 4.6, 4.4), 'puff', 3, .3); p.flat(p.e(14.4, -11.6, 1.6, 2.4), INK); p.c.dot(*p.at(13, -13.6)); p.flat(p.tube((1.6, 1.6), (7.4, -17.6), (18.4, -14)), INK)
    lx, ly = 32 + W(t, .1) * 1.4, -19 + W(t, .3) * 1.6; p.solid(p.tube((2.4, 1.6), (4, -21), (15, -35), (28, -32), (lx, ly - 3)), 'deep', 1.5, .4)
    r = 4.4 + (2 * t if m == 'warn' else 0); p.solid(p.e(lx, ly, r, r), 'flame', 4, .7); [p.flat(p.tube((.9, .9), (lx + cos(a) * (r + 2.4), ly + sin(a) * (r + 2.4)), (lx + cos(a) * (r + 4), ly + sin(a) * (r + 4))), ('flame', 3)) for a in np.arange(0, tau, tau / 6) + t * tau / 6]
    p.solid(p.blob((-9, 3), (-19, 7 + s * .7), (-16, 14 + s * .7), (-6, 9)), 'deep', 3, .5)


def AbyssJelly(p, m, t):
    p.dy = W(t, .25) * 2
    tentacles(p, 'abyss', [(-17, 1, -5), (-9, 3, -2), (9, 3, 2), (17, 1, 5)], t, 27, 4, (3.4, 1.4), -.9)
    for i, x in enumerate((-7, 0, 7)):                                    # ribbons
        w = lambda k: 3.4 * k * W(t, i * .3 - k * .5); p.solid(p.tube((7, 5, 6, 3), (x, 2), (x + w(.5), 9), (x + w(.8), 17), (x + w(1), 25)), 'violet', 3, .4)
    b, R = bell(p, t, 24, -27, 2); p.solid(b, 'abyss', 12, .1); p.solid(b & p.blob((-R, 0), (-R * .5, -5), (0, -3), (R * .5, -5), (R, 0), (R * .5, 6), (-R * .5, 6)), 'violet', 3, .5, False)
    for x, y, r in ((-12, -15, 2), (-3, -21, 1.5), (8, -19, 2.2), (15, -11, 1.5), (-17, -8, 1.4), (1, -13, 1.2)):
        X, Y = x * R / 24, y; p.flat(p.p((X, Y - r * 1.7), (X + r * .5, Y - r * .5), (X + r * 1.7, Y), (X + r * .5, Y + r * .5), (X, Y + r * 1.7), (X - r * .5, Y + r * .5), (X - r * 1.7, Y), (X - r * .5, Y - r * .5)), ('cyan', 4))
    for x in (-3, 7): p.glow_eye(x, -7, 1.8, 'cyan')


def EelLancer(p, m, t):
    n = 26; pts = []
    for i in range(n): k = i / (n - 1); pts.append((-40 + 60 * k, sin(tau * (t - k * 1.15)) * 6.5 * (1 - k) ** .8 + 0))
    w = [2, 5, 8, 10, 11, 11.6]; x, y = pts[0]
    fin = [(a, b - 5.5 - 2.4 * abs(sin(i * 1.3))) for i, (a, b) in enumerate(pts[2:-4])]; p.solid(p.p(*fin, *[(a, b) for a, b in pts[2:-4]][::-1]), 'coral', 2, -.1)
    p.solid(p.blob((x + 3, y), (x - 6, y - 6), (x - 4, y), (x - 6, y + 6)), 'coral', 2, 0)
    b = p.tube(w, *pts[::3], pts[-1]); p.solid(b, 'lancer', 6, 0); p.solid(b & p.tube([v * .45 for v in w], *[(a, c + 3.4) for a, c in pts[::3]], (20, 3.6)), 'cream', 3, .2, False)
    for i in range(4, 21, 4): p.on(b, p.e(pts[i][0], pts[i][1] - 2, 1.3, 1.3), ('lancer', 4))
    p.solid(p.p((27, -5.4), (56, -1.4), (27, 1.4)), 'steel', 2.4, .4); p.flat(p.tube((.9, .9), (30, -3), (50, -1.8)), ('steel', 5))                # the lance
    h = p.blob((12, -5), (20, -8.6), (29, -6), (33, -1), (29, 5), (18, 7), (11, 5)); p.solid(h, 'lancer', 6, .3)
    p.solid(h & p.blob((9, -10), (30, -10), (30, -3.4), (21, -2.4), (14, 1), (9, 0)), 'gold', 4, .2); p.solid(p.blob((17, -7), (11, -16 + W(t)), (6, -13 + W(t)), (11, -5)), 'coral', 2, .3)
    p.eye(24, -1, 1.8, 1.2, angry=True); p.flat(p.tube((1.1, 1.1), (23, 4), (28, 3.6), (32, 1.6)), INK)


CANVAS = {'Puffer': (46, 44), 'Gull': (32, 32), 'OctoGunner': (40, 32), 'ReefShark': (46, 28), 'Salamander': (44, 34), 'CinderBat': (34, 28), 'MagmaSnail': (32, 52), 'TubeWorm': (30, 36), 'VentShrimp': (38, 24),
          'Walrus': (52, 44), 'IceSquid': (26, 42), 'Narwhal': (68, 30), 'TempleScorpion': (46, 40), 'Angler': (46, 46), 'AbyssJelly': (36, 40), 'EelLancer': (60, 28), 'StoneGuard': (30, 42), 'SlidePenguin': (40, 30),
          'LostLantern': (24, 38), 'GhostSailor': (32, 34), 'FrostSprite': (32, 32), 'SulfurJelly': (30, 36), 'IceJelly': (30, 36), 'HermitPirate': (34, 28)}


# ---- shields, drawn apart so that they can flash ----
def wheel():
    p = Pen(16, 26); p.solid(p.e(0, 0, 8, 19), 'plank', 5, 0); p.solid(p.e(0, 0, 8, 19) & ~p.e(0, 0, 5.6, 16), 'gold', 2, .1, False)
    for y in (-8, 0, 8): p.flat(p.tube((1, 1), (-4, y), (5, y)), ('plank', 1))
    p.solid(p.e(1, 0, 3.4, 5), 'gold', 3, .5); return p.c.done()


def slab():
    p = Pen(16, 34); b = p.p((-6, -28), (6, -28), (9, -20), (9, 20), (5, 29), (-5, 29), (-7, 20), (-7, -20)); p.solid(b, 'stone', 4, .3); p.solid(b & ~p.p((-3, -23), (4, -23), (6, -18), (6, 18), (3, 24), (-3, 24), (-4, 18), (-4, -18)), 'gold', 2, .1, False)
    p.flat(p.p((1, -14), (4, -6), (1, 2), (-2, -6)) | p.tube((1.4, 1.4), (1, 4), (1, 15)) | p.tube((1.4, 1.4), (-2, 9), (4, 9)), ('cyan', 3)); p.solid(b & p.e(-4, 27, 8, 5), 'moss', 3, .2, False); return p.c.done()


def draw(name):
    hw, hh = CANVAS[name]; rows, floor = [], MONSTERS[name][1][1] - 1 if MONSTERS[name][4] in ('walk', 'still') else None
    for mode, (n, _, loop) in FRAMES.items():
        row = []
        for i in range(n): p = Pen(hw, hh, floor); globals()[name](p, mode, i / n if loop else (i + 1) / n); row.append(p.c.done())
        rows.append(np.concatenate(row + [np.zeros((hh * 2, hw * 2 * (8 - n), 4), np.uint8)], 1))
    return name, np.concatenate(rows, 0)


def frames(name, hw, hh):
    w, h = hw * 2 * ZOOM, hh * 2 * ZOOM; subs, anims = [], []
    for r, (mode, (n, fps, loop)) in enumerate(FRAMES.items()):
        ids = []
        for i in range(n): ids.append(f'{mode}_{i}'); subs.append(f'[sub_resource type="AtlasTexture" id="{ids[-1]}"]\natlas = ExtResource("1")\nregion = Rect2({i * w}, {r * h}, {w}, {h})\n')
        anims.append('{\n"frames": [' + ', '.join(f'{{\n"duration": 1.0,\n"texture": SubResource("{i}")\n}}' for i in ids) + f'],\n"loop": {str(loop).lower()},\n"name": &"{mode}",\n"speed": {fps}.0\n}}')
    return (f'[gd_resource type="SpriteFrames" format=3]\n\n[ext_resource type="Texture2D" path="res://assets/sprites/creatures/{name}.png" id="1"]\n\n' + '\n'.join(subs) + '\n[resource]\nanimations = [' + ', '.join(anims) + ']\n')


def main():
    root = Path(sys.argv[1]); shot = sys.argv[sys.argv.index('--preview') + 1] if '--preview' in sys.argv else None
    names = [a for a in sys.argv[2:] if a in MONSTERS] or list(MONSTERS); out = root / 'assets/sprites/creatures'; res = root / 'scenes/enemies/frames'; res.mkdir(exist_ok=True)
    big = lambda a: Image.fromarray(a).resize((a.shape[1] * ZOOM, a.shape[0] * ZOOM), Image.NEAREST)
    with Pool(4) as pool: art = dict(pool.map(draw, names, 1))
    for n, a in art.items(): big(a).save(out / f'{n}.png'); (res / f'{n}.tres').write_text(frames(n, *CANVAS[n]))
    big(wheel()).save(out / 'guard_HermitPirate.png'); big(slab()).save(out / 'guard_StoneGuard.png')
    if shot:
        S = Image.new('RGB', (1640, 2000), (112, 146, 172)); x = y = row = 0
        for n, a in art.items():
            hw, hh = CANVAS[n]; f = [a[:hh * 2, :hw * 2], a[:hh * 2, hw * 6:hw * 8], a[hh * 2:hh * 4, hw * 6:hw * 8], a[hh * 4:, hw * 2:hw * 4]]
            im = big(np.concatenate(f, 1))
            if x + im.width > S.width: x, y, row = 0, y + row, 0
            S.paste(im, (x, y), im); x += im.width + 6; row = max(row, im.height)
        S.crop((0, 0, S.width, y + row)).save(shot); print('preview', y + row)
    print(len(art), 'monsters')


if __name__ == '__main__': main()
