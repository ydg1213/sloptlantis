"""
Cuts the ChatGPT sheets (chroma background) into game textures.
Usage: python3 -I cut_sheets.py <source_dir> <assets_dir>
Sheet file names are listed in SHEETS. Fisola's poses are only planned here (pose_plan); unify_fisola.py draws them and the attack effects. Every pose is scaled so that the head is as large as in
idle_0.png, then placed in a frame by unify_fisola.py: the anchor point goes to the frame centre (swim poses)
or the feet go to row 160, the ground line of the 128 px frames (land poses).
"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

SRC, OUT = Path(sys.argv[1]), Path(sys.argv[2])
SHEETS = {
    'swim': '초록 배경의 인어 소녀 스프라이트 시트 1.png',
    'dive': '초록 배경의 인어 소녀 스프라이트 시트.png',
    'land': '청록 배경의 인어 소녀 공격 스프라이트 시트.png',
    'water': '초록 배경의 인어 소녀 픽셀 스프라이트 6종.png',
    'fx': '물빛 픽셀아트 스프라이트 효과 모음.png',
    'coral': '네온 초록 배경의 해저 코랄 스프라이트 시트.png',
    'tiles': '마젠타 배경 픽셀 아트 타일 시트.png',
}
BACKGROUNDS = {
    'zone0_land': '파스텔 픽셀 아트 해안 마을 풍경.png',
    'zone0_sea': '고요한 햇살 아래 픽셀풍 바닷속 풍경.png',
    'zone1_land': '고요한 맹그로브 숲과 반짝이는 물결.png',
    'zone1_sea': '몽환적인 햇살 아래 산호초 바다.png',
}
FRAME, GROUND = 192, 160
IDLE_SCALE, IDLE_HEAD = 126 / 489, 288.0
# head width (ear tip to ear tip) in source px of each sheet
HEAD = {'swim': 256, 'dive': 260, 'land': 230, 'water': 234}


def load(key):
    return np.array(Image.open(SRC / SHEETS[key]).convert('RGB')).astype(np.int16)


def key_green(rgb, has_green_art=False):
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    if has_green_art:
        bg = (g > 170) & (r < 95) & (b < 95) & (g - np.maximum(r, b) > 110)
        for _ in range(2):  # blended rim
            bg |= ndi.binary_dilation(bg) & (g - np.maximum(r, b) > 75)
    else:
        bg = g - np.maximum(r, b) > 12
    out = rgb.copy()
    if not has_green_art:
        out[..., 1] = np.minimum(g, np.maximum(r, b))
    return out, ~bg


def key_magenta(rgb, outer_only=False):
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    bg = (r > 190) & (b > 190) & (g < 70)
    if outer_only:  # pink art inside a tile is not background
        lab, _ = ndi.label(bg)
        bg = lab == lab[0, 0]
    for _ in range(3):
        bg |= ndi.binary_dilation(bg) & (np.minimum(r, b) - g > 70) & (r > 90) & (np.abs(r - b) < 70)
    return rgb.copy(), ~bg


def cells(rgb, mask, cols, rows, speck=40, reach=20):
    """One RGBA crop per grid cell with its offset; a figure belongs to the cell its centre is in."""
    h, w = mask.shape
    lab, n = ndi.label(ndi.binary_dilation(mask, iterations=reach))
    small, m = ndi.label(mask)
    sizes = ndi.sum(mask, small, range(1, m + 1))
    mask = mask & np.isin(small, [i + 1 for i, s in enumerate(sizes) if s >= speck])
    owner = np.zeros(n + 1, int) - 1
    for i, (cy, cx) in enumerate(ndi.center_of_mass(mask, lab, range(1, n + 1)) if n else []):
        if np.isfinite(cy):
            owner[i + 1] = int(cy * rows // h) * cols + int(cx * cols // w)
    own = owner[lab]
    res = []
    for k in range(cols * rows):
        m2 = mask & (own == k)
        ys, xs = np.nonzero(m2)
        y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
        c = np.dstack([rgb[y0:y1, x0:x1], np.where(m2[y0:y1, x0:x1], 255, 0)]).astype(np.uint8)
        c[c[..., 3] == 0] = 0
        res.append((c, x0, y0))
    return res


def scale(c, s, soft=False):
    w, h = max(1, round(c.shape[1] * s)), max(1, round(c.shape[0] * s))
    im = Image.fromarray(c, 'RGBA').convert('RGBa').resize((w, h), Image.LANCZOS).convert('RGBA')
    a = np.array(im)
    if not soft:
        a[..., 3] = np.where(a[..., 3] >= 128, 255, 0)
    a[a[..., 3] == 0] = 0
    return a


def put(img, x, y, size=FRAME):
    f = Image.new('RGBA', (size, size))
    f.paste(Image.fromarray(img, 'RGBA'), (int(round(x)), int(round(y))))
    return f


def pose_plan():
    """Yields name, source crop, scale and the crop's top-left corner relative to the frame centre (128 px frame units)."""
    # name, sheet, cell, anchor (source px) for floating poses or None for feet-on-ground poses
    v = 1536 / 780
    plan = [
        ('swim_0', 'swim', 0, (150 * v, 135 * v)), ('swim_1', 'swim', 1, (400 * v, 140 * v)),
        ('swim_2', 'swim', 2, (675 * v, 132 * v)), ('swim_3', 'swim', 3, (150 * v, 385 * v)),
        ('jump', 'swim', 4, None), ('fall', 'swim', 5, None),
        ('dive_0', 'dive', 0, (150 * v, 135 * v)), ('dive_1', 'dive', 1, (405 * v, 135 * v)),
        ('dive_2', 'dive', 2, (672 * v, 140 * v)),
        ('hurt', 'dive', 3, None), ('faint_0', 'dive', 4, None), ('faint_1', 'dive', 5, None),
        ('attack_land_0', 'land', 0, None), ('attack_land_1', 'land', 1, None), ('attack_land_2', 'land', 2, None),
        ('charge_land', 'land', 3, None), ('heavy_land_0', 'land', 4, None), ('heavy_land_1', 'land', 5, None),
        ('attack_water_0', 'water', 0, (275, 265)), ('attack_water_1', 'water', 1, (735, 270)),
        ('attack_water_2', 'water', 2, (1300, 275)), ('charge_water', 'water', 3, (275, 780)),
        ('heavy_water_0', 'water', 4, (790, 800)), ('heavy_water_1', 'water', 5, (1370, 770)),
    ]
    cache = {}
    for name, sheet, k, anchor in plan:
        if sheet not in cache:
            cache[sheet] = cells(*key_green(load(sheet)), 3, 2)
        c, x0, y0 = cache[sheet][k]
        s = IDLE_SCALE * IDLE_HEAD / HEAD[sheet]
        if anchor:
            yield name, c, s, (x0 - anchor[0]) * s, (y0 - anchor[1]) * s
        else:
            low = np.nonzero((c[-round(14 / s):, :, 3] > 0).any(0))[0]
            shift = 44 if name == 'heavy_land_0' else 0  # keeps the stretched braid inside the frame
            yield name, c, s, -shift - (low.min() + low.max()) / 2 * s, GROUND - FRAME / 2 - c.shape[0] * s


def props():
    names = ['coral_branch', 'coral_brain', 'coral_tube', 'coral_fan', 'coral_table', 'coral_mix', 'coral_stag',
             'coral_anemone', 'rock_weed', 'rock_star', 'rock_moss', 'rock_spire']
    for name, (c, _, _) in zip(names, cells(*key_green(load('coral'), True), 4, 3, 60, 6)):
        Image.fromarray(scale(c, 0.62), 'RGBA').save(OUT / f'props/{name}.png')


def ground_kind(atlas, m, c, T=64):
    """Turns the picture c of one ground block into rows m*6 .. m*6+5 of the ground atlas."""
    inner = Image.fromarray(c[:, 14:-14], 'RGBA')
    inner = inner.crop((0, 0, inner.width, inner.height - 9)).resize((4 * T, 4 * T), Image.LANCZOS)
    a = np.array(inner)
    a[..., 3] = np.where(a[..., 3] >= 128, 255, 0)
    a[T // 2:, :, 3] = 255
    wide = np.concatenate([a, a[:, ::-1]], 1)
    body = np.concatenate([wide[2 * T:], wide[2 * T:][::-1]], 0)
    atlas.paste(Image.fromarray(np.concatenate([wide[:2 * T], body], 0), 'RGBA'), (0, m * 6 * T))


def tiles():
    got = cells(*key_magenta(load('tiles'), True), 4, 2, 60, 6)
    T = 64
    atlas = Image.new('RGBA', (8 * T, 4 * 6 * T))
    for m in range(4): ground_kind(atlas, m, got[m][0])
    atlas.save(OUT / 'tiles/ground.png')
    # overlay: columns 0-7 = outline on left(1) right(2) bottom(4); second row = six depths of shade
    ov = np.zeros((3 * T, 8 * T, 4), np.uint8)
    navy = (16, 22, 84)
    for k in range(1, 8):
        t = ov[:T, k * T:(k + 1) * T]
        for w, alpha in ((14, 60), (5, 255)):
            if k & 1: t[:, :w] = (*navy, alpha)
        for w, alpha in ((14, 60), (5, 255)):
            if k & 2: t[:, -w:] = np.maximum(t[:, -w:], np.array((*navy, alpha), np.uint8))
            if k & 4: t[-w:, :] = np.maximum(t[-w:, :], np.array((*navy, alpha), np.uint8))
    ov[2 * T:] = ov[:T]
    ov[2 * T:2 * T + 14] = 0                 # third row: same outlines for surface tiles, below the grass tips
    for k, alpha in enumerate((30, 58, 84, 108, 130, 150)):
        ov[T:, k * T:(k + 1) * T] = (14, 20, 60, alpha)
    Image.fromarray(ov, 'RGBA').save(OUT / 'tiles/overlay.png')
    for name, (c, _, _) in zip(['village', 'sea', 'mangrove', 'coral'], got[4:]):
        if name == 'village':  # shaded scrap of background between the stakes
            r, g, b = (c[..., i].astype(int) for i in range(3))
            c[(r > 150) & (b > 130) & (g < np.minimum(r, b) - 25)] = 0
        Image.fromarray(scale(c, 0.5), 'RGBA').save(OUT / f'tiles/spikes_{name}.png')


def backgrounds():
    """Mirrored copy on the right, so the picture repeats without a seam."""
    for name, f in BACKGROUNDS.items():
        a = np.array(Image.open(SRC / f).convert('RGB'))
        Image.fromarray(np.concatenate([a, a[:, ::-1]], 1)).save(OUT / f'backgrounds/{name}.png')


if __name__ == '__main__':
    for step in (props, tiles, backgrounds):
        step()
        print(step.__name__, 'ok')
