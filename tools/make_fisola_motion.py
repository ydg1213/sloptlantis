"""
More frames for Fisola's walk, jump, fall, landing and swim, her two ways to open a chest and her upward strikes.
The drawings in assets/sprites/fisola are bent on their own pixel grid (inbetween.py); only the walking legs are drawn anew,
because both walking drawings have the same leg in front. Run it after unify_fisola.py.
Usage: python3 -I make_fisola_motion.py <project_dir>     Writes sprites/fisola/moves.png and scenes/player/FisolaFrames.tres.
"""
import re, sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
from PIL import Image
from scipy import ndimage as ndi
from inbetween import warp, ease

ROOT = Path(sys.argv[1])
ART = ROOT / 'assets/sprites/fisola'
N, ZOOM, COLS = 80, 2, 12
OUTLINE, INNER = (27, 18, 44), (38, 26, 70)
FLOOR = 64                                   # row of the outline under her feet

# landmarks: tip and root of the braid's fin, braid, crown, brow, ear, face, hip, foot, hand
MARKS = {
    'idle_0': [(25, 50), (32, 46), (33, 38), (42, 17), (50, 25), (52, 32), (43, 32), (42, 47), (42, 62), (47, 46)],
    'action/jump': [(23, 53), (33, 50), (31, 42), (47, 23), (59, 33), (62, 36), (53, 39), (45, 50), (42, 62), (37, 44)],
    'action/fall': [(28, 57), (36, 50), (37, 43), (47, 22), (60, 31), (62, 35), (54, 37), (51, 48), (51, 62), (38, 39)],
    'action/heavy_land_1': [(27, 56), (33, 50), (34, 44), (49, 34), (58, 43), (61, 48), (51, 48), (42, 57), (50, 62), (46, 54)],
    'action/swim_0': [(12, 35), (23, 32), (30, 31), (47, 22), (57, 30), (58, 37), (49, 38), (36, 44), (24, 45), (57, 41)],
    'action/swim_1': [(15, 31), (26, 30), (32, 29), (47, 19), (56, 28), (59, 34), (49, 35), (40, 41), (33, 51), (32, 35)],
    'action/swim_2': [(11, 34), (22, 32), (30, 31), (49, 22), (58, 31), (60, 36), (51, 37), (39, 45), (25, 48), (36, 42)],
    'action/swim_3': [(12, 35), (23, 33), (30, 31), (46, 22), (57, 31), (58, 36), (48, 37), (35, 45), (34, 54), (48, 43)],
    'action/dive_0': [(13, 30), (25, 30), (31, 31), (46, 21), (57, 31), (57, 36), (48, 38), (33, 44), (24, 48), (57, 41)],
}
FIN, ROOT_, BRAID, CROWN, BROW, EAR, FACE, HIP, FOOT, HAND = range(10)
REACH = .3                                   # a hand that is drawn elsewhere in the next drawing goes only this far towards it


def bare(name):
    """The drawing on its own pixel grid, without the outer outline."""
    a = np.array(Image.open(ART / f'{name}.png').convert('RGBA'))[::ZOOM, ::ZOOM].copy()
    a[(a[..., :3] == OUTLINE).all(-1)] = 0
    return a


def lined(a):
    a = a.copy(); solid = a[..., 3] > 0
    parts, n = ndi.label(solid, np.ones((3, 3)))
    if n > 1:
        big = ndi.sum(solid, parts, range(n + 1)); a[(big[parts] < 6)] = 0; solid = a[..., 3] > 0
    holes = ndi.binary_fill_holes(solid) & ~solid              # single missing pixels inside
    lab, k = ndi.label(holes)
    for i in range(1, k + 1):
        if (lab == i).sum() > 2: continue
        for y, x in np.argwhere(lab == i): a[y, x] = a[y, x - 1] if a[y, x - 1, 3] else (*INNER, 255)
    solid = a[..., 3] > 0
    a[ndi.binary_dilation(solid) & ~solid] = (*OUTLINE, 255)
    return a


def bend(name, **moves):
    """The drawing with some landmarks moved by (dx, dy). `all` moves everything."""
    src = np.array(MARKS[name], float); dst = src.copy(); shift = moves.pop('all', (0, 0))
    for k, d in moves.items(): dst[globals()[k]] += d
    out = warp(bare(name), src, dst, 1.3) if moves else bare(name)
    return np.roll(out, (int(round(shift[1])), int(round(shift[0]))), (0, 1))


def tween(a, b, t, extra=None):
    """How the way from drawing a to drawing b looks at t (0 to 1)."""
    if t <= 0: return bend(a)
    if t >= 1: return bend(b)
    la, lb = np.array(MARKS[a], float), np.array(MARKS[b], float); now = la + (lb - la) * t
    far = np.linalg.norm(la[HAND] - lb[HAND]) > 9
    name, own, other, part = (a, la, lb, t) if t < .5 else (b, lb, la, 1 - t)
    if far: now[HAND] = own[HAND] + (now.mean(0) - own.mean(0)) + (other[HAND] - own[HAND]) * REACH * part
    if extra is not None: now = now + extra
    return warp(bare(name), own, now, 1.3)


# ---- walking ----
def body_without_legs(name):
    a = bare(name); rgb = a[..., :3].astype(int); r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    ys, xs = np.mgrid[:N, :N]
    skin = (a[..., 3] > 0) & (r > 150) & (r > g + 15) & (r > b - 10)
    zone = (ys >= 46) & (xs >= 32) & (xs <= 50)
    legs = skin & zone
    dark = (a[..., 3] > 0) & (rgb.sum(-1) < 240) & zone & ndi.binary_dilation(legs, np.ones((3, 3)))
    gone = legs | dark | ((ys >= 55) & (xs >= 33))
    a[gone] = 0
    blue = (a[..., 3] > 0) & ~skin & (rgb.sum(-1) > 300) & (ys >= 43) & (ys < 55) & (xs >= 33)
    _, (iy, ix) = ndi.distance_transform_edt(~blue, return_indices=True)
    for y in range(45, 53):                  # closes the skirt where the leg was
        row = np.nonzero((a[y, 33:50, 3] > 0))[0]
        if len(row) < 2: continue
        for x in range(33 + row.min(), 33 + row.max() + 1):
            if not a[y, x, 3]: a[y, x] = a[iy[y, x], ix[y, x]]
    return a


SKIN = {'near': ((247, 208, 197), (226, 172, 172)), 'far': ((232, 166, 180), (186, 122, 158))}


def leg(hip, foot, which, pitch):
    """A leg of two bones with a small foot; the knee points forward."""
    hip, foot = np.array(hip, float), np.array(foot, float)
    reach = foot - hip; far = np.linalg.norm(reach); a, b = 7.6, 7.6
    if far > a + b - .1: reach *= (a + b - .1) / far; far = a + b - .1; foot = hip + reach
    along = far / 2; out = np.sqrt(max(0, a * a - along * along)); d = reach / far
    knee = hip + d * along + np.array((d[1], -d[0])) * out
    big = 6; img = np.zeros((N * big, N * big), np.uint8)
    yy, xx = np.mgrid[:N * big, :N * big] / big + .5 / big
    def bone(p, q, w0, w1):
        v = q - p; t = np.clip(((xx - p[0]) * v[0] + (yy - p[1]) * v[1]) / max(v @ v, 1e-6), 0, 1)
        return np.hypot(xx - p[0] - t * v[0], yy - p[1] - t * v[1]) < w0 + (w1 - w0) * t
    toe = foot + 2.6 * np.array((np.cos(pitch), np.sin(pitch)))
    m = bone(hip, knee, 2.7, 2.0) | bone(knee, foot, 2.0, 1.4) | bone(foot, toe, 1.4, 1.0)
    m = m.reshape(N, big, N, big).mean((1, 3)) > .5
    out_ = np.zeros((N, N, 4), np.uint8); out_[m] = (*SKIN[which][0], 255)
    edge = m & ~np.roll(m, 1, 1); out_[edge & (np.mgrid[:N, :N][0] > hip[1] + 4)] = (*SKIN[which][1], 255)   # shade at the back
    return out_


def over(*layers):
    out = np.zeros((N, N, 4), np.uint8)
    for l in layers: out = np.where(l[..., 3:] > 0, l, out)
    return out


def walk(count=12):
    upper = {n: body_without_legs(n) for n in ('walk_0', 'walk_1')}
    marks = {'walk_0': [(21, 47), (30, 43), (31, 37), (42, 18), (50, 24), (55, 33), (34, 44), (44, 38), (41, 47), (47, 40)],
             'walk_1': [(28, 50), (30, 43), (31, 37), (40, 18), (50, 25), (55, 32), (35, 43), (43, 38), (41, 47), (50, 46)]}
    frames = []
    for i in range(count):
        t = i / count; swing = .5 - .5 * np.cos(2 * np.pi * t)          # 0: arm back, near leg in front; 1: the other way
        a, b = np.array(marks['walk_0'], float), np.array(marks['walk_1'], float); now = a + (b - a) * swing
        now[0] += (0, 2.2 * np.sin(4 * np.pi * t - 1)); now[2] += (0, .8 * np.sin(4 * np.pi * t))
        name = 'walk_0' if swing < .5 else 'walk_1'
        top = warp(upper[name], marks[name], now, 1.3)
        dip = int(round(.9 * np.cos(4 * np.pi * t)))                    # lowest when both feet are on the ground
        top = np.roll(top, dip, 0)
        def step(p):
            p %= 1
            if p < .5: x, y, tilt = 7.5 - 30 * p, 0, 0 if p > .08 else -.35
            else:
                q = (p - .5) * 2; x, y, tilt = -7.5 + 15 * ease(q), 6 * np.sin(np.pi * q ** .8), .9 * (1 - q) - .35 * q
            return np.array((42.5 + x, FLOOR - 2.4 - y)), tilt
        fn, tn = step(t); ff, tf = step(t + .5)
        near, far = leg((42, 48 + dip), fn, 'near', tn), leg((43.5, 48 + dip), ff, 'far', tf)
        rim = np.zeros((N, N, 4), np.uint8); m = near[..., 3] > 0
        rim[ndi.binary_dilation(m) & ~m & ((far[..., 3] > 0) | (top[..., 3] > 0)) & (np.mgrid[:N, :N][0] > 48)] = (*INNER, 255)
        frames.append(lined(over(far, top, rim, near)))
    return frames


# ---- air ----
def jump():
    """From taking off (fastest) to the top. The game picks the frame by the speed."""
    out = []
    for i in range(6):
        q = i / 5; s = 1 - q
        out.append(lined(bend('action/jump', CROWN=(0, -2.6 * s + q), BROW=(-1 * s, -2 * s), EAR=(-1 * s, -1 * s + q), FACE=(0, -1.6 * s), FOOT=(-3 * s + q, .4 * s - 2 * q),
                              HIP=(0, 0), FIN=(5 * s - 2 * q, 3.4 * s - 5 * q), ROOT_=(1.5 * s - q, 2 * s - 2 * q), BRAID=(1 * s, 1 * s - q), HAND=(0, 2 * s - q))))
    return out


def fall():
    """From the top to the full speed of falling: the braid stays behind and rises."""
    first = [lined(tween('action/jump', 'action/fall', t)) for t in (.18, .36, .6, .8)]
    return first + [lined(blown(q, 0)) for q in (.3, .65, 1)]


def blown(q, wave):
    return bend('action/fall', FIN=(-5 * q + 1.5 * np.cos(wave) - 1.5, (-17 + 2.6 * np.sin(wave)) * q), ROOT_=(-3 * q, (-9 + 1.4 * np.sin(wave + .9)) * q), BRAID=(-1 * q, -3 * q),
                HAND=(0, (-1.6 + .8 * np.sin(wave + 2)) * q), CROWN=(0, .6 * q), FOOT=(0, 0), HIP=(0, -.5 * q))


def fall_loop(): return [lined(blown(1, 2 * np.pi * i / 6)) for i in range(6)]


def crouching(q): return tween('idle_0', 'action/heavy_land_1', q)


def land(): return [lined(crouching(q)) for q in (.66, 1, .74, .36, .16)]


# ---- water ----
def swim(each=4):
    names = [f'action/swim_{i}' for i in range(4)]; out = []
    for i in range(4):
        for k in range(each):
            wave = 2 * np.pi * (i + k / each) / 4; sway = np.zeros((10, 2))
            sway[FIN, 1], sway[ROOT_, 1], sway[BRAID, 1] = 2.4 * np.sin(wave - 1.6), 1.3 * np.sin(wave - .8), .5 * np.sin(wave)
            t = k / each
            out.append(lined(tween(names[i], names[(i + 1) % 4], max(t, .001), sway)))
    return out


# ---- chests ----
def tug(name, q):
    """Pulling with her whole body. q: -1 leans into it, 1 leans back."""
    return bend(name, CROWN=(-2.4 * q, -1.4 * abs(q)), BROW=(-2.4 * q, -1.2 * q), EAR=(-2 * q, -1.2 * q), FACE=(-1.6 * q, -.8 * q), FIN=(-1.5 * q, 3 * q), HAND=(.8 * q, 0), FOOT=(0, 0))


def cheer(q, up): return bend('action/fall', all=(-6, -up), HAND=(-.5 * q, -2.6 * q), EAR=(0, -1 * q), FIN=(-2 * q, -6 * q), ROOT_=(-1 * q, -3 * q), FOOT=(0, 0))


def open_land():
    f = [crouching(q) for q in (.2, .5, .85)] + [tug('action/heavy_land_1', q) for q in (0, -.9, -.4, .5, 1, 1.2, .6)]
    f += [crouching(.6), cheer(.2, 0), cheer(.7, 3), cheer(1, 5), cheer(1, 5), cheer(.8, 3), cheer(.3, 0), crouching(.45), crouching(.2), bend('idle_0')]
    return [lined(x) for x in f]


def open_water():
    f = [tween('action/swim_3', 'action/dive_0', t) for t in (.25, .5, .8)] + [tug('action/dive_0', q) for q in (0, -.9, -.4, .5, 1, 1.2, .6)]
    f += [tween('action/dive_0', 'action/swim_1', t) for t in (.35, .7)] + [bend('action/swim_1', all=(0, -u), HAND=(0, -h), FIN=(0, -2 * h)) for u, h in ((1, .5), (2, 1.5), (3, 2), (3, 1.5), (2, .8))]
    f += [tween('action/swim_1', 'action/swim_2', t) for t in (.35, .7)] + [bend('action/swim_2')]
    return [lined(x) for x in f]


# ---- striking upwards ----
def whip(name, cut, foot=34, lean=0.):
    """The braid of a forward strike, turned to point straight up. cut: first column of the free braid. lean: px its tip hangs to the back."""
    a = bare(name); braid = np.zeros_like(a); braid[28:47, cut:] = a[28:47, cut:]
    ys, xs = np.nonzero(braid[..., 3]); up = np.rot90(braid[ys.min():ys.max() + 1, xs.min():xs.max() + 1])
    out = np.zeros_like(a); h, w = up.shape[:2]
    for i in range(h):                                            # i rows above the root
        x = int(round(39 - w / 2 - lean * (i / h) ** 2)); y = foot - i
        if y >= 1: out[y, x:x + w] = up[h - 1 - i]
    return out


def strike_body():
    a = bare('action/attack_land_1'); a[28:47, 50:] = 0; a[40:47, 45:] = 0
    return a


def up_stroke(name, cut, lean): return over(whip(name, cut, lean=lean), strike_body())


def attack_up(): return [lined(x) for x in (crouching(.7), up_stroke('action/attack_land_1', 50, 0), up_stroke('action/attack_land_1', 50, 7), up_stroke('action/attack_land_1', 50, 13))]


def heavy_up(): return [lined(x) for x in (crouching(1), up_stroke('action/heavy_land_0', 47, 0), up_stroke('action/heavy_land_0', 47, 6), crouching(.8))]


MOVES = {'walk': (walk, 20, True), 'jump': (jump, 5, False), 'fall': (fall, 5, False), 'fall_loop': (fall_loop, 12, True), 'land': (land, 24, False),
         'swim': (swim, 24, True), 'open_land': (open_land, 16, False), 'open_water': (open_water, 16, False),
         'attack_up': (attack_up, 14, False), 'heavy_up': (heavy_up, 10, False)}


def main():
    every, spans = [], {}
    for name, (make, fps, loop) in MOVES.items():
        f = make(); spans[name] = (len(every), len(f), fps, loop); every += f
    sheet = np.zeros((-(-len(every) // COLS) * N, COLS * N, 4), np.uint8)
    for i, f in enumerate(every): sheet[i // COLS * N:i // COLS * N + N, i % COLS * N:i % COLS * N + N] = f
    Image.fromarray(sheet).resize((sheet.shape[1] * ZOOM, sheet.shape[0] * ZOOM), Image.NEAREST).save(ART / 'moves.png')
    path = ROOT / 'scenes/player/FisolaFrames.tres'; text = path.read_text()
    kept = [a for a in re.findall(r'\{\n"frames": \[.*?"speed": [\d.]+\n\}', text, re.S) if re.search(r'"name": &"(\w+)"', a)[1] not in MOVES]
    side = N * ZOOM
    ext = [l for l in re.findall(r'\[ext_resource .*?\]', text) if re.search(r'id="([^"]+)"', l)[1] in ' '.join(re.findall(r'ExtResource\("([^"]+)"\)', ' '.join(kept))).split()]
    ext.append('[ext_resource type="Texture2D" path="res://assets/sprites/fisola/moves.png" id="moves"]')
    sub = [f'[sub_resource type="AtlasTexture" id="m{i}"]\natlas = ExtResource("moves")\nregion = Rect2({i % COLS * side}, {i // COLS * side}, {side}, {side})\n' for i in range(len(every))]
    new = ['{\n"frames": [' + ', '.join(f'{{\n"duration": 1.0,\n"texture": SubResource("m{i}")\n}}' for i in range(at, at + n)) + f'],\n"loop": {str(loop).lower()},\n"name": &"{name}",\n"speed": {float(fps)}\n}}'
           for name, (at, n, fps, loop) in spans.items()]
    path.write_text('[gd_resource type="SpriteFrames" format=3]\n\n' + '\n'.join(ext) + '\n\n' + '\n'.join(sub) + '\n[resource]\nanimations = [' + ', '.join(kept + new) + ']\n')
    print({k: v[1] for k, v in spans.items()}, len(every), 'frames')
    return spans, every


if __name__ == '__main__': main()
