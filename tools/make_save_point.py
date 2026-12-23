"""
Draws the save point: a small data centre of three server racks.
Usage: python3 -I make_save_point.py <project_dir>
save_point.png, frames side by side: 0 off, 1-4 starting up, 5-8 running.   save_beacon.png: 0-1 the lamp on top, lit.
One picture pixel is half a world pixel, like the other objects.
"""
import random, sys
from pathlib import Path
from PIL import Image, ImageDraw

W, H = 92, 84
LINE = (20, 18, 44)
SHELL = [(38, 42, 78), (56, 64, 108), (82, 94, 144), (122, 138, 186), (176, 192, 224)]       # dark to light
STONE = [(52, 46, 78), (84, 76, 116), (122, 112, 152), (160, 152, 188)]
GLOW = [(16, 74, 122), (32, 142, 196), (84, 214, 244), (206, 250, 255)]
GREEN, AMBER, RED = (112, 240, 150), (255, 200, 96), (206, 66, 84)
FLOOR = H - 1
# x, width, height of the racks; the middle one stands in front
RACKS = [(9, 24, 48), (59, 24, 48), (30, 32, 62)]


def shell(d, x, w, h):
    top, foot = FLOOR - 8 - h, FLOOR - 8
    d.rectangle((x, top, x + w - 1, foot), fill=LINE)
    d.rectangle((x + 1, top + 1, x + w - 2, foot), fill=SHELL[1])
    d.rectangle((x + 1, top + 1, x + w - 2, top + 3), fill=SHELL[3])
    d.line((x + 1, top + 1, x + w - 3, top + 1), fill=SHELL[4])
    d.line((x + 1, top + 2, x + 1, foot), fill=SHELL[3])
    d.rectangle((x + w - 4, top + 4, x + w - 2, foot), fill=SHELL[0])
    return top, foot


def unit(d, x, y, w, lit, step, seed):
    """One server in a rack: a dark slot with vents and three lamps."""
    rng = random.Random(seed)
    d.rectangle((x, y, x + w - 1, y + 5), fill=LINE)
    d.rectangle((x + 1, y + 1, x + w - 2, y + 4), fill=SHELL[0])
    d.line((x + 1, y + 1, x + w - 2, y + 1), fill=SHELL[2])
    for vent in range(x + w // 2 + 1, x + w - 2, 2):
        d.line((vent, y + 2, vent, y + 3), fill=LINE)
    for k in range(3):
        color = LINE
        if lit:
            on = rng.random() < .75 or (step + k + seed) % 4 == 0
            color = rng.choice([GLOW[2], GLOW[2], GREEN, AMBER]) if on and (step + seed + k * 2) % 5 else GLOW[0]
        d.point([(x + 2 + k * 2, y + 3), (x + 2 + k * 2, y + 2)], fill=color)
    if lit:
        d.line((x + 1, y + 4, x + w - 2, y + 4), fill=GLOW[1 if (step + seed) % 3 else 2])


def screen(d, x, y, w, h, state, step):
    d.rectangle((x, y, x + w - 1, y + h - 1), fill=LINE)
    if state == 'off':
        d.rectangle((x + 1, y + 1, x + w - 2, y + h - 2), fill=(26, 28, 58))
        d.line((x + 2, y + h - 4, x + 8, y + 2), fill=(44, 48, 86))
        d.line((x + 4, y + h - 4, x + 10, y + 2), fill=(36, 40, 74))
        return
    d.rectangle((x + 1, y + 1, x + w - 2, y + h - 2), fill=GLOW[0])
    if state == 'boot':
        d.rectangle((x + 3, y + h // 2 - 1, x + w - 4, y + h // 2 + 1), fill=LINE)
        d.rectangle((x + 3, y + h // 2 - 1, x + 3 + (w - 7) * step // 4, y + h // 2 + 1), fill=GLOW[3])
        return
    # a whale's tail above moving water
    c, t = x + w // 2, y + 3
    for row, spans in enumerate([((-8, -5), (4, 7)), ((-7, -2), (1, 6)), ((-5, 4),), ((-2, 1),), ((-1, 0),), ((-2, 1),)]):
        for a, b in spans:
            d.line((c + a, t + row, c + b, t + row), fill=GLOW[3])
    for px in range(x + 2, x + w - 2):
        d.point((px, y + h - 4 + (1 if (px + step * 2) % 8 < 4 else 0)), fill=GLOW[2])


def frame(state, step):
    im = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(im)
    lit = {'off': 0, 'boot': step, 'on': 9}[state]
    # plinth
    d.rectangle((2, FLOOR - 8, W - 3, FLOOR), fill=LINE)
    d.rectangle((3, FLOOR - 7, W - 4, FLOOR), fill=STONE[1]); d.line((3, FLOOR - 7, W - 4, FLOOR - 7), fill=STONE[3])
    d.line((3, FLOOR - 6, W - 4, FLOOR - 6), fill=STONE[2]); d.line((3, FLOOR, W - 4, FLOOR), fill=STONE[0])
    for x in (18, 37, 55, 74):
        d.line((x, FLOOR - 5, x, FLOOR), fill=STONE[0])
    d.line((6, FLOOR - 3, W - 7, FLOOR - 3), fill=GLOW[2] if lit > 1 else LINE)
    for n, (x, w, h) in enumerate(RACKS):
        top, foot = shell(d, x, w, h)
        first = top + (26 if n == 2 else 6)
        rows = list(range(first, foot - 6, 7))
        for i, y in enumerate(rows):
            unit(d, x + 4, y, w - 9, lit > (len(rows) - 1 - i) * 4 // len(rows), step, n * 7 + i)
        if n == 2:
            screen(d, x + 4, top + 6, w - 9, 18, 'on' if state == 'on' else 'boot' if lit else 'off', step)
        else:
            # cooling fins on top
            for fx in range(x + 3, x + w - 4, 4):
                d.rectangle((fx, top - 3, fx + 2, top), fill=LINE); d.point((fx + 1, top - 2), fill=SHELL[3]); d.point((fx + 1, top - 1), fill=SHELL[2])
    # lamp on the middle rack
    top = FLOOR - 8 - RACKS[2][2]
    d.rectangle((41, top - 3, 50, top), fill=LINE); d.rectangle((42, top - 2, 49, top - 1), fill=SHELL[2])
    d.rectangle((42, top - 9, 49, top - 3), fill=LINE); d.rectangle((43, top - 8, 48, top - 4), fill=SHELL[1] if lit < 4 else GLOW[0]); d.line((44, top - 7, 44, top - 5), fill=SHELL[3])
    if not lit:
        d.point([(RACKS[2][0] + 26, top + 27), (RACKS[2][0] + 26, top + 28)], fill=RED)       # standby lamp
    return im


def beacon(step):
    im = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(im); top = FLOOR - 8 - RACKS[2][2]
    d.rectangle((43, top - 8, 48, top - 4), fill=GLOW[2]); d.rectangle((44, top - 7, 46 + step, top - 5), fill=GLOW[3])
    return im


def main(project):
    out = project / 'assets/props'
    strips = {'save_point': [frame('off', 0)] + [frame('boot', k) for k in range(1, 5)] + [frame('on', k) for k in range(4)],
              'save_beacon': [beacon(0), beacon(1)]}
    for name, frames in strips.items():
        strip = Image.new('RGBA', (W * len(frames), H))
        for k, f in enumerate(frames): strip.paste(f, (k * W, 0))
        strip.save(out / f'{name}.png')


if __name__ == '__main__':
    main(Path(sys.argv[1]))
