"""
Fisola sprite cleaner.
Usage: python3 -I clean_sprite.py <input.png> <out_96.png> [<out_full_clean.png>] [--size 96]

- Removes the near-black background (border-connected black, plus large enclosed black pockets
  such as the gap between the legs or between braid and body).
- Strips the dark halo and thin noise spurs along the outline.
- Maps the WHOLE source canvas into a size x size frame (scaled by canvas height, centred
  horizontally), so every frame generated with the same framing lines up without manual offsets.
"""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

BLACK = 40          # max channel below this counts as background black
HALO = 80           # outline pixels darker than this that touch the background are removed
POCKET_MIN = 400    # enclosed black areas larger than this (source px) become transparent


def clean(src):
    im = np.array(Image.open(src).convert('RGB')).astype(np.int32)
    mx = im.max(axis=2)
    dark = mx < BLACK
    lab, n = ndi.label(dark)
    sizes = ndi.sum(dark, lab, range(1, n + 1))
    border = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    bg_ids = [i + 1 for i, s in enumerate(sizes) if (i + 1) in border or s >= POCKET_MIN]
    bg = np.isin(lab, bg_ids)
    fg = ~bg
    for _ in range(2):
        halo = fg & ndi.binary_dilation(bg) & (mx < HALO)
        fg &= ~halo
        bg |= halo
    fg = ndi.binary_opening(fg, structure=np.ones((5, 5)))
    lab, n = ndi.label(fg)
    if n > 1:
        sizes = ndi.sum(fg, lab, range(1, n + 1))
        keep = [i + 1 for i, s in enumerate(sizes) if s >= 0.002 * sizes.max()]
        fg = np.isin(lab, keep)
    return np.dstack([im, fg * 255]).astype(np.uint8)


def to_frame(rgba, size):
    h, w = rgba.shape[:2]
    scale = size / h
    tw = max(1, round(w * scale))
    f = rgba.astype(np.float32)
    a = f[..., 3:] / 255.0
    pre = np.dstack([f[..., :3] * a, a * 255]).astype(np.uint8)
    small = np.array(Image.fromarray(pre, 'RGBA').resize((tw, size), Image.BOX)).astype(np.float32)
    alpha = small[..., 3] / 255.0
    rgb = np.where(alpha[..., None] > 0, small[..., :3] / np.maximum(alpha[..., None], 1e-6), 0)
    frame = np.zeros((size, size, 4), np.uint8)
    ox = (size - tw) // 2
    src_x0 = max(0, -ox)
    dst_x0 = max(0, ox)
    cw = min(tw - src_x0, size - dst_x0)
    frame[:, dst_x0:dst_x0 + cw, :3] = np.clip(rgb[:, src_x0:src_x0 + cw], 0, 255).astype(np.uint8)
    frame[:, dst_x0:dst_x0 + cw, 3] = (alpha[:, src_x0:src_x0 + cw] >= 0.5) * 255
    frame[..., :3][frame[..., 3] == 0] = 0
    return frame


if __name__ == '__main__':
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    size = 96
    if '--size' in sys.argv:
        size = int(sys.argv[sys.argv.index('--size') + 1])
        args = [a for a in args if a != str(size)]
    rgba = clean(args[0])
    if len(args) > 2:
        Image.fromarray(rgba, 'RGBA').save(args[2])
    Image.fromarray(to_frame(rgba, size), 'RGBA').save(args[1])
