"""
Cuts the bear sheets (4 x 3) and the sea serpent parts (4 x 2), all on magenta, into sprites/boss/.
Pixels are kept at the size they were drawn; the scenes scale them down.
Usage: python3 -I make_zone1_bosses.py <bear.png> <horned bear.png> <serpent.png> <assets_dir>
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
from PIL import Image

PATHS, sys.argv[1:] = sys.argv[1:5], [str(Path(sys.argv[1]).parent), sys.argv[4]]
import cut_sheets as cs  # reads its own two folders from sys.argv

HEADS, PARTS = 4, 4


def read(path):
    return np.array(Image.open(path).convert('RGB')).astype(np.int16)


def bear(calm, horned, out):
    """Both sheets share one frame size and the same anchors, so the change never makes the bear jump."""
    sheets = [cs.cells(*cs.key_magenta(read(p)), 4, 3, 40, 6) for p in (calm, horned)]
    size = read(calm).shape
    cw, ch = size[1] / 4, size[0] / 3
    anchors = []
    for k, (c, x, y) in enumerate(sheets[0]):
        solid = c[..., 3] > 0
        feet = np.nonzero(solid[-max(8, solid.shape[0] // 8):].any(0))[0]
        middle = (feet.min() + feet.max()) / 2 if k in (6, 8, 9) else solid.shape[1] / 2
        anchors.append((x + middle, y + solid.shape[0]))
    half = max(max(ax - x, x + c.shape[1] - ax) for s in sheets for (c, x, y), (ax, ay) in zip(s, anchors))
    tall = max(ay - y for s in sheets for (c, x, y), (ax, ay) in zip(s, anchors))
    w, h = int(half) * 2 + 4, int(tall) + 6
    for cells, name in zip(sheets, ('bear', 'bear_horned')):
        strip = Image.new('RGBA', (w * 12, h))
        for k, ((c, x, y), (ax, ay)) in enumerate(zip(cells, anchors)):
            strip.paste(Image.fromarray(c, 'RGBA'), (k * w + w // 2 + round(x - ax), h - 4 + round(y - ay)))
        strip.save(out / f'{name}.png')
    stand = sheets[0][0][0]
    print('bear frame', w, h, 'standing', stand.shape[1], stand.shape[0])


def serpent(path, out):
    got = cs.cells(*cs.key_magenta(read(path)), 4, 2, 40, 6)
    heads = got[:HEADS]
    # the four heads are lined up by the back of the neck
    middle = []
    for c, x, y in heads:
        rows = np.nonzero((c[:, :max(6, c.shape[1] // 12), 3] > 0).any(1))[0]
        middle.append((rows.min() + rows.max()) / 2)
    w = max(c.shape[1] for c, _, _ in heads) + 4
    up, down = max(middle), max(c.shape[0] - m for (c, _, _), m in zip(heads, middle))
    h = int(up + down) + 6
    strip = Image.new('RGBA', (w * HEADS, h))
    for k, ((c, _, _), m) in enumerate(zip(heads, middle)):
        strip.paste(Image.fromarray(c, 'RGBA'), (k * w + 2, round(up - m) + 2))
    strip.save(out / 'serpent_head.png')
    print('head frame', w, h, 'neck at y', round(up) + 2)
    for name, (c, _, _) in zip(('fin', 'plain', 'rear', 'tail'), got[HEADS:]):
        Image.fromarray(c, 'RGBA').save(out / f'serpent_{name}.png')
        print(name, c.shape[1], c.shape[0])


if __name__ == '__main__':
    out = Path(PATHS[3]) / 'sprites/boss'
    out.mkdir(parents=True, exist_ok=True)
    bear(PATHS[0], PATHS[1], out)
    serpent(PATHS[2], out)
