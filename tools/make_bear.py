"""
Bear boss: 12 drawn poses -> about 100 frames. Usage: python3 -I make_bear.py <project>
Reads the strips written by make_zone1_bosses.py (bear.png, bear_horned.png), writes bear_moves.png,
bear_horned_moves.png and the two SpriteFrames. An animation called "a>b" is played on the way from pose a to pose b.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
from PIL import Image
from inbetween import warp, between, write

PIXEL, POSES, PAD = 4, 12, 10
NAMES = 'nose ear withers back rump chest shoulder near_front far_front near_hind far_hind hip belly'.split()
N = {n: i for i, n in enumerate(NAMES)}
# landmark positions in each drawn pose, in sheet pixels
MARKS = [
    [(395, 205), (322, 165), (280, 150), (215, 140), (110, 215), (325, 250), (262, 215), (285, 330), (350, 330), (140, 330), (200, 330), (160, 230), (215, 270)],
    [(392, 210), (317, 167), (278, 155), (215, 148), (107, 213), (327, 240), (262, 215), (350, 318), (310, 290), (140, 330), (235, 330), (160, 230), (215, 268)],
    [(392, 205), (322, 167), (285, 155), (212, 145), (105, 213), (322, 245), (265, 215), (320, 330), (350, 318), (130, 330), (215, 330), (160, 230), (215, 262)],
    [(392, 292), (322, 243), (300, 190), (250, 165), (115, 258), (330, 290), (262, 245), (278, 328), (370, 328), (130, 328), (190, 325), (165, 250), (215, 300)],
    [(420, 235), (350, 190), (325, 165), (250, 160), (120, 228), (355, 262), (310, 245), (400, 308), (365, 330), (80, 315), (155, 315), (180, 240), (240, 280)],
    [(385, 220), (312, 175), (300, 150), (225, 140), (105, 250), (300, 250), (255, 215), (240, 325), (262, 318), (190, 322), (215, 330), (175, 245), (235, 280)],
    [(335, 85), (250, 50), (225, 75), (185, 110), (175, 245), (290, 150), (220, 165), (250, 165), (390, 140), (195, 330), (320, 330), (205, 270), (275, 230)],
    [(330, 262), (265, 195), (290, 150), (220, 150), (108, 238), (270, 300), (225, 240), (275, 320), (395, 310), (100, 325), (165, 305), (150, 245), (200, 290)],
    [(418, 180), (345, 135), (310, 125), (265, 130), (165, 215), (350, 215), (290, 215), (330, 250), (475, 215), (145, 330), (355, 325), (195, 240), (255, 280)],
    [(340, 80), (262, 74), (235, 90), (200, 110), (165, 250), (305, 170), (215, 190), (180, 185), (410, 180), (165, 325), (325, 325), (195, 270), (285, 240)],
    [(345, 175), (265, 135), (245, 135), (200, 180), (115, 300), (305, 235), (250, 210), (300, 325), (380, 305), (230, 300), (190, 325), (165, 280), (270, 300)],
    [(385, 310), (325, 262), (300, 210), (200, 205), (85, 270), (340, 320), (250, 250), (305, 325), (410, 320), (85, 325), (130, 325), (130, 260), (210, 310)],
]
STAND, STEP, PASS, CROUCH, REACH, GATHER, REAR, SLAM, SWIPE, ROAR, STUNNED, DOWN = range(12)
UPPER = {'nose': 1, 'ear': 1, 'withers': 1, 'back': .8, 'chest': .7, 'shoulder': .6, 'rump': .4, 'belly': .4}


class Bear:
    def __init__(self, strip):
        im = Image.open(strip)
        w, h = im.width // POSES, im.height
        self.w, self.h = w // PIXEL + 2 * PAD, h // PIXEL + PAD
        self.art, self.marks = [], []
        for k in range(POSES):
            a = np.array(im.crop((k * w, 0, k * w + w, h)))
            # every sheet pixel block becomes one pixel, whatever its offset inside the frame
            solid = a[..., 3] > 0
            best = max(((self.even(a, ox, oy), ox, oy) for ox in range(PIXEL) for oy in range(PIXEL)))
            _, ox, oy = best
            small = a[oy + PIXEL // 2::PIXEL, ox + PIXEL // 2::PIXEL]
            canvas = np.zeros((self.h, self.w, 4), np.uint8)
            y = self.h - small.shape[0]
            canvas[y:, PAD:PAD + small.shape[1]] = small[:, :self.w - PAD]
            self.art.append(canvas)
            self.marks.append((np.array(MARKS[k], float) - (ox, oy)) / PIXEL + (PAD, y))

    @staticmethod
    def even(a, ox, oy):
        """How well the pixel grid at this offset fits: colour steps should fall on its lines."""
        dx = np.abs(np.diff(a.astype(int), axis=1)).sum((0, 2)); dy = np.abs(np.diff(a.astype(int), axis=0)).sum((1, 2))
        return dx[(ox - 1) % PIXEL::PIXEL].sum() + dy[(oy - 1) % PIXEL::PIXEL].sum()

    def bend(self, pose, **moves):
        """The drawn pose with some landmarks moved (in art pixels)."""
        to = self.marks[pose].copy()
        for name, by in moves.items(): to[N[name]] += by
        return warp(self.art[pose], self.marks[pose], to)

    def to(self, a, b, count, **more):
        return between(self.art[a], self.marks[a], self.art[b], self.marks[b], count, keep=((N['ear'], N['nose']),), **more)

    def breathe(self, pose, count, deep, sway=0., lag=.7):
        out = []
        for i in range(count):
            turn = 2 * np.pi * i / count
            out.append(self.bend(pose, **{n: (sway * k * np.sin(turn - (lag if n in ('nose', 'ear') else 0)),
                                              deep * k * (1 - np.cos(turn - (lag if n in ('nose', 'ear') else 0))) / 2) for n, k in UPPER.items()}))
        return out

    def walk(self):
        """Near front paw: forward (STEP), planted (PASS), under the body (STAND). The hind paws follow half a turn later."""
        keys, out = [STAND, STEP, PASS, STAND], []
        for leg in range(3):
            a, b = keys[leg], keys[leg + 1]
            for i in range(4):
                t = i / 4
                now = self.marks[a] + (self.marks[b] - self.marks[a]) * t
                turn = 2 * np.pi * (leg + t) / 3
                now[N['near_hind']] += (3.5 * np.sin(turn + 2.6), -2.2 * max(0, np.cos(turn + 2.6)))
                now[N['near_front']] += (0, -2.5 * max(0, np.sin(turn * 1.5)) if leg < 1 else 0)
                bob = 1.1 * np.cos(2 * turn)
                for n, k in UPPER.items(): now[N[n]] += (0, bob * k)
                now[N['nose']] += (0, 1.2 * np.sin(turn))
                k = a if t < .5 else b
                out.append(warp(self.art[k], self.marks[k], now))
        return out

    def animations(self):
        a = self.art
        run = [a[REACH]] + self.to(REACH, GATHER, 2) + [a[GATHER]] + self.to(GATHER, REACH, 2)
        fast = lambda t: t ** .6                                # strikes start at full speed
        slow = lambda t: t ** 1.5
        heavy = lambda pose: [self.bend(pose, **{n: (0, d * k) for n, k in UPPER.items()}) for d in (2.6, 1.6, .7)] + [a[pose]]
        return {
            'walk': (self.walk(), 11, True), 'stand': (self.breathe(STAND, 10, 2.2), 8, True),
            'crouch': (self.breathe(CROUCH, 6, 2.4, 1.2, 0), 12, True), 'run': (run, 15, True),
            'rear': (self.breathe(REAR, 8, 1.6, 1.3), 9, True), 'roar': (self.breathe(ROAR, 6, 1.4, 1.5, 1.6), 16, True),
            'slam': (heavy(SLAM), 14, False), 'swipe': (heavy(SWIPE), 14, False),
            'stunned': (self.breathe(STUNNED, 12, 2.6, 2.2, 1.), 9, True), 'defeated': ([a[DOWN]], 1, False),
            'stand>crouch': (self.to(STAND, CROUCH, 3), 20, False), 'crouch>run': (self.to(CROUCH, REACH, 2, curve=fast), 30, False),
            'run>stunned': (self.to(REACH, STUNNED, 4), 20, False), 'run>stand': (self.to(REACH, STAND, 3), 20, False),
            'stunned>stand': (self.to(STUNNED, STAND, 4), 16, False), 'stand>rear': (self.to(STAND, REAR, 5), 22, False),
            'rear>slam': (self.to(REAR, SLAM, 3, curve=fast), 40, False), 'slam>stand': (self.to(SLAM, STAND, 4), 16, False),
            'slam>rear': (self.to(SLAM, REAR, 4), 22, False), 'rear>swipe': (self.to(REAR, SWIPE, 2, curve=fast), 36, False),
            'swipe>rear': (self.to(SWIPE, REAR, 3), 22, False), 'swipe>stand': (self.to(SWIPE, STAND, 4), 16, False),
            'stand>roar': (self.to(STAND, ROAR, 5), 20, False), 'roar>stand': (self.to(ROAR, STAND, 5), 18, False),
            'stand>defeated': (self.to(STAND, DOWN, 6, curve=slow), 14, False),
        }


if __name__ == '__main__':
    project = Path(sys.argv[1])
    for strip, name, target in (('bear', 'bear_moves', 'BearFrames'), ('bear_horned', 'bear_horned_moves', 'HornedBearFrames')):
        write(project, name, f'scenes/boss/{target}.tres', Bear(project / f'assets/sprites/boss/{strip}.png').animations(), 2)
