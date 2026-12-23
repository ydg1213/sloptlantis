"""
Motion for the final boss, bent out of the few pictures there are:
the human (body and tentacle weapon move apart) and the kraken's slow writhing.
Usage: python3 -I make_boss_motion.py <project>
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
from PIL import Image, ImageDraw
from inbetween import warp, write, ease

# ---- the human -------------------------------------------------------------------------------------------------
LEFT, TOP, WIDE, TALL = 125, 95, 440, 316                       # where the picture sits on the larger frame
CLUB = [(0, 0), (90, 0), (90, 22), (93, 40), (76, 40), (62, 48), (40, 78), (0, 80)]
SHAFT = [(112, 44), (137, 49), (136, 62), (122, 61), (112, 54)]
END = [(146, 54), (190, 70), (190, 120), (165, 120), (155, 82), (146, 68)]
BODY = dict(head=(103, 33), neck=(97, 55), hand=(140, 59), elbow=(133, 80), left_shoulder=(80, 62), belt=(103, 104),
            left_knee=(78, 158), right_knee=(118, 156), left_foot=(60, 205), right_foot=(125, 203),
            tatter=(20, 118), long_tatter=(22, 185), low_tatter=(48, 172), right_cape=(150, 130), right_tatter=(145, 165))
CAPE = {'tatter': 1.0, 'long_tatter': 1.3, 'low_tatter': .7, 'right_cape': .6, 'right_tatter': .8}
UPPER = {'head': 1, 'neck': 1, 'hand': .9, 'elbow': .9, 'left_shoulder': .9, 'belt': .5, 'tatter': .5}


def polygon(size, points):
    mask = Image.new('1', size); ImageDraw.Draw(mask).polygon(points, fill=1)
    return np.array(mask)


class Human:
    def __init__(self, path):
        picture = Image.open(path).convert('RGBA')
        art = np.array(picture)
        weapon_part = polygon(picture.size, CLUB) | polygon(picture.size, SHAFT) | polygon(picture.size, END)
        weapon, body = art.copy(), art.copy()
        weapon[~weapon_part] = 0; body[weapon_part] = 0
        # the length of the weapon that the head and the hand hide
        shaft = Image.fromarray(weapon); d = ImageDraw.Draw(shaft)
        for wide, colour in ((19, (13, 12, 38, 255)), (15, (35, 42, 92, 255)), (6, (58, 72, 138, 255))): d.line([(84, 30), (114, 52), (152, 63)], fill=colour, width=wide)
        weapon = np.where((weapon[..., 3:] > 0), weapon, np.array(shaft))
        self.body, self.weapon = self.place(body), Image.fromarray(self.place(weapon))
        self.names = list(BODY); self.marks = np.array(list(BODY.values()), float) + (LEFT, TOP)

    @staticmethod
    def place(art):
        out = np.zeros((TALL, WIDE, 4), np.uint8); out[TOP:TOP + art.shape[0], LEFT:LEFT + art.shape[1]] = art
        return out

    def frame(self, pose):
        """pose: landmark name -> (dx, dy), and 'turn': how far the weapon is swung (degrees, clockwise)."""
        to = self.marks.copy()
        for n, by in pose.items():
            if n != 'turn': to[self.names.index(n)] += by
        body = Image.fromarray(warp(self.body, self.marks, to, 1.3))
        hand = self.names.index('hand'); a, b = self.marks[hand], to[hand]
        weapon = self.weapon.rotate(-pose.get('turn', 0), Image.NEAREST, center=tuple(a), translate=tuple(np.round(b - a)))
        weapon.alpha_composite(body)
        return np.array(weapon)

    def flow(self, pose, turn, wind=3., breath=1.5):
        """The pose at one moment of a loop: breathing, and the torn cape waving."""
        out = {n: np.array(v, float) if n != 'turn' else v for n, v in pose.items()}
        for i, (n, k) in enumerate(CAPE.items()):
            out[n] = out.get(n, np.zeros(2)) + (wind * k * np.sin(turn - i * .9), wind * .6 * k * np.cos(turn - i * .9))
        for n, k in UPPER.items():
            out[n] = out.get(n, np.zeros(2)) + (0, breath * k * (1 - np.cos(turn - (.5 if n == 'head' else 0))) / 2)
        return out

    def loop(self, pose, count, **more): return [self.frame(self.flow(pose, 2 * np.pi * i / count, **more)) for i in range(count)]

    def to(self, a, b, count, curve=ease, drag=10.):
        """From pose a to pose b. The cape trails behind the body's movement."""
        out = []
        for i in range(1, count + 1):
            t = curve(i / (count + 1)); lag = np.sin(np.pi * i / (count + 1))
            pose = {}
            for n in set(a) | set(b):
                p, q = (a.get(n, 0), b.get(n, 0)) if n == 'turn' else (np.array(a.get(n, (0, 0)), float), np.array(b.get(n, (0, 0)), float))
                pose[n] = p + (q - p) * t
            swing = np.sign(b.get('turn', 0) - a.get('turn', 0))
            for n, k in CAPE.items(): pose[n] = pose.get(n, np.zeros(2)) + (-swing * drag * k * lag, -drag * .4 * k * lag)
            out.append(self.frame(pose))
        return out

    def walk(self, count=12):
        out = []
        for i in range(count):
            turn = 2 * np.pi * i / count
            # a planted foot is carried back at an even pace, so it does not slide over the floor
            step = lambda t: (26 * (1 - 4 * t), 0) if t < .5 else (-26 * np.cos(2 * np.pi * (t - .5)), -13 * np.sin(2 * np.pi * (t - .5)))
            left, right = step(i / count), step((i / count + .5) % 1)
            pose = {'left_foot': left, 'right_foot': right,
                    'left_knee': (left[0] * .5, left[1] * .6), 'right_knee': (right[0] * .5, right[1] * .6),
                    'turn': 2 * np.sin(2 * turn)}
            for n, k in UPPER.items(): pose[n] = np.array((3., 2.5 * np.cos(2 * turn - .6))) * k
            for j, (n, k) in enumerate(CAPE.items()): pose[n] = np.array(pose.get(n, (0, 0)), float) + (-4 * k + 4 * k * np.sin(2 * turn - j), 3 * k * np.cos(2 * turn - j))
            out.append(self.frame(pose))
        return out

    def animations(self):
        def lean(x, y, turn, **more):
            pose = {n: (x * k, y * k) for n, k in UPPER.items()}; pose['turn'] = turn
            for n, by in more.items(): pose[n] = by
            return pose
        rest = {}
        windup = lean(-13, 9, -28, left_knee=(-5, 5), right_knee=(4, 5), hand=(-16, 2), elbow=(-14, 4))
        swing = lean(18, 13, 158, right_knee=(9, 5), right_foot=(12, 0), left_knee=(4, 6), hand=(26, 16), elbow=(20, 12), long_tatter=(-6, -10), tatter=(-4, -8))
        air = lean(6, -4, 62, left_foot=(6, -16), right_foot=(-8, -24), left_knee=(6, -12), right_knee=(6, -20), hand=(4, -14),
                   long_tatter=(-10, -36), low_tatter=(-6, -26), tatter=(-4, -22), right_tatter=(8, -28), right_cape=(8, -18))
        down = lean(20, 44, -48, belt=(6, 40), left_knee=(-2, 34), right_knee=(10, 18), left_foot=(-10, 0), right_foot=(8, 0), hand=(22, 52), elbow=(18, 46),
                    head=(34, 56), neck=(22, 46), tatter=(-8, 34), low_tatter=(-10, 24), long_tatter=(-10, 14), right_cape=(6, 34), right_tatter=(8, 26))
        turned = lean(-8, 10, -16, left_foot=(16, 0), right_foot=(-16, 0), left_knee=(12, 4), right_knee=(-8, 4), long_tatter=(26, -10), tatter=(18, -8), low_tatter=(20, -6))
        strike = lambda t: 1 - (1 - t) ** 1.6
        return {
            'stand': (self.loop(rest, 12), 9, True), 'walk': (self.walk(), 12, True),
            'windup': (self.loop(windup, 6, wind=2, breath=2), 12, True), 'swing': (self.loop(swing, 6, wind=3, breath=1), 10, True),
            'air': (self.loop(air, 6, wind=6, breath=0), 14, True), 'defeated': (self.loop(down, 12, wind=2, breath=2.5), 7, True),
            'turn': (self.to(turned, rest, 7, strike), 26, False),
            'stand>windup': (self.to(rest, windup, 4), 24, False), 'swing>windup': (self.to(swing, windup, 5), 24, False),
            'windup>swing': (self.to(windup, swing, 4, strike, 18), 40, False), 'swing>stand': (self.to(swing, rest, 6), 20, False),
            'windup>air': (self.to(windup, air, 3), 30, False), 'air>swing': (self.to(air, swing, 2, strike, 14), 40, False),
            'stand>defeated': (self.to(rest, down, 9), 14, False), 'swing>defeated': (self.to(swing, down, 6), 12, False), 'windup>defeated': (self.to(windup, down, 8), 14, False),
        }


# ---- the kraken ----------------------------------------------------------------------------------------------------
ARMS = [((105, 25), 3, 0.), ((165, 95), 4, .7), ((150, 170), 4, 1.4), ((95, 185), 5, 2.1), ((25, 90), 3, .4), ((62, 145), 4, 3.), ((195, 45), 4, 1.), ((228, 72), 5, 1.8),
        ((405, 30), 4, 2.6), ((430, 205), 4, .5), ((445, 270), 4, 1.2), ((395, 335), 5, 1.9), ((380, 135), 3, 3.4), ((445, 140), 3, 4.), ((100, 262), 3, 2.4),
        ((160, 218), 3, 3.), ((290, 292), 4, 4.2), ((345, 350), 4, 4.9), ((60, 220), 3, 5.4), ((455, 25), 5, 2.), ((130, 10), 5, 3.3)]
STILL = [(280, 90), (305, 115), (262, 140), (330, 60), (245, 60), (335, 20), (255, 200), (215, 195), (320, 215), (350, 90)]


def kraken(project, frames=16, cols=4):
    art = np.array(Image.open(project / 'assets/sprites/boss/kraken.png').convert('RGBA')); h, w = art.shape[:2]
    edge = [(x, y) for x in range(0, w + 1, 60) for y in (0, h)] + [(x, y) for y in range(48, h, 48) for x in (0, w)]
    marks = np.array([a for a, _, _ in ARMS] + STILL + edge, float)
    sheet = np.zeros((h * (frames // cols), w * cols, 4), np.uint8)
    for i in range(frames):
        turn = 2 * np.pi * i / frames; to = marks.copy()
        for k, (_, far, lag) in enumerate(ARMS): to[k] += (far * np.sin(turn - lag), far * .8 * np.cos(turn - lag))
        for k in range(len(ARMS), len(ARMS) + len(STILL)): to[k] += (0, .8 * np.sin(turn))
        # bent in bands to keep the memory small
        sheet[i // cols * h:i // cols * h + h, i % cols * w:i % cols * w + w] = warp(art, marks, to, 1.6)
    Image.fromarray(sheet).save(project / 'assets/sprites/boss/kraken_moves.png')
    print('kraken', w, h, 'x', frames)


# ---- the sea serpent: a body that can be bent like a ribbon -----------------------------------------------------------
HEAD = {'closed': [(330, 125), (255, 118), (310, 168), (195, 170), (45, 228), (22, 118), (150, 14), (50, 25), (38, 85), (190, 200)],
        'open': [(322, 140), (248, 125), (270, 240), (200, 185), (55, 245), (15, 130), (132, 24), (50, 40), (35, 95), (180, 222)]}


def serpent(project, block=4):
    folder = project / 'assets/sprites/boss'
    read = lambda n: np.array(Image.open(folder / f'serpent_{n}.png').convert('RGBA'))
    plain = read('plain')[2::block, 2::block]                       # one pixel for each drawn pixel
    tile = plain[4:36, 10:68].copy()                                # between the outlines and the two ends
    solid = tile[..., 3] > 0
    for x in range(tile.shape[1]):                                  # the back is a little uneven: fill up from the scales below
        first = np.argmax(solid[:, x]); dark = tile[:, x, :3].sum(1) < 130
        while first < 6 and dark[first]: first += 1
        tile[:first, x] = tile[first, x]
    best = min(((np.abs(tile[:, a:a + 4, :3].astype(int) - tile[:, b:b + 4, :3]).mean(), a, b) for a in range(0, 8) for b in range(a + 36, tile.shape[1] - 4)))
    _, a, b = best; tile = tile[:, a:b]
    Image.fromarray(np.concatenate([tile[::-1], tile])).save(folder / 'serpent_skin.png')      # back to back: rolls over without a seam
    fin = read('fin')[2::block, 2::block][:21, 12:65].copy()
    warm = (fin[..., 0] > 150) | (np.arange(21)[:, None] < 15)
    fin[~warm & (np.arange(21)[:, None] > 16)] = 0
    Image.fromarray(fin).save(folder / 'serpent_fins.png')
    tail = read('tail')[2::block, 2::block][:, :70]
    Image.fromarray(tail).save(folder / 'serpent_tail_fin.png')
    print('skin', tile.shape, 'fins', fin.shape, 'tail', tail.shape, 'seam', best)
    strip = read('head'); w = strip.shape[1] // 4
    heads = {n: strip[:, i * w:i * w + w][2::block, 2::block] for i, n in enumerate(('closed', 'open', 'charge', 'stunned'))}
    marks = {n: np.array(HEAD['open' if n in ('open', 'stunned') else 'closed'], float) / block for n in heads}

    def flutter(name, count, far, shake=0.):
        out = []
        for i in range(count):
            turn = 2 * np.pi * i / count; to = marks[name].copy()
            for k, lag in ((6, 0.), (7, .8), (8, 1.6), (9, 2.4)): to[k] += (far * np.sin(turn - lag), far * np.cos(turn - lag))
            to[2] += (0, shake * np.sin(turn))
            out.append(warp(heads[name], marks[name], to))
        return out

    def jaw(a, b, count):
        out = []
        for i in range(1, count + 1):
            t = i / (count + 1); now = marks[a] + (marks[b] - marks[a]) * t; n = a if t < .5 else b
            out.append(warp(heads[n], marks[n], now))
        return out
    write(project, 'serpent_head_moves', 'scenes/boss/SerpentHeadFrames.tres', {
        'closed': (flutter('closed', 8, 1.5), 9, True), 'open': (flutter('open', 6, 1.5, 1.2), 12, True), 'charge': (flutter('charge', 4, 1.5, .8), 18, True),
        'stunned': (flutter('stunned', 8, 1., 1.5), 7, True), 'closed>open': (jaw('closed', 'open', 3), 26, False), 'open>closed': (jaw('open', 'closed', 3), 20, False),
        'charge>open': (jaw('charge', 'open', 2), 34, False), 'stunned>closed': (jaw('stunned', 'closed', 3), 14, False)}, 2)


if __name__ == '__main__':
    project = Path(sys.argv[1])
    write(project, 'human_moves', 'scenes/boss/HumanFrames.tres', Human(project / 'assets/sprites/boss/human.png').animations(), 1, 10)
    kraken(project)
    serpent(project)
