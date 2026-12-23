"""
The armoured man grown into the kraken (second phase of the final boss). He stands in the fold below the head: legs and hips are
inside, both forearms are swallowed by coiled flesh, the rest of him moves freely.
Writes core_moves.png and CoreFrames.tres: sink (once), bound, hurt, limp. One pixel is one pixel of the kraken picture.
Usage: python3 -I make_core.py <project> [preview.png]
"""
import sys
from multiprocessing import Pool
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
from PIL import Image, ImageDraw
from make_armor_poses import Armour, Body, full, LEFT, TOP

W, H, AT, SCALE = 176, 160, np.array((88., 124.)), 1.12              # AT: the waist, where the folds of the kraken meet
FOLD = (257, 141)                                                  # the same place in the kraken picture
INK = (10, 14, 50)
FLESH = np.array([(17, 24, 78), (28, 42, 112), (44, 64, 154), (66, 90, 194), (112, 134, 222), (196, 206, 238)], np.uint8)
STEEL = np.array([(13, 14, 44), (28, 33, 76), (46, 56, 112), (86, 102, 176), (150, 168, 226), (232, 238, 255)], np.uint8)
CYAN, WHITE = (52, 190, 232), (214, 252, 255)
YS, XS = np.mgrid[:H, :W] + .5
SMOOTH = lambda t: float(np.clip(t, 0, 1) ** 2 * (3 - 2 * np.clip(t, 0, 1)))


def curve(points, count=60):
    """A soft line through the points (Catmull-Rom)."""
    p = np.array(points, float); p = np.concatenate([[2 * p[0] - p[1]], p, [2 * p[-1] - p[-2]]]); out = []
    for i in range(1, len(p) - 2):
        t = np.linspace(0, 1, count // (len(p) - 3), endpoint=i == len(p) - 3)[:, None]; a, b, c, d = p[i - 1:i + 3]
        out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
    return np.concatenate(out)


def tube(art, points, wide, ramp=FLESH, suckers=0, vein=-1., rings=0, light=0.):
    """A round limb along the points. wide: half widths from its root to its end. vein: where the light running through it is (0 to 1)."""
    line = curve(points); n = len(line); r = np.interp(np.linspace(0, 1, n), np.linspace(0, 1, len(wide)), wide)
    v = np.stack([XS.ravel(), YS.ravel()], 1)[:, None] - line[None]; d = np.sqrt((v ** 2).sum(2)); k = (d - r).argmin(1); rows = np.arange(len(k)); far = d[rows, k]; rad = r[k]
    tan = np.gradient(line, axis=0); tan /= np.maximum(np.hypot(*tan.T), .01)[:, None]; off = v[rows, k]
    side = off / np.maximum(rad, .1)[:, None]; up = -(side[:, 0] * .45 + side[:, 1] * .9)                     # lit from above left
    inside, rim = far < rad, (far < rad + 1.1) & (rad > .4); shade = 2.2 + up * 2.6 + light; flat = art.reshape(-1, 4)
    along = k / (n - 1); length = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(line, axis=0).T))])[k]
    if rings: shade = np.where((length % rings) < 1.2, 0, shade)
    flat[rim] = (*INK, 255); flat[inside, :3] = ramp[np.clip(np.round(shade), 0, 5).astype(int)][inside]
    across = tan[k][:, 0] * off[:, 1] - tan[k][:, 1] * off[:, 0]
    thread = inside & (np.abs(across + rad * .15) < .8) & (rad > 2)
    if vein >= 0: flat[thread, :3] = np.where((np.abs(along - vein) < .16)[thread][:, None], WHITE, np.where((np.abs(along - vein) < .4)[thread][:, None], CYAN, flat[thread, :3]))
    if suckers:
        for s in np.arange(suckers * .7, length.max(), suckers):
            i = int(np.searchsorted(np.concatenate([[0], np.cumsum(np.hypot(*np.diff(line, axis=0).T))]), s)); i = min(i, n - 1)
            if r[i] < 2.5: continue
            c = line[i] + np.array((-tan[i][1], tan[i][0])) * r[i] * .55; q = r[i] * .42; e = np.hypot(XS - c[0], YS - c[1])
            for size, colour in ((q + .9, INK), (q, FLESH[5]), (q * .62, FLESH[3]), (q * .3, FLESH[0])): art[(e < size) & (art[..., 3] > 0), :3] = colour


RIDGE = np.array([(-90, 38), (-77, 31.5), (-56, 20), (-35, 10.5), (-18, 4.5), (-3, 1.5), (6, 2), (17, 8), (30, 13), (45, 17), (62, 21), (90, 28)], float)      # top of the front folds, seen from the waist


def fold(art, picture, swell, glow, beat):
    """The folds of the kraken picture itself in front of him, pushed up a little where he is held. Light runs through them."""
    x = XS - AT[0]; near = np.exp(-(x / 24.) ** 2); rise = swell * near; top = np.interp(x, *RIDGE.T) + AT[1] - rise; deep = YS - top
    row = np.clip((np.interp(x, *RIDGE.T) + FOLD[1] + deep + rise * np.clip(deep / 30, 0, 1)).astype(int), 0, picture.shape[0] - 1); col = np.clip((x + FOLD[0]).astype(int), 0, picture.shape[1] - 1)
    part = picture[row, col]; fade = 30 + 4 * np.sin(x * .4); mask = (deep >= 0) & (deep < fade) & (np.abs(x) < 84) & (part[..., 3] > 0)
    art[mask] = part[mask]; art[(deep >= -1.3) & (deep < 0) & (np.abs(x) < 60)] = (*INK, 255); art[mask & (deep < 1.6) & (np.abs(x) < 46), :3] = FLESH[5]; art[mask & (deep >= 1.6) & (deep < 3) & (np.abs(x) < 40), :3] = FLESH[4]
    for i, (far, slant) in enumerate(((-34, -.9), (-15, -.55), (1, .1), (16, .5), (36, .9))):
        lit = np.sin(beat - deep * .22 - i * .7) * glow; bright = mask & (np.abs(x - far - slant * deep - 1.6 * np.sin(deep * .5)) < .8) & (deep > 5) & (deep < 24)
        art[bright & (lit > .25), :3] = CYAN; art[bright & (lit > .8), :3] = WHITE


class Core:
    def __init__(self, project):
        self.rig = Armour(project / 'assets/sprites/boss/armor_walk.png'); self.plate = self.rig.pad; empty = np.zeros_like(self.rig.pad)
        self.picture = np.array(Image.open(project / 'assets/sprites/boss/kraken.png').convert('RGBA')); self.rig.arms = {n: empty for n in self.rig.arms}

    def man(self, chest, head):
        pose = full('stand'); pose.update(chest=np.array(float(chest)), head=np.array(float(head)), hip=np.array((0., 0.)), pelvis=np.array(0.), far_foot=np.array((-10., 5., 24.)), near_foot=np.array((10., 4., 24.)))
        art = Image.fromarray(self.rig.frame(Body(pose).step(pose, 0))); w, h = round(art.width * SCALE), round(art.height * SCALE)
        a = np.array(art.convert('RGBa').resize((w, h), Image.LANCZOS).convert('RGBA')); a[..., 3] = np.where(a[..., 3] > 120, 255, 0); a[a[..., 3] == 0] = 0
        return Image.fromarray(a)

    def frame(self, sink=1., sleeve=1., breath=0., chest=-3., head=0., glow=.6, beat=0., open_=0., slump=0., reach=1.):
        """sink: how deep he is. sleeve: how much of his forearms is swallowed. open_: the hole around him gapes. slump: he hangs."""
        art = np.zeros((H, W, 4), np.uint8); lift = (1 - sink) * 28; up = np.array((0., -lift - breath))
        x, y = (XS - AT[0]), (YS - AT[1]); hole = 1 + .35 * open_
        for size, colour in ((1.12, INK), (1.03, FLESH[2]), (.95, CYAN if open_ > .3 else FLESH[1]), (.9, (22, 60, 140) if open_ > .1 else INK), (.8, (8, 10, 36))):
            art[(x / (30 * hole * size)) ** 2 + ((y - 3) / (12 * hole * size)) ** 2 < 1] = (*colour, 255)
        waist = AT + up
        bend = lambda v: np.array((v[0] * np.cos(np.radians(chest)) - v[1] * np.sin(np.radians(chest)), v[0] * np.sin(np.radians(chest)) + v[1] * np.cos(np.radians(chest))))
        shoulders = {-1: waist + bend((-15., -31)), 1: waist + bend((13.5, -33))}; arms = {}
        for s, top in shoulders.items():
            free = np.array((s * 44., -38.)); held = np.array((s * 47., 17. + 1.2 * np.sin(beat + s)))
            hand = AT + held * (1, 1) if reach >= 1 else waist + free + (AT + held - waist - free) * reach
            hand = hand; way = hand - top; far = np.hypot(*way); half = max(27., far / 2 + .1); n = np.array((-way[1], way[0])) / far * -s
            elbow = top + way / 2 - n * np.sqrt(max(half ** 2 - far ** 2 / 4, 0)) * (.9 if slump < .5 else -.5); arms[s] = top, elbow, hand
            tube(art, [elbow, elbow + (hand - elbow) * .5, hand], [4.4, 4.8, 4.], STEEL, rings=7)
            tube(art, [top, top + (elbow - top) * .5, elbow], [5.6, 5., 4.4], STEEL)
            e = np.hypot(XS - elbow[0], YS - elbow[1]); art[e < 5.4] = (*INK, 255); art[e < 4.2] = (*STEEL[4], 255); art[e < 1.9] = (*CYAN, 255)
        picture = Image.fromarray(art); body = self.man(chest, head); cut = np.array(body)
        spot = np.round(waist - np.array(((LEFT + 41) * SCALE, (TOP + 60) * SCALE))).astype(int); layer = Image.new('RGBA', (W, H)); layer.paste(body, tuple(int(v) for v in spot)); a = np.array(layer)
        a[YS > AT[1] + 9] = 0                                                                                           # what is inside
        solid = a[..., 3] > 0; near = solid | np.roll(solid, 1, 0) | np.roll(solid, -1, 0) | np.roll(solid, 1, 1) | np.roll(solid, -1, 1)
        edge = np.zeros_like(a); edge[near] = (*INK, 255); edge[YS > AT[1] + 9] = 0; picture.alpha_composite(Image.fromarray(edge)); picture.alpha_composite(Image.fromarray(a)); art = np.array(picture)
        for s, (top, elbow, hand) in arms.items():                                                                     # shoulder plates over the arms
            c = top + bend((s * 1.5, -.5)); e = ((XS - c[0]) / 1.15) ** 2 + (YS - c[1]) ** 2
            for r, colour in ((8.6, INK), (7.4, STEEL[2]), (5.8, STEEL[3])): art[e < r * r] = (*colour, 255)
            art[(e < 52) & (YS < c[1] - 3) & (e > 20)] = (*STEEL[5], 255); art[e < 8] = (*INK, 255); art[e < 4.4] = (*CYAN, 255)
        # flesh that climbs out of the folds, up his forearms
        for s, (top, elbow, hand) in arms.items():
            g = SMOOTH(sleeve)
            if g < .03: continue
            deep = AT + (s * 56, 40); goal = hand + (elbow - hand) * .56; t = min(1., g * 1.5)
            line = [deep, deep + (hand - deep) * min(1, t * 1.4), deep + (hand - deep) * t + (goal - hand) * max(0, (g - .66) * 2.94)]
            if t < 1: line = [deep, deep + (hand - deep) * t * .6 + (s * 4, 0), deep + (hand - deep) * t]
            tube(art, line, [13, 10.5, 6.8] if t >= 1 else [12, 8, 2.5], suckers=7.5, vein=(1.2 - (beat / 6.28 + (s > 0) * .4) % 1.6))
            if g > .9:
                w = elbow - hand; w = w / max(np.hypot(*w), 1); q = np.array((-w[1], w[0]))
                for off, long in ((-5, 13), (0, 8), (5, 11)): tube(art, [goal - w * 3 + q * off, goal + q * off * 1.1 + w * long * .5, goal + q * off * .45 + w * long], [2.6, 2., .5], light=.5)
        fold(art, self.picture, 6 * sink - 7 * open_ + .5 * np.sin(beat), glow, beat)
        grow = SMOOTH((sink - .72) / .28) * SMOOTH(sleeve * 1.3)                                                        # strands holding his waist and ribs
        if grow > .05:
            for i, (a, b, c, wide) in enumerate((((-20, 9), (-15, -7), (-3, -13), 4.2), ((21, 12), (15, -6), (4, -9), 3.8), ((-27, 12), (-20, -14), (-12, -22), 2.6), ((27, 14), (19, -14), (11, -23), 2.6))):
                a, b, c = (np.array(v, float) + AT for v in (a, b, c)); b = b + (0, -breath * .7); c = c + (0, -breath)
                tube(art, [a, a + (b - a) * grow, a + (b - a) * grow + (c - b) * grow], [wide, wide * .8, wide * .25], vein=(beat / 6.28 + i * .37) % 1.4)
        return art


def motions():
    out = {}; n = 34; frames = []
    for i in range(n):                                                                                                   # half a breath of struggle, then he is drawn in
        t = i / (n - 1); sink = SMOOTH((t - .12) / .56) ; jerk = 1.4 * np.sin(i * 1.9) * (1 - t); gape = np.interp(t, [0, .1, .55, .78, 1], [.1, .8, .75, .2, 0])
        frames.append(dict(sink=sink, sleeve=float(np.clip((t - .2) / .62, 0, 1)), reach=float(np.clip((t - .05) / .5, 0, .999)) if t < .55 else 1., breath=0, chest=np.interp(t, [0, .3, .6, .8, 1], [2, -9, -13, -6, -3]) + jerk, head=np.interp(t, [0, .3, .62, .82, 1], [4, -14, -24, 6, 0]) + jerk, glow=1., beat=i * .6, open_=gape))
    out['sink'] = frames, 15, False; frames = []
    for i in range(24):
        a = 2 * np.pi * i / 24; frames.append(dict(breath=1.1 + 1.1 * np.sin(a), chest=-3 + 1.6 * np.sin(a - .6), head=1 + 3 * np.sin(a - 1.2), beat=a, glow=.62 + .38 * np.sin(a)))
    out['bound'] = frames, 11, True
    out['hurt'] = [dict(chest=c, head=h, beat=1. + i, glow=1., breath=b) for i, (c, h, b) in enumerate(((-11, -22, 0), (-13, -20, 1), (-9, -10, 1), (-5, -3, 1)))], 16, False
    out['limp'] = [dict(chest=np.interp(i, [0, 9], [-3, 13]), head=np.interp(i, [0, 9], [0, 36]), glow=0., beat=0., slump=0., breath=-float(np.interp(i, [0, 9], [0, 2]))) for i in range(10)], 12, False
    return out


CORE = None
def prepare(project): global CORE; CORE = Core(project)
def paint(job): return CORE.frame(**job)


if __name__ == '__main__':
    project = Path(sys.argv[1]); jobs = motions(); every, spans = [], []
    for n, (poses, fps, loop) in jobs.items(): spans.append((n, len(every), len(poses), fps, loop)); every += poses
    with Pool(4, prepare, (project,)) as pool: frames = pool.map(paint, every, 2)
    if len(sys.argv) > 2:
        kraken = Image.open(project / 'assets/sprites/boss/kraken.png').convert('RGBA'); pick = [0, 5, 9, 12, 15, 18, 22, 26, 30, 33, 40, 50, 59, 71]; w, h = 250, 160; S = Image.new('RGB', (5 * w * 2, 3 * h * 2))
        for j, i in enumerate(pick):
            back = Image.new('RGBA', kraken.size, (14, 18, 34, 255)); back.alpha_composite(kraken); back.alpha_composite(Image.fromarray(frames[i]), (257 - int(AT[0]), 141 - int(AT[1])))
            S.paste(back.crop((257 - 125, 32, 257 + 125, 192)).resize((w * 2, h * 2), 0).convert('RGB'), (j % 5 * w * 2, j // 5 * h * 2))
        S.save(sys.argv[2]); sys.exit()
    cols = 12; sheet = np.zeros(((len(frames) + cols - 1) // cols * H, cols * W, 4), np.uint8); out = ['[gd_resource type="SpriteFrames" format=3]\n', '[ext_resource type="Texture2D" path="res://assets/sprites/boss/core_moves.png" id="0"]\n']
    for i, f in enumerate(frames):
        x, y = i % cols * W, i // cols * H; sheet[y:y + H, x:x + W] = f; out.append(f'[sub_resource type="AtlasTexture" id="f{i}"]\natlas = ExtResource("0")\nregion = Rect2({x}, {y}, {W}, {H})\n')
    Image.fromarray(sheet).save(project / 'assets/sprites/boss/core_moves.png')
    anims = ['{\n"frames": [' + ', '.join(f'{{\n"duration": 1.0,\n"texture": SubResource("f{i}")\n}}' for i in range(at, at + n)) + f'],\n"loop": {str(loop).lower()},\n"name": &"{key}",\n"speed": {float(fps)}\n}}' for key, at, n, fps, loop in spans]
    (project / 'scenes/boss/CoreFrames.tres').write_text('\n'.join(out) + '\n[resource]\nanimations = [' + ', '.join(anims) + ']\n'); print('core', len(frames), 'frames', sheet.shape)
