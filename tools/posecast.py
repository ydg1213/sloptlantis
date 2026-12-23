"""
Shared by the boss art tools: cuts a drawn pose sheet (4 sheet pixels = 1 art pixel) into poses that stand on one
anchor, and makes the frames between them from landmarks (see inbetween.py).
"""
import numpy as np
from PIL import Image
from scipy import ndimage as ndi
from inbetween import warp, between

P = 4


def shrink(path, green=False):
    """The whole sheet at art size, RGBA with the background cut out."""
    a = np.array(Image.open(path).convert('RGB')).astype(np.int16)
    h, w = a.shape[0] // P, a.shape[1] // P
    small = np.median(a[:h * P, :w * P].reshape(h, P, w, P, 3)[:, 1:3, :, 1:3].transpose(0, 2, 1, 3, 4).reshape(h, w, 4, 3), axis=2).astype(np.int16)
    r, g, b = small[..., 0], small[..., 1], small[..., 2]
    if green:
        bg = (g > 150) & (g - np.maximum(r, b) > 80)
        edge = g - np.maximum(r, b) > 40
    else:
        bg = (r > 170) & (b > 170) & (g < 80)
        edge = (np.minimum(r, b) - g > 95) & (np.abs(r - b) < 60)
    bg |= ndi.binary_dilation(bg) & edge
    out = np.dstack([small.clip(0, 255).astype(np.uint8), np.where(bg, 0, 255).astype(np.uint8)])
    out[bg] = 0
    return out


def figures(sheet, cols, rows, reach=2, speck=3):
    """One picture per grid cell, as large as the sheet, so that sheet positions keep their meaning."""
    solid = sheet[..., 3] > 0
    small, m = ndi.label(solid, np.ones((3, 3)))
    size = ndi.sum(solid, small, range(1, m + 1))
    solid &= np.isin(small, [i + 1 for i, s in enumerate(size) if s >= speck])
    lab, n = ndi.label(ndi.binary_dilation(solid, iterations=reach))
    h, w = solid.shape
    out = [np.zeros_like(sheet) for _ in range(cols * rows)]
    for i, (y, x) in enumerate(ndi.center_of_mass(solid, lab, range(1, n + 1))):
        if np.isfinite(y):
            mine = solid & (lab == i + 1)
            out[int(y * rows // h) * cols + int(x * cols // w)][mine] = sheet[mine]
    return out


def crop(a):
    ys, xs = np.nonzero(a[..., 3])
    return a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]


def resize(a, k):
    """Smaller drawing with hard edges."""
    im = Image.fromarray(a, 'RGBA').convert('RGBa').resize((max(1, round(a.shape[1] * k)), max(1, round(a.shape[0] * k))), Image.LANCZOS).convert('RGBA')
    a = np.array(im)
    a[..., 3] = np.where(a[..., 3] >= 128, 255, 0)
    a[a[..., 3] == 0] = 0
    return a


def turn(a, degrees):
    im = Image.fromarray(a, 'RGBA').rotate(degrees, Image.NEAREST, expand=True)
    return crop(np.array(im))


def save(a, path, block=2):
    Image.fromarray(a, 'RGBA').resize((a.shape[1] * block, a.shape[0] * block), Image.NEAREST).save(path)


def paste(under, over, x, y):
    """over drawn on under with its top left corner at x, y."""
    x, y = round(x), round(y)
    h, w = under.shape[:2]
    x0, y0, x1, y1 = max(0, x), max(0, y), min(w, x + over.shape[1]), min(h, y + over.shape[0])
    if x1 > x0 and y1 > y0:
        part = over[y0 - y:y1 - y, x0 - x:x1 - x]
        spot = under[y0:y1, x0:x1]
        spot[part[..., 3] > 0] = part[part[..., 3] > 0]
    return under


class Cast:
    """art[pose], marks[pose] on one canvas. anchors: sheet position of every pose that lands on `at` of the canvas."""

    def __init__(self, poses, names, marks, anchors, size, at):
        self.names = {n: i for i, n in enumerate(names)}
        self.w, self.h, self.at = size[0], size[1], at
        self.art, self.marks = [], []
        for pose, mark, (ax, ay) in zip(poses, marks, anchors):
            dx, dy = round(at[0] - ax / P), round(at[1] - ay / P)
            self.art.append(paste(np.zeros((self.h, self.w, 4), np.uint8), pose, dx, dy))
            self.marks.append(np.array(mark, float) / P + (dx, dy))

    def bend(self, pose, moves):
        """The pose with some landmarks moved by (x, y) art pixels."""
        to = self.marks[pose].copy()
        for name, by in moves.items():
            to[self.names[name]] += by
        return warp(self.art[pose], self.marks[pose], to)

    def rotated(self, pose, names, pivot, degrees, moves=None):
        """Some landmarks turned together around another one."""
        to = self.marks[pose].copy()
        p, a = to[self.names[pivot]].copy(), np.deg2rad(degrees)
        r = np.array([[np.cos(a), -np.sin(a)], [np.sin(a), np.cos(a)]])
        for n in names:
            to[self.names[n]] = p + r @ (to[self.names[n]] - p)
        for n, by in (moves or {}).items():
            to[self.names[n]] += by
        return warp(self.art[pose], self.marks[pose], to)

    def to(self, a, b, count, keep=(), **more):
        return between(self.art[a], self.marks[a], self.art[b], self.marks[b], count,
                       keep=tuple((self.names[p], self.names[q]) for p, q in keep), **more)

    def wave(self, pose, count, parts, phase=0.):
        """A breathing loop. parts: name -> (x, y, lag): how far it swings and how late."""
        out = []
        for i in range(count):
            t = 2 * np.pi * i / count + phase
            out.append(self.bend(pose, {n: (x * np.sin(t - lag), y * (1 - np.cos(t - lag)) / 2) for n, (x, y, lag) in parts.items()}))
        return out

    def settle(self, pose, parts, steps=(1., .55, .2)):
        """Sinks into the pose under its weight and comes to rest in it."""
        return [self.bend(pose, {n: (x * k, y * k) for n, (x, y) in parts.items()}) for k in steps] + [self.art[pose]]
