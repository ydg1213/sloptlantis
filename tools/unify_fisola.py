"""
Redraws every Fisola frame and her attack effects in the pixel style of the creatures: big square art pixels, few colours,
and a dark outline one art pixel wide. The design, poses, size and position do not change.
Usage: python3 -I unify_fisola.py <source_dir> <assets_dir>
One art pixel is half a world pixel. Frames are 80 x 80 art pixels saved at double size (160 px),
so they are drawn at scale 0.25 like the creatures. The frame centre is the sprite's origin.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
from PIL import Image
from scipy import ndimage as ndi
from scipy.cluster.vq import kmeans2
import cut_sheets as cs
from pack_frames import tidy

ART = 8 / 3           # px of the old 128 px frame (0.1875 world px each) in one art pixel
FRAME, ZOOM = 80, 2
SKIN_COLOURS, COLOURS = 3, 14
BARE = 0.55            # share of skin from which an art pixel is skin; clothes win below it
OUTLINE, LINE, EYE = (27, 18, 44), (30, 36, 118), (38, 26, 70)


def standing_frames(src):
    """idle_0, idle_1, walk_0, walk_1 from their own sheet, without the baked floor shadow."""
    sheet = np.array(Image.open(src / 'chibi_idle_walk_sheet.png').convert('RGBA'))
    half, out = sheet.shape[0] // 2, []
    for band in (tidy(sheet[:half]), tidy(sheet[half:])):
        fg = band[..., 3] > 0
        lab, _ = ndi.label(ndi.binary_dilation(fg, iterations=20))
        figures = [(sl, i + 1) for i, sl in enumerate(ndi.find_objects(lab)) if (lab[sl] == i + 1).sum() > 5000]
        for sl, i in sorted(figures, key=lambda f: f[0][1].start):
            c = band[sl].copy()
            c[(lab[sl] != i) | ~fg[sl]] = 0
            ys = np.nonzero(c[..., 3].any(1))[0]
            low = np.arange(len(c))[:, None] >= ys.max() - int((ys.max() - ys.min()) * 0.06)
            c[low & (c[..., 2].astype(int) - c[..., 0] > 40)] = 0
            parts, n = ndi.label(c[..., 3] > 0)
            sizes = ndi.sum(parts > 0, parts, range(n + 1))
            c[low & (sizes[parts] < 30)] = 0
            ys, xs = np.nonzero(c[..., 3])
            out.append(c[ys.min():ys.max() + 1, xs.min():xs.max() + 1])
    s = 126 / out[0].shape[0]
    for name, c in zip(('idle_0', 'idle_1', 'walk_0', 'walk_1'), out):
        head = np.nonzero(c[:int(len(c) * 0.4), :, 3].any(0))[0]
        yield name, c, s, -(head.min() + head.max()) / 2 * s, 64 - len(c) * s


def is_skin(rgb):
    r, g, b = (rgb[..., i].astype(int) for i in range(3))
    return (r > 195) & (r > g + 7) & (r > b - 4)


def palette(crops):
    """Skin colours first, then the blues and whites; kept apart so that white hair never turns into skin."""
    px = np.concatenate([c[c[..., 3] > 0][::97, :3] for c in crops])
    skin, fits = is_skin(px), []
    for part, n in ((px[skin], SKIN_COLOURS), (px[~skin], COLOURS)):
        tries = [kmeans2(part.astype(float), n, minit='++', seed=seed) for seed in range(3)]
        fits.append(min(tries, key=lambda t: ((part - t[0][t[1]]) ** 2).sum())[0])
    return np.concatenate(fits)


def grade(p):
    """Brings the pale glossy colours to the depth of the other sprites; skin turns a little warmer."""
    lum = p.mean(-1, keepdims=True)
    skin = np.arange(len(p)) < SKIN_COLOURS
    blue = (lum + (p - lum) * 0.88) * (0.80 + 0.17 * lum / 255)
    warm = p * (0.98, 0.90, 0.84) * (0.86 + 0.14 * lum / 255)
    return np.clip(np.where(skin[..., None], warm, blue), 0, 255)


def pixelize(c, step, pal, skin_too=True):
    """One art pixel per step x step source px: fill colour, dark lines and eyes are decided separately."""
    h, w = c.shape[:2]
    H, W = int(np.ceil(h / step - 1e-6)), int(np.ceil(w / step - 1e-6))
    ys = ((np.arange(h) - h + H * step) / step).astype(int).clip(0, H - 1)
    xs = (np.arange(w) / step).astype(int).clip(0, W - 1)
    key, n = ys[:, None] * W + xs[None], H * W
    count = lambda m: np.bincount(key[m], minlength=n).astype(float)
    solid, rgb = c[..., 3] > 0, c[..., :3].astype(float)
    dark = solid & (rgb.mean(-1) < 105)
    skin = solid & is_skin(rgb) & skin_too
    mean = lambda m: np.stack([np.bincount(key[m], rgb[..., i][m], minlength=n) for i in range(3)], 1) \
        / np.maximum(count(m), 1)[:, None]
    cover, total = count(solid), np.bincount(key.ravel(), minlength=n)
    d, sk = count(dark) / np.maximum(cover, 1), count(skin) / np.maximum(cover, 1)
    fill = np.where((sk > BARE)[:, None], mean(skin), mean(solid & ~dark)).reshape(H, W, 3)
    on = ((cover > 0) & (cover >= 0.45 * total)).reshape(H, W)
    d, sk = d.reshape(H, W), sk.reshape(H, W)
    # averaging flattens the shading, so the local contrast is raised again
    around = np.stack([ndi.gaussian_filter(fill[..., i] * on, 1.2) for i in range(3)], -1) \
        / np.maximum(ndi.gaussian_filter(on * 1.0, 1.2), 0.05)[..., None]
    fill = fill + (fill - around) * 0.45
    far = ((fill[:, :, None] - pal) ** 2).sum(-1)
    kind = (sk > BARE)[..., None] == (np.arange(len(pal)) < SKIN_COLOURS)
    lab = np.where(kind, far, np.inf).argmin(-1)
    for _ in range(2):  # lonely pixels take the closest neighbouring colour
        p = np.pad(np.where(on, lab, -1), 1, constant_values=-1)
        near = np.stack([p[:-2, 1:-1], p[2:, 1:-1], p[1:-1, :-2], p[1:-1, 2:]])
        for y, x in zip(*np.nonzero(on & ~(near == lab).any(0))):
            v = near[:, y, x][near[:, y, x] >= 0]
            if len(v) >= 3: lab[y, x] = min(v, key=lambda q: ((pal[q] - pal[lab[y, x]]) ** 2).sum())
    out = np.zeros((H, W, 4), np.uint8)
    out[on] = np.concatenate([grade(pal)[lab[on]], np.full((on.sum(), 1), 255)], 1)
    out[on & (d > 0.5)] = (*LINE, 255)
    out[on & (ndi.maximum_filter(sk, 3) > 0.6) & (d > 0.26)] = (*EYE, 255)
    parts, n = ndi.label(on, np.ones((3, 3)))
    out[(ndi.sum(on, parts, range(n + 1))[parts] < (10 if skin_too else 3))] = 0  # crumbs would turn into dark dots
    return out


def framed(img, x, y):
    f = np.zeros((FRAME, FRAME, 4), np.uint8)
    x, y = FRAME // 2 + round(x / ART), FRAME // 2 + round(y / ART)
    h, w = img.shape[:2]
    if min(x, y) < 1 or x + w >= FRAME or y + h >= FRAME: raise ValueError(f'does not fit: {x, y, w, h}')
    f[y:y + h, x:x + w] = img
    solid = f[..., 3] > 0
    f[ndi.binary_dilation(solid) & ~solid] = (*OUTLINE, 255)
    return Image.fromarray(f, 'RGBA').resize((FRAME * ZOOM,) * 2, Image.NEAREST)


def effects():
    """Attack effects on the same art-pixel grid. They keep a blue rim, because black would make water look solid."""
    names = ('slash_land_0', 'slash_land_1', 'slash_water_0', 'slash_water_1', 'charge_0', 'charge_1',
             'heavy_land', 'heavy_water')
    world = {'charge': 38, 'heavy_land': 54, 'heavy_water': 58}  # drawn width of the frame in world px
    crops = [c for c, _, _ in cs.cells(*cs.key_magenta(cs.load('fx')), 4, 2, 12, 14)]
    px = np.concatenate([c[c[..., 3] > 0][::97, :3] for c in crops]).astype(float)
    # an unused skin row keeps the layout pixelize expects
    pal = np.concatenate([np.full((SKIN_COLOURS, 3), 255.0), kmeans2(px, 9, minit='++', seed=0)[0]])
    for name, c in zip(names, crops):
        size = world.get(name, world.get(name[:-2], 36)) * 2
        img = pixelize(c, 350 / size, pal, skin_too=False)
        h, w = img.shape[:2]
        f = np.zeros((size, size, 4), np.uint8)
        f[(size - h) // 2:(size - h) // 2 + h, (size - w) // 2:(size - w) // 2 + w] = img
        solid = f[..., 3] > 0
        f[ndi.binary_dilation(solid) & ~solid] = (*LINE, 255)
        Image.fromarray(f, 'RGBA').resize((size * ZOOM,) * 2, Image.NEAREST).save(cs.OUT / f'sprites/effects/{name}.png')


def main():
    folder = cs.OUT / 'sprites/fisola'
    jobs = [('', *j) for j in standing_frames(cs.SRC)] + [('action/', *j) for j in cs.pose_plan()]
    pal = palette([j[2] for j in jobs])
    for sub, name, c, s, x, y in jobs:
        bottom = y + len(c) * s
        img = pixelize(c, ART / s, pal)
        framed(img, x, bottom - len(img) * ART).save(folder / f'{sub}{name}.png')


if __name__ == '__main__':
    main()
    effects()
