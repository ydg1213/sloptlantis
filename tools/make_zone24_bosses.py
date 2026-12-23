"""
The six bosses of zones 2 to 4: eight or nine drawn poses each -> all in-between frames, props and SpriteFrames.
Reads the sheets in assets/sprites/fisola/source. Usage: python3 -I make_zone24_bosses.py <project> [name ...]
An animation called "a>b" is played on the way from pose a to pose b.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
from scipy import ndimage as ndi
from inbetween import write
from posecast import Cast, crop, figures, paste, resize, save, shrink, turn

SHEETS = {
    'captain': '마젠타 배경의 유령 해적 스프라이트 시트.png', 'crab': '마젠타 배경의 해적 게 보스 스프라이트 시트.png',
    'lizard': '마그마 도마뱀 픽셀 아트 스프라이트 시트.png', 'worm': '초록 배경 픽셀 아트 몬스터 부품 시트.png',
    'dancer': '얼음 부채 인형 발레리나 스프라이트 시트.png', 'knight': '마젠타 배경의 나르왈 기사 스프라이트 시트.png',
}
DARK = (26, 18, 42, 255)
fast = lambda t: t ** .55
slow = lambda t: t ** 1.6


def poses(name, project):
    grid = (3, 3) if name == 'knight' else (4, 2)
    return figures(shrink(project / 'assets/sprites/fisola/source' / SHEETS[name], name == 'worm'), *grid)


def props(project, **art):
    for name, a in art.items():
        save(a, project / f'assets/sprites/boss/{name}.png')
        print(name, a.shape[1] * 2, 'x', a.shape[0] * 2)


# ---- 2 land: the captain ------------------------------------------------------------------------------------------
CAPTAIN = 'hat face back_arm front_arm chest hip back_hand front_hand back_foot front_foot coat'.split()
CAPTAIN_MARKS = [
    [(225, 125), (232, 180), (125, 180), (265, 210), (200, 230), (200, 290), (140, 268), (297, 268), (95, 425), (255, 425), (30, 330)],
    [(640, 130), (645, 180), (560, 180), (665, 220), (625, 235), (622, 302), (475, 195), (692, 292), (490, 425), (680, 425), (415, 350)],
    [(1000, 150), (1010, 190), (925, 185), (985, 220), (970, 235), (990, 300), (835, 225), (1095, 235), (865, 425), (1060, 425), (790, 355)],
    [(1320, 130), (1340, 175), (1275, 215), (1400, 190), (1335, 230), (1390, 300), (1372, 262), (1452, 225), (1275, 425), (1450, 425), (1215, 385)],
    [(220, 630), (232, 665), (175, 680), (265, 675), (225, 720), (230, 780), (150, 580), (308, 580), (108, 915), (290, 915), (38, 850)],
    [(660, 740), (630, 790), (560, 735), (690, 800), (600, 770), (592, 818), (575, 905), (715, 900), (450, 912), (635, 900), (405, 835)],
    [(1050, 755), (1030, 795), (945, 770), (1050, 830), (985, 790), (988, 840), (980, 915), (1070, 915), (835, 915), (910, 915), (790, 905)],
]
CAPTAIN_STANDS = [(180, 431), (585, 431), (962, 431), (1362, 431), (199, 921), (560, 921), (940, 921)]
UPPER = {'hat': 1, 'face': 1, 'back_arm': .9, 'front_arm': .9, 'chest': .8, 'back_hand': .8, 'front_hand': .8, 'hip': .45}


def upper(parts, x=0., y=0.):
    return {n: (x * k, y * k) for n, k in parts.items()}


def captain(project):
    figs = poses('captain', project)
    anchor = resize(crop(figs[7]), .62)
    props(project, captain_anchor=anchor)
    make = lambda f: Cast(f, CAPTAIN, CAPTAIN_MARKS, CAPTAIN_STANDS, (212, 132), (106, 128))
    write(project, 'captain_moves', 'scenes/boss/CaptainFrames.tres', captain_motion(make(figs[:7]), False), 2)
    write(project, 'captain_anchor_moves', 'scenes/boss/CaptainAnchorFrames.tres', captain_motion(armed(make(figs[:7]), anchor), True), 2)


def armed(c, anchor):
    """The chain has snapped: he holds the anchor itself. Pose -> angle (0 hangs down, 90 points forward), hand."""
    hold = {0: (-148, 'back_hand'), 1: (-128, 'back_hand'), 2: (82, 'front_hand'), 3: (75, 'front_hand'), 4: (90, 'back_hand'), 5: (78, 'front_hand')}
    for pose, (angle, hand) in hold.items():
        held = turn(anchor, angle)
        # the ring end of the turned anchor goes into the hand
        up = np.deg2rad(angle)
        reach = anchor.shape[0] * .42
        ring = np.array([held.shape[1] / 2 - np.sin(up) * reach, held.shape[0] / 2 - np.cos(up) * reach])
        x, y = c.marks[pose][c.names[hand]] - ring
        layer = paste(np.zeros_like(c.art[pose]), held, x, min(y, c.at[1] - held.shape[0]))
        c.art[pose] = paste(layer, c.art[pose], 0, 0)
    return c


def captain_motion(c, rage):
    STAND, WIND, THROW, PULL, RAISE, SLAM, FALLEN = range(7)
    a = c.art
    walk = []
    for i in range(12):
        t = 2 * np.pi * i / 12
        # one boot is planted and slides back under him while the other swings forward
        def boot(p):
            return 7 * np.cos(p), -4.5 * max(0., np.sin(p)) if np.sin(p) > 0 else 0.
        bob = 1.6 * np.cos(2 * t)
        walk.append(c.bend(STAND, {'front_foot': (-boot(t)[0], boot(-t)[1]), 'back_foot': (boot(t)[0], boot(t + np.pi)[1] if np.sin(t) < 0 else 0),
                                   **upper(UPPER, 1.2 * np.sin(t), 1.6 + bob), 'coat': (2.5 * np.sin(t - 1), 1.5 * np.cos(t - 1)),
                                   'front_hand': (2.5 * np.cos(t), 1.5 + bob), 'back_hand': (-2.5 * np.cos(t), 1.5 + bob)}))
    crouch = lambda k: c.bend(STAND, {**upper(UPPER, 1.5 * k, 11 * k), 'back_foot': (-3 * k, 0), 'front_foot': (3 * k, 0)})
    breathe = lambda pose, deep, n=10, lag=.8: c.wave(pose, n, {n_: (.5 * k, deep * k, lag if n_ in ('hat', 'face') else 0) for n_, k in UPPER.items()} | {'coat': (1.6, 1.2, 1.4)})
    shake = lambda pose: [c.bend(pose, upper(UPPER, x, y)) for x, y in ((.8, 0), (-.8, .8), (.6, 1.2), (-.6, .3))]
    heavy = upper(UPPER, 1.5, 5)
    grip = (('front_arm', 'front_hand'), ('back_arm', 'back_hand'))
    return {
        'walk': (walk, 12, True), 'stand': (breathe(STAND, 2.2), 8, True), 'crouch': ([crouch(k) for k in (.95, 1., 1.05, 1.)], 12, True),
        'wind': (shake(WIND), 14, True), 'throw': (c.settle(THROW, upper(UPPER, 4, 2)), 18, False), 'pull': (shake(PULL), 12, True),
        'raise': (shake(RAISE), 14, True), 'slam': (c.settle(SLAM, heavy), 18, False), 'fallen': (breathe(FALLEN, 2.6, 10), 7, True),
        'stand>crouch': ([crouch(k) for k in (.3, .65)], 24, False), 'crouch>raise': (c.to(STAND, RAISE, 3, grip, curve=fast), 30, False),
        'stand>wind': (c.to(STAND, WIND, 4, grip), 22, False), 'wind>throw': (c.to(WIND, THROW, 2, grip, curve=fast), 36, False),
        'throw>pull': (c.to(THROW, PULL, 4, grip), 20, False), 'pull>stand': (c.to(PULL, STAND, 4, grip), 18, False),
        'throw>stand': (c.to(THROW, STAND, 4, grip), 18, False), 'throw>wind': (c.to(THROW, WIND, 4, grip), 24, False),
        'stand>raise': (c.to(STAND, RAISE, 4, grip), 22, False), 'raise>slam': (c.to(RAISE, SLAM, 2, grip, curve=fast), 40, False),
        'slam>raise': (c.to(SLAM, RAISE, 4, grip), 22, False), 'slam>stand': (c.to(SLAM, STAND, 5, grip), 18, False),
        'pull>fallen': (c.to(PULL, FALLEN, 3, grip, curve=fast), 24, False), 'throw>fallen': (c.to(THROW, FALLEN, 3, grip, curve=fast), 24, False),
        'fallen>stand': (c.to(FALLEN, STAND, 5, grip), 14, False),
    }


# ---- 2 water: the hermit crab -------------------------------------------------------------------------------------
CRAB = 'mast hull top cannon eyes base claw small leg_b leg_m leg_f'.split()
CRAB_MARKS = [
    [(205, 85), (45, 250), (210, 175), (130, 160), (242, 290), (200, 330), (280, 410), (355, 390), (60, 405), (115, 410), (165, 405)],
    [(505, 100), (435, 270), (545, 180), (465, 185), (610, 275), (690, 230), (590, 140), (725, 385), (470, 405), (525, 410), (610, 375)],
    [(960, 125), (800, 260), (965, 205), (885, 185), (985, 320), (1000, 350), (1140, 410), (1050, 320), (820, 405), (870, 410), (920, 405)],
    [(1345, 125), (1200, 260), (1360, 200), (1285, 180), (1385, 330), (1370, 390), (1420, 395), (1480, 390), (1220, 395), (1265, 405), (1300, 405)],
    [(155, 590), (30, 740), (190, 650), (90, 650), (270, 705), (170, 740), (245, 790), (350, 815), (65, 890), (130, 885), (270, 875)],
    [(735, 540), (430, 740), (545, 690), (510, 630), (615, 720), (600, 800), (560, 835), (715, 770), (455, 905), (530, 880), (700, 905)],
    [(1205, 625), (790, 740), (915, 650), (850, 675), (918, 755), (935, 815), (1000, 725), (1060, 860), (795, 905), (850, 900), (1070, 900)],
    [(1360, 710), (1155, 840), (1345, 770), (1290, 735), (1385, 845), (1430, 860), (1515, 890), (1270, 900), (1190, 895), (1250, 905), (1380, 905)],
]
CRAB_STANDS = [(200, 412), (580, 412), (930, 416), (1350, 410), (185, 896), (580, 908), (935, 908), (1335, 912)]
CRAB_AT, CRAB_MIDDLE = (85, 124), 33
HULL = {'mast': 1.15, 'hull': .8, 'top': 1, 'cannon': 1, 'eyes': .8, 'base': .8, 'claw': .6, 'small': .6}


def crab(project):
    figs = poses('crab', project)
    # hiding pulls the mast in, so that the rolling ball is round
    ball = figs[3].copy()
    ys, xs = np.mgrid[:ball.shape[0], :ball.shape[1]] * 4
    ball[(ys < 205) & (xs > 1318)] = 0
    ball = rim(ball, (ys < 214) & (ys >= 204) & (xs > 1318))
    figs[3] = ball
    marks = [list(m) for m in CRAB_MARKS]
    marks[3][0] = (1345, 180)
    c = Cast(figs, CRAB, marks, CRAB_STANDS, (170, 128), CRAB_AT)
    write(project, 'crab_moves', 'scenes/boss/CrabFrames.tres', crab_motion(c, 0, 1, 2, ball), 2)
    write(project, 'crab_spear_moves', 'scenes/boss/CrabSpearFrames.tres', crab_motion(c, 5, 5, 5, ball), 2)


def rim(art, where):
    """A dark outline on the cut edge."""
    solid = art[..., 3] > 0
    edge = solid & ~ndi.binary_erosion(np.pad(solid, 1))[1:-1, 1:-1] & where
    art = art.copy()
    art[edge] = DARK
    return art


def crab_motion(c, STAND, UP, DOWN, ball):
    HIDE, POP, THRUST, FLAT = 3, 4, 6, 7
    spear = STAND == 5
    a = c.art
    legs = ('leg_b', 'leg_m', 'leg_f')
    walk = []
    for i in range(12):
        t = 2 * np.pi * i / 12
        # legs tap one after another while the wreck on its back lags behind and sways
        step = {n: (5 * np.cos(t + k * 2.1), -4 * max(0., np.sin(t + k * 2.1))) for k, n in enumerate(legs)}
        walk.append(c.bend(STAND, {**upper(HULL, 1.4 * np.sin(t), 1.2 + 1.2 * np.cos(2 * t)), **step,
                                   'mast': (3.2 * np.sin(t - .9), 1.2 * np.cos(2 * t)), 'claw': (0, 1.5 * np.sin(t))}))
    breathe = lambda pose, deep, n=10: c.wave(pose, n, {n_: (.4 * k, deep * k, .5 if n_ == 'mast' else 0) for n_, k in HULL.items()} | {'small': (1.5, 1.5, 1.2)})
    low = lambda pose, k: c.bend(pose, {**upper(HULL, 0, 8 * k), 'leg_b': (-3 * k, 0), 'leg_f': (3 * k, 0)})
    shake = lambda pose: [c.bend(pose, upper(HULL, x, y)) for x, y in ((.9, 0), (-.9, .8), (.7, 1.4), (-.7, .4))]
    # the ball turns about its own middle, which is where the fighter's body is
    middle = np.array([1345, 312]) / 4
    size = 41
    cut = np.zeros((size * 2, size * 2, 4), np.uint8)
    paste(cut, ball, size - middle[0], size - middle[1])
    from PIL import Image
    roll = []
    for i in range(12):
        f = np.zeros((c.h, c.w, 4), np.uint8)
        paste(f, np.array(Image.fromarray(cut, 'RGBA').rotate(-30 * i, Image.NEAREST)), c.at[0] - size, c.at[1] - CRAB_MIDDLE - size)
        roll.append(f)
    out = {
        'walk': (walk, 14, True), 'stand': (breathe(STAND, 2.4), 9, True), 'brace': (shake(STAND), 16, True), 'recoil': (c.settle(STAND, upper(HULL, -6, 2)), 20, False),
        'hide': ([c.bend(HIDE, upper(HULL, x, y)) for x, y in ((1, 0), (-1, .5), (0, 1), (0, 1), (0, 0), (0, 0))], 10, True), 'roll': (roll, 26, True),
        'pop': (breathe(POP, 3, 8), 12, True), 'flat': (breathe(FLAT, 1.6, 10), 6, True), 'defeated': ([a[FLAT]], 1, False),
        'stand>hide': (c.to(STAND, HIDE, 4), 24, False), 'hide>pop': (c.to(HIDE, POP, 2, curve=fast), 30, False),
        'pop>stand': (c.to(POP, STAND, 4), 18, False), 'stand>defeated': (c.to(STAND, FLAT, 5, curve=slow), 16, False),
        'hide>stand': (c.to(HIDE, STAND, 4), 20, False),
    }
    if spear:
        spin = lambda k: c.bend(STAND, {**upper(HULL, -4 * k, 5 * k), 'mast': (-10 * k, 4 * k)})
        out |= {
            'raise': ([low(STAND, k) for k in (1., 1.08, 1., .94)], 14, True), 'air': ([c.bend(STAND, {'leg_b': (-2, -3), 'leg_m': (0, -5), 'leg_f': (3, -4)})], 1, True),
            'slam': (c.settle(STAND, upper(HULL, 0, 10)), 18, False), 'aim': ([spin(k) for k in (1., 1.1, 1., .9)], 14, True),
            'thrust': (c.settle(THRUST, upper(HULL, 5, 1)), 24, False), 'stand>raise': ([low(STAND, k) for k in (.35, .7)], 24, False),
            'raise>air': ([low(STAND, k) for k in (.5, .1)], 36, False), 'slam>stand': ([low(STAND, .3)], 16, False),
            'stand>aim': ([spin(k) for k in (.35, .7)], 20, False), 'aim>thrust': (c.to(STAND, THRUST, 2, curve=fast), 36, False),
            'thrust>stand': (c.to(THRUST, STAND, 4), 18, False),
        }
    else:
        out |= {
            'raise': (shake(UP), 14, True), 'air': ([a[UP]], 1, True), 'slam': (c.settle(DOWN, upper(HULL, 2, 6)), 18, False),
            'stand>raise': (c.to(STAND, UP, 4), 24, False), 'air>slam': (c.to(UP, DOWN, 2, curve=fast), 40, False),
            'slam>raise': (c.to(DOWN, UP, 4), 24, False), 'slam>stand': (c.to(DOWN, STAND, 4), 18, False),
        }
    return out


# ---- 3 land: the lizard -------------------------------------------------------------------------------------------
LIZARD = 'snout jaw eye neck crater crater2 belly tail_root tail_bend tail_tip near_fore far_fore near_hind far_hind'.split()
LIZARD_MARKS = [
    [(372, 310), (340, 335), (318, 297), (285, 290), (228, 220), (170, 228), (195, 345), (60, 330), (20, 355), (70, 392), (265, 398), (335, 385), (125, 398), (200, 390)],
    [(760, 285), (725, 300), (703, 265), (655, 270), (597, 215), (540, 248), (590, 345), (450, 330), (410, 355), (475, 392), (700, 380), (660, 385), (540, 398), (575, 390)],
    [(1112, 230), (1085, 265), (1055, 220), (1030, 260), (977, 212), (925, 245), (950, 345), (835, 330), (795, 355), (850, 392), (980, 398), (1065, 390), (885, 398), (930, 395)],
    [(1500, 225), (1490, 325), (1440, 240), (1400, 260), (1357, 222), (1297, 262), (1330, 350), (1210, 330), (1170, 350), (1220, 395), (1355, 400), (1455, 390), (1250, 398), (1290, 398)],
    [(350, 595), (360, 665), (298, 612), (270, 650), (203, 625), (140, 668), (200, 760), (65, 780), (20, 800), (75, 845), (235, 848), (325, 820), (120, 848), (190, 835)],
    [(740, 765), (735, 775), (690, 765), (660, 780), (640, 840), (500, 840), (600, 760), (430, 780), (415, 750), (425, 735), (675, 690), (590, 680), (490, 700), (560, 720)],
    [(1145, 825), (1120, 835), (1085, 790), (1040, 770), (960, 728), (905, 735), (960, 825), (830, 815), (785, 820), (800, 840), (1050, 840), (1080, 840), (890, 840), (910, 840)],
]
LIZARD_STANDS = [(195, 402), (590, 402), (950, 402), (1320, 402), (180, 850), (575, 866), (965, 846)]
STUMP = [92, 487, 862, 1238, 96, 452, 862]
BACK = {'snout': .9, 'jaw': .9, 'eye': .95, 'neck': 1, 'crater': 1, 'crater2': .9, 'belly': .9, 'tail_root': .4}


def ash(art):
    """Smoke picked up the pink of the background: back to grey."""
    c = art[..., :3].astype(int)
    light = c.mean(-1)
    pink = (art[..., 3] > 0) & (light > 135) & (c[..., 0] - c[..., 1] > 18) & (c[..., 2] - c[..., 1] > 14)
    art = art.copy()
    for k, tone in enumerate((.98, .93, .9)):
        art[..., k][pink] = np.clip(light[pink] * tone, 0, 255)
    return art


def lizard(project):
    figs = [ash(f) for f in poses('lizard', project)]
    part = figs[7]
    props(project, lizard_tail=resize(crop(np.where(np.arange(256)[:, None, None] < 196, part, 0).astype(np.uint8)), .85),
          lizard_tongue=crop(np.where(np.arange(256)[:, None, None] >= 196, part, 0).astype(np.uint8)))
    make = lambda f: Cast(f, LIZARD, LIZARD_MARKS, LIZARD_STANDS, (136, 92), (68, 88))
    write(project, 'lizard_moves', 'scenes/boss/LizardFrames.tres', lizard_motion(make(figs[:7])), 2)
    write(project, 'lizard_cut_moves', 'scenes/boss/LizardCutFrames.tres', lizard_motion(make([docked(f, x // 4) for f, x in zip(figs, STUMP)])), 2)


def docked(art, x):
    """Without the tail: cut at column x and closed with a glowing stump."""
    art = art.copy()
    smoke = art[..., :3].astype(int).mean(-1) > 130
    art[:, :x] = 0
    lab, n = ndi.label(art[..., 3] > 0)
    big = np.argmax(ndi.sum(art[..., 3] > 0, lab, range(1, n + 1))) + 1
    art[(lab != big) & ~smoke] = 0
    # the cut is round, not a wall: its ends lean into the body
    rows = np.nonzero((lab == big)[:, x:x + 3].any(1) & ~smoke[:, x:x + 3].any(1))[0]
    middle, half = (rows[0] + rows[-1]) / 2, (rows[-1] - rows[0]) / 2 + 1
    glow = [(255, 236, 150, 255), (255, 170, 60, 255), (214, 74, 40, 255)]
    for y in rows:
        off = abs(y - middle) / half
        edge = x + round(7 * off ** 2.2)
        art[y, :edge] = 0
        art[y, edge] = DARK
        if off < .55:
            for i, tone in enumerate(glow):
                if (y + i) % 5 or i:
                    art[y, edge + 1 + i] = tone
    return art


def lizard_motion(c):
    STAND, STEP, PUFF, GAPE, ERUPT, FLIP, DOWN = range(7)
    a = c.art
    walk = []
    for i in range(12):
        t = 2 * np.pi * i / 12
        # diagonal pairs, as real lizards walk; the body snakes from side to side
        foot = lambda p: (6.5 * np.cos(p), -3.5 * max(0., -np.sin(p)))
        walk.append(c.bend(STAND, {'near_fore': foot(t), 'far_hind': foot(t), 'far_fore': foot(t + np.pi), 'near_hind': foot(t + np.pi),
                                   **upper(BACK, 1.3 * np.sin(t), .8 + .8 * np.cos(2 * t)), 'snout': (1.3 * np.sin(t), 2 * np.sin(t - .8)), 'jaw': (1.3 * np.sin(t), 2 * np.sin(t - .8)),
                                   'tail_bend': (0, 2.5 * np.sin(t - 1.6)), 'tail_tip': (3 * np.sin(t - 2.2), 0)}))
    breathe = lambda pose, deep, n=10: c.wave(pose, n, {n_: (0, deep * k, .7 if n_ in ('snout', 'jaw', 'eye') else 0) for n_, k in BACK.items()} | {'tail_tip': (3.5, 0, 1.6), 'tail_bend': (0, 2, 1.)})
    shake = lambda pose: [c.bend(pose, upper(BACK, x, y)) for x, y in ((.8, 0), (-.8, .8), (.6, 1.4), (-.6, .4))]
    feet = ('near_fore', 'far_fore', 'near_hind', 'far_hind')
    kick = [c.bend(FLIP, {n: (3.5 * np.sin(2 * np.pi * i / 8 + k * 1.9), 2 * np.cos(2 * np.pi * i / 8 + k * 1.9)) for k, n in enumerate(feet)}
                   | {'tail_tip': (3 * np.sin(2 * np.pi * i / 8), 0), 'belly': (0, 1.2 * np.sin(2 * np.pi * i / 8))}) for i in range(8)]
    return {
        'walk': (walk, 14, True), 'stand': (breathe(STAND, 2), 9, True), 'land': (c.settle(STAND, upper(BACK, 0, 9)), 16, False),
        'puff': (shake(PUFF), 14, True), 'gape': (c.settle(GAPE, upper(BACK, 5, 1)), 24, False), 'erupt': (shake(ERUPT), 16, True), 'spew': (c.settle(ERUPT, upper(BACK, -1, 7)), 20, False),
        'flipped': (kick, 12, True), 'defeated': ([a[DOWN]], 1, False),
        'stand>puff': (c.to(STAND, PUFF, 4), 22, False), 'puff>gape': (c.to(PUFF, GAPE, 1, curve=fast), 40, False), 'gape>stand': (c.to(GAPE, STAND, 4), 18, False),
        'gape>puff': (c.to(GAPE, PUFF, 3), 22, False), 'stand>erupt': (c.to(STAND, ERUPT, 4), 20, False), 'spew>stand': (c.to(ERUPT, STAND, 4), 18, False),
        'land>stand': ([c.bend(STAND, upper(BACK, 0, k)) for k in (3, 1.5)], 14, False), 'stand>defeated': (c.to(STAND, DOWN, 5, curve=slow), 14, False),
        'erupt>defeated': (c.to(ERUPT, DOWN, 5, curve=slow), 14, False),
    }


# ---- 3 water: the tube worm ---------------------------------------------------------------------------------------
WORM = 'neck_up neck_down eye lip chin plume1 plume2 plume3 plume4 gauge'.split()
WORM_MARKS = [
    [(85, 318), (85, 402), (215, 310), (345, 310), (330, 375), (40, 235), (170, 115), (240, 140), (320, 230), (155, 380)],
    [(475, 318), (475, 402), (582, 298), (715, 240), (715, 372), (415, 255), (520, 100), (615, 95), (715, 195), (545, 367)],
    [(850, 322), (850, 400), (983, 318), (1110, 318), (1100, 375), (815, 240), (915, 145), (1060, 130), (1135, 235), (928, 385)],
    [(1240, 325), (1240, 400), (1365, 318), (1485, 285), (1485, 385), (1210, 290), (1310, 160), (1385, 140), (1435, 200), (1312, 380)],
]
WORM_NECK = [(165, 360), (555, 361), (930, 361), (1320, 362)]


def worm(project):
    figs = poses('worm', project)
    living, metal, vent, rock = (crop(f) for f in figs[4:])
    # skin strip for SerpentSkin: turned over in the upper half, upright in the lower one
    strip = np.concatenate([snug(living, 40), snug(metal, 40), snug(living, 40)[:, ::-1], snug(living, 40)], axis=1)
    props(project, worm_skin=np.concatenate([strip[::-1], strip]), worm_vent=resize(vent, .6), worm_rock=resize(rock, .55))
    c = Cast(figs[:4], WORM, WORM_MARKS, WORM_NECK, (104, 108), (44, 74))
    SHUT, OPEN, SPRAY, STUNNED = range(4)
    a = c.art
    plume = lambda k, lag=0.: {f'plume{i}': (4 * k, 2.6 * k, i * .8 + lag) for i in range(1, 5)}
    shake = [c.bend(SPRAY, {f'plume{j}': (x * 2, y * 2) for j in range(1, 5)} | {'eye': (x, 0), 'lip': (x, y), 'chin': (x, -y)}) for x, y in ((1, 0), (-1, 1), (1, 1), (-1, 0))]
    chew = c.wave(STUNNED, 10, plume(.7) | {'lip': (0, 3, 0), 'chin': (0, -2, 0), 'eye': (.6, .6, 0)})
    snap = lambda k: {'lip': (0, -4 * k), 'chin': (0, 4 * k)} | {f'plume{j}': (-5 * k, 1 * k) for j in range(1, 5)}
    write(project, 'worm_moves', 'scenes/boss/WormHeadFrames.tres', {
        'closed': (c.wave(SHUT, 12, plume(1) | {'chin': (0, 1.2, 0)}), 10, True), 'open': ([c.bend(OPEN, snap(k)) for k in (1., .5, 0)] + [a[OPEN]], 20, False),
        'spray': (shake, 16, True), 'stunned': (chew, 10, True),
        'closed>open': (c.to(SHUT, OPEN, 1, curve=fast), 40, False), 'open>closed': (c.to(OPEN, SHUT, 3), 20, False), 'closed>spray': (c.to(SHUT, SPRAY, 3), 18, False),
        'spray>open': (c.to(SPRAY, OPEN, 1, curve=fast), 40, False), 'closed>stunned': (c.to(SHUT, STUNNED, 3), 18, False), 'stunned>closed': (c.to(STUNNED, SHUT, 4), 16, False),
    }, 2)


def snug(art, height):
    """A body segment cut to its full-height part, so that segments join without gaps."""
    wide = np.nonzero((art[..., 3] > 0).sum(0) > art.shape[0] * .8)[0]
    art = art[:, wide.min() + 8:wide.max() - 3]
    out = np.zeros((height, art.shape[1], 4), np.uint8)
    for x in range(art.shape[1]):
        ys = np.nonzero(art[:, x, 3])[0]
        # the drawn outline is dropped, SerpentSkin draws its own
        rows = np.linspace(ys[0] + 2, ys[-1] - 2, height).round().astype(int)
        out[:, x] = art[rows, x]
    out[..., 3] = 255
    return out


# ---- 4 land: the dancer -------------------------------------------------------------------------------------------
DANCER = 'bun face crown neck back_arm front_arm fan_hand free_hand fan waist hem_l hem_r hem sash foot1 foot2'.split()
DANCER_MARKS = [
    [(165, 80), (215, 125), (235, 90), (215, 172), (195, 190), (245, 190), (213, 295), (262, 305), (228, 385), (220, 235), (75, 445), (310, 440), (200, 455), (80, 385), (205, 455), (240, 455)],
    [(560, 100), (610, 140), (630, 105), (610, 185), (595, 205), (640, 205), (605, 305), (685, 295), (640, 385), (615, 240), (450, 410), (680, 430), (560, 445), (445, 365), (500, 455), (680, 458)],
    [(865, 135), (935, 150), (930, 112), (955, 190), (950, 215), (985, 190), (1020, 95), (960, 240), (1020, 25), (975, 235), (835, 440), (1060, 430), (940, 455), (835, 380), (1020, 450), (1040, 452)],
    [(1372, 125), (1395, 180), (1420, 150), (1370, 222), (1350, 235), (1375, 230), (1455, 235), (1370, 260), (1510, 235), (1325, 265), (1185, 440), (1435, 420), (1300, 455), (1190, 375), (1410, 445), (1435, 455)],
    [(185, 578), (240, 605), (255, 575), (245, 650), (225, 665), (275, 665), (90, 685), (375, 655), (60, 620), (240, 705), (50, 790), (375, 840), (210, 900), (110, 750), (208, 945), (216, 945)],
    [(675, 595), (665, 660), (695, 640), (620, 650), (610, 665), (628, 672), (612, 795), (655, 820), (650, 890), (575, 690), (440, 935), (670, 920), (560, 940), (460, 815), (605, 935), (640, 935)],
    [(985, 655), (990, 725), (1025, 700), (970, 762), (945, 780), (985, 790), (945, 845), (1010, 835), (1050, 830), (920, 815), (805, 940), (1040, 935), (920, 945), (850, 850), (1000, 940), (1030, 940)],
    [(1230, 835), (1260, 885), (1285, 860), (1300, 880), (1325, 885), (1310, 920), (1290, 935), (1180, 930), (1230, 940), (1350, 855), (1420, 940), (1515, 930), (1460, 940), (1450, 850), (1500, 940), (1515, 940)],
]
DANCER_STANDS = [(210, 460), (580, 460), (955, 460), (1320, 460), (212, 951), (575, 944), (930, 944), (1335, 944)]
HEAD = ('bun', 'face', 'crown')


def dancer(project):
    """
    A doll that has only ever watched people. Nothing eases: she holds dead still, then is somewhere else a frame
    later; the head goes on its own, too far, and comes back wrong; the step starts, stops and starts again.
    """
    figs = poses('dancer', project)
    c = Cast(figs, DANCER, DANCER_MARKS, DANCER_STANDS, (152, 124), (76, 120))
    STAND, STEP, RAISE, SWEEP, SPIN, BOW, STUNNED, DOWN = range(8)
    a = c.art
    nod = lambda pose, deg, **m: c.rotated(pose, HEAD, 'neck', deg, m)
    hold = lambda f, n: [f] * n
    chest = lambda pose, y: c.bend(pose, {n: (0, y) for n in ('neck', 'back_arm', 'front_arm', 'bun', 'face', 'crown')})
    jerk = nod(STAND, -34)
    still = (hold(a[STAND], 9) + [nod(STAND, 14)] + hold(nod(STAND, 22), 7) + [nod(STAND, 26), nod(STAND, 20)] + hold(nod(STAND, 22), 5)
             + [jerk] + hold(nod(STAND, -28), 8) + [chest(STAND, 2), chest(STAND, 0), chest(STAND, 2)] + [nod(STAND, 9), a[STAND]])
    mid = c.to(STAND, STEP, 3)
    walk = [a[STAND], a[STAND], mid[0], mid[1], mid[0], mid[2], a[STEP], a[STEP], a[STEP], nod(STEP, 24), nod(STEP, 24), mid[2], mid[1], mid[0]]
    # turning on one toe: narrow, away, narrow, back
    whirl = []
    for wide, flip in ((1, 1), (.72, 1), (.34, 1), (.34, -1), (.72, -1), (1, -1), (.72, -1), (.34, -1), (.34, 1), (.72, 1)):
        whirl.append(narrow(a[SPIN], c.at[0], wide * flip))
    twitch = lambda pose, degs: [nod(pose, d) if d else a[pose] for d in degs]
    bow = [a[BOW]] * 6 + twitch(BOW, (0, 0, -18, -18, -18, 26, 26, 0))
    gather = twitch(RAISE, (0, 0, 0, 16, 16, 0, -20, -20))
    limp = twitch(STUNNED, (0, 0, 0, 0, 10, 24, 30, 30, 30, 8, -12, -12, -12, 0))
    write(project, 'dancer_moves', 'scenes/boss/DancerFrames.tres', {
        'walk': (walk, 11, True), 'stand': (still, 10, True), 'raise': (gather, 14, True), 'sweep': ([c.bend(SWEEP, {'fan_hand': (5, 0), 'fan': (6, 0)}), a[SWEEP], a[SWEEP], nod(SWEEP, 30), nod(SWEEP, 30), nod(SWEEP, 26)], 16, False),
        'spin': (whirl, 26, True), 'bow': (bow, 11, True), 'stunned': (limp, 9, True), 'defeated': ([a[DOWN]], 1, False),
        'stand>raise': (c.to(STAND, RAISE, 1), 30, False), 'raise>sweep': (c.to(RAISE, SWEEP, 1, curve=fast), 40, False), 'raise>spin': ([narrow(a[RAISE], c.at[0], .5), narrow(a[SPIN], c.at[0], .4)], 30, False),
        'sweep>raise': (c.to(SWEEP, RAISE, 1), 30, False), 'sweep>stand': (hold(a[SWEEP], 2) + c.to(SWEEP, STAND, 1), 18, False), 'bow>stand': ([a[BOW], c.to(BOW, STAND, 1)[0], nod(STAND, -40)], 16, False),
        'raise>bow': (c.to(RAISE, BOW, 1), 24, False), 'stand>stunned': (c.to(STAND, STUNNED, 1), 24, False), 'stunned>stand': (hold(a[STUNNED], 2) + c.to(STUNNED, STAND, 2) + [nod(STAND, 40), nod(STAND, 40)], 16, False),
        'stand>defeated': ([jerk, jerk, nod(STAND, 40), a[BOW], a[BOW], a[BOW]] + [a[STUNNED]] * 3 + [nod(STUNNED, 36)] * 2, 12, False),
        'stunned>defeated': ([nod(STUNNED, 36)] * 4 + [nod(STUNNED, -30)] * 2, 12, False),
    }, 2)


def narrow(art, x, wide):
    """Squeezed about column x, mirrored when wide is negative."""
    h, w = art.shape[:2]
    at = np.round((np.arange(w) - x) / wide + x).astype(int)
    out = np.zeros_like(art)
    ok = (at >= 0) & (at < w)
    out[:, ok] = art[:, at[ok]]
    return out


# ---- 4 water: the narwhal knight ----------------------------------------------------------------------------------
KNIGHT = 'fluke stem belly chest shield head horn tip cape fin'.split()
KNIGHT_MARKS = [
    [(90, 115), (85, 175), (170, 225), (245, 185), (285, 240), (345, 165), (388, 170), (498, 137), (150, 180), (175, 298)],
    [(565, 225), (630, 215), (680, 225), (755, 185), (800, 245), (860, 160), (900, 165), (1008, 130), (655, 180), (735, 295)],
    [(1090, 235), (1160, 215), (1230, 220), (1290, 185), (1350, 240), (1375, 145), (1405, 125), (1510, 40), (1200, 180), (1240, 255)],
    [(95, 450), (70, 520), (150, 550), (235, 500), (285, 550), (345, 480), (378, 500), (497, 487), (150, 440), (200, 605)],
    [(565, 550), (620, 555), (690, 550), (770, 520), (800, 575), (880, 520), (915, 525), (1037, 503), (620, 520), (700, 608)],
    [(1090, 600), (1160, 590), (1215, 575), (1280, 520), (1345, 550), (1360, 450), (1385, 435), (1494, 350), (1165, 500), (1250, 610)],
    [(60, 910), (110, 870), (160, 870), (225, 850), (255, 905), (345, 865), (383, 885), (495, 937), (130, 810), (180, 920)],
    [(575, 890), (640, 885), (690, 890), (770, 860), (805, 910), (865, 855), (915, 875), (1035, 896), (660, 840), (720, 930)],
]


def knight(project):
    figs = poses('knight', project)
    props(project, knight_ice=crop(figs[8]))
    chest = [m[3] for m in KNIGHT_MARKS]
    c = Cast(figs[:8], KNIGHT, KNIGHT_MARKS, [(x + 20, y + 10) for x, y in chest], (148, 116), (68, 60))
    UP, DOWN, GUARD, CURL, CHARGE, THRUST, STUNNED, DEAD = range(8)
    # the thrust was drawn upwards; the body turns by itself in the game, so it is laid level here
    level = np.degrees(np.arctan2(*(c.marks[THRUST][c.names['tip']] - c.marks[THRUST][c.names['horn']])[::-1]))
    p, r = c.marks[THRUST][c.names['chest']], np.deg2rad(-level * .8)
    flat = p + (c.marks[THRUST] - p) @ np.array([[np.cos(r), np.sin(r)], [-np.sin(r), np.cos(r)]])
    from inbetween import warp
    c.art[THRUST], c.marks[THRUST] = warp(c.art[THRUST], c.marks[THRUST], flat), flat
    a = c.art
    lance = (('head', 'horn'), ('horn', 'tip'))
    swim = [a[UP]] + c.to(UP, DOWN, 5, lance) + [a[DOWN]] + c.to(DOWN, UP, 5, lance)
    cloth = {'cape': (3.5, 2.5, 0), 'fluke': (1.5, 2.5, 1.2), 'fin': (2, 1.5, .8)}
    tense = [c.bend(CURL, {n: (x, y) for n in ('head', 'horn', 'tip', 'chest', 'shield')} | {'fluke': (-x * 2, y * 2)}) for x, y in ((.8, 0), (-.8, .6), (.8, .8), (-.8, .2))]
    write(project, 'knight_moves', 'scenes/boss/KnightFrames.tres', {
        'closed': (swim, 12, True), 'guard': (c.wave(GUARD, 10, cloth | {'tip': (0, 1.5, 0), 'horn': (0, .8, 0)}), 9, True), 'charge': (tense, 16, True),
        'open': (c.wave(CHARGE, 6, {'cape': (4, 3, 0), 'fluke': (1, 5, .5), 'fin': (3, 1, 0)}), 20, True), 'thrust': (c.settle(THRUST, {'tip': (5, 0), 'horn': (4, 0), 'head': (3, 0), 'chest': (1.5, 0)}), 24, False),
        'stunned': (c.wave(STUNNED, 12, cloth | {'head': (1.5, 1.5, 0), 'horn': (1.5, 1.5, 0), 'tip': (1.5, 2, 0)}), 9, True), 'defeated': (c.wave(DEAD, 10, cloth), 6, True),
        'closed>guard': (c.to(UP, GUARD, 4, lance), 20, False), 'guard>charge': (c.to(GUARD, CURL, 4, lance), 24, False), 'closed>charge': (c.to(UP, CURL, 4, lance), 20, False),
        'charge>open': (c.to(CURL, CHARGE, 2, lance, curve=fast), 36, False), 'charge>thrust': (c.to(CURL, THRUST, 2, lance, curve=fast), 36, False),
        'open>closed': (c.to(CHARGE, DOWN, 4, lance), 18, False), 'thrust>closed': (c.to(THRUST, DOWN, 4, lance), 18, False), 'open>stunned': (c.to(CHARGE, STUNNED, 3, lance), 24, False),
        'charge>stunned': (c.to(CURL, STUNNED, 3, lance), 24, False), 'stunned>closed': (c.to(STUNNED, DOWN, 5, lance), 16, False), 'stunned>defeated': (c.to(STUNNED, DEAD, 4, lance), 12, False),
        'closed>defeated': (c.to(DOWN, DEAD, 5, lance), 12, False),
    }, 2)


if __name__ == '__main__':
    project = Path(sys.argv[1])
    for job in (captain, crab, lizard, worm, dancer, knight):
        if len(sys.argv) < 3 or job.__name__ in sys.argv[2:]:
            job(project)
