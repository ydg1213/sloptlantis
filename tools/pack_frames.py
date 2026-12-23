"""
Fisola frame packer for sprites that already have a transparent background.
Usage:
  python3 -I pack_frames.py sheet <sheet.png> <out_prefix> --row Y0 Y1 [--size 128] [--height 126]
      Cuts every figure in the horizontal band Y0..Y1 of a sprite sheet (left to right),
      scales them all by one factor so the first figure is --height px tall, and packs each
      into a size x size frame. The first frame is bottom-aligned (feet on the ground), the
      last is centred (ready to blend into centred swim frames), the ones between move
      evenly from one to the other.
  python3 -I pack_frames.py single <in.png> <out.png> [--size 128]
      Rescales one square frame (e.g. 96x96) to size x size, keeping its framing.
Faint haze (alpha < 100), semi-transparent outline pixels, the pale fringe of a white background and specks smaller than
60 source px are removed.
"""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

ALPHA_MIN = 100
SPECK_MIN = 60
WHITE_MIN = 185
OPAQUE = 250
SOFT_EDGE_PASSES = 3
FRINGE_PASSES = 3


def opt(name, default, cast=int, count=1):
    if name not in sys.argv:
        return default
    i = sys.argv.index(name)
    vals = [cast(v) for v in sys.argv[i + 1:i + 1 + count]]
    return vals if count > 1 else vals[0]


def tidy(rgba):
    a = rgba[..., 3] >= ALPHA_MIN
    # semi-transparent pixels on the outline are haze, not art: peel them off layer by layer.
    # (partly transparent pixels inside the figure, such as the sheer skirt, stay and become opaque)
    soft = rgba[..., 3] < OPAQUE
    for _ in range(SOFT_EDGE_PASSES):
        edge = a & ndi.binary_dilation(~a) & soft
        if not edge.any():
            break
        a &= ~edge
    # strip the pale fringe left over from a white background: near-white, low-saturation
    # pixels that touch the transparent area (a few passes peel it off layer by layer)
    rgb = rgba[..., :3].astype(np.int32)
    pale = (rgb.min(axis=2) > WHITE_MIN) & (rgb.max(axis=2) - rgb.min(axis=2) < 60)
    for _ in range(FRINGE_PASSES):
        edge = a & ndi.binary_dilation(~a) & pale
        if not edge.any():
            break
        a &= ~edge
    lab, n = ndi.label(a)
    if n:
        sizes = ndi.sum(a, lab, range(1, n + 1))
        a = np.isin(lab, [i + 1 for i, s in enumerate(sizes) if s >= SPECK_MIN])
    out = rgba.copy()
    out[..., 3] = np.where(a, 255, 0)
    out[..., :3][~a] = 0
    return out


def resize(rgba, w, h):
    f = rgba.astype(np.float32)
    al = f[..., 3:] / 255.0
    pre = np.dstack([f[..., :3] * al, al * 255]).astype(np.uint8)
    small = np.array(Image.fromarray(pre, 'RGBA').resize((w, h), Image.LANCZOS)).astype(np.float32)
    alpha = small[..., 3] / 255.0
    rgb = np.where(alpha[..., None] > 0, small[..., :3] / np.maximum(alpha[..., None], 1e-6), 0)
    out = np.zeros((h, w, 4), np.uint8)
    keep = alpha >= 0.5
    out[..., :3] = np.clip(rgb, 0, 255).astype(np.uint8)
    out[..., 3] = keep * 255
    out[..., :3][~keep] = 0
    return out


def paste(frame, img, x, y):
    h, w = img.shape[:2]
    size = frame.shape[0]
    x0, y0 = max(0, x), max(0, y)
    x1, y1 = min(size, x + w), min(size, y + h)
    if x1 <= x0 or y1 <= y0:
        return
    sub = img[y0 - y:y1 - y, x0 - x:x1 - x]
    m = sub[..., 3] > 0
    frame[y0:y1, x0:x1][m] = sub[m]


def sheet(src, prefix, y0, y1, size, height):
    rgba = tidy(np.array(Image.open(src).convert('RGBA')))
    band = rgba[y0:y1]
    fg = band[..., 3] > 0
    lab, n = ndi.label(ndi.binary_dilation(fg, iterations=12))
    groups = []
    for i, sl in enumerate(ndi.find_objects(lab)):
        mask = (lab[sl] == i + 1) & fg[sl]
        if mask.sum() < 3000:
            continue
        crop = band[sl].copy()
        crop[~mask] = 0
        ys, xs = np.nonzero(mask)
        groups.append((sl[1].start, crop[ys.min():ys.max() + 1, xs.min():xs.max() + 1]))
    groups.sort(key=lambda g: g[0])
    crops = [g[1] for g in groups]
    scale = height / crops[0].shape[0]
    last = len(crops) - 1
    for k, c in enumerate(crops):
        w = max(1, round(c.shape[1] * scale))
        h = max(1, round(c.shape[0] * scale))
        small = resize(c, w, h)
        t = k / last if last else 0
        y_bottom = size - h
        y_centre = (size - h) // 2
        y = round(y_bottom + (y_centre - y_bottom) * t)
        frame = np.zeros((size, size, 4), np.uint8)
        paste(frame, small, (size - w) // 2, y)
        Image.fromarray(frame, 'RGBA').save(f'{prefix}_{k}.png')
        print(f'{prefix}_{k}.png', (w, h), 'y', y)


def single(src, out, size):
    rgba = tidy(np.array(Image.open(src).convert('RGBA')))
    Image.fromarray(resize(rgba, size, size), 'RGBA').save(out)
    print(out)


if __name__ == '__main__':
    mode = sys.argv[1]
    size = opt('--size', 128)
    if mode == 'sheet':
        y0, y1 = opt('--row', (0, 0), int, 2)
        sheet(sys.argv[2], sys.argv[3], y0, y1, size, opt('--height', 126))
    else:
        single(sys.argv[2], sys.argv[3], size)
