"""
Cuts the creature sheet (4 x 3, magenta) into sprites/creatures/<name>_0.png and _1.png, 4 px per world px.
Usage: python3 -I cut_creatures.py <source_dir> <assets_dir>
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
from PIL import Image
import cut_sheets as cs

SHEET = '마젠타 배경의 귀여운 픽셀 스프라이트 시트.png'
# name: (width or height in world px, measured along, how the two frames are lined up)
PLAN = [('crab', 26, 'w', 'middle'), ('boar', 36, 'w', 'right'), ('fish', 25, 'w', 'right'), ('eel', 42, 'w', 'right'),
        ('shopkeeper', 33, 'h', 'feet'), ('map_merchant', 31, 'h', 'feet')]


def main(src, out):
    out = out / 'sprites/creatures'
    out.mkdir(parents=True, exist_ok=True)
    rgb = np.array(Image.open(src / SHEET).convert('RGB')).astype(np.int16)
    got = cs.cells(*cs.key_magenta(rgb), 4, 3, 30, 8)
    for i, (name, size, along, line_up) in enumerate(PLAN):
        pair = [got[i * 2][0], got[i * 2 + 1][0]]
        s = size * 4 / pair[0].shape[1 if along == 'w' else 0]
        pair = [cs.scale(c, s) for c in pair]
        anchor = []
        for a in pair:
            if line_up == 'right': anchor.append(a.shape[1])
            elif line_up == 'middle': anchor.append(a.shape[1] / 2)
            else:
                cols = np.nonzero((a[-8:, :, 3] > 0).any(0))[0]
                anchor.append((cols.min() + cols.max()) / 2)
        left, right = max(anchor), max(a.shape[1] - k for a, k in zip(pair, anchor))
        half = left / 2 + right / 2 if line_up != 'feet' else max(left, right)
        w, h = int(np.ceil(half * 2)) + 4, max(a.shape[0] for a in pair) + 2
        start = (left if line_up != 'feet' else half) + 2
        for k, (a, at) in enumerate(zip(pair, anchor)):
            f = Image.new('RGBA', (w, h))
            f.paste(Image.fromarray(a, 'RGBA'), (round(start - at), h - a.shape[0]))
            f.save(out / f'{name}_{k}.png')
        print(name, (w, h))


if __name__ == '__main__': main(Path(sys.argv[1]), Path(sys.argv[2]))
