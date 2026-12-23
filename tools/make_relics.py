"""
Draws the later collectibles (shop charms, chest charms, boss relics), the skill point and the small icons and frames
of the skill screen, in the same style as make_treasures.py.
Usage: python3 make_relics.py <project_dir>
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
from PIL import Image
from pixelkit import Art, RAMPS, LINE
from make_treasures import OUT, charm, save

W = (255, 255, 255)
R = RAMPS


# ---- charms, 28 x 28 ----
def bottle(c):
    c.solid(c.poly((9, 10), (19, 10), (22, 14), (22, 25), (6, 25), (6, 14)) | c.poly((11, 5), (17, 5), (17, 11), (11, 11)), 'teal', 5, .5); c.solid(c.poly((11, 2), (17, 2), (17, 6), (11, 6)), 'wood', 2)
    c.solid(c.poly((9, 15), (18, 13), (19.5, 22), (10.5, 23.5)), 'bone', 2, .5, False); [c.flat(c.line(.9, (11, y), (17, y - 1)), R['wood'][2]) for y in (17, 19.4, 21.6)]; c.shine(8, 14)
def lens(c):
    c.solid(c.poly((7, 22), (21, 22), (24, 26), (4, 26)), 'wood', 2); c.solid(c.ell(14, 12.5, 11, 11), 'gold', 3); c.solid(c.ell(14, 12.5, 8, 8), 'sky', 7, .6)
    [c.flat(c.line(1, (14, 12.5), (14 + 7 * np.cos(a), 12.5 + 7 * np.sin(a))), R['gold'][4]) for a in np.arange(0, 6.2, np.pi / 4)]; c.flat(c.ell(14, 12.5, 2.4, 2.4), W)
def candy(c):
    c.solid(c.poly((8, 14), (1.5, 8), (3, 15), (1.5, 20)) | c.poly((20, 14), (26.5, 8), (25, 15), (26.5, 20)), 'pearl', 2, .3); c.solid(c.ell(14, 14, 8, 8), 'sky', 6, .5)
    c.flat((c.line(1.6, (9, 19), (13, 14), (12, 7)) | c.line(1.6, (15, 21.4), (18, 15), (17, 8))) & c.ell(14, 14, 7.6, 7.6), W); c.shine(10, 9)
def radio(c):
    c.solid(c.line(1.6, (20, 10), (24, 2)), 'steel', 1); c.solid(c.poly((3, 9), (25, 9), (25, 25), (3, 25)), 'coral', 4); c.solid(c.ell(10, 17, 5.4, 5.4), 'steel', 4); [c.flat(c.ell(10 + x, 17 + y, .8, .8), LINE) for x in (-2, 0, 2) for y in (-2, 0, 2)]
    c.solid(c.poly((17, 12), (23, 12), (23, 16), (17, 16)), 'teal', 2, .5); c.flat(c.line(1, (17.5, 15), (19.5, 13), (21, 15), (22.6, 13)), W); c.flat(c.ell(18.6, 20.5, 1.6, 1.6) | c.ell(22.4, 20.5, 1.2, 1.2), R['gold'][3]); c.flat(c.line(1, (6, 10), (8, 13), (6, 15)), LINE)
def seahorse(c):
    [c.solid(c.poly((5, y), (23, y), (23, y + 3), (5, y + 3)), 'gold', 2) for y in (1.5, 23.5)]; g = c.poly((7, 4.5), (21, 4.5), (20, 9), (15.6, 14), (20, 19), (21, 23.5), (7, 23.5), (8, 19), (12.4, 14), (8, 9)); c.solid(g, 'pearl', 5, .2)
    c.flat(c.poly((9.5, 8), (18.5, 8), (14.4, 13)) | c.poly((8.6, 22.6), (19.4, 22.6), (14, 17.6)) | c.line(1, (14, 12), (14, 20)), R['fire'][3]); c.solid(c.line(2.2, (23, 8), (24.6, 12), (22.6, 16), (24, 20)), 'coral', 1.4)
def foam(c):
    for x, y, r in ((9, 18, 7), (19, 19.5, 5.4), (16, 8.4, 6)): c.solid(c.ell(x, y, r, r), 'sky', 3, .9); c.flat(c.ell(x + .6, y + .6, r - 2.2, r - 2.2), R['sky'][3]); c.shine(x - r * .55, y - r * .55)
    c.flat(c.line(1.3, (6.6, 18), (9, 21), (12, 15.4)), W)
def cucumber(c):
    c.solid(c.line(11, (8, 18), (14, 15.5), (20, 17)), 'violet', 5.4, .1); [c.solid(c.ell(x, y, 1.6, 1.6), 'fire', 1.5, .6, False) for x, y in ((8, 14), (13, 12), (18.6, 13), (11, 18.4), (17, 18))]
    c.flat(c.line(1.1, (20, 17), (22, 18), (23.6, 17)), LINE); c.flat(c.line(1.2, (18, 3), (22, 3), (18, 7), (22, 7)) | c.line(1, (23, 7.6), (25.6, 7.6), (23, 10.4), (25.6, 10.4)), W)
def manta(c):
    c.solid(c.poly((14, 3), (19, 7), (27, 13), (20, 16), (16, 21), (12, 21), (8, 16), (1, 13), (9, 7)), 'navy', 5, .2); c.solid(c.line(1.6, (14, 20), (15, 24), (13, 27)), 'navy', 1); c.flat(c.poly((14, 8), (17, 13), (14, 18), (11, 13)), R['navy'][4]); [c.flat(c.ell(x, 7.4, 1.1, 1.1), W) for x in (11, 17)]


# ---- boss relics: a gold setting behind the thing itself ----
def relic(draw):
    c = Art(28, 28); c.solid(c.ell(14, 14, 13, 13), 'gold', 2.4); c.solid(c.ell(14, 14, 10.6, 10.6), 'navy', 9, -1.4)
    for a in range(4): x, y = 14 + 12.2 * np.cos(a * np.pi / 2 + .785), 14 + 12.2 * np.sin(a * np.pi / 2 + .785); c.solid(c.ell(x, y, 1.9, 1.9), 'pearl', 1.5, .8)
    draw(c); return c


def horn(c):
    c.solid(c.poly((8, 22), (9, 13), (13, 7), (20, 4), (17, 10), (18, 13), (15, 22)), 'violet', 4, .5); [c.flat(c.poly((x, y), (x + w, y), (x + w, y + 2), (x, y + 2)), k) for x, y, w, k in ((16, 9, 6, (90, 250, 250)), (6, 15, 6, (255, 80, 190)), (13, 18, 7, (90, 250, 250)), (19, 5, 3, W))]
def fang(c): c.solid(c.poly((8, 5), (20, 5), (19, 13), (13, 24), (11, 14)), 'bone', 4, .5); c.solid(c.poly((7, 4), (21, 4), (20, 8), (8, 8)), 'coral', 2); c.solid(c.ell(17.6, 21, 2.4, 3), 'green', 2, .9)
def anchor(c): c.solid(c.line(2.8, (14, 8), (14, 22)) | c.line(2.6, (9, 11), (19, 11)) | c.line(3, (6, 16), (8.5, 21), (14, 23), (19.5, 21), (22, 16)), 'teal', 2, .7); c.solid(c.ell(14, 6, 3, 3) & ~c.ell(14, 6, 1.1, 1.1), 'teal', 1.4, .8)
def hermit(c): c.solid(c.ell(14, 15, 8.6, 7.6), 'fire', 6, .2); t = np.linspace(.6, 9.5, 30); c.flat(c.line(1.3, *[(14 + np.cos(a) * a * .78, 15 + np.sin(a) * a * .7) for a in t]) & c.ell(14, 15, 8, 7), R['fire'][0]); c.solid(c.poly((14, 8), (18, 3), (20, 9)), 'bone', 2, .3)
def ember(c): c.solid(c.poly((14, 3), (18, 9), (22, 14), (20, 21), (14, 24), (8, 21), (6, 14), (10, 11)), 'fire', 6, .2); c.solid(c.poly((14, 11), (18, 17), (14, 22), (10, 17)), 'gold', 3, 1); c.flat(c.line(1, (8, 15), (11, 16), (10, 19)) | c.line(1, (20, 14), (18, 17)), R['fire'][0])
def tube(c):
    for x, y in ((9, 10), (19, 9), (14, 6)): c.solid(c.poly((x - 2.6, y + 1), (x + 2.6, y + 1), (x + 2, 23), (x - 2, 23)), 'bone', 2, -.2); c.solid(c.ell(x, y, 3.6, 3), 'coral', 3, .5)
    c.flat(c.line(1.2, (7, 18), (21, 18)), R['steel'][3])
def mirror(c): c.solid(c.poly((14, 3), (21, 8), (21, 17), (14, 23), (7, 17), (7, 8)), 'pearl', 2.6); c.solid(c.poly((14, 6), (18.6, 9.6), (18.6, 16), (14, 20), (9.4, 16), (9.4, 9.6)), 'sky', 5, .9); c.flat(c.line(1.1, (12, 6.6), (14.6, 11), (11.4, 14), (15, 19.6)) | c.line(1, (14.6, 11), (18.6, 13)), LINE)
def tusk(c): c.solid(c.poly((6, 23), (9, 17), (22, 4), (12, 20)), 'pearl', 3, .5); [c.flat(c.line(1.1, (x, y), (x + 2.6, y + 2.6)), R['gold'][2]) for x, y in ((8.4, 17.6), (11, 14.4), (13.8, 11.4), (16.6, 8.6))]; c.solid(c.poly((4, 20), (10, 25), (6, 26), (3, 24)), 'gold', 2)
def gear(c):
    g = c.ell(14, 14, 6.6, 6.6)
    for a in np.arange(0, 6.2, np.pi / 4): g = g | c.line(3, (14, 14), (14 + 8.6 * np.cos(a), 14 + 8.6 * np.sin(a)))
    c.solid(g, 'steel', 3, .3); c.solid(c.ell(14, 14.6, 3.6, 3.6) | c.poly((14, 7), (17, 13), (11, 13)), 'sky', 3, 1.1); c.shine(13, 13)


def skill_point():
    c = Art(24, 24); c.solid(c.poly((12, 1.5), (15, 8.4), (22.5, 9.2), (17, 14.2), (18.6, 21.6), (12, 17.8), (5.4, 21.6), (7, 14.2), (1.5, 9.2), (9, 8.4)), 'gold', 4, .6); c.solid(c.ell(12, 12, 3.6, 3.6), 'sky', 3, 1); c.shine(10, 10); return c


def small_worm(): c = Art(12, 16); c.solid(c.line(3.4, (6, 14), (5, 10), (7, 6)), 'bone', 2, .3); c.solid(c.ell(7, 4.4, 4, 3.4), 'coral', 3, .5); c.dot(6, 4, LINE); c.dot(9, 4, LINE); return c
def lance(): c = Art(44, 20); c.solid(c.poly((2, 10), (14, 5), (42, 10), (14, 15)), 'sky', 4, 1); c.solid(c.poly((8, 2), (18, 7), (14, 10), (18, 13), (8, 18), (12, 10)), 'pearl', 3, .8); return c


# ---- skill screen: icons are white on nothing, the frames give the colour ----
def sign(draw): c = Art(14, 14); draw(c); return c
def s(colour, *shapes): return lambda c: [c.flat(f(c), colour) for f in shapes]


SIGNS = {
    'land': s((255, 214, 150), lambda c: c.line(2.2, (3, 11), (11, 3)) | c.line(1.6, (3, 7), (7, 11))),
    'jump': s((255, 235, 170), lambda c: c.line(2, (2.4, 7), (7, 2.4), (11.6, 7)) | c.line(2, (2.4, 12), (7, 7.4), (11.6, 12))),
    'water': s((150, 225, 255), lambda c: c.line(1.8, (2, 5), (5, 3), (9, 6), (12, 4)) | c.line(1.8, (2, 10), (5, 8), (9, 11), (12, 9))),
    'heavy': s((255, 170, 110), lambda c: c.poly((7, 1), (8.6, 5.2), (13, 7), (8.6, 8.8), (7, 13), (5.4, 8.8), (1, 7), (5.4, 5.2))),
    'charge': s((190, 255, 230), lambda c: c.ell(7, 7, 5.6, 5.6) & ~c.ell(7, 7, 3.8, 3.8) | c.ell(7, 7, 1.8, 1.8)),
    'breath': s((190, 235, 255), lambda c: c.ell(5.4, 8.4, 4.2, 4.2) & ~c.ell(5.4, 8.4, 2.6, 2.6) | c.ell(11, 4, 2.2, 2.2)),
    'heart': s((255, 130, 140), lambda c: c.ell(4.6, 5, 3, 3) | c.ell(9.4, 5, 3, 3) | c.poly((1.8, 6.4), (12.2, 6.4), (7, 12.6))),
    'guard': s((215, 225, 245), lambda c: c.poly((2, 2.6), (7, 1), (12, 2.6), (11.4, 8), (7, 13), (2.6, 8)) & ~c.poly((4.6, 4.4), (7, 3.4), (9.4, 4.4), (9, 7.4), (7, 10), (5, 7.4))),
    'shot': s((140, 205, 255), lambda c: c.ell(7, 9, 3.8, 3.6) | c.poly((7, 1), (10.4, 8), (3.6, 8))),
    'sonar': s((170, 255, 235), lambda c: c.mask(lambda d, k: [d.arc([(3 - r) * k, (7 - r) * k, (3 + r) * k, (7 + r) * k], -50, 50, fill=255, width=int(1.5 * k)) for r in (4.4, 8)]) | c.ell(3, 7, 1.6, 1.6)),
    'shell': s((255, 220, 130), lambda c: c.poly((7, 13), (1.6, 7), (3.4, 2.8), (7, 1.4), (10.6, 2.8), (12.4, 7)) & ~c.line(.8, (7, 10), (7, 4))),
    'slam': s((255, 200, 120), lambda c: c.poly((3, 5), (11, 5), (7, 10.6)) | c.line(1.8, (7, 1.4), (7, 6)) | c.line(1.4, (2, 12.6), (12, 12.6))),
}


def frame(size, big, state):
    """state: 0 locked, 1 can be taken, 2 taken"""
    c = Art(size, size); m = size / 2; ring, fill = (('steel', (22, 27, 46)), ('gold', (34, 44, 74)), ('teal', (22, 84, 104)))[state]
    shape = (lambda r: c.ell(m, m, r, r)) if big else (lambda r: c.poly((m, m - r * 1.12), (m + r * 1.12, m), (m, m + r * 1.12), (m - r * 1.12, m)) | c.poly((m - r * .72, m - r * .72), (m + r * .72, m - r * .72), (m + r * .72, m + r * .72), (m - r * .72, m + r * .72)))
    c.solid(shape(m - 1.4), ring, 2.4, -1.6 if state == 0 else .3); c.flat(shape(m - (4 if big else 3.2)), fill)
    if big and state == 2: c.flat(c.ell(m, m, m - 5, m - 5) & ~c.ell(m, m + 2, m - 5, m - 5), (70, 190, 200))
    return c.done()


def main():
    items = {**{f'charm_{k}': charm(v) for k, v in dict(BottleLetter=bottle, LighthouseLens=lens, GlacierCandy=candy, BrokenRadio=radio, SeahorseGlass=seahorse, FoamAmulet=foam, SleepyCucumber=cucumber, MantaCloak=manta).items()},
             **{f'relic_{k}': relic(v) for k, v in dict(GlitchHorn=horn, SerpentFang=fang, GhostAnchor=anchor, HermitShell=hermit, EmberHeart=ember, WormColony=tube, BrokenMirror=mirror, KnightTusk=tusk, FriendGear=gear).items()},
             'skill_point': skill_point()}
    for name, c in items.items(): save(f'items/{name}', c.done())
    save('props/relic_worm', small_worm().done()); save('props/relic_lance', lance().done())
    ui = OUT / 'ui'; ui.mkdir(exist_ok=True)
    for name, draw in SIGNS.items(): Image.fromarray(sign(draw).a).save(ui / f'skill_{name}.png')
    for name, size, big in (('skill_main', 38, True), ('skill_small', 20, False)): Image.fromarray(np.concatenate([frame(size, big, k) for k in range(3)], 1)).save(ui / f'{name}.png')
    print(len(items), 'items')


if __name__ == '__main__': main()
