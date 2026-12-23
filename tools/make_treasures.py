"""
Draws the collectibles and the chests in the pixel style of the creatures: one art pixel is half a world pixel,
few colours, light from the upper left, a dark outline. Everything is drawn here from simple shapes.
Usage: python3 -I make_treasures.py <project_dir>
Writes assets/items/<name>.png and assets/props/chest.png, chest_grand.png (8 frames in a row: closed ... open).
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
from PIL import Image
from pixelkit import Art, RAMPS, LINE, ZOOM

OUT = Path(sys.argv[1]) / 'assets'
def save(name, *frames):
    a = np.concatenate(frames, 1); Image.fromarray(a).resize((a.shape[1] * ZOOM, a.shape[0] * ZOOM), Image.NEAREST).save(OUT / f'{name}.png')


# ---- collectibles, 28 x 28 ----
def clam(ramp, gem):
    c = Art(28, 28)
    c.solid(c.poly((3, 17), (6, 23), (14, 26), (22, 23), (25, 17)), ramp, 5, -.8)
    c.solid(c.poly((2, 14), (4, 7), (9, 3), (14, 2), (19, 3), (24, 7), (26, 14), (14, 18)), ramp, 6, .3)
    r = RAMPS[ramp]
    for x in (4.5, 9, 14, 19, 23.5): c.flat(c.line(1, (14, 17), (x, 5 + abs(x - 14) * .45)) & c.poly((2, 14), (4, 7), (9, 3), (14, 2), (19, 3), (24, 7), (26, 14), (14, 18)), r[1])
    c.flat(c.poly((3, 15), (25, 15), (22, 20), (14, 21), (6, 20)), r[0]); gem(c); return c


def heart(c): c.solid(c.ell(11.8, 17, 3.2, 3) | c.ell(16.2, 17, 3.2, 3) | c.poly((8.8, 18), (19.2, 18), (14, 24)), 'fire', 3, .4); c.shine(11, 16)


def bubble(c): c.solid(c.ell(14, 18.4, 4.4, 4.4), 'sky', 4, .8); c.shine(12, 16)


def orb(ramp, sign):
    c = Art(36, 36); c.solid(c.ell(18, 18, 14.5, 14.5), ramp, 13, -.5); c.flat(c.ell(18, 18, 11.5, 11.5) & ~c.ell(18, 18, 10.5, 10.5), RAMPS[ramp][3]); sign(c)
    c.flat(c.line(1.6, (8.5, 13), (10, 10), (13, 7.6)), (255, 255, 255)); return c


W = (255, 255, 255)


def sonar(c): [c.flat(c.mask(lambda d, s, r=r: d.arc([(12 - r) * s, (18 - r) * s, (12 + r) * s, (18 + r) * s], -48, 48, fill=255, width=int(1.7 * s))), W) for r in (5, 9.5, 14)]; c.flat(c.ell(12, 18, 2, 2), W)
def fountain(c): c.flat(c.line(2.2, (18, 26), (18, 12)) | c.line(1.7, (18, 12), (13.5, 11), (11.5, 16)) | c.line(1.7, (18, 12), (22.5, 11), (24.5, 16)) | c.line(1.8, (12, 27), (24, 27)), W)
def dash(c): c.flat(c.poly((17, 10), (27, 18), (17, 26), (20, 18)) | c.line(1.7, (9, 14), (15, 14)) | c.line(1.7, (8, 18), (17, 18)) | c.line(1.7, (9, 22), (15, 22)), W)
def climb(c): c.flat(c.mask(lambda d, s: d.rectangle([22 * s, 9 * s, 25 * s, 27 * s], fill=255)) | c.poly((14, 9), (19.5, 16), (8.5, 16)) | c.line(2.6, (14, 15), (14, 26)), W)
def scale(c): c.flat((c.poly((18, 8), (26, 11), (25, 20), (18, 28), (11, 20), (10, 11))) & ~c.poly((18, 11), (23.4, 13), (22.6, 19), (18, 24.5), (13.4, 19), (12.6, 13)) | c.line(1.6, (18, 14), (18, 21)), W)
def drop(c): c.flat(c.ell(18, 21, 6, 5.6) | c.poly((18, 8), (23.4, 19), (12.6, 19)), W); c.flat(c.ell(16, 21.5, 1.6, 2.2), RAMPS['sky'][2])
def poison(c): c.flat(c.ell(18, 15.5, 7, 6) & c.poly((9, 8), (27, 8), (27, 17), (9, 17)) | c.line(1.6, (13, 18), (12, 22), (13.5, 26)) | c.line(1.6, (18, 18), (18, 27)) | c.line(1.6, (23, 18), (24, 22), (22.5, 26)), W)
def stomp(c): c.flat(c.line(2.6, (18, 8), (18, 20)) | c.poly((11, 17), (25, 17), (18, 25)) | c.line(1.7, (10, 27), (26, 27)), W)


def charm(draw):
    c = Art(28, 28); draw(c); return c


def magnet(c):
    m = c.ell(14, 12, 10, 10) & ~c.ell(14, 12, 4.6, 4.6); c.solid(m & (np.mgrid[:28, :28][0] < 12) | c.poly((4, 11), (9.4, 11), (9.4, 24), (4, 24)) | c.poly((18.6, 11), (24, 11), (24, 24), (18.6, 24)), 'coral', 3)
    c.solid(c.poly((4, 20), (9.4, 20), (9.4, 25), (4, 25)), 'pearl', 2); c.solid(c.poly((18.6, 20), (24, 20), (24, 25), (18.6, 25)), 'pearl', 2)
def fin(c): c.solid(c.poly((3, 24), (8, 11), (21, 3), (18, 11), (25, 14), (18, 17), (22, 24), (12, 21)), 'sky', 4, .2); [c.flat(c.line(1, (5, 22), p), RAMPS['sky'][1]) for p in ((17, 7), (21, 14), (18, 21))]
def whirl(c):
    c.solid(c.ell(14, 14, 11.5, 11.5), 'teal', 10, -.3); t = np.linspace(.4, 11.5, 40); c.flat(c.line(1.8, *[(14 + np.cos(a) * a * .78, 14 + np.sin(a) * a * .78) for a in t]) & c.ell(14, 14, 10.5, 10.5), RAMPS['teal'][4])
def breath(c):
    for p in (((14, 25), (14, 8)), ((14, 18), (7, 13), (6, 7)), ((14, 16), (21, 11), (22, 5)), ((8, 14), (3.5, 12)), ((20, 12), (25, 12)), ((14, 9), (11, 4))): c.solid(c.line(3.2, *p), 'coral', 1.8, .3, False)
    c.solid(c.ell(20, 21, 3.4, 3.4), 'sky', 3, .8)
def pearl(c): c.solid(c.poly((3, 17), (25, 17), (21, 24), (14, 26), (7, 24)), 'gold', 4); c.solid(c.ell(14, 12, 8.4, 8.4), 'pearl', 8, .1); c.shine(10, 8)
def compass(c): c.solid(c.ell(14, 14, 12, 12), 'gold', 3); c.solid(c.ell(14, 14, 8.6, 8.6), 'navy', 8, -.3); c.flat(c.poly((14, 6.5), (16.6, 14), (11.4, 14)), (245, 96, 96)); c.flat(c.poly((14, 21.5), (16.6, 14), (11.4, 14)), W)
def hard(c):
    for x, y in ((14, 6), (8.5, 12), (19.5, 12), (14, 18)): c.solid(c.ell(x, y, 6.4, 6.4) | c.poly((x - 6, y + 1), (x + 6, y + 1), (x, y + 9)), 'steel', 5, .2)
def tooth(c): c.solid(c.poly((5, 6), (23, 6), (20, 15), (12, 26), (9, 15)), 'bone', 5, .2); c.solid(c.ell(14, 6, 10, 3.6), 'wood', 3); c.solid(c.line(1.8, (6, 5), (14, 1.6), (22, 5)), 'gold', 1.5)
def twin(c):
    for x, y, k in ((18.5, 11, .8), (10, 17, 1)): c.solid(c.ell(x, y + 2 * k, 6.4 * k, 6.2 * k) | c.poly((x, y - 11 * k), (x + 5.6 * k, y), (x - 5.6 * k, y)), 'sky', 6, .4); c.shine(x - 3, y)
def deep(c): c.solid(c.ell(9, 10, 6.6, 6.4) | c.ell(19, 10, 6.6, 6.4) | c.poly((3, 13), (25, 13), (14, 26)), 'violet', 7, .1); c.flat(c.line(1.2, (14, 6), (12, 12), (16, 15), (14, 22)), (150, 250, 255)); c.shine(7, 7)
def tide(c): c.solid(c.ell(14, 15, 11, 10.4), 'navy', 9); c.solid(c.poly((4, 18), (9, 13), (14, 17), (19, 12), (24, 17), (21, 23), (14, 25), (7, 23)), 'sky', 4, .5); c.solid(c.ell(14, 8.6, 4.2, 4.2), 'pearl', 4, .5)
def puffer(c):
    for a in np.arange(0, 2 * np.pi, np.pi / 5): c.solid(c.poly((14 + 13.4 * np.cos(a), 14 + 13.4 * np.sin(a)), (14 + 8 * np.cos(a + .35), 14 + 8 * np.sin(a + .35)), (14 + 8 * np.cos(a - .35), 14 + 8 * np.sin(a - .35))), 'bone', 2, .2)
    c.solid(c.ell(14, 14, 8.6, 8.6), 'fire', 7, .1); [c.flat(c.ell(x, 12.5, 1.5, 1.7), LINE) for x in (11, 17)]; c.flat(c.line(1.2, (11.5, 18), (14, 16.8), (16.5, 18)), LINE)
def wave(c): c.solid(c.poly((2, 24), (3, 13), (9, 5), (18, 3), (24, 8), (24, 13), (20, 10), (15, 11), (14, 16), (18, 20), (26, 24)), 'navy', 5, .5); c.flat(c.line(1.6, (9, 6), (17, 4), (23, 8), (23, 11)), W); c.flat(c.line(1.2, (6, 22), (7, 14), (12, 8)), RAMPS['navy'][4])
def turtle(c): c.solid(c.ell(14, 15, 11.4, 10), 'green', 8); [c.flat(c.line(1.1, *p) & c.ell(14, 15, 10, 8.6), RAMPS['green'][0]) for p in (((14, 9), (19, 12), (19, 18), (14, 21), (9, 18), (9, 12), (14, 9)), ((14, 9), (14, 4)), ((19, 12), (24, 9)), ((19, 18), (24, 21)), ((9, 12), (4, 9)), ((9, 18), (4, 21)), ((14, 21), (14, 26)))]


def shell():
    c = Art(18, 18); c.solid(c.poly((9, 16), (2, 9), (3, 5), (6, 2.6), (9, 2), (12, 2.6), (15, 5), (16, 9)), 'gold', 5, .3); [c.flat(c.line(.9, (9, 15), p), RAMPS['gold'][1]) for p in ((5, 6), (9, 4), (13, 6))]; c.solid(c.poly((6, 14), (12, 14), (11, 17), (7, 17)), 'coral', 2); return c


ITEMS = {'health_clam': clam('coral', heart), 'breath_clam': clam('sky', bubble), 'shell': shell(),
         **{f'ability_{k}': orb(*v) for k, v in dict(Sonar=('teal', sonar), FountainJump=('sky', fountain), CurrentDash=('navy', dash), WallClimb=('green', climb), PressureScale=('steel', scale), WaterShot=('sky', drop),
                                                     PoisonResist=('violet', poison), TailSlam=('fire', stomp)).items()},
         **{f'charm_{k}': charm(v) for k, v in dict(ShellMagnet=magnet, SharpFin=fin, QuickCharge=whirl, Healing=breath, Fortune=pearl, Compass=compass, HardScale=hard, SharkTooth=tooth, TwinDrop=twin, DeepHeart=deep,
                                                    TidePearl=tide, PufferSpine=puffer, LastWave=wave, TurtleShell=turtle).items()}}


# ---- chests: the lid swings back in 8 frames ----
def chest(w, h, body, band, grand, open_):
    """w x h: size of the closed chest. open_: 0 shut, 1 wide open (a little more is a swing over)."""
    W_, H_ = w + 12, h + 22; c = Art(W_, H_); x0, x1, base = 6, 6 + w, H_ - 2; box = base - h * .56; lid = h * .44
    turn = open_ * np.pi * .62; up = np.cos(turn); back = np.sin(turn)
    if open_ > .02:                                                        # the inside of the lid, behind the box
        top = box - lid * (.55 + .75 * back)
        c.solid(c.poly((x0 + 1, box + 1), (x0 + 1 - back, top + 3), (x0 + 5, top), (x1 - 5, top), (x1 - 1 + back, top + 3), (x1 - 1, box + 1)), body, 3, -.9)
        c.flat(c.poly((x0 + 4, box), (x0 + 4, top + 4), (x0 + 7, top + 2.6), (x1 - 7, top + 2.6), (x1 - 4, top + 4), (x1 - 4, box)), (RAMPS[body][0] * .75).astype(int))
        for x in (x0 + w * .22, x1 - w * .22): c.solid(c.poly((x - 1.8, box), (x - 1.8, top), (x + 1.8, top), (x + 1.8, box)), band, 1.5, -.6, False)
        glow = min(1, open_ * 1.4); c.flat(c.poly((x0 + 3, box + 2), (x0 + 6, box - 4 * glow), (x1 - 6, box - 4 * glow), (x1 - 3, box + 2)), (255, 246, 190)); c.flat(c.poly((x0 + 3, box + 2), (x0 + 4.5, box - 1.6 * glow), (x1 - 4.5, box - 1.6 * glow), (x1 - 3, box + 2)), (255, 222, 110))
    c.solid(c.poly((x0, box), (x1, box), (x1 - 1.5, base), (x0 + 1.5, base)), body, 3)
    for y in (box + h * .2, box + h * .38): c.flat(c.line(1, (x0 + 2, y), (x1 - 2, y)), RAMPS[body][1])
    if up > .05:                                                           # the front of the lid, foreshortened while it rises
        rise = lid * back * .5; tall = lid * up; low = box - rise
        m = c.poly((x0 - .5, low + .5), (x0, low - tall * .55), (x0 + 5, low - tall), (x1 - 5, low - tall), (x1, low - tall * .55), (x1 + .5, low + .5))
        c.solid(m, body, 4, .5)
        for x in (x0 + w * .22, x1 - w * .22): c.solid(c.poly((x - 2, low + .5), (x - 2, low - tall), (x + 2, low - tall), (x + 2, low + .5)) & m, band, 1.5, .4)
        c.solid(c.poly((x0 - 1, low - 1.8), (x1 + 1, low - 1.8), (x1 + 1, low + 1), (x0 - 1, low + 1)), band, 1.6, .3)
    for x in (x0 + w * .22, x1 - w * .22): c.solid(c.poly((x - 2, box + 1), (x + 2, box + 1), (x + 2, base), (x - 2, base)), band, 1.5)
    c.solid(c.poly((x0 - .5, base - 2.6), (x1 + .5, base - 2.6), (x1 + .5, base), (x0 - .5, base)), band, 1.4, -.3)
    c.solid(c.poly((x0 - .5, box), (x1 + .5, box), (x1 + .5, box + 2), (x0 - .5, box + 2)), band, 1.2, .2)
    mx = (x0 + x1) / 2; r = 4.6 if grand else 3.6; cy = box + 2 - (0 if open_ < .02 else -1.5)
    c.solid(c.poly((mx, cy + r * 1.3), (mx - r * 1.25, cy - r * .1), (mx - r * .8, cy - r), (mx, cy - r * 1.25), (mx + r * .8, cy - r), (mx + r * 1.25, cy - r * .1)), 'pearl' if grand else 'coral', 4, .5)   # shell clasp
    if grand: c.solid(c.ell(mx, cy, 2.2, 2.2), 'sky', 2, .8); [c.solid(c.ell(x, base - 3, 2.6, 2.6), 'pearl', 2, .4) for x in (x0 + 2, x1 - 2)]
    return c


SWING = (0, .1, .3, .56, .82, 1.06, .97, 1)


def main():
    (OUT / 'items').mkdir(exist_ok=True)
    for name, c in ITEMS.items(): save(f'items/{name}', c.done())
    save('props/chest', *[chest(44, 32, 'wood', 'gold', False, k).done() for k in SWING])
    save('props/chest_grand', *[chest(56, 40, 'navy', 'gold', True, k).done() for k in SWING])
    print(len(ITEMS), 'items')


if __name__ == '__main__': main()
