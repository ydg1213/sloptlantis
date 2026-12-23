"""
Motion of the man in the last phase: he swings a severed kraken arm with both hands like a greatsword.
The body is bent out of one picture (human.png); arms and blade are drawn anew. The blade is a ribbon that hangs limp
while he carries it, stiffens when he fights, and lags behind in a fast cut. Light is left along the path of its edge.
Writes human_moves.png (frames trimmed and packed) and HumanFrames.tres. Everything faces right.
Usage: python3 -I make_human_blade.py <project> [preview.png pose pose ...]
"""
import sys
from multiprocessing import Pool
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi
from inbetween import warp
from sheet import pack

LEFT, TOP, WIDE, TALL, SMALL = 187, 160, 580, 390, .72             # where the picture sits on the canvas; canvas px -> sheet px
LONG, FPS = 188, 30
INK = (12, 12, 36)
RAMP = np.array([(16, 17, 48), (26, 31, 76), (40, 50, 108), (62, 80, 154), (100, 126, 210), (166, 188, 248)], np.uint8)
CLUB = [(0, 0), (90, 0), (90, 22), (93, 40), (76, 40), (62, 48), (40, 78), (0, 80)]
SHAFT = [(112, 44), (137, 49), (136, 62), (122, 61), (112, 54)]
END = [(146, 54), (190, 70), (190, 120), (165, 120), (155, 82), (146, 68)]
ARM = [(121, 60), (134, 50), (150, 52), (150, 70), (146, 97), (133, 91), (126, 86), (121, 74)]
MARKS = dict(head=(103, 33), neck=(97, 55), lead=(121, 66), left_shoulder=(80, 62), chest=(100, 80), belt=(103, 104), left_knee=(78, 158), right_knee=(118, 156),
             left_foot=(60, 205), right_foot=(125, 203), left_heel=(68, 211), left_toe=(50, 211), left_ankle=(64, 184), right_heel=(108, 208), right_toe=(137, 208), right_ankle=(113, 184), tatter=(20, 118), long_tatter=(22, 185), low_tatter=(48, 172), right_cape=(150, 130), right_tatter=(145, 165))
CAPE = {'tatter': 1.0, 'long_tatter': 1.3, 'low_tatter': .7, 'right_cape': .6, 'right_tatter': .8}
UPPER, BELT, HIPS = ('head', 'neck', 'lead', 'left_shoulder', 'chest'), np.array((103., 104.)), {'left': np.array((92., 112.)), 'right': np.array((112., 112.))}
UPARM, FOREARM = 31, 31

# hip: moved. lean, head: degrees forward. left, right: feet moved ahead, lifted. grip: where the leading hand is, seen from the neck in standing
# degrees of the blade (0 ahead, 90 down). limp: how far the blade droops. wind: how the cape is blown. over: blade in front of the body.
REST = dict(hip=(0, 0), lean=0, head=0, left=(0, 0), right=(0, 0), grip=(43, 4), blade=205, limp=1., wind=(0, 0), over=0, hold=0)
POSES = {
    'stand': {},
    'raised': dict(hip=(-14, 9), lean=-13, head=6, left=(-14, 0), right=(12, 0), grip=(6, -20), blade=222, limp=.12, wind=(-4, 0), hold=1),
    'cleave': dict(hip=(20, 22), lean=30, head=-10, left=(-24, 0), right=(28, 0), grip=(48, 44), blade=16, limp=0, wind=(-26, -20), over=1, hold=1),
    'low': dict(hip=(-10, 20), lean=20, head=-14, left=(-22, 0), right=(18, 0), grip=(-6, 60), blade=172, limp=.05, wind=(10, -4), over=1, hold=1),
    'rise': dict(hip=(16, 2), lean=-10, head=8, left=(-20, 0), right=(24, 0), grip=(38, -8), blade=-62, limp=0, wind=(-22, 8), over=1, hold=1),
    'leapt': dict(hip=(4, -16), lean=10, head=10, left=(-6, 24), right=(16, 34), grip=(8, -28), blade=232, limp=0, wind=(-14, 26), hold=1),
    'upright': dict(hip=(-6, 2), lean=-8, head=10, left=(-6, 0), right=(8, 0), grip=(46, -30), blade=88, limp=0, wind=(-4, 4), over=1, hold=1),
    'stab': dict(hip=(10, 26), lean=26, head=6, left=(-20, 0), right=(26, 0), grip=(52, 14), blade=80, limp=0, wind=(-14, -22), over=1, hold=1),
    'drag': dict(hip=(10, 8), lean=24, head=-12, grip=(-14, 50), blade=168, limp=.45, wind=(-20, -8), hold=0),
    'turned': dict(hip=(-6, 8), lean=-6, left=(18, 0), right=(-16, 0), grip=(40, 6), blade=198, limp=1, wind=(24, -8)),
    'kneel': dict(hip=(4, 44), lean=26, head=20, left=(-16, 0), right=(10, 0), grip=(52, 22), blade=84, limp=.1, wind=(-4, 10), over=1, hold=1),
}


def polygon(size, points):
    mask = Image.new('1', size); ImageDraw.Draw(mask).polygon(points, fill=1); return np.array(mask)


def way(degrees): a = np.radians(degrees); return np.array((np.cos(a), np.sin(a)))


def turned(v, degrees): (c, s) = way(degrees); return np.array((v[0] * c - v[1] * s, v[0] * s + v[1] * c))


def full(name): return {k: np.array(v, float) for k, v in {**REST, **POSES[name]}.items()}


def mix(a, b, t): return {k: a[k] + (b[k] - a[k]) * t for k in a}


def blade_skin():
    """The severed arm laid out straight: armoured back above, suckers along the edge below. Returns colours and half widths."""
    high = 44; x, y = np.meshgrid(np.arange(LONG), np.arange(high)); mid = high / 2
    t = np.arange(LONG) / LONG; rng = np.random.default_rng(4)
    wide = np.interp(t, [0, .05, .12, .2, .24, .5, .74, .9, 1], [7, 9, 6.5, 6.5, 13, 16.5, 14.5, 8, .6])          # butt, grip, then the broad blade
    ragged = ndi.gaussian_filter1d(rng.normal(size=LONG), 1.4) * 1.6 * (t > .22) * (t < .97)
    up, down = wide + ragged, wide + np.roll(ragged, 7) * .6
    for at, far in ((.33, 8), (.47, 10), (.6, 9), (.72, 8), (.83, 7)):                                             # torn barbs on the back
        i = int(at * LONG); up[i - 9:i + 1] += np.linspace(0, far, 10)
    v = np.where(y < mid, (mid - y) / np.maximum(up, .1), (y - mid) / np.maximum(down, .1)); solid = v < 1
    side = (y - mid) / np.maximum(np.where(y < mid, up, down), .1)
    shade = 2.4 - side * 1.5 - np.abs(side) ** 3 * 1.2 + ndi.gaussian_filter(rng.normal(size=x.shape), (0.7, 3)) * 2.2
    shade += np.where((side > -.62) & (side < -.4), 1.6, 0)                                                        # gleam along the back
    art = np.zeros((high, LONG, 4), np.uint8); art[..., :3] = RAMP[np.clip(np.round(shade), 0, 5).astype(int)]; art[..., 3] = solid * 255
    for i in range(48, LONG - 14, 15):                                                                              # plates
        seam = np.abs(x - i - side * 4) < .8; art[seam & (side < .2) & solid, :3] = INK
        art[(np.abs(x - i - 6) < 2.2) & (np.abs(side + .12) < .1) & solid, :3] = (70, 220, 255)
    for i, cx in enumerate(np.arange(50, LONG - 8, 12.5)):                                                          # suckers
        r = np.interp(cx / LONG, [.2, .5, 1], [4.6, 5.6, 1.6]); cy = mid + wide[int(cx)] * .56; d = np.hypot(x - cx, y - cy)
        for out, colour in ((r + 1.1, INK), (r, RAMP[5]), (r * .72, RAMP[4]), (r * .45, RAMP[1])): art[(d < out) & solid, :3] = colour
    wrap = (x > 20) & (x < 37) & solid; art[wrap, :3] = np.where(((x + y) // 3 % 2 == 0)[wrap][:, None], (150, 140, 168), (92, 84, 118))
    edge = solid & ~ndi.binary_erosion(np.pad(solid, 1), iterations=2)[1:-1, 1:-1]; art[edge, :3] = INK
    return art


class Man:
    def __init__(self, path):
        picture = Image.open(path).convert('RGBA'); art = np.array(picture)
        for part in (CLUB, SHAFT, END, ARM): art[polygon(picture.size, part)] = 0
        lab, n = ndi.label(art[..., 3] > 0, np.ones((3, 3))); size = ndi.sum(lab > 0, lab, range(n + 1)); art[size[lab] < 60] = 0
        self.body = np.zeros((TALL, WIDE, 4), np.uint8); self.body[TOP:TOP + art.shape[0], LEFT:LEFT + art.shape[1]] = art
        self.names = list(MARKS); self.marks = np.array(list(MARKS.values()), float); self.skin = blade_skin()
        self.ys, self.xs = np.mgrid[:TALL, :WIDE] + .5

    def joints(self, pose):
        """Where everything is: landmarks of the body, shoulders, hands."""
        at = dict(zip(self.names, self.marks.copy())); hip = pose['hip']; belt = BELT + hip
        for n in UPPER: at[n] = belt + turned(at[n] - BELT, pose['lean'])
        at['head'] = at['neck'] + turned(at['head'] - at['neck'], pose['head']); at['belt'] = belt
        for n in ('left', 'right'):
            foot = np.array(MARKS[n + '_foot'], float) + pose[n] * (1, -1); top = HIPS[n] + hip
            rest = np.array(MARKS[n + '_foot'], float); knee = np.array(MARKS[n + '_knee'], float)
            thigh, shin = np.hypot(*(knee - HIPS[n])), np.hypot(*(rest - knee)); d = foot - top; far = np.clip(np.hypot(*d), 12, thigh + shin - .5)
            bend = np.arccos(np.clip((thigh ** 2 + far ** 2 - shin ** 2) / (2 * thigh * far), -1, 1))
            at[n + '_knee'] = top + thigh * way(np.degrees(np.arctan2(d[1], d[0]) - bend)); at[n + '_foot'] = foot
            for m in ('_heel', '_toe', '_ankle'): at[n + m] = np.array(MARKS[n + m], float) + foot - rest
        for n, k in CAPE.items(): at[n] = at[n] + hip * (.8, .55) + pose['wind'] * k + turned(at[n] - BELT, pose['lean'] * .35) - (at[n] - BELT)
        knee = at['right_knee'] - MARKS['right_knee']
        for n in ('right_cape', 'right_tatter'): at[n] = np.array(MARKS[n], float) + knee * (1.05, .9) + pose['wind'] * (.12, .3)   # this side hangs over the leading leg
        for n in CAPE: at[n][1] = min(at[n][1], 208)
        grip = at['neck'] + turned(pose['grip'], pose['lean'] * .4)
        lead = at['lead'] + (0, 1); reach = grip - lead; far = np.hypot(*reach)                                        # no longer than the arm
        if far > UPARM + FOREARM - 2: grip = lead + reach / far * (UPARM + FOREARM - 2)
        return at, grip

    def spine(self, grip, angle, limp, bend, count=70):
        """Points along the blade from its butt to its tip. bend: degrees by which the tip trails."""
        s = np.linspace(0, 1, count); out = np.clip((s - .16) / .84, 0, 1)
        a = angle + bend * out ** 1.3 - limp * (34 * out ** 1.1 - 14 + 78 * np.clip((out - .72) / .28, 0, 1) ** 1.2 * 1.0)
        step = np.stack([np.cos(np.radians(a)), np.sin(np.radians(a))], 1) * LONG / (count - 1); line = np.concatenate([[(0, 0)], np.cumsum(step[:-1], 0)])
        return line - line[int(.155 * (count - 1))] + grip

    def ribbon(self, line, flip):
        out = np.zeros((TALL, WIDE, 4), np.uint8); line = line + (LEFT, TOP); lo, hi = np.floor(line.min(0) - 26).astype(int), np.ceil(line.max(0) + 26).astype(int)
        x0, y0, x1, y1 = max(lo[0], 0), max(lo[1], 0), min(hi[0], WIDE), min(hi[1], TALL); px = np.stack([self.xs[y0:y1, x0:x1].ravel(), self.ys[y0:y1, x0:x1].ravel()], 1)
        d = ((px[:, None] - line[None]) ** 2).sum(2); k = d.argmin(1); tan = np.gradient(line, axis=0); tan /= np.hypot(*tan.T)[:, None]; r = px - line[k]
        along = np.clip(k / (len(line) - 1) * LONG + (r * tan[k]).sum(1), -1, LONG); side = tan[k][:, 0] * r[:, 1] - tan[k][:, 1] * r[:, 0]
        if flip: side = -side
        u, v = np.floor(along).astype(int), np.floor(side + 22).astype(int); ok = (u >= 0) & (u < LONG) & (v >= 0) & (v < 44)
        part = np.zeros((len(px), 4), np.uint8); part[ok] = self.skin[v[ok], u[ok]]; out[y0:y1, x0:x1] = part.reshape(y1 - y0, x1 - x0, 4); return out

    @staticmethod
    def limb(d, a, b, bow, sleeve):
        """Two straight pieces from a to b, the elbow on the side of bow."""
        away = b - a; far = np.clip(np.hypot(*away), 4, UPARM + FOREARM - .5); h = np.sqrt(max(UPARM ** 2 - (far / 2) ** 2, 0)); n = np.array((-away[1], away[0])) / max(np.hypot(*away), 1)
        n = n if n[1] > 0 else -n; elbow = a + away / 2 + n * h * bow; pt = lambda p: (p[0] + LEFT, p[1] + TOP)
        for wide, colour in ((17, INK), (13, sleeve[0]), (6, sleeve[1])): d.line([pt(a), pt(elbow)], fill=(*colour, 255), width=wide); d.ellipse([*(np.array(pt(elbow)) - wide / 2), *(np.array(pt(elbow)) + wide / 2)], fill=(*colour, 255))
        for wide, colour in ((14, INK), (10, (112, 104, 140)), (4, (186, 180, 206))): d.line([pt(elbow), pt(b)], fill=(*colour, 255), width=wide)
        for t in (.3, .5, .7): p = elbow + (b - elbow) * t; q = np.array((-(b - elbow)[1], (b - elbow)[0])); q = q / max(np.hypot(*q), 1) * 5; d.line([pt(p - q), pt(p + q + (b - elbow) * .1)], fill=(58, 52, 88, 255), width=2)

    @staticmethod
    def fist(d, p):
        x, y = p[0] + LEFT, p[1] + TOP
        for r, colour in ((7.5, INK), (5.5, (196, 188, 212)), (3, (240, 236, 246))): d.ellipse((x - r, y - r, x + r - (r < 4), y + r - (r < 4) * 2), fill=(*colour, 255))

    def glow(self, sweep):
        """Light left where the outer half of the blade has just been. sweep: spines, oldest first."""
        im = Image.new('RGBA', (WIDE, TALL)); n = len(sweep)
        if n < 2: return im
        big = [np.array(s) + (LEFT, TOP) for s in sweep]
        for i in range(n - 1):
            t = (i + 1) / (n - 1)                                                                                      # 1: newest
            for inner, colour in ((.97 - .62 * t ** .8, (46, 84, 214)), (.975 - .42 * t, (92, 190, 255)), (.985 - .2 * t, (232, 250, 255))):
                k = int(np.clip(inner, 0, .99) * (len(big[0]) - 1)); a, b = big[i][k:], big[i + 1][k:]
                if len(a) > 1: ImageDraw.Draw(im).polygon([tuple(p) for p in a] + [tuple(p) for p in b[::-1]], fill=(*colour, 255))
        return im

    def frame(self, pose, bend=0., sweep=(), wave=None):
        at, grip = self.joints(pose)
        if wave is not None:
            for i, (n, k) in enumerate(CAPE.items()): at[n] = at[n] + np.array((np.sin(wave - i * .9), .6 * np.cos(wave - i * .9))) * 3 * k
        to = np.array([at[n] for n in self.names]); off = np.array((LEFT, TOP)); body = Image.fromarray(warp(self.body, self.marks + off, to + off, 1.4))
        line = self.spine(grip, float(pose['blade']), float(pose['limp']), bend); blade = Image.fromarray(self.ribbon(line, float(pose['blade']) % 360 > 90 and float(pose['blade']) % 360 < 270 and pose['hold'] < .5))
        butt = line[int(.06 * (len(line) - 1))]; picture = self.glow(sweep); front = pose['over'] > .5
        d = lambda: ImageDraw.Draw(picture); cloth, coat = ((78, 58, 68), (118, 88, 90)), ((26, 30, 72), (46, 58, 118))
        if not front: picture.alpha_composite(blade)
        picture.alpha_composite(body)
        if pose['hold'] > .5:                                                                                        # the other hand comes from under the cape
            back = at['left_shoulder'] + turned((14, 10), pose['lean'])
            reach = butt - back; far = np.hypot(*reach); 
            if far > UPARM + FOREARM - 2: back = butt - reach / far * (UPARM + FOREARM - 2)
            self.limb(d(), back, butt, 1, cloth)
        if front: picture.alpha_composite(blade)
        self.limb(d(), at['lead'] + (0, 1), grip, 1, coat)
        if pose['hold'] > .5: self.fist(d(), butt)
        self.fist(d(), grip)
        a = np.array(picture); a[TOP + 214:] = 0                                                                     # what is driven into the floor
        return small(Image.fromarray(a))


def small(picture):
    w, h = round(WIDE * SMALL), round(TALL * SMALL); a = np.array(picture.convert('RGBa').resize((w, h), Image.LANCZOS).convert('RGBA'))
    a[..., 3] = np.where(a[..., 3] >= 128, 255, 0); a[a[..., 3] == 0] = 0; return a


# ---- timing ----------------------------------------------------------------------------------------------------------
EASE = {'in': lambda t: t ** 2.4, 'out': lambda t: 1 - (1 - t) ** 2.2, 'both': lambda t: t * t * (3 - 2 * t), 'snap': lambda t: 1 - (1 - t) ** 3.4}
CUTS = {'raised>cleave', 'leapt>cleave', 'low>rise'}
# from > to: pose, frames, easing
WAYS = {
    'stand>raised': [('low', 5, 'both'), ('raised', 8, 'out')], 'rise>raised': [('raised', 8, 'both')], 'raised>cleave': [('cleave', 5, 'snap')], 'cleave>low': [('low', 8, 'both')], 'low>rise': [('rise', 5, 'snap')],
    'cleave>stand': [('low', 6, 'both'), ('stand', 9, 'both')], 'rise>stand': [('raised', 6, 'both'), ('stand', 8, 'both')], 'cleave>raised': [('raised', 9, 'both')],
    'low>leapt': [('leapt', 6, 'snap')], 'stand>low': [('low', 8, 'both')], 'rise>low': [('low', 8, 'both')], 'leapt>cleave': [('cleave', 4, 'snap')],
    'stand>upright': [('low', 4, 'both'), ('upright', 7, 'out')], 'upright>stab': [('stab', 3, 'snap')], 'stab>stand': [('upright', 6, 'both'), ('stand', 9, 'both')], 'stab>raised': [('raised', 9, 'both')], 'stab>low': [('low', 8, 'both')],
    **{f'{n}>kneel': [('kneel', 11, 'both')] for n in ('stand', 'raised', 'cleave', 'low', 'rise', 'upright', 'stab')}, 'kneel>stand': [('upright', 9, 'both'), ('stand', 10, 'both')],
    'leapt>kneel': [('kneel', 5, 'out')], 'stand>drag': [('drag', 5, 'both')], 'run>raised': [('raised', 9, 'both')], 'run>low': [('low', 6, 'both')], 'run>upright': [('upright', 8, 'both')],
    'leapt>stand': [('low', 5, 'out'), ('stand', 9, 'both')],
}
TURN = {('low', 'rise'): -360, ('leapt', 'cleave'): 0}
# name: frames, frames a second, breath
HOLDS = dict(stand=(12, 9, 1.8), raised=(8, 13, 1.6), cleave=(8, 12, 1.), low=(8, 13, 1.4), rise=(8, 12, 1.2), leapt=(6, 14, .6), upright=(8, 14, 1.2), stab=(8, 12, 1.2), kneel=(12, 7, 2.6))


def nearest(a, b, cut):
    """The end pose with its blade angle written so that the turn goes over the top, never through the floor or his body."""
    b = {k: v.copy() for k, v in b.items()}; best = [b['blade'] + k * 360 for k in (-1, 0, 1)]
    if cut == 'low>rise': b['blade'] = np.array(min(best, key=lambda v: abs(v - (a['blade'] - 234) )))
    else: b['blade'] = np.array(min((v for v in best), key=lambda v: abs(v - a['blade']) + (400 if over_floor(float(a['blade']), float(v)) else 0)))
    return b


def over_floor(a, b): return any(60 < v % 360 < 120 for v in np.linspace(a, b, 12)[1:-1]) and not (70 < a % 360 < 100 or 70 < b % 360 < 100)


def motions(man):
    jobs = {}                                                                                                        # name -> list of (pose, bend, sweep, wave), fps, loop
    for n, (count, fps, deep) in HOLDS.items():
        out = []
        for i in range(count):
            a = 2 * np.pi * i / count; p = full(n); p['hip'] = p['hip'] + (0, deep * (1 - np.cos(a)) / 2); p['lean'] = p['lean'] + deep * .5 * np.sin(a - .5); p['head'] = p['head'] - deep * .4 * np.sin(a - 1); p['grip'] = p['grip'] + (0, deep * .5 * np.sin(a - .8))
            out.append((p, 1.5 * np.sin(a) * float(p['limp']), (), a))
        jobs[n] = (out, fps, True)
    out = []
    for i in range(14):                                                                                               # walking: planted feet slide back evenly
        t = i / 14; a = 2 * np.pi * t; p = full('stand')
        step = lambda t: (20 * (1 - 4 * t), 0) if t < .5 else (-20 * np.cos(2 * np.pi * (t - .5)), 13 * np.sin(2 * np.pi * (t - .5)))
        p['left'], p['right'] = np.array(step(t), float), np.array(step((t + .5) % 1), float); p['hip'] = np.array((3., 3 + 3 * np.cos(2 * a - .6))); p['lean'] = np.array(5 + 1.5 * np.cos(2 * a)); p['grip'] = p['grip'] + (0, 1.5 * np.cos(2 * a - 1))
        p['blade'] = p['blade'] + 2 * np.sin(2 * a - 1); p['wind'] = np.array((-5., -1.)); out.append((p, 3 * np.sin(2 * a - 2), (), 2 * a))
    jobs['walk'] = (out, 14, True)
    out = []
    for i in range(12):                                                                                               # running, the blade trailing behind
        t = i / 12; a = 2 * np.pi * t; p = full('drag'); hold = .4
        step = lambda t: (30 - 60 * t / hold, 0) if t < hold else (-30 * np.cos(np.pi * (t - hold) / (1 - hold)), 26 * np.sin(np.pi * (t - hold) / (1 - hold)))
        p['left'], p['right'] = np.array(step(t), float) + (18, 0), np.array(step((t + .5) % 1), float) + (-8, 0); p['hip'] = p['hip'] + (0, 3 * np.cos(2 * a)); p['lean'] = p['lean'] + 2 * np.cos(2 * a - .8)
        p['blade'] = p['blade'] + 3 * np.sin(2 * a - 1); out.append((p, 4 * np.sin(2 * a - 2), (), 2 * a))
    jobs['run'] = (out, 20, True)
    for name, keys in {**WAYS, 'turn': [('stand', 7, 'out')]}.items():
        start = 'turned' if name == 'turn' else name.split('>')[0].replace('run', 'drag'); now = full(start); out = []; clock = 0.; cut = name in CUTS; old = float(now['blade']); trail = []
        for goal, count, ease in keys:
            end = nearest(now, full(goal), name)
            for i in range(1, count + 1):
                t = EASE[ease](i / (count + (0 if cut else 1))); p = mix(now, end, t); lag = np.sin(np.pi * i / (count + 1)); swing = np.sign(end['blade'] - now['blade'])
                p['wind'] = p['wind'] + np.array((-10., -5.)) * lag * (1 if abs(end['hip'][0] - now['hip'][0]) > 8 else .3)
                speed = float(p['blade']) - old; bend = float(np.clip(-speed * .22, -26, 26)); clock += .5; sweep = ()
                p['over'], p['hold'] = (end if t > .35 else now)['over'], (end if t > .3 else now)['hold']
                if cut:                                                                                              # the path between this frame and the last ones
                    t0 = EASE[ease](max(0, (i - 1.7) / count)); path = []
                    for u in np.linspace(t0, t, 14): q = mix(now, end, u); _, g = man.joints(q); path.append(man.spine(g, float(q['blade']), 0, bend))
                    sweep = path
                old = float(p['blade']); out.append((p, bend, sweep, clock))
            now = end
        if cut:                                                                                                      # it swings past, and the light dies away
            for i, (past, keep) in enumerate(((5, 9), (3, 5))): p = {k: v.copy() for k, v in now.items()}; p['blade'] = p['blade'] + past * swing * (0 if goal == 'cleave' else 1); p['hip'] = p['hip'] + (2, past * .5); out.append((p, 0., trail_of(sweep, keep), clock + i))
        jobs[name.replace('drag', 'run')] = (out, 40 if cut or name in ('upright>stab', 'low>leapt') else FPS, False)
    return jobs


def trail_of(sweep, keep): return sweep[-keep:]


MAN = None
def prepare(path): global MAN; MAN = Man(path)
def paint(job): return MAN.frame(job[0], job[1], job[2], job[3])


if __name__ == '__main__':
    project = Path(sys.argv[1]); path = project / 'assets/sprites/boss/human.png'; man = Man(path); jobs = motions(man)
    if len(sys.argv) > 2:
        prepare(path); rows = [[paint(j) for j in (jobs[n][0][:1] if '>' not in n and n != 'walk' else jobs[n][0])] for n in sys.argv[3:]]
        w, h = max(len(r) for r in rows), len(rows); a = np.zeros((h * rows[0][0].shape[0], w * rows[0][0].shape[1], 4), np.uint8) + np.array((120, 110, 140, 255), np.uint8)
        for y, r in enumerate(rows):
            for x, f in enumerate(r): spot = a[y * f.shape[0]:(y + 1) * f.shape[0], x * f.shape[1]:(x + 1) * f.shape[1]]; spot[f[..., 3] > 0] = f[f[..., 3] > 0]
        Image.fromarray(a).convert('RGB').save(sys.argv[2])
    else:
        every, spans = [], []
        for n, (poses, fps, loop) in jobs.items(): spans.append((n, len(every), len(poses), fps, loop)); every += poses
        with Pool(4, prepare, (path,)) as pool: frames = pool.map(paint, every, 4)
        pack(project, 'assets/sprites/boss/human_moves.png', 'scenes/boss/HumanFrames.tres', frames, spans)
