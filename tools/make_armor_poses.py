"""
Motion of the armoured man (first phase of the final boss), made out of two walking frames.
Arms, legs and coat tails are cut loose. The feet are placed first and the legs reach for them, so a planted foot never slides;
the spine bends in three pieces; forearms, head and coat hang on springs, so they arrive late and swing past.
Writes armor_moves.png, armor_merged.png and ArmorFrames.tres. All poses are drawn facing right.
Usage: python3 -I make_armor_poses.py <project>
"""
import sys
from multiprocessing import Pool
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
from PIL import Image, ImageDraw
from inbetween import warp

FRAME, HIGH = 72, 119
WIDE, TALL, LEFT, TOP = 200, 191, 64, 36                          # same middle as the walking frames
COLS, FPS = 20, 30
DARK, STEEL, EDGE = (13, 14, 44, 255), (43, 50, 104, 255), (88, 104, 178, 255)
# cut out of the standing frame (arms) and the striding frame (legs, coat)
FAR_ARM = [(51, 28), (56, 28), (58, 41), (72, 52), (72, 63), (66, 62), (53, 53), (51, 44)]
NEAR_ARM = [(14, 41), (24, 41), (28, 46), (28, 56), (25, 73), (14, 73)]
PAD = [(20, 26), (32, 25), (35, 33), (29, 41), (20, 42)]
ARMS = {'far': ((53, 33), (60, 47), (69, 58)), 'near': ((27, 36), (22, 47), (20, 67))}
FAR_LEG = [(41, 60), (54, 60), (57, 72), (59, 90), (55, 98), (70, 108), (70, 115), (46, 118), (43, 100), (42, 84)]
NEAR_LEG = [(30, 62), (43, 60), (42, 86), (36, 97), (43, 110), (43, 119), (19, 119), (19, 99), (25, 89), (31, 88)]
FAR_COAT = [(50, 60), (54, 60), (61, 70), (67, 88), (58, 101), (55, 97), (59, 88), (56, 74)]
NEAR_COAT = [(22, 57), (32, 57), (32, 88), (22, 90), (21, 99), (13, 101), (3, 90), (17, 72)]
LEGS = {'far': ((48, 64), (51, 84), (50, 103), (66, 111), (48, 114)), 'near': ((37, 64), (35, 82), (27, 103), (39, 114), (22, 113))}     # hip, knee, ankle, toe, heel
COATS = {'far': ((54, 62), (58, 76), (64, 88), (58, 98)), 'near': ((28, 60), (20, 80), (9, 89), (14, 97))}
SHOULDER = 27                                                      # how far the plate travels in a full twist
HIP, SOLE = np.array((41., 62.)), 117
BELLY, NECK = np.array((42., 50.)), np.array((42., 27.))
PELVIS_MARKS, CHEST_MARKS, HEAD_MARKS = [(34, 63), (48, 63)], [(30, 38), (53, 36), (42, 40), (42, 28), (26, 33)], [(32, 6), (46, 13), (43, 22)]
BALL = {'far': np.array((62., 116.)), 'near': np.array((37., 116.))}
HEEL = {'far': np.array((46., 116.)), 'near': np.array((22., 116.))}
CHAIN = {(n, j): p for n, marks in COATS.items() for j, p in enumerate(marks[1:])}

# hip: moved from standing. pelvis, chest, head: degrees forward. far, near: directions of upper arm and forearm (0 ahead, 90 down).
# far_foot, near_foot: moved ahead, lifted, heel up (degrees). coat: how the tails are blown. flutter: how hard they flap. orb: light in the hand.
# twist: 1 turns the upper body so that the big shoulder plate leads and the chin hides behind it.
REST = dict(hip=(0, 1), pelvis=1, chest=2, head=1, far=(68, 48), near=(114, 94), far_foot=(0, 0, 0), near_foot=(0, 0, 0), coat=(0, 0), flutter=1, orb=0, twist=0)
POSES = {
    'stand': {},
    'turned': dict(hip=(5, 9), pelvis=9, chest=16, head=-10, far=(112, 84), near=(78, 50), far_foot=(-20, 0, 14), near_foot=(20, 0, 0), coat=(30, -12)),
    'crouch': dict(hip=(-9, 17), pelvis=16, chest=36, head=6, far=(48, -32), near=(160, 34), far_foot=(13, 0, 0), near_foot=(-17, 0, 26), coat=(-6, -4)),
    'coil': dict(hip=(-15, 22), pelvis=20, chest=44, head=4, far=(62, -20), near=(172, 40), far_foot=(13, 0, 0), near_foot=(-17, 0, 30), coat=(4, 4)),
    # the shoulder plate goes first, the arm folded behind it
    'charge': dict(hip=(2, 10), pelvis=24, chest=36, head=16, far=(128, 116), near=(62, 138), coat=(-32, -26), flutter=4, twist=1),
    'ram': dict(hip=(16, 1), pelvis=34, chest=46, head=22, far=(150, 142), near=(66, 144), far_foot=(-24, 7, 62), near_foot=(-46, 14, 80), coat=(-38, -30), flutter=5, twist=1),
    'backstep': dict(hip=(-10, 6), pelvis=2, chest=14, head=2, far=(112, -58), near=(150, 96), far_foot=(20, 9, -18), near_foot=(-20, 5, 34), coat=(28, -14), flutter=4, orb=5),
    'backcast': dict(hip=(-6, 4), pelvis=8, chest=26, head=-2, far=(2, -3), near=(178, 150), far_foot=(22, 12, -20), near_foot=(-22, 5, 38), coat=(30, -16), flutter=4),
    'brace': dict(hip=(-11, 22), pelvis=14, chest=34, head=0, far=(108, -52), near=(152, 100), far_foot=(23, 0, 0), near_foot=(-20, 0, 24), coat=(18, -8), flutter=2, orb=5),
    'bracecast': dict(hip=(-5, 19), pelvis=16, chest=38, head=-4, far=(4, -3), near=(180, 156), far_foot=(23, 0, 0), near_foot=(-20, 0, 34), coat=(-10, -4), flutter=2.4),
    'skid': dict(hip=(-13, 21), pelvis=-10, chest=16, head=8, far=(10, -26), near=(120, 98), far_foot=(24, 0, -16), near_foot=(-3, 0, 6), coat=(20, -16), flutter=3),
    # after the ram: a deep, wide stance that eats the speed, then holds the ground, eyes up
    'dig': dict(hip=(-9, 26), pelvis=10, chest=34, head=-4, far=(46, -40), near=(164, 104), far_foot=(27, 0, 0), near_foot=(-29, 0, 36), coat=(-4, -14), flutter=3),
    'anchor': dict(hip=(-3, 29), pelvis=20, chest=46, head=-6, far=(66, -36), near=(150, 62), far_foot=(27, 0, 0), near_foot=(-31, 0, 38), coat=(-10, -4), flutter=2),
    'pivot': dict(hip=(5, 31), pelvis=6, chest=20, head=-8, far=(150, 118), near=(56, 8), far_foot=(-26, 0, 36), near_foot=(28, 0, 0), coat=(34, -16), flutter=3),
    'tired': dict(hip=(-3, 14), pelvis=18, chest=42, head=34, far=(84, 72), near=(94, 84), far_foot=(9, 0, 0), near_foot=(-9, 0, 8)),
    'squat': dict(hip=(-3, 25), pelvis=28, chest=52, head=10, far=(146, 160), near=(164, 176), far_foot=(3, 0, 0), near_foot=(-4, 0, 16), coat=(-4, 0)),
    'spring': dict(hip=(1, -12), pelvis=0, chest=-4, head=-14, far=(40, 20), near=(130, 120), far_foot=(-8, -5, 48), near_foot=(-4, -7, 54), coat=(0, 26)),
    'hover': dict(hip=(0, -4), pelvis=0, chest=-4, head=8, far=(84, 168), near=(102, 4), far_foot=(-7, -2, 46), near_foot=(5, -6, 52), coat=(-2, -3), flutter=2.4),
    'tuck': dict(hip=(0, 4), pelvis=6, chest=-10, head=22, far=(-78, -122), near=(-104, -62), far_foot=(0, 32, 30), near_foot=(4, 22, 48), coat=(0, 8), flutter=2),
    'plunge': dict(hip=(0, -8), pelvis=4, chest=20, head=20, far=(-120, -150), near=(-80, -112), far_foot=(-6, -6, 34), near_foot=(8, 20, 54), coat=(0, -58), flutter=4),
    'slam': dict(hip=(-3, 39), pelvis=32, chest=64, head=6, far=(204, 214), near=(72, 84), far_foot=(15, 0, 0), near_foot=(-47, 0, 68), coat=(-10, -40), flutter=3),
    'land': dict(hip=(-4, 36), pelvis=28, chest=62, head=4, far=(196, 200), near=(76, 86), far_foot=(15, 0, 0), near_foot=(-47, 0, 68), coat=(-12, 0)),
    'fallen': dict(hip=(-6, 37), pelvis=12, chest=38, head=42, far=(92, 80), near=(96, 86), far_foot=(15, 0, 0), near_foot=(-47, 0, 68), coat=(-6, 4), flutter=.6),
    'embrace': dict(hip=(0, -4), pelvis=-8, chest=-20, head=-24, far=(-18, -46), near=(-160, -132), far_foot=(-7, -2, 46), near_foot=(5, -6, 52), coat=(0, 6), flutter=3),
}
SPRINGS = dict(chest=(34, .62), head=(24, .5), far=((40, .7), (26, .45)), near=((40, .7), (26, .45)))          # how quick, how damped
COAT_SPRING = ((17, .5), (11, .36), (10, .34))


def inside(points):
    mask = Image.new('1', (FRAME, HIGH)); ImageDraw.Draw(mask).polygon(points, fill=1)
    return np.array(mask)


def place(art):
    out = np.zeros((TALL, WIDE, 4), np.uint8); out[TOP:TOP + HIGH, LEFT:LEFT + FRAME] = art
    return out


def ahead(degrees): return np.array((np.cos(np.radians(degrees)), np.sin(np.radians(degrees))))


def turn(degrees):
    c, s = np.cos(np.radians(degrees)), np.sin(np.radians(degrees))
    return np.array(((c, -s), (s, c)))


def rimmed(picture):
    """With a dark line around it, to stand out from what lies behind."""
    solid = np.pad(np.array(picture)[..., 3] > 0, 1); near = solid | np.roll(solid, 1, 0) | np.roll(solid, -1, 0) | np.roll(solid, 1, 1) | np.roll(solid, -1, 1)
    out = np.zeros((*solid.shape, 4), np.uint8); out[near] = DARK; out = Image.fromarray(out); out.alpha_composite(picture, (1, 1))
    return out


def full(name): return {n: np.array(v, float) for n, v in {**REST, **POSES[name]}.items()}


def mix(p, q, t): return {n: p[n] + (q[n] - p[n]) * t for n in p}


EASE = {'in': lambda t: t ** 2.2, 'out': lambda t: 1 - (1 - t) ** 2.4, 'both': lambda t: t * t * (3 - 2 * t), 'snap': lambda t: 1 - (1 - t) ** 4}


class Body:
    """Follows wanted poses in small time steps. What it gives back can be drawn."""
    STEPS = 8

    def __init__(self, pose):
        self.value = {n: pose[n].copy() for n in SPRINGS}; self.speed = {n: np.zeros_like(pose[n]) for n in SPRINGS}
        self.tips = self.wanted(pose, 0); self.rush = {k: np.zeros(2) for k in CHAIN}

    @staticmethod
    def wanted(pose, time):
        """Where the coat would hang if it had no weight."""
        hang, out = turn(pose['pelvis'] * .45), {}
        for (n, j), mark in CHAIN.items():
            root = np.array(COATS[n][0], float); flap = pose['flutter'] * (.4, 1.2, 1.4)[j]
            at = HIP + pose['hip'] + turn(pose['pelvis']) @ (root - HIP) + hang @ (np.array(mark) - root) + pose['coat'] * (.45, 1., 1.05)[j]
            wave = time - j * .8 - (n == 'far') * 1.1
            at = at + flap * np.array((np.sin(wave), np.cos(wave)))
            at[1] = min(at[1], SOLE - 3 + j)
            out[n, j] = at
        return out

    def step(self, pose, time):
        dt = 1 / FPS / self.STEPS
        for _ in range(self.STEPS):
            for n, spring in SPRINGS.items():
                quick, damp = np.array(spring).T
                self.speed[n] += ((pose[n] - self.value[n]) * quick ** 2 - 2 * damp * quick * self.speed[n]) * dt
                self.value[n] = self.value[n] + self.speed[n] * dt
            for k, goal in self.wanted(pose, time).items():
                quick, damp = COAT_SPRING[k[1]]
                self.rush[k] += ((goal - self.tips[k]) * quick ** 2 - 2 * damp * quick * self.rush[k]) * dt
                self.tips[k] = self.tips[k] + self.rush[k] * dt
                root = np.array(COATS[k[0]][0], float); long = 1.12 * np.hypot(*(np.array(CHAIN[k]) - root))      # cloth does not stretch
                root = HIP + pose['hip'] + turn(pose['pelvis']) @ (root - HIP); away = self.tips[k] - root; far = np.hypot(*away)
                if far > long: self.tips[k] = root + away / far * long
        return {**pose, **{n: v.copy() for n, v in self.value.items()}, **{k: v.copy() for k, v in self.tips.items()}}


class Armour:
    def __init__(self, path):
        strip = np.array(Image.open(path).convert('RGBA'))
        still, stride = strip[:, 6 * FRAME:7 * FRAME], strip[:, :FRAME]
        body = still.copy(); body[inside(FAR_ARM) | inside(NEAR_ARM)] = 0
        lower = stride.copy(); lower[:58] = 0                     # the frame where the legs do not hide each other
        body[62:] = 0; belt = inside([(30, 58), (54, 58), (53, 67), (42, 71), (31, 67)]); body[belt] = np.where(still[..., 3:] > 0, still, stride)[belt]
        cut = lambda shape: place(np.where(inside(shape)[..., None], lower, 0).astype(np.uint8))
        self.legs = {'far': cut(FAR_LEG), 'near': cut(NEAR_LEG)}; self.coats = {'far': cut(FAR_COAT), 'near': cut(NEAR_COAT)}
        self.legs['far'][place(np.dstack([inside(FAR_COAT)] * 4).astype(np.uint8))[..., 0] > 0] = 0
        self.legs['near'][place(np.dstack([inside(NEAR_COAT)] * 4).astype(np.uint8))[..., 0] > 0] = 0
        pad = body.copy(); pad[~inside(PAD)] = 0
        self.body, self.pad = place(body), place(pad)
        self.arms = {}
        for name, shape in (('far', FAR_ARM), ('near', NEAR_ARM)):
            arm = still.copy(); arm[~inside(shape)] = 0
            shoulder, elbow, _ = ARMS[name]
            sleeve = Image.new('RGBA', (FRAME, HIGH)); d = ImageDraw.Draw(sleeve)     # what the shoulder plate hides
            for wide, colour in ((9, DARK), (6, STEEL), (2, EDGE)): d.line([shoulder, elbow], fill=colour, width=wide)
            self.arms[name] = place(np.where(arm[..., 3:] > 0, arm, np.array(sleeve)))
        marks = [('pelvis', p) for p in PELVIS_MARKS] + [('chest', p) for p in CHEST_MARKS] + [('head', p) for p in HEAD_MARKS] + [('belly', tuple(BELLY))]
        self.pieces = [n for n, _ in marks]; self.marks = np.array([p for _, p in marks], float)

    @staticmethod
    def bent(art, src, dst, stiff): return warp(art, np.array(src, float) + (LEFT, TOP), np.array(dst, float) + (LEFT, TOP), stiff)

    @staticmethod
    def ankle(name, foot):
        """Ankle, toe and heel over a foot standing on its ball (heel up) or on its heel (toe up)."""
        ahead_, lift, pitch = foot; base = BALL[name] if pitch >= 0 else HEEL[name]; spin = turn(pitch)
        place = lambda p: base + spin @ (np.array(p, float) - base) + (ahead_, -lift)
        return [place(p) for p in LEGS[name][2:]]

    def frame(self, pose):
        hip = HIP + pose['hip']; feet = {n: self.ankle(n, pose[n + '_foot']) for n in LEGS}
        bones = {n: (np.hypot(*np.subtract(m[1], m[0])), np.hypot(*np.subtract(m[2], m[1]))) for n, m in LEGS.items()}
        root = lambda p: hip + turn(pose['pelvis']) @ (np.array(p, float) - HIP)
        for _ in range(40):                                       # sink until both planted feet can be reached
            if all(pose[n + '_foot'][1] != 0 or np.hypot(*(feet[n][0] - root(LEGS[n][0]))) <= sum(bones[n]) * .985 for n in LEGS): break
            hip = hip + (0, .5)
        belly = hip + turn((pose['pelvis'] * .6 + pose['chest'] * .4)) @ (BELLY - HIP)
        chest = lambda p: belly + turn(pose['chest']) @ (np.array(p, float) - BELLY)
        neck = chest(NECK)
        twist = float(pose['twist']); lead = turn(pose['chest']) @ np.array((SHOULDER * twist, 2 * twist))
        put = {'pelvis': root, 'chest': chest, 'head': lambda p: neck + turn(pose['head']) @ (np.array(p) - NECK) + (-7 * twist, 3 * twist), 'belly': lambda p: belly}
        goal = np.array([put[n](p) for n, p in zip(self.pieces, self.marks)])
        arms, hands = {}, {}
        for n, marks in ARMS.items():
            at = [chest(marks[0]) + (lead if n == 'near' else -lead * .8)]
            for bone, angle in zip(np.diff(np.array(marks, float), axis=0), pose[n]): at.append(at[-1] + ahead(angle) * np.hypot(*bone))
            arms[n] = self.bent(self.arms[n], marks, at, 1.6); hands[n] = at[-1]
        legs = {}
        for n, marks in LEGS.items():
            top, (ankle, toe, heel), (thigh, shin) = root(marks[0]), feet[n], bones[n]
            way = ankle - top; far = np.hypot(*way); reach = np.clip(far, abs(thigh - shin) + 1, thigh + shin - .2)
            short = way / max(far, .1) * (reach - far)
            bend = np.arccos(np.clip((thigh ** 2 + reach ** 2 - shin ** 2) / (2 * thigh * reach), -1, 1))
            knee = top + thigh * ahead(np.degrees(np.arctan2(way[1], way[0]) - bend))          # knees always bend forward
            legs[n] = self.bent(self.legs[n], marks, (top, knee, ankle + short, toe + short, heel + short), 1.6)
        coats = {n: self.bent(self.coats[n], marks, [root(marks[0])] + [pose[n, j] - HIP - pose['hip'] + hip for j in range(3)], 1.2) for n, marks in COATS.items()}
        picture = Image.new('RGBA', (WIDE, TALL))
        for part in (arms['far'], coats['far'], legs['far'], legs['near'], coats['near'], self.bent(self.body, self.marks, goal, 1.5), arms['near']):
            picture.alpha_composite(Image.fromarray(part))
        plate = Image.fromarray(self.bent(self.pad, self.marks, goal, 1.5)); box = plate.getbbox()
        if box:                                                   # nearer to the eye, so it also grows
            plate = plate.crop(box); w, h = plate.size; grown = plate.resize((round(w * (1 + .6 * twist)), round(h * (1 + .6 * twist))), Image.NEAREST)
            if twist > .05: grown = rimmed(grown)
            x, y = np.round(np.array(box[:2]) + lead + (4 * twist, -2 * twist) - np.subtract(grown.size, (w, h)) / 2).astype(int)
            plate = Image.new('RGBA', picture.size); plate.paste(grown, (int(x), int(y)))
        picture.alpha_composite(plate)
        size = float(pose['orb'])
        if size >= 1:
            x, y = np.round(hands['far'] + ahead(pose['far'][1]) * 5 + (LEFT, TOP)); d = ImageDraw.Draw(picture)
            for r, colour in ((size + 1, (20, 60, 150, 255)), (size, (40, 150, 240, 255)), (size - 2, (100, 235, 255, 255)), (size - 4, (245, 255, 255, 255))):
                if r >= 0: d.ellipse((x - r, y - r, x + r, y + r), fill=colour)
        return np.array(picture)


# ---- timing ----------------------------------------------------------------------------------------------------------
def stride(phase, stance, reach, lift, roll):
    """One foot over a step cycle: planted and carried back at an even pace, then swung forward."""
    if phase < stance:
        t = phase / stance
        return np.array((reach * (.5 - t), 0, max(0, (t - .62) / .38) * roll * .6 - max(0, 1 - t / .12) * 9))
    t = (phase - stance) / (1 - stance); go = t * t * (3 - 2 * t)
    return np.array((reach * (go - .5), lift * np.sin(np.pi * t) ** .8, roll * .6 + (roll * .5) * np.sin(np.pi * min(1, t * 1.4)) - (roll * .6 + 9) * t))


STRIDE = dict(walk=(.62, 46, 9, 38), charge=(.36, 60, 13, 52))
CYCLES = dict(walk=18, charge=8)                                      # frames in two steps


def cycle(name, turned):
    """The wanted pose of walking or running at one moment (0 to 1)."""
    stance, reach, lift, roll = STRIDE[name]; pose = full('stand' if name == 'walk' else name); a = 2 * np.pi * turned
    mid = np.array((12, 0, 0))                                    # both feet share one line under the hip
    pose['far_foot'] = stride(turned % 1, stance, reach, lift, roll) - mid; pose['near_foot'] = stride((turned + .5) % 1, stance, reach, lift, roll) + mid
    if name == 'walk':                                            # heavy: drops onto every step, then rises over it
        pose['hip'] = np.array((3 + 1.5 * np.cos(2 * a), 5 + 2.6 * np.cos(2 * a - .9))); pose['pelvis'] += 4 + 2 * np.cos(2 * a); pose['chest'] += 7 + 3 * np.cos(2 * a - .6); pose['head'] += 3 - 2 * np.cos(2 * a - .6)
        pose['far'] = np.array((84 + 26 * np.cos(a), 62 + 30 * np.cos(a - .5))); pose['near'] = np.array((102 - 24 * np.cos(a), 78 - 30 * np.cos(a - .5)))
        pose['coat'] = np.array((-8 - 3 * np.cos(2 * a), -3)); pose['flutter'] = np.array(1.5)
    else:
        pose['hip'] = pose['hip'] + (0, 4 * np.cos(2 * a - 1.2)); pose['chest'] += 4 * np.cos(2 * a - 1); pose['far'] = pose['far'] + (6 * np.cos(a), 8 * np.cos(a - .5)); pose['near'] = pose['near'] + (3 * np.cos(2 * a), 4 * np.cos(2 * a))
    return pose


# name: frames, frames a second, how deep the breath is
HOLDS = dict(stand=(20, 14, 1.6), crouch=(8, 16, 1.2), ram=(6, 20, .8), backstep=(6, 20, .5), backcast=(6, 20, .5), brace=(8, 16, 1), bracecast=(8, 16, 1), anchor=(14, 16, 1.4), pivot=(6, 20, .4), hover=(18, 13, 2.2), land=(12, 14, 1.2), fallen=(16, 11, 2), embrace=(14, 14, 2), plunge=(6, 24, .8), tuck=(8, 20, 1),)
# from > to: through which poses, in how many seconds and how. The last pose is where the loop goes on.
WAYS = {
    'stand>crouch': [('coil', .2, 'both'), ('crouch', .1, 'both')], 'crouch>charge': [('coil', .07, 'out'), ('charge', .1, 'snap')], 'charge>ram': [('ram', .11, 'snap')],
    **{f'{n}>anchor': [('dig', .1, 'snap'), ('dig', .24, 'both'), ('anchor', .14, 'both')] for n in ('charge', 'ram')}, 'pivot>anchor': [('coil', .1, 'snap'), ('anchor', .14, 'out')], **{f'{n}>crouch': [('dig', .14, 'out'), ('crouch', .2, 'both')] for n in ('charge', 'ram')},
    'anchor>stand': [('stand', .34, 'both')], 'charge>stand': [('dig', .14, 'out'), ('stand', .3, 'both')],
    'stand>squat': [('squat', .16, 'out')], 'squat>hover': [('spring', .1, 'snap'), ('hover', .34, 'both')], 'stand>hover': [('hover', .3, 'both')],
    'squat>backstep': [('backstep', .1, 'snap')], 'backstep>backcast': [('backcast', .08, 'snap')], 'backcast>brace': [('brace', .12, 'out')], 'brace>bracecast': [('bracecast', .08, 'snap')],
    'bracecast>backstep': [('squat', .1, 'both'), ('backstep', .1, 'snap')], 'bracecast>stand': [('brace', .14, 'both'), ('stand', .3, 'both')],
    'hover>tuck': [('tuck', .2, 'out')], 'tuck>plunge': [('plunge', .08, 'snap')], 'plunge>land': [('slam', .05, 'snap'), ('slam', .1, 'out'), ('land', .2, 'both')], 'hover>plunge': [('plunge', .1, 'snap')],
    'land>stand': [('squat', .14, 'both'), ('stand', .3, 'both')], 'hover>stand': [('squat', .1, 'out'), ('stand', .3, 'both')], 'plunge>stand': [('squat', .1, 'out'), ('stand', .3, 'both')],
    'fallen>embrace': [('stand', .4, 'both'), ('embrace', .5, 'both')], 'fallen>stand': [('squat', .25, 'both'), ('stand', .4, 'both')], 'embrace>hover': [('hover', .3, 'both')],
    **{f'{n}>fallen': [('skid', .16, 'out'), ('tired', .3, 'both'), ('fallen', .3, 'in')] for n in ('stand', 'crouch', 'charge', 'ram', 'anchor', 'brace', 'bracecast')}, **{f'{n}>fallen': [('squat', .14, 'snap'), ('fallen', .4, 'both')] for n in ('backstep', 'backcast', 'hover', 'tuck', 'plunge', 'land')},
}
ONCE = {'turn': ('turned', [('stand', .26, 'both')]), 'touchdown': ('spring', [('squat', .08, 'snap'), ('squat', .06, 'both'), ('stand', .3, 'both')])}


def loop(name):
    """One settled round of a loop."""
    count = CYCLES.get(name) or HOLDS[name][0]; body = None; out = []
    for i in range(count * 3):
        a = 2 * np.pi * i / count
        if name in CYCLES: pose = cycle(name, i / count)
        else:
            deep = HOLDS[name][2]; pose = full(name)
            pose['hip'] = pose['hip'] + (0, deep * .5 * (1 - np.cos(a))); pose['chest'] = pose['chest'] + deep * .9 * np.sin(a - .4); pose['head'] = pose['head'] - deep * .6 * np.sin(a - .9)
            for arm in ('far', 'near'): pose[arm] = pose[arm] + deep * np.array((.6, 1.2)) * np.sin(a - 1.1)
            if pose['orb'] > 0: pose['orb'] = pose['orb'] + np.sin(2 * a)
        body = body or Body(pose); out.append(body.step(pose, a))
    return out[-count:]


def way(start, keys, loops, goal=None):
    """Through the keys, starting from how the loop `start` (or the pose) looks. Ends exactly where the loop `goal` begins."""
    first = loops[start][0] if start in loops else None
    now = {n: np.array(first[n], float) for n in REST} if first else full(start); body = Body(now); out = []; clock = 0.
    if first: body.tips = {k: first[k].copy() for k in CHAIN}
    edges = np.cumsum([0] + [k[1] for k in keys]); count = max(2, int(round(edges[-1] * FPS)))
    poses = [now] + [full(k[0]) if k[0] not in CYCLES else cycle(k[0], 0) for k in keys]
    for i in range(1, count + 1):
        t = edges[-1] * i / (count + 1); k = min(np.searchsorted(edges, t, 'right') - 1, len(keys) - 1)
        part = (t - edges[k]) / (edges[k + 1] - edges[k]); clock += .5
        out.append(body.step(mix(poses[k], poses[k + 1], EASE[keys[k][2]](part)), clock))
    if goal:
        soft = min(4, count - 1)
        for i in range(soft): out[-soft + i] = mix(out[-soft + i], loops[goal][0], (i + 1) / (soft + 1))
    return out


def motions():
    loops = {n: loop(n) for n in (*HOLDS, *CYCLES)}
    out = {n: (loops[n], HOLDS[n][1] if n in HOLDS else {'walk': 24., 'charge': 35.}[n], True) for n in loops}
    for name, keys in WAYS.items():
        a, b = name.split('>'); out[name] = (way(a if a in loops else a, keys, loops, b if b in loops else None), FPS, False)
    out['squat'] = ([Body(full('squat')).step(full('squat'), 0)], 1, True)
    for name, (a, keys) in ONCE.items(): out[name] = (way(a, keys, loops, 'stand'), FPS, False)
    return out


PAINTER = None


def prepare(path): global PAINTER; PAINTER = Armour(path)


def paint(pose): return PAINTER.frame(pose)


def save(project, motions_):
    path = project / 'assets/sprites/boss/armor_walk.png'; every = [p for poses, _, _ in motions_.values() for p in poses]
    with Pool(4, prepare, (path,)) as pool: frames = pool.map(paint, every, 8)
    sheet = np.zeros((-(-len(frames) // COLS) * TALL, COLS * WIDE, 4), np.uint8)
    for i, f in enumerate(frames): sheet[i // COLS * TALL:(i // COLS + 1) * TALL, i % COLS * WIDE:(i % COLS + 1) * WIDE] = f
    Image.fromarray(sheet).save(project / 'assets/sprites/boss/armor_moves.png')
    out = ['[gd_resource type="SpriteFrames" format=3]\n', '[ext_resource type="Texture2D" path="res://assets/sprites/boss/armor_moves.png" id="0"]\n']
    out += [f'[sub_resource type="AtlasTexture" id="f{i}"]\natlas = ExtResource("0")\nregion = Rect2({i % COLS * WIDE}, {i // COLS * TALL}, {WIDE}, {TALL})\n' for i in range(len(frames))]
    anims, at = [], 0
    for name, (poses, fps, again) in motions_.items():
        anims.append('{\n"frames": [' + ', '.join(f'{{\n"duration": 1.0,\n"texture": SubResource("f{i}")\n}}' for i in range(at, at + len(poses)))
                     + f'],\n"loop": {str(again).lower()},\n"name": &"{name}",\n"speed": {float(fps)}\n}}'); at += len(poses)
    (project / 'scenes/boss/ArmorFrames.tres').write_text('\n'.join(out) + '\n[resource]\nanimations = [' + ', '.join(anims) + ']\n')
    print('armor_moves', len(frames), 'frames, sheet', sheet.shape[1], 'x', sheet.shape[0])
    return dict(zip(motions_, np.split(np.arange(len(frames)), np.cumsum([len(m[0]) for m in motions_.values()])[:-1]))), frames


def merged(project):
    """The upper half of the man, grown into the kraken: its colours, its flesh over his waist and hands, light in its veins."""
    pose = Body(full('embrace')).step(full('embrace'), 0); art = Armour(project / 'assets/sprites/boss/armor_walk.png').frame(pose)[TOP - 6:TOP + 72, 34:174].copy()
    light = art[..., :3].astype(float).mean(2) / 255; ramp = np.array([(12, 16, 58), (24, 38, 108), (44, 70, 168), (84, 120, 220), (150, 200, 250), (225, 250, 255)], float)
    at = np.clip(light * 6.2 + 1.1, 0, 4.999); art[..., :3] = ramp[np.round(at).astype(int)]
    picture = Image.fromarray(art); d = ImageDraw.Draw(picture); w, h = picture.size; middle = 73
    for k, (x, up, bow) in enumerate(((-34, 20, -9), (32, 22, 9), (-24, 33, -6), (23, 35, 7), (-13, 26, 5), (12, 28, -5), (0, 18, 3))):      # strands climbing up his body
        line = [(middle + x * (1 - .55 * t) + bow * np.sin(t * 3.1), h - 1 - up * t) for t in np.linspace(0, 1, 9)]
        for wide, colour in ((9, (10, 14, 52, 255)), (6, (32, 50, 132, 255)), (2, (96, 136, 232, 255))):
            for i, (a, b) in enumerate(zip(line, line[1:])): d.line([a, b], fill=colour, width=max(1, int(round(wide * (1 - i / 11)))))
    solid = np.pad(np.array(picture)[..., 3] > 0, 2); rim = lambda a: a | np.roll(a, 1, 0) | np.roll(a, -1, 0) | np.roll(a, 1, 1) | np.roll(a, -1, 1)
    out = np.zeros((*solid.shape, 4), np.uint8); out[rim(rim(solid))] = (120, 236, 255, 255); out[h - 16:] = 0; out[rim(solid)] = (10, 14, 52, 255)      # dark line, then light, to stand out
    out = Image.fromarray(out); out.alpha_composite(picture, (2, 2)); picture = out
    picture.save(project / 'assets/sprites/boss/armor_merged.png'); print('merged', picture.size)


if __name__ == '__main__':
    merged(Path(sys.argv[1]))
    if 'merged' not in sys.argv: save(Path(sys.argv[1]), motions())
