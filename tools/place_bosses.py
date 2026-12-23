"""
Puts finished bosses into the empty boss rooms of zones 2 to 4 without rebuilding the zones: a 30 tile arena with its own
doors around each "BossPlace". Does nothing where a boss already stands. Usage: python3 place_bosses.py <project>
"""
import base64, re, struct, sys
from pathlib import Path

ROOT = Path(sys.argv[1])
WHO = {'Zone2': ('CaptainBoss', 'CrabBoss'), 'Zone3': ('LizardBoss', 'WormBoss'), 'Zone4': ('DancerBoss', 'KnightBoss')}
T = 16
v = lambda x, y: f'Vector2({x:g}, {y:g})'

def flatten(text, mid, floor):
    """The crab walks, so the one tile step in the middle of its arena goes; what stood on the step moves down with it."""
    cells = {}
    pattern = r'(\[node name="%s" type="TileMapLayer"[^\n]*\n(?:[^\n]+\n)*?tile_map_data = PackedByteArray\(")([^"]*)'
    for name in ('Ground', 'EdgesSide'):
        data = base64.b64decode(re.search(pattern % name, text)[2])
        cells[name] = {struct.unpack_from('<hh', data, i): struct.unpack_from('<HHHH', data, i + 4) for i in range(2, len(data), 12)}
    ground, side = cells['Ground'], cells['EdgesSide']
    step = [x for x in range(mid - 14, mid + 14) if (x, floor - 1) in ground]
    for x in step:
        for down in (1, 0):                                 # the surface and the row under it each take the picture from one row higher
            ground[x, floor + down] = ground[x, floor + down - 1]
    for x in step:
        del ground[x, floor - 1]
        for edge in (x, x + 1):
            side.pop((edge, floor - 1), None)
    for name, layer in cells.items():
        data = struct.pack('<H', 0) + b''.join(struct.pack('<hhHHHH', *at, *tile) for at, tile in layer.items())
        text = re.sub(pattern % name, lambda m: m[1] + base64.b64encode(data).decode(), text)
    lower = lambda m: m[1] + v(float(m[2]), float(m[3]) + T) if float(m[3]) == (floor - 1) * T + 2 and int(float(m[2])) // T in step else m[0]
    return re.sub(r'(\[node name="Prop[^\n]*\n(?:texture_filter[^\n]*\n)?position = )Vector2\(([-\d.]+), ([-\d.]+)\)', lower, text)


for zone, bosses in WHO.items():
    path = ROOT / f'scenes/zones/{zone}.tscn'
    text = path.read_text()
    for i, boss in enumerate(bosses):
        n = '' if i == 0 else '2'
        place = re.search(rf'\[node name="BossPlace{n}" [^\n]*\n(?:[^\n]+\n)*', text)
        if not place:
            continue
        x, y = map(float, re.search(r'position = Vector2\(([-\d.]+), ([-\d.]+)\)', place[0]).groups())
        text = text.replace(place[0], f'[node name="{boss}" parent="Boss" node_paths=PackedStringArray("Room") instance=ExtResource("{boss}")]\n'
                            f'position = {v(x, y)}\nRoom = NodePath("../BossRoom{n}")\n')

        def move(name, at, size):
            global text
            text, count = re.subn(rf'(\[node name="{name}" [^\n]*parent="Boss"[^\n]*\]\nscript = [^\n]*\n)position = [^\n]*\nSize = [^\n]*\n',
                                  rf'\g<1>position = {at}\nSize = {size}\n', text)
            assert count == 1, (zone, name)
        doors = ('Door', 'Door2') if i == 0 else ('Door3', 'Door4')
        move(doors[0], v(x - 256, y - 192), v(16, 192))
        move(doors[1], v(x + 240, y - 192), v(16, 192))
        move(f'BossRoom{n}', v(x - 208, y - 192), v(416, 192))
        last = list(re.finditer(r'\[ext_resource [^\n]*\n', text))[-1].end()
        text = text[:last] + f'[ext_resource type="PackedScene" path="res://scenes/boss/{boss}.tscn" id="{boss}"]\n' + text[last:]
    if zone == 'Zone2':
        text = flatten(text, 2288 // T, 944 // T)
    path.write_text(text)
    print(zone, bosses)
