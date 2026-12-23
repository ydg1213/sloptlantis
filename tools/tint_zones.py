"""Temporary art for zones 2-5: recoloured copies of zone 1's tiles, spikes and backgrounds. Usage: python3 tint_zones.py <project>
Replace the PNG files with real pictures when they exist; nothing else has to change."""
import sys
from pathlib import Path
import numpy as np
from PIL import Image

ROOT = Path(sys.argv[1])
# zone: (land hue shift, saturation, brightness), (sea ...), target colour mixed in (land, sea) with its weight
LOOK = {2: ((0.62, 0.95), (150, 120, 85), 0.45, (0.6, 0.72), (45, 90, 95), 0.4),
        3: ((0.4, 0.62), (150, 55, 35), 0.5, (0.4, 0.55), (130, 35, 45), 0.45),
        4: ((0.25, 1.15), (190, 225, 250), 0.55, (0.5, 0.85), (70, 130, 200), 0.45),
        5: ((0.3, 0.75), (120, 105, 165), 0.5, (0.35, 0.5), (55, 35, 110), 0.5)}
NAMES = {2: 'wreck', 3: 'lava', 4: 'ice', 5: 'temple'}


def tint(img, look):
    (sat, bright), color, weight = look
    a = np.asarray(img).astype(np.float32)
    rgb = a[..., :3]
    gray = rgb.mean(-1, keepdims=True)
    out = (gray + (rgb - gray) * sat) * bright
    # keep the light and dark of the picture, take the colour from the target
    toned = gray / 128 * np.array(color, np.float32)
    a = a.copy()
    a[..., :3] = np.clip(out * (1 - weight) + toned * weight, 0, 255)
    return Image.fromarray(a.astype(np.uint8), img.mode)


tiles, backs = ROOT / 'assets/tiles', ROOT / 'assets/backgrounds'
scene = (ROOT / 'scenes/zones/ZoneTiles.tres').read_text()
for n, look in LOOK.items():
    land, sea = look[:3], look[3:]
    for name, row in (('ground', 384), ('edges', 64)):
        img = Image.open(tiles / f'{name}.png').convert('RGBA')
        for kind, how in ((2, land), (3, sea)):
            box = (0, row * kind, img.width, row * (kind + 1))
            img.paste(tint(img.crop(box), how), box)
        img.save(tiles / f'{name}_{n}.png')
    (ROOT / f'scenes/zones/ZoneTiles{n}.tres').write_text(scene.replace('tiles/ground.png', f'tiles/ground_{n}.png').replace('tiles/edges.png', f'tiles/edges_{n}.png'))
    for part, source, how in (('land', 'mangrove', land), ('sea', 'coral', sea)):
        tint(Image.open(tiles / f'spikes_{source}.png').convert('RGBA'), how).save(tiles / f'spikes_{NAMES[n]}_{part}.png')
        tint(Image.open(backs / f'zone1_{part}.png').convert('RGB'), how).save(backs / f'zone{n}_{part}.png')
