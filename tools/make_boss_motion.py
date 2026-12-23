"""
Motion bent out of the few pictures there are: the kraken's slow writhing and the sea serpent.
The man of the last phase is made by make_human_blade.py.
Usage: python3 -I make_boss_motion.py <project>
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
from PIL import Image, ImageDraw
from inbetween import warp, write, ease

# ---- the kraken ----------------------------------------------------------------------------------------------------
ARMS = [((105, 25), 3, 0.), ((165, 95), 4, .7), ((150, 170), 4, 1.4), ((95, 185), 5, 2.1), ((25, 90), 3, .4), ((62, 145), 4, 3.), ((195, 45), 4, 1.), ((228, 72), 5, 1.8),
        ((405, 30), 4, 2.6), ((430, 205), 4, .5), ((445, 270), 4, 1.2), ((395, 335), 5, 1.9), ((380, 135), 3, 3.4), ((445, 140), 3, 4.), ((100, 262), 3, 2.4),
        ((160, 218), 3, 3.), ((290, 292), 4, 4.2), ((345, 350), 4, 4.9), ((60, 220), 3, 5.4), ((455, 25), 5, 2.), ((130, 10), 5, 3.3)]
STILL = [(280, 90), (305, 115), (262, 140), (330, 60), (245, 60), (335, 20), (255, 200), (215, 195), (320, 215), (350, 90)]


def kraken(project, frames=16, cols=4):
    art = np.array(Image.open(project / 'assets/sprites/boss/kraken.png').convert('RGBA')); h, w = art.shape[:2]
    edge = [(x, y) for x in range(0, w + 1, 60) for y in (0, h)] + [(x, y) for y in range(48, h, 48) for x in (0, w)]
    marks = np.array([a for a, _, _ in ARMS] + STILL + edge, float)
    sheet = np.zeros((h * (frames // cols), w * cols, 4), np.uint8)
    for i in range(frames):
        turn = 2 * np.pi * i / frames; to = marks.copy()
        for k, (_, far, lag) in enumerate(ARMS): to[k] += (far * np.sin(turn - lag), far * .8 * np.cos(turn - lag))
        for k in range(len(ARMS), len(ARMS) + len(STILL)): to[k] += (0, .8 * np.sin(turn))
        # bent in bands to keep the memory small
        sheet[i // cols * h:i // cols * h + h, i % cols * w:i % cols * w + w] = warp(art, marks, to, 1.6)
    Image.fromarray(sheet).save(project / 'assets/sprites/boss/kraken_moves.png')
    print('kraken', w, h, 'x', frames)


# ---- the sea serpent: a body that can be bent like a ribbon -----------------------------------------------------------
HEAD = {'closed': [(330, 125), (255, 118), (310, 168), (195, 170), (45, 228), (22, 118), (150, 14), (50, 25), (38, 85), (190, 200)],
        'open': [(322, 140), (248, 125), (270, 240), (200, 185), (55, 245), (15, 130), (132, 24), (50, 40), (35, 95), (180, 222)]}


def serpent(project, block=4):
    folder = project / 'assets/sprites/boss'
    read = lambda n: np.array(Image.open(folder / f'serpent_{n}.png').convert('RGBA'))
    plain = read('plain')[2::block, 2::block]                       # one pixel for each drawn pixel
    tile = plain[4:36, 10:68].copy()                                # between the outlines and the two ends
    solid = tile[..., 3] > 0
    for x in range(tile.shape[1]):                                  # the back is a little uneven: fill up from the scales below
        first = np.argmax(solid[:, x]); dark = tile[:, x, :3].sum(1) < 130
        while first < 6 and dark[first]: first += 1
        tile[:first, x] = tile[first, x]
    best = min(((np.abs(tile[:, a:a + 4, :3].astype(int) - tile[:, b:b + 4, :3]).mean(), a, b) for a in range(0, 8) for b in range(a + 36, tile.shape[1] - 4)))
    _, a, b = best; tile = tile[:, a:b]
    Image.fromarray(np.concatenate([tile[::-1], tile])).save(folder / 'serpent_skin.png')      # back to back: rolls over without a seam
    fin = read('fin')[2::block, 2::block][:21, 12:65].copy()
    warm = (fin[..., 0] > 150) | (np.arange(21)[:, None] < 15)
    fin[~warm & (np.arange(21)[:, None] > 16)] = 0
    Image.fromarray(fin).save(folder / 'serpent_fins.png')
    tail = read('tail')[2::block, 2::block][:, :70]
    Image.fromarray(tail).save(folder / 'serpent_tail_fin.png')
    print('skin', tile.shape, 'fins', fin.shape, 'tail', tail.shape, 'seam', best)
    strip = read('head'); w = strip.shape[1] // 4
    heads = {n: strip[:, i * w:i * w + w][2::block, 2::block] for i, n in enumerate(('closed', 'open', 'charge', 'stunned'))}
    marks = {n: np.array(HEAD['open' if n in ('open', 'stunned') else 'closed'], float) / block for n in heads}

    def flutter(name, count, far, shake=0.):
        out = []
        for i in range(count):
            turn = 2 * np.pi * i / count; to = marks[name].copy()
            for k, lag in ((6, 0.), (7, .8), (8, 1.6), (9, 2.4)): to[k] += (far * np.sin(turn - lag), far * np.cos(turn - lag))
            to[2] += (0, shake * np.sin(turn))
            out.append(warp(heads[name], marks[name], to))
        return out

    def jaw(a, b, count):
        out = []
        for i in range(1, count + 1):
            t = i / (count + 1); now = marks[a] + (marks[b] - marks[a]) * t; n = a if t < .5 else b
            out.append(warp(heads[n], marks[n], now))
        return out
    write(project, 'serpent_head_moves', 'scenes/boss/SerpentHeadFrames.tres', {
        'closed': (flutter('closed', 8, 1.5), 9, True), 'open': (flutter('open', 6, 1.5, 1.2), 12, True), 'charge': (flutter('charge', 4, 1.5, .8), 18, True),
        'stunned': (flutter('stunned', 8, 1., 1.5), 7, True), 'closed>open': (jaw('closed', 'open', 3), 26, False), 'open>closed': (jaw('open', 'closed', 3), 20, False),
        'charge>open': (jaw('charge', 'open', 2), 34, False), 'stunned>closed': (jaw('stunned', 'closed', 3), 14, False)}, 2)


if __name__ == '__main__':
    project = Path(sys.argv[1])
    kraken(project)
    serpent(project)
