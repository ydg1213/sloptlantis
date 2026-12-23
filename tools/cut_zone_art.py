"""
Cuts the pictures of zones 2 to 5 (two tile sheets and one background per zone half) into the files the zones use.
Usage: python3 -I cut_zone_art.py <source_dir> <assets_dir>       A picture that is not there yet is skipped.
ground_N.png and edges_N.png: rows of kind 2 = land, kind 3 = sea, like in ground.png.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
from PIL import Image
import cut_sheets as cs
import make_edges as me

SRC, OUT = Path(sys.argv[1]), Path(sys.argv[2])
NAMES = {2: 'wreck', 3: 'lava', 4: 'ice', 5: 'temple'}
SHEETS = {(2, 3): '픽셀 아트 지형과 장애물 타일 세트.png', (4, 5): '마젠타 배경 픽셀 아트 지형 타일 시트.png'}
BACKGROUNDS = {'zone2_land': '석양 속 난파선 해안 풍경.png', 'zone2_sea': '침몰선 무덤의 해저 풍경.png', 'zone3_land': '황혼의 화산 해안 픽셀아트.png',
               'zone3_sea': '보랏빛 심해 열수분출공 풍경.png',
               'zone4_land': '고요한 오로라 빙해 풍경.png', 'zone4_sea': '얼음 아래 신비로운 심해 동굴.png', 'zone5_land': '황혼의 고대 해안 유적 도시.png',
               'zone5_sea': '심해의 고대 수중 신전 폐허-2.png'}


def palette(c):
    """Stone colours (dark to light) and the brightest accents of a ground block, for the drawn block edges."""
    body = c[c.shape[0] // 3:-20, 20:-20]
    px = body[body[..., 3] > 0][:, :3].astype(float)
    light = px.mean(1)
    tones = [tuple(int(v) for v in np.median(px[(light >= np.percentile(light, a)) & (light <= np.percentile(light, b))], 0))
             for a, b in ((22, 38), (42, 58), (62, 76), (82, 93))]
    sat = px.max(1) - px.min(1)
    vivid = px[(sat >= np.percentile(sat, 88)) & (light > np.percentile(light, 45))]
    vl = vivid.mean(1)
    accent = [tuple(int(v) for v in np.median(vivid[(vl >= np.percentile(vl, a)) & (vl <= np.percentile(vl, b))], 0)) for a, b in ((5, 30), (40, 65), (75, 98))]
    return dict(tones=tones, accent=accent, chance=.16)


def level(c, above=14):
    """Cuts tall decorations so that the ground itself starts at the top of the picture, where the player stands."""
    full = (c[..., 3] > 0)[:, 14:-14].mean(1) > 0.93
    return c[max(0, int(np.argmax(full)) - above):]


def scrap(c):
    """Shaded bits of the magenta background between the stakes."""
    r, g, b = (c[..., i].astype(int) for i in range(3))
    c = c.copy()
    c[(r > 100) & (b > 100) & (g < np.minimum(r, b) - 45)] = 0
    return c


for zones, name in SHEETS.items():
    if not (SRC / name).exists(): print('missing', name); continue
    got = cs.cells(*cs.key_magenta(np.array(Image.open(SRC / name).convert('RGB')).astype(np.int16), True), 4, 2, 60, 6)
    for i, n in enumerate(zones):
        ground = Image.open(OUT / 'tiles/ground.png').convert('RGBA')
        edges = Image.open(OUT / 'tiles/edges.png').convert('RGBA')
        for half, part in enumerate(('land', 'sea')):
            block = level(scrap(got[i * 2 + half][0]) if (n, part) == (2, 'land') else got[i * 2 + half][0])
            ground.paste((0, 0, 0, 0), (0, (2 + half) * 384, 512, (3 + half) * 384))
            cs.ground_kind(ground, 2 + half, block)
            edges.paste((0, 0, 0, 0), (0, (2 + half) * 64, 768, (3 + half) * 64))
            me.row(edges, 2 + half, palette(block))
            spikes = got[4 + i * 2 + half][0]
            if (n, part) == (2, 'land'): spikes = scrap(spikes)
            Image.fromarray(cs.scale(spikes, 0.5), 'RGBA').save(OUT / f'tiles/spikes_{NAMES[n]}_{part}.png')
        ground.save(OUT / f'tiles/ground_{n}.png')
        edges.save(OUT / f'tiles/edges_{n}.png')
        print('tiles', n)
for name, f in BACKGROUNDS.items():
    if not (SRC / f).exists(): print('missing', f); continue
    a = np.array(Image.open(SRC / f).convert('RGB'))
    Image.fromarray(np.concatenate([a, a[:, ::-1]], 1)).save(OUT / f'backgrounds/{name}.png')
    print(name)
