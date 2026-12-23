"""
Draws the window frames, portraits and the theme of every screen, and the shop building of the village.
A frame is 72 x 72: corners of 24 stay as they are, edges and the middle are repeated by the game.
Usage: python3 make_ui.py <project_dir>
Writes assets/ui/*.png, assets/ui/theme.tres, assets/ui/skins/*.tres and assets/props/shop.png.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
from PIL import Image
from pixelkit import Art, RAMPS, LINE, ZOOM

ROOT = Path(sys.argv[1]); OUT = ROOT / 'assets/ui'
N, M = 72, 24
Y, X = np.mgrid[:N, :N]
EDGE = np.minimum(np.minimum(X, N - 1 - X), np.minimum(Y, N - 1 - Y))            # distance to the nearest side
CX, CY = np.minimum(X, N - 1 - X), np.minimum(Y, N - 1 - Y)                        # the same for every corner


def rgb(h): return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))
def blank(): return np.zeros((N, N, 4), np.uint8)
def put(a, m, colour, alpha=255): a[m] = (*(rgb(colour) if isinstance(colour, str) else colour), alpha)
def rings(a, dist, *colours):
    for i, c in enumerate(colours):
        if c: put(a, dist == i, c)
def rounded(r):
    """Distance from the side of a rounded rectangle, -1 outside."""
    d = EDGE.astype(float); m = (CX < r) & (CY < r); d[m] = r - np.hypot(r - CX[m] - .5, r - CY[m] - .5); return np.floor(d).astype(int)
def cut(n):
    """The same with corners cut off at 45 degrees."""
    return np.minimum(EDGE, CX + CY - n)
def spots(a, places, colour): [put(a, (CX == x) & (CY == y), colour) for x, y in places]
def disc(x, y, r): return np.hypot(CX - x, CY - y) <= r


def menu():
    a = blank(); d = rounded(9); put(a, d >= 0, '0c1730', 240); rings(a, d, '1b122c', '2a7f8c', '5edcc0', '187a80', '1b122c')
    put(a, (d > 6) & ((X + Y) % 24 == 0), '101e3c', 240); put(a, disc(6, 6, 5.2), '1b122c'); put(a, disc(6, 6, 4.2), 'dc9a38'); put(a, disc(5.4, 5.4, 3), 'f8cc5c'); put(a, disc(5, 5, 1.2), 'fffbe0'); return a


def wave():                                                                        # Fisola: water that laps over the upper edge
    a = blank(); d = rounded(12); top = 5 + np.round(2.2 * np.sin(X * 2 * np.pi / 24)).astype(int)
    put(a, d >= 0, '17356f', 238); rings(a, d, '1b2450', '84c8f8', '2f6bc4'); put(a, (d >= 3) & (Y <= top + 4), '2f6bc4', 238); put(a, (d >= 3) & (Y == top + 5), 'c2ebff'); put(a, (d >= 3) & (Y == top + 8), '4c9be6', 238)
    for x, y, r in ((9, 60, 3), (15, 64, 2), (62, 58, 2.4)): m = np.hypot(X - x, Y - y); put(a, m <= r, '4c9be6'); put(a, m <= r - 1, '17356f', 238); put(a, (X == x - 1) & (Y == y - 1), 'ffffff')
    return a


def wood(plank, dark, light, rim, nail, wet=False):
    a = blank(); d = EDGE; put(a, d >= 0, plank); put(a, Y % 12 == 0, dark); put(a, Y % 12 == 1, light)
    for y in range(0, N, 12):                                                       # grain, different on every plank
        for x in range(0, N, 24): put(a, (Y == y + 5 + (x // 24 + y // 12) % 2) & ((X - x - y) % 24 < 9), dark); put(a, (Y == y + 9) & ((X + y) % 24 < 5), dark)
    rings(a, d, LINE, rim[0], rim[1], rim[1], rim[0], LINE)
    if wet:                                                                         # a rope instead of the plain rim
        m = (d >= 1) & (d <= 4); put(a, m, 'b0764c'); put(a, m & ((X + Y) % 6 < 2), '5e3238'); put(a, m & ((X + Y) % 6 == 3), 'f0cc94')
    put(a, disc(6, 6, 4.6), LINE); put(a, disc(6, 6, 3.6), nail[0]); put(a, disc(5.4, 5.4, 2), nail[1]); return a


def parchment():
    a = blank(); jag = np.array([0, 0, 1, 2, 1, 0, 0, 1, 1, 2, 3, 2, 1, 0, 1, 0, 0, 2, 1, 1, 0, 0, 1, 0]); d = np.minimum(np.minimum(X - jag[Y % 24], N - 1 - X - jag[(Y + 7) % 24]), np.minimum(Y - jag[(X + 5) % 24], N - 1 - Y - jag[(X + 13) % 24]))
    put(a, d >= 0, 'ecd9ac'); put(a, (d >= 2) & ((X * 7 + Y * 13) % 41 == 0), 'd8c08c'); rings(a, d, '4a2c22', 'b98d55', 'd8c08c')
    put(a, (d >= 7) & (CX == 8) & (Y % 8 < 5) | (d >= 7) & (CY == 8) & (X % 8 < 5), 'b0764c')                                 # the dotted way of a map
    put(a, disc(8, 8, 5), 'ecd9ac'); put(a, (np.abs(CX - 8) == np.abs(CY - 8)) & (np.abs(CX - 8) < 4), 'a8325c'); return a


def torn(fill, rim, glow, cloth):                                                 # a cloak in rags
    a = blank(); teeth = np.array([0, 1, 2, 4, 6, 4, 3, 1, 0, 2, 3, 5, 3, 2, 1, 0, 1, 3, 7, 5, 3, 2, 1, 0]); d = np.minimum(np.minimum(X - teeth[Y % 24] // 2, N - 1 - X - teeth[(Y + 9) % 24] // 2), np.minimum(Y - teeth[(X + 4) % 24] // 3, N - 1 - Y - teeth[X % 24]))
    put(a, d >= 0, cloth); rings(a, d, LINE); put(a, (d >= 1) & ((X * 5 + Y * 3) % 17 == 0), rim); e = EDGE - 9; put(a, e >= 0, fill, 250); rings(a, e, LINE, glow); put(a, (e > 2) & ((X * 3 + Y * 5) % 47 == 0), rim, 250); return a


def steel():
    a = blank(); d = cut(12); put(a, d >= 0, '0b1024', 245); rings(a, d, '05070f', '8a98c8', '3a4676', '28325c', '28325c', '05070f'); put(a, (d == 7) & ((X + Y) % 24 < 14), '3ad8ff'); put(a, (d > 9) & (Y % 4 == 0), '0f1630', 245)
    put(a, (CX + CY >= 13) & (CX + CY <= 17) & (np.abs(CX - CY) < 6), '3ad8ff'); put(a, (CX + CY == 15) & (np.abs(CX - CY) < 5), 'e6fbff'); return a


def ice():
    a = blank(); d = rounded(4); put(a, d >= 0, '223468', 240); rings(a, d, '3a2a78', 'e8f4ff', '9cc4f4', '5d7fd0'); put(a, (d > 4) & ((X - Y) % 24 == 0) & (Y % 24 < 9), '3b56a0', 240)
    for x, y, w, h in ((3, 3, 4, 20), (3, 3, 20, 4), (3, 3, 13, 13)):                                                          # crystals grow out of the corners
        m = (np.abs((CX - x) * h - (CY - y) * w) <= 26 + 60 * (1 - np.clip((CX * w + CY * h) / (w * w + h * h), 0, 1))) & (CX * w + CY * h <= (w * w + h * h) * 1.15); put(a, m, 'c8e4ff'); put(a, m & (CX > CY), '8fb8f0')
    put(a, disc(3, 3, 3), 'ffffff'); return a


def noble():
    a = blank(); d = rounded(7); put(a, d >= 0, '1c2c60', 242); rings(a, d, LINE, 'fffbe0', 'dfe6fa', 'aab6e0', 'dc9a38', '6b3a1e'); m = (CX + CY < 22); put(a, m & (d >= 0), 'f3f6ff'); put(a, (CX + CY == 22) & (d >= 0), 'dc9a38'); put(a, (CX + CY == 23) & (d >= 0), '6b3a1e')
    put(a, (CX + CY < 20) & (CX == CY) & (d >= 0), 'aab6e0'); put(a, (CX + CY > 9) & (CX + CY < 14) & (np.abs(CX - CY) < 3), 'f8cc5c'); rings(a, d, LINE); return a


def machine():
    a = blank(); d = EDGE; put(a, d >= 0, '07100f', 250); put(a, (Y % 3 == 0), '0b1a18', 250); rings(a, d, '010303', '2c4a46', '010303'); put(a, (d == 5) & (np.maximum(CX, CY) < 20), '7dffcf'); put(a, (d == 6) & (np.maximum(CX, CY) < 14), '2f8f74')
    put(a, (d == 5) & (np.maximum(CX, CY) >= 28) & ((X + Y) % 6 < 2), '2c4a46'); return a


def cell(fill, edge, glow=None):
    a = np.zeros((24, 24, 4), np.uint8); y, x = np.mgrid[:24, :24]; d = np.minimum(np.minimum(x, 23 - x), np.minimum(y, 23 - y)); c = np.minimum(x, 23 - x) + np.minimum(y, 23 - y); d = np.minimum(d, c - 2)
    a[d >= 0] = (*rgb(fill), 235); a[d == 0] = (*LINE, 255); a[d == 1] = (*rgb(edge), 255)
    if glow: a[d == 2] = (*rgb(glow), 255)
    return a


FRAMES = {'menu': menu(), 'fisola': wave(), 'shop': wood('86503f', '5e3238', '9a6048', ('6b3a1e', 'dc9a38'), ('6b3a1e', 'f8cc5c')), 'map': parchment(), 'stranger': torn('140c22', '241638', '7a4cc0', '3a2c40'),
          'armor': steel(), 'human': torn('111a34', '1a2648', '6aa0ff', '6a4c46'), 'captain': wood('24404a', '16282f', '2f5560', ('5e3238', 'b0764c'), ('187a80', '5edcc0'), True), 'dancer': ice(), 'knight': noble(), 'machine': machine()}
CELLS = {'cell': cell('16233f', '3a5478'), 'cell_hover': cell('20365c', 'c2ebff'), 'cell_equipped': cell('135262', '5edcc0', '2aaea2'), 'cell_relic': cell('3a2830', 'f8cc5c', 'a8642a'), 'plate': cell('0c1730', '5edcc0'), 'button_off': cell('141a2a', '2a3450')}

# speaker, frame, picture, corner of the 64 x 64 cut-out, name colour, text colour, on the right
SKINS = {
    'fisola': ('피솔라', 'fisola', 'fisola/idle_0.png', (44, 26), 'c2ebff', 'ffffff', False),
    'shopkeeper': ('상점 아저씨', 'shop', 'creatures/shopkeeper_0.png', (11, 0), 'ffee9e', 'fff0dc', True),
    'shopkeeper_machine': ('상점 관리자', 'machine', 'creatures/shopkeeper_0.png', (11, 0), '7dffcf', 'c8ffe8', True),
    'map_merchant': ('지도상인', 'map', 'creatures/map_merchant_0.png', (28, 0), 'ffee9e', '4a2c22', True),
    'stranger': ('???', 'stranger', 'boss/cloak_walk.png', (15, 0), 'c8a0ff', 'e8dcff', True),
    'armor': ('사내', 'armor', 'boss/armor_moves.png', (75, 32), '3ad8ff', 'e6f4ff', True),
    'human': ('사내#인간', 'human', 'boss/human.png', (72, 14), '9cc4ff', 'f2f0ff', True),
    'captain': ('선장', 'captain', 'boss/captain_moves.png', (196, 84), '9ceaff', 'e4f8f4', True),
    'dancer': ('무희', 'dancer', 'boss/dancer_moves.png', (112, 36), 'ffffff', 'eef6ff', True),
    'knight': ('일각고래 기사', 'knight', 'boss/knight_moves.png', (138, 62), 'ffe9a8', 'ffffff', True),
}


def portrait(name, path, at, mirrored):
    im = Image.open(ROOT / 'assets/sprites' / path).convert('RGBA').crop((*at, at[0] + 64, at[1] + 64))
    a = np.array(im)[:, ::-1] if mirrored else np.array(im)                     # those on the right look to the left
    a = a.copy()
    if name.endswith('machine'):                                                   # the same man without the warmth: grey skin, lit eyes, scan lines
        g = a[..., :3].mean(2); a[..., 0], a[..., 1], a[..., 2] = g * .55, g * .8, g * .78; a[::4, :, :3] = (a[::4, :, :3] * .7).astype(np.uint8)
        for x in (21, 33): a[29:33, x:x + 5, :3] = (125, 255, 207)
    return Image.fromarray(a)


def shop():
    """The shop of the village, 150 x 112 art pixels: a hut of planks with an awning, a sign and goods in the window."""
    c = Art(150, 112); g = 111
    for x in (14, 131): c.solid(c.poly((x, 30), (x + 6, 30), (x + 6, g), (x, g)), 'wood', 2)                                    # posts
    c.solid(c.poly((18, 40), (132, 40), (132, g), (18, g)), 'wood', 3, -.7)
    for y in range(48, g, 9): c.flat(c.poly((19, y), (131, y), (131, y + 1), (19, y + 1)), RAMPS['wood'][0])
    for i, y in enumerate(range(48, g, 9)): [c.flat(c.poly((x, y - 8), (x + 1, y - 8), (x + 1, y), (x, y)), RAMPS['wood'][0]) for x in range(30 + (i % 2) * 17, 130, 34)]
    c.solid(c.poly((4, 34), (20, 8), (130, 8), (146, 34), (146, 38), (4, 38)), 'navy', 3, -.2)                                # roof, rows of slates
    for i, y in enumerate(range(13, 36, 5)):
        r = 16 * (y - 8) / 26; c.flat(c.poly((20 - r, y), (130 + r, y), (130 + r, y + 1), (20 - r, y + 1)), RAMPS['navy'][0]); [c.flat(c.poly((x, y), (x + 1, y), (x + 1, y + 5), (x, y + 5)), RAMPS['navy'][0]) for x in range(18 + (i % 2) * 5, 132, 10)]
    c.solid(c.poly((102, 0), (114, 0), (114, 14), (102, 14)), 'steel', 2)
    c.solid(c.poly((26, 56), (90, 56), (90, 88), (26, 88)), 'wood', 2, .8); c.flat(c.poly((29, 59), (87, 59), (87, 85), (29, 85)), (54, 34, 58)); c.flat(c.poly((29, 59), (87, 59), (80, 72), (36, 72)), (120, 74, 70)); c.flat(c.poly((40, 59), (76, 59), (70, 66), (46, 66)), (236, 170, 96))
    c.solid(c.poly((29, 72), (87, 72), (87, 75), (29, 75)), 'wood', 1.4, .5)
    for x, k in ((36, 'coral'), (47, 'teal'), (58, 'gold'), (69, 'violet'), (80, 'sky')): c.solid(c.ell(x, 68.4, 3.4, 3.6) | c.poly((x - 1.4, 62), (x + 1.4, 62), (x + 1.4, 67), (x - 1.4, 67)), k, 3, .4)
    for x, k in ((37, 'green'), (52, 'pearl'), (67, 'fire'), (80, 'bone')): c.solid(c.poly((x - 5, 78), (x + 5, 78), (x + 4, 85), (x - 4, 85)), k, 2)
    for i in range(8):                                                                                                          # striped awning
        x = 20 + i * 9.4; c.solid(c.poly((x + 2, 46), (x + 11.4, 46), (x + 9.4, 58), (x, 58)) | c.ell(x + 4.7, 58, 4.7, 3.4), 'coral' if i % 2 else 'pearl', 3, .3)
    c.solid(c.poly((22, 43), (97, 43), (97, 47), (22, 47)), 'wood', 1.6, .4)
    c.solid(c.poly((100, 58), (126, 58), (126, g), (100, g)), 'wood', 2, .9); c.solid(c.poly((103, 61), (123, 61), (123, g), (103, g)), 'teal', 2, -.8); c.flat(c.poly((112.4, 61), (113.6, 61), (113.6, g), (112.4, g)), RAMPS['teal'][0]); c.solid(c.ell(119, 88, 1.8, 1.8), 'gold', 1.5, .6)
    c.solid(c.poly((106, 65), (120, 65), (120, 76), (106, 76)), 'gold', 2, .8); c.flat(c.poly((112.4, 65), (113.6, 65), (113.6, 76), (112.4, 76)), RAMPS['wood'][1])
    c.solid(c.line(1.6, (52, 24), (52, 30)), 'steel', 1); c.solid(c.line(1.6, (82, 24), (82, 30)), 'steel', 1); c.solid(c.poly((44, 18), (90, 18), (92, 21), (90, 38), (44, 38), (42, 21)), 'wood', 3, 1)
    s = c.poly((67, 35), (58, 27), (60, 22), (64, 20.4), (67, 20), (70, 20.4), (74, 22), (76, 27)); c.solid(s, 'gold', 3, .6); [c.flat(c.line(.9, (67, 34), p), RAMPS['gold'][1]) for p in ((62, 24), (67, 22), (72, 24))]
    for x, w, k in ((2, 17, 'wood'), (133, 15, 'wood')): c.solid(c.poly((x, g - 14), (x + w, g - 14), (x + w, g), (x, g)), k, 2, .5); c.flat(c.line(1.2, (x + 2, g - 12), (x + w - 2, g - 2)), RAMPS[k][0])
    for x, y in ((7, g - 17), (13, g - 16.4), (138, g - 17), (143, g - 16)): c.solid(c.ell(x, y, 3.6, 3.4), 'fire' if x < 50 else 'green', 3, .3)
    c.solid(c.line(1.4, (95, 44), (95, 49)), 'steel', 1); c.solid(c.poly((92, 49), (98, 49), (99, 57), (91, 57)), 'gold', 2, 1.4); return c


def box(name, file, margin, inset, tile=True):
    m = '\n'.join(f'texture_margin_{k} = {margin}.0' for k in ('left', 'top', 'right', 'bottom')); i = '\n'.join(f'content_margin_{k} = {v}.0' for k, v in zip(('left', 'top', 'right', 'bottom'), inset))
    return f'[sub_resource type="StyleBoxTexture" id="{name}"]\n{i}\ntexture = ExtResource("{file}")\n{m}\n' + ('axis_stretch_horizontal = 1\naxis_stretch_vertical = 1\n' if tile else '')


def colour(h): return 'Color(%s, 1)' % ', '.join(f'{v / 255:.3f}' for v in rgb(h))


def main():
    (OUT / 'skins').mkdir(parents=True, exist_ok=True); (OUT / 'portraits').mkdir(exist_ok=True)
    for k, a in FRAMES.items(): Image.fromarray(a).save(OUT / f'panel_{k}.png')
    for k, a in CELLS.items(): Image.fromarray(a).save(OUT / f'{k}.png')
    a = shop().done(); Image.fromarray(a).resize((a.shape[1] * ZOOM, a.shape[0] * ZOOM), Image.NEAREST).save(ROOT / 'assets/props/shop.png')
    for k, (speaker, frame, path, at, name, text, right) in SKINS.items():
        portrait(k, path, at, right).save(OUT / f'portraits/{k}.png')
        dark = 'panel_' + frame
        (OUT / f'skins/{k}.tres').write_text(f'''[gd_resource type="Resource" script_class="DialogueSkin" format=3]

[ext_resource type="Script" path="res://scripts/ui/DialogueSkin.cs" id="1"]
[ext_resource type="Texture2D" path="res://assets/ui/{dark}.png" id="2"]
[ext_resource type="Texture2D" path="res://assets/ui/plate.png" id="3"]
[ext_resource type="Texture2D" path="res://assets/ui/portraits/{k}.png" id="4"]

{box('panel', 2, M, (12, 12, 12, 12))}
{box('plate', 3, 8, (6, 2, 6, 2))}
[resource]
script = ExtResource("1")
Speaker = "{speaker}"
Panel = SubResource("panel")
NamePlate = SubResource("plate")
Portrait = ExtResource("4")
NameColor = {colour(name)}
TextColor = {colour(text)}
OnRight = {str(right).lower()}
''')
    boxes = [box('panel', 'panel_menu', M, (12, 12, 12, 12))] + [box(k, k, 8, (4, 4, 4, 4)) for k in CELLS] + [box('row', 'cell', 8, (8, 3, 8, 3)), box('row_hover', 'cell_hover', 8, (8, 3, 8, 3)), box('row_off', 'button_off', 8, (8, 3, 8, 3)), box('row_down', 'cell_equipped', 8, (8, 3, 8, 3))]
    files = ['panel_menu', *CELLS]
    def states(kind, normal, hover, down): return ''.join(f'{kind}/styles/{s} = SubResource("{b}")\n' for s, b in (('normal', normal), ('hover', hover), ('focus', hover), ('pressed', down), ('hover_pressed', hover), ('disabled', 'row_off')))
    kinds = ''.join(f'{k}/base_type = &"Button"\n' + states(k, n, 'cell_hover' if k == 'Cell' else n, n) for k, n in (('Cell', 'cell'), ('CellEquipped', 'cell_equipped'), ('CellRelic', 'cell_relic')))
    # an equipped cell keeps its look and gets the bright rim on top when it is chosen
    kinds = kinds.replace('CellEquipped/styles/focus = SubResource("cell_equipped")', 'CellEquipped/styles/focus = SubResource("chosen")')
    boxes.append('[sub_resource type="StyleBoxFlat" id="chosen"]\ndraw_center = false\nborder_width_left = 2\nborder_width_top = 2\nborder_width_right = 2\nborder_width_bottom = 2\nborder_color = Color(1, 0.95, 0.65, 1)\n')
    text = '[gd_resource type="Theme" format=3]\n\n' + ''.join(f'[ext_resource type="Texture2D" path="res://assets/ui/{f}.png" id="{f}"]\n' for f in files) + '\n' + '\n'.join(boxes) + '\n[resource]\n'
    text += states('Button', 'row', 'row_hover', 'row_down') + f'Button/colors/font_color = {colour("dfe8fa")}\nButton/colors/font_hover_color = {colour("ffffff")}\nButton/colors/font_focus_color = {colour("ffffff")}\nButton/colors/font_disabled_color = {colour("68769a")}\n'
    text += kinds + f'Label/colors/font_color = {colour("e6eefc")}\nPanel/styles/panel = SubResource("panel")\n'
    (OUT / 'theme.tres').write_text(text); print(len(FRAMES), 'frames,', len(SKINS), 'skins')


if __name__ == '__main__': main()
