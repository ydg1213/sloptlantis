"""
Small pixel-art drawing kit shared by make_treasures.py and make_monsters.py: one art pixel is half a world pixel,
few colours, light from the upper left, a dark outline.
"""
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi

LINE, BIG, ZOOM = (27, 18, 44), 8, 2
RAMPS = {
    'coral': '6e1f4a a8325c d9536f f58a86 ffc4ae fff0e0', 'sky': '1d3f8f 2f6bc4 4c9be6 84c8f8 c2ebff ffffff', 'gold': '6b3a1e a8642a dc9a38 f8cc5c ffee9e fffbe0',
    'pearl': '6f6a9c 9d9cc8 c9cbe8 e6e8f8 f8faff ffffff', 'violet': '3a1f6e 5f34a8 8a55d6 b486f2 dcbcff fff4ff', 'teal': '0f4a56 187a80 2aaea2 5edcc0 a8f6dc f0fff8',
    'navy': '141a48 20307a 2f4cac 4a78d8 80aef4 cfe6ff', 'wood': '3c1f2e 5e3238 86503f b0764c d49e66 f0cc94', 'green': '1f4a32 2f7a44 4eac52 86d466 c4f08e f6ffd8',
    'fire': '6a1a2a a8302c e0582c f89038 ffcc5c fff6c0', 'bone': '6a5a6e 9c8a92 cbbcb4 e8dccc f8f2e4 ffffff', 'steel': '2a3050 46507c 6c7aa6 98a8cc c8d6ec ffffff',
}
RAMPS = {k: np.array([[int(h[i:i + 2], 16) for i in (0, 2, 4)] for h in v.split()]) for k, v in RAMPS.items()}


class Art:
    def __init__(self, w, h): self.w, self.h = w, h; self.a = np.zeros((h, w, 4), np.uint8)

    def mask(self, draw):
        im = Image.new('L', (self.w * BIG, self.h * BIG)); draw(ImageDraw.Draw(im), BIG)
        return np.array(im).reshape(self.h, BIG, self.w, BIG).mean((1, 3)) > 127

    def ell(self, x, y, rx, ry): return self.mask(lambda d, s: d.ellipse([(x - rx) * s, (y - ry) * s, (x + rx) * s, (y + ry) * s], fill=255))

    def poly(self, *p): return self.mask(lambda d, s: d.polygon([(a * s, b * s) for a, b in p], fill=255))

    def line(self, w, *p): return self.mask(lambda d, s: (d.line([(a * s, b * s) for a, b in p], fill=255, width=int(w * s), joint='curve'), [d.ellipse([(a - w / 2) * s, (b - w / 2) * s, (a + w / 2) * s, (b + w / 2) * s], fill=255) for a, b in p]))

    def solid(self, m, ramp, round_=4., lift=0., rim=True):
        """Fills a shape as if it bulged towards the viewer."""
        if not m.any(): return
        deep = np.minimum(ndi.distance_transform_edt(np.pad(m, 1))[1:-1, 1:-1], round_) / round_
        z = ndi.gaussian_filter(np.sqrt(np.clip(1 - (1 - deep) ** 2, 0, 1)) * m, .8) * round_
        gy, gx = np.gradient(z); nz = 1 / np.sqrt(gx ** 2 + gy ** 2 + 1)
        light = (-gx * -.55 - gy * -.65 + .55) * nz * 1.0; r = RAMPS[ramp]
        k = np.clip(np.round(.6 + light * 3.6 + lift), 0, 5).astype(int)
        if rim: self.a[ndi.binary_dilation(m) & ~m & (self.a[..., 3] > 0)] = (*(r[0] * .6).astype(int), 255)
        self.a[m] = np.concatenate([r[k[m]], np.full((m.sum(), 1), 255)], 1)

    def flat(self, m, colour): self.a[m] = (*colour, 255)

    def dot(self, x, y, colour=(255, 255, 255)): self.a[int(y), int(x)] = (*colour, 255)

    def shine(self, x, y): [self.dot(x + a, y + b) for a, b in ((0, 0), (1, 0), (0, 1))]

    def done(self):
        a = self.a.copy(); s = a[..., 3] > 0; a[ndi.binary_dilation(s) & ~s] = (*LINE, 255); return a
