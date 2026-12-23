"""
Turns one zone (a grid of solid tiles plus objects) into a Godot scene. Used by build_world.py.
1 tile = 16 px, y 0 = sea level.
"""
import base64, random, re, struct, sys
from pathlib import Path
import numpy as np
from scipy import ndimage as ndi

ROOT = Path(sys.argv[1])
T = 16
from make_enemies import MONSTERS
SCRIPTS = {'zone': 'ZoneArea', 'backdrop': 'Backdrop', 'water': 'WaterZone', 'breath': 'BreathHole', 'save': 'SavePoint',
           'hazard': 'Hazard', 'passage': 'ZonePassage', 'current': 'WaterCurrent', 'barrier': 'AbilityBarrier', 'switch': 'ShotSwitch', 'cracked': 'CrackedFloor', 'hidden': 'HiddenPassage', 'door': 'Door', 'boss': 'BossRoom', 'box': 'PlaceholderBox'}
SCENES = {'Crab': 'enemies', 'Boar': 'enemies', 'Fish': 'enemies', 'Eel': 'enemies', 'Shell': 'rewards', 'Chest': 'rewards', 'GrandChest': 'rewards', 'HealthPiece': 'rewards',
          **{k: 'enemies' for k in MONSTERS},
          'BreathPiece': 'rewards', 'SonarOrb': 'rewards', 'FountainOrb': 'rewards', 'Charm': 'rewards', 'AbilityOrb': 'rewards', 'Npc': 'npc', 'Shopkeeper': 'npc', 'MapMerchant': 'npc'}


class Zone:
    def __init__(self, name, w, top, bottom, land, sea, seed):
        self.name, self.w, self.top, self.bottom = name, w, top, bottom
        self.land, self.sea = land, sea        # row of the ground atlas, spike and backdrop names
        self.g = np.zeros((bottom - top, w), bool)
        self.rng = random.Random(seed)
        self.res, self.nodes, self.counts = {}, [], {}
        self.hazards = []                       # spike areas in px (x0, y0, x1, y1)
        self.standing = []                      # (node, kind, column, row) of monsters on the ground
        self.map_open = False                   # True: the map needs no merchant
        self.keep = []                          # columns where no prop is placed
        self.tiles = 'ZoneTiles'                # tile set scene; other zones use recoloured copies
        self.ground = 'ground'
        self.props_tint = None
        self.water_tint = '0.18, 0.45, 0.9, 0.16'
        self.title = f'{name[4:]}구역'

    # ---- terrain (x0..x1 and y0..y1 are inclusive) ----
    def fill(self, x0, x1, y0, y1, solid=True):
        self.g[y0 - self.top:y1 - self.top + 1, x0:x1 + 1] = solid

    def dig(self, *a): self.fill(*a, solid=False)

    def rough(self, x0, x1, y, up, amount=2):
        """Uneven sea floor (up=True: bumps on top of row y) or ceiling (up=False: hanging below row y)."""
        x = x0
        while x <= x1:
            n = self.rng.randint(3, 7)
            h = self.rng.randint(0, amount)
            if h:
                self.fill(x, min(x1, x + n - 1), *((y - h, y - 1) if up else (y + 1, y + h)))
            x += n

    def solid(self, x, y):
        if not (0 <= x < self.w): return True
        if y < self.top: return False
        if y >= self.bottom: return True
        return bool(self.g[y - self.top, x])

    def floor(self, x, y):
        """First solid row at or below y."""
        while not self.solid(x, y): y += 1
        return y

    # ---- scene text ----
    def ext(self, kind, path):
        if path not in self.res: self.res[path] = (kind, f'r{len(self.res) + 1}')
        return f'ExtResource("{self.res[path][1]}")'

    def node(self, base, typ, parent, props, script=None, scene=None, paths=()):
        n = self.counts[base] = self.counts.get(base, 0) + 1
        name = base if n == 1 else f'{base}{n}'
        head = f'[node name="{name}"' + (f' type="{typ}"' if typ else '') + f' parent="{parent}"'
        if paths: head += ' node_paths=PackedStringArray(' + ', '.join(f'"{p}"' for p in paths) + ')'
        if scene: head += f' instance={self.ext("PackedScene", f"res://scenes/{SCENES[scene]}/{scene}.tscn")}'
        lines = [head + ']']
        if script: props = {'script': self.ext('Script', f'res://scripts/world/{SCRIPTS[script]}.cs'), **props}
        lines += [f'{k} = {v}' for k, v in props.items()]
        self.nodes.append('\n'.join(lines) + '\n')
        return name

    # ---- objects ----
    def spikes(self, x0, x1, y):
        f = min(self.floor(x, y) for x in range(x0, x1 + 1))
        for x in range(x0, x1 + 1): self.fill(x, x, f, self.floor(x, y))   # level ground under the spikes
        kind = self.land if f <= 2 else self.sea
        self.keep.append((x0, x1))
        self.hazard(x0 * T, f * T - 10, (x1 - x0 + 1) * T, 10, 0, kind)

    def under(self, x0, x1, y):
        """Spikes hanging from the block whose lowest row is y."""
        start = y
        for x in range(x0, x1 + 1):
            while self.solid(x, y + 1): y += 1
        self.fill(x0, x1, start, y)              # level ceiling above the spikes
        self.hazard(x0 * T, (y + 1) * T, (x1 - x0 + 1) * T, 10, 1, self.land if y <= 0 else self.sea)

    def wall(self, x, y0, y1, right):
        """Spikes on the right or left face of block column x."""
        for y in range(y0, y1 + 1):
            assert self.solid(x, y) and not self.solid(x + (1 if right else -1), y), (self.name, 'no wall face at', x, y)
        self.hazard((x + 1) * T if right else x * T - 10, y0 * T, 10, (y1 - y0 + 1) * T, 3 if right else 2, self.land if y1 <= 0 else self.sea)

    def hazard(self, x, y, w, h, facing, kind):
        self.hazards.append((x, y, x + w, y + h))
        self.node('Spikes', 'Area2D', 'Spikes', {'position': v(x, y), 'Size': v(w, h), **({'Facing': facing} if facing else {}),
                  'Texture': self.ext('Texture2D', f'res://assets/tiles/spikes_{kind[1]}.png')}, 'hazard')

    def check_spikes(self):
        """Every place in the water that can be reached must also be reachable without touching a spike (6 px to spare)."""
        q = 2                                    # grid step in px
        rock = np.kron(self.g[-self.top:], np.ones((T // q, T // q), bool))
        rock[:1] = True                          # the way over land does not count
        def grow(m, px, py): return ndi.maximum_filter(m, (2 * (py // q) + 1, 2 * (px // q) + 1), mode='constant', cval=1)
        open_ = ~grow(rock, 5, 11)
        spikes = np.zeros_like(rock)
        for x0, y0, x1, y1 in self.hazards:
            if y1 > 0: spikes[max(y0, 0) // q:y1 // q, x0 // q:x1 // q] = True
        safe = open_ & ~ndi.maximum_filter(spikes, (2 * (17 // q) + 1, 2 * (11 // q) + 1))
        before, _ = ndi.label(open_)
        after, _ = ndi.label(safe)
        for area in range(1, before.max() + 1):
            parts = np.bincount(after[(before == area) & safe])
            big = [p for p in parts[1:] if p > 40]
            assert len(big) <= 1, (self.name, 'spikes cut the way in area', area, big,
                                   [tuple(np.argwhere(after == i)[0][::-1] * q // T) for i in np.nonzero(parts > 40)[0] if i])

    def save(self, x, y):
        self.keep.append((x - 1, x + 1))
        self.node('Save', 'Area2D', 'SavePoints', {'position': v(x * T + 8, self.floor(x, y) * T)}, 'save')

    def breath(self, x, y): self.node('Breath', 'Area2D', 'BreathHoles', {'position': v(x * T, y * T)}, 'breath')

    def enemy(self, kind, x, y):
        if kind in ('Crab', 'Boar'): y = self.floor(x, y) - (0.45 if kind == 'Crab' else 0.65)
        elif kind in MONSTERS and MONSTERS[kind][5] in ('walk', 'still'):
            row, y = int(y), self.stand(kind, x, int(y))
            self.standing.append((len(self.nodes), kind, x, row))
        self.node(kind, None, 'Enemies', {'position': v(x * T + 8, y * T)}, scene=kind)

    def stand(self, kind, x, row):
        """Height of the middle of a monster that stands on the ground at or under this row."""
        while self.solid(x, row): row -= 1
        return self.floor(x, row) - (MONSTERS[kind][2][1] / 2 + 1) / T

    def settle(self):
        """The ground may have been raised after a monster was put on it."""
        for i, kind, x, row in self.standing:
            self.nodes[i] = re.sub(r'position = Vector2\(.*?\)', f'position = {v(x * T + 8, self.stand(kind, x, row) * T)}', self.nodes[i])

    def shells(self, x, y, n=1, step=1.5):
        for i in range(n): self.reward('Shell', x + i * step, y)

    def reward(self, kind, x, y, **props):
        assert not self.solid(int(x), int(y // 1)), (self.name, kind, 'is inside rock', x, y)
        n = self.node(kind, None, 'Rewards', {'position': v(x * T + 8, y * T), **props}, scene=kind)
        if kind != 'Shell': self.chest(n, 'GrandChest' if kind.endswith('Orb') else 'Chest', x, y)
        return n

    def chest(self, contents, kind, x, y):
        """The chest that holds the reward node `contents`, on the floor under it. Leans away from a wall or a drop beside it."""
        def side_ok(i, f, s):
            j = i + s
            return (not self.solid(j, f - 1) and not self.solid(j, f - 2) and (f > 3 or self.solid(j, f))
                    and not any(a < j * T + 14 and b > j * T + 2 and c < f * T and d > f * T - 24 for a, c, b, d in self.hazards))
        def fits(i, f): return not self.solid(i, f - 1) and not self.solid(i, f - 2) and (side_ok(i, f, 1) or side_ok(i, f, -1))
        x, y = int(x), int(y)
        spots = [(x, self.floor(x, y))] + [(x + s * d, self.floor(x + s * d, y - 3)) for d in range(1, 7) for s in (-1, 1) if not self.solid(x + s * d, y - 3)]
        x, f = next((p for p in spots if fits(*p)), spots[0]); room = 6 if kind == 'GrandChest' else 3
        bad = [self.solid(x + s, f - 1) or not self.solid(x + s, f) for s in (-1, 1)]
        self.keep.append((x - 1, x + 1))
        self.node(kind, None, 'Rewards', {'position': v(x * T + 8 + room * (bad[0] - bad[1]), f * T), 'Contents': f'NodePath("../{contents}")'},
                  scene=kind, paths=('Contents',))

    def picture(self, reward, name):
        self.nodes.append(f'[node name="Visual" parent="Rewards/{reward}" index="0"]\ntexture = ' + self.ext('Texture2D', f'res://assets/items/{name}.png') + '\n')

    def charm(self, name, label, x, y):
        """name = node under Player/Charms. Charms must never change how the player moves; only abilities open zones."""
        n = self.reward('Charm', x, y, CharmName=f'&"{name}"')
        self.picture(n, f'charm_{name}')

    def npc(self, name, x, y, lines, scene):
        self.keep.append((x - 2, x + 2))
        self.node(name, None, 'Npcs', {'position': v(x * T + 8, self.floor(x, y) * T),
                      'Lines': 'PackedStringArray(' + ', '.join(f'"{t}"' for t in lines) + ')'}, scene=scene)

    def passage(self, gid, target, way, outward, x, y, w, h, arrive, label):
        """x, y, w, h: the touch area in tiles. arrive: where the player stands after coming in, in tiles from its middle."""
        n = self.node('Passage_' + gid.replace('-', '_'), 'Area2D', 'Gates', {'position': v((x + w / 2) * T, (y + h / 2) * T), 'PassageId': f'"{gid}"',
                      'TargetId': f'"{target}"', 'Way': way, 'Outward': v(*outward), 'Size': v(w * T, h * T),
                      'ArrivalOffset': v(arrive[0] * T, arrive[1] * T)}, 'passage')
        self.node('Mark', 'Node2D', f'Gates/{n}', {'position': v(0, h * T / 2), 'Size': v(w * T, h * T), 'Color': 'Color(0.75, 0.5, 1, 0.45)',
                  'Label': f'"{label}"'}, 'box')

    def hidden(self, x0, x1, y0, y1):
        self.node('HiddenPassage', 'StaticBody2D', 'Secrets', {'position': v(x0 * T, y0 * T), 'z_index': 1,
                  'Size': v((x1 - x0 + 1) * T, (y1 - y0 + 1) * T), 'Texture': self.ext('Texture2D', f'res://assets/tiles/{self.ground}.png'),
                  'TextureRegion': f'Rect2(0, {self.sea[0] * 384 + 128}, 512, 256)'}, 'hidden')

    def boss_fight(self, scene, x, y, w, h):
        """A finished boss: a 30 tile wide arena in the middle of the room, shut by its own doors."""
        left = x + w / 2 - 15
        d = [self.node('Door', 'StaticBody2D', 'Boss', {'position': v(dx * T, y * T), 'Size': v(T, h * T)}, 'door') for dx in (left - 1, left + 30)]
        room = self.node('BossRoom', 'Area2D', 'Boss', {'position': v((left + 2) * T, y * T), 'Size': v(26 * T, h * T),
                         'Doors': '[' + ', '.join(f'NodePath("../{n}")' for n in d) + ']'}, 'boss', paths=('Doors',))
        boss = self.ext('PackedScene', f'res://scenes/boss/{scene}.tscn')
        self.nodes.append(f'[node name="{scene}" parent="Boss" node_paths=PackedStringArray("Room") instance={boss}]\n'
                          f'position = {v((x + w / 2) * T, (y + h) * T)}\nRoom = NodePath("../{room}")\n')

    def boss_room(self, doors, x, y, w, h):
        """doors: (x, y, height) of each doorway in tiles."""
        d = [self.node('Door', 'StaticBody2D', 'Boss', {'position': v(dx * T, dy * T), 'Size': v(T, dh * T)}, 'door') for dx, dy, dh in doors]
        self.node('BossRoom', 'Area2D', 'Boss', {'position': v(x * T, y * T), 'Size': v(w * T, h * T),
                  'Doors': '[' + ', '.join(f'NodePath("../{n}")' for n in d) + ']'}, 'boss', paths=('Doors',))
        self.node('BossPlace', 'Node2D', 'Boss', {'position': v((x + w / 2) * T, (y + h) * T), 'Size': v(64, 64), 'Color': 'Color(0.9, 0.25, 0.4, 0.4)',
                  'Label': '"보스 자리"', 'LabelHeight': 9}, 'box')

    def current(self, x0, x1, y0, y1, flow):
        self.node('Current', 'Area2D', 'Secrets', {'position': v(x0 * T, y0 * T), 'Size': v((x1 - x0 + 1) * T, (y1 - y0 + 1) * T), 'Flow': v(*flow)}, 'current')

    def barrier(self, x0, x1, y0, y1, ability, look):
        self.node('Barrier', 'StaticBody2D', 'Secrets', {'position': v(x0 * T, y0 * T), 'Size': v((x1 - x0 + 1) * T, (y1 - y0 + 1) * T),
                  'AbilityName': f'&"{ability}"', 'Look': look}, 'barrier')

    def shot_door(self, x0, x1, y0, y1, sx, sy):
        """A closed door and the switch on the ceiling (sx, sy = the empty tile right under it) that opens it."""
        d = self.node('ShotDoor', 'StaticBody2D', 'Secrets', {'position': v(x0 * T, y0 * T), 'Size': v((x1 - x0 + 1) * T, (y1 - y0 + 1) * T),
                      'Closed': 'true', 'DoorColor': 'Color(0.45, 0.75, 0.95, 1)'}, 'door')
        self.node('Switch', 'Area2D', 'Secrets', {'position': v(sx * T + 8, sy * T + 6), 'Target': f'NodePath("../{d}")'}, 'switch', paths=('Target',))

    def cracked(self, x0, x1, y0, y1):
        self.node('CrackedFloor', 'StaticBody2D', 'Secrets', {'position': v(x0 * T, y0 * T), 'Size': v((x1 - x0 + 1) * T, (y1 - y0 + 1) * T)}, 'cracked')

    def orb(self, name, label, text, x, y):
        n = self.reward('AbilityOrb', x, y, AbilityName=f'&"{name}"', Title=f'"{label}"', Description=f'"{text}"')
        self.picture(n, f'ability_{name}')

    # ---- tiles ----
    def tile_layers(self):
        g = self.g
        pad = np.pad(g, 1, constant_values=True)
        pad[0, 1:-1] = g[0]
        depth = ndi.distance_transform_cdt(np.pad(g, 6, mode='edge'), 'chessboard')[6:-6, 6:-6]
        ground, over, sides, unders = [], [], [], []
        flip = 1 << 12                           # TileSetAtlasSource.TRANSFORM_FLIP_H
        for r in range(g.shape[0]):
            for x in range(self.w):
                if not g[r, x]: continue
                y = r + self.top
                up = 0
                while up < 2 and pad[r + 1 - up - 1, x + 1] and r - up - 1 >= 0: up += 1
                # how the surface looks is decided by where the surface is, the inside by its own row
                kind = (self.land if y - up <= 1 and y <= 3 else self.sea)[0]
                row = kind * 6
                ground.append((x, y, 0, x % 8, row + (up if up < 2 else 2 + y % 4), 0))
                # sides are covered by edge pictures; undersides too on sea blocks, and by an outline on land blocks
                shape = y % 4 + (4 if up == 0 else 0)
                if not pad[r + 1, x]: sides.append((x, y, 2, shape, kind, flip))
                if not pad[r + 1, x + 2]: sides.append((x + 1, y, 2, shape, kind, 0))
                bare = not pad[r + 2, x + 1]
                if bare and kind % 2: unders.append((x, y + 1, 2, 8 + x % 4, kind, 0))
                mask = 4 if bare and kind % 2 == 0 else 0
                if mask: over.append((x, y, 1, mask, 0, 0))
                elif depth[r, x] >= 3: over.append((x, y, 1, min(depth[r, x] - 3, 5), 1, 0))
        return ground, over, unders, sides

    def props(self):
        names = {'sea': (['rock_weed', 'rock_star', 'rock_spire', 'coral_mix', 'coral_fan'], 0.55),
                 'coral': (['coral_branch', 'coral_brain', 'coral_tube', 'coral_fan', 'coral_table', 'coral_mix', 'coral_stag',
                            'coral_anemone', 'rock_star', 'rock_spire', 'rock_weed'], 0.8)}
        names = names['sea' if self.sea[1] == 'sea' else 'coral']
        for r in range(1, self.g.shape[0]):
            y, x = r + self.top, 1
            if y < 5: continue
            while x < self.w - 3:
                flat = all(self.solid(x + i, y) and not self.solid(x + i, y - 1) and not self.solid(x + i, y - 2) for i in range(3))
                if flat and self.rng.random() < names[1] and not any(a - 2 <= x + 1 <= b + 2 for a, b in self.keep):
                    p = self.rng.choice(names[0])
                    s = self.rng.uniform(0.2, 0.27)
                    self.node('Prop', 'Sprite2D', 'Props', {'texture_filter': 2, 'position': v(x * T + 24, y * T + 2), 'scale': v(round(s, 3), round(s, 3)),
                              'texture': self.ext('Texture2D', f'res://assets/props/{p}.png'), 'centered': 'false', 'offset': PROP_OFFSET[p],
                              'flip_h': 'true' if self.rng.random() < 0.5 else 'false'})
                    x += self.rng.randint(4, 7)
                else: x += 1

    def write(self):
        self.settle()
        w, h = self.w * T, (self.bottom - self.top) * T
        body = self.nodes
        self.nodes = []
        sky = -self.top * T
        self.node('Area', 'Node2D', '.', {'position': v(0, self.top * T), 'Size': v(w, h), 'DisplayName': f'"{self.title}"',
                  'Ground': 'NodePath("../Ground")', **({'MapOpenFromStart': 'true'} if self.map_open else {})}, 'zone', paths=('Ground',))
        self.node('LandBackdrop', 'Node2D', '.', {'position': v(0, self.top * T), 'Size': v(w, sky),
                  'Texture': self.ext('Texture2D', f'res://assets/backgrounds/{self.land[2]}.png')}, 'backdrop')
        self.node('SeaBackdrop', 'Node2D', '.', {'position': v(0, 0), 'Size': v(w, self.bottom * T),
                  'Texture': self.ext('Texture2D', f'res://assets/backgrounds/{self.sea[2]}.png')}, 'backdrop')
        self.nodes.append('[node name="Props" type="Node2D" parent="."]\nz_index = -1\n' + (f'modulate = Color({self.props_tint})\n' if self.props_tint else ''))
        ts = self.ext('TileSet', f'res://scenes/zones/{self.tiles}.tres')
        for name, cells, shift in zip(('Ground', 'Shade', 'EdgesUnder', 'EdgesSide'), self.tile_layers(), (None, None, v(0, -T / 2), v(-T / 2, 0))):
            data = struct.pack('<H', 0) + b''.join(struct.pack('<hhHHHH', *c) for c in cells)
            self.node(name, 'TileMapLayer', '.', {'texture_filter': 2, **({'position': shift} if shift else {}), 'scale': 'Vector2(0.25, 0.25)',
                      'tile_map_data': f'PackedByteArray("{base64.b64encode(data).decode()}")', 'tile_set': ts})
        self.node('Water', 'Area2D', '.', {'position': v(0, 0), 'Size': v(w, self.bottom * T),
                  'WaterColor': f'Color({self.water_tint})', 'DrawOrder': -5}, 'water')
        for n in ('Spikes', 'BreathHoles', 'SavePoints', 'Secrets', 'Boss', 'Rewards', 'Enemies', 'Npcs', 'Gates'):
            self.nodes.append(f'[node name="{n}" type="Node2D" parent="."]\n')
        head = self.nodes
        self.nodes = []
        self.counts = {}
        self.props()
        nodes = head + self.nodes + body
        text = ['[gd_scene format=4]\n'] + [f'[ext_resource type="{k}" path="{p}" id="{i}"]' for p, (k, i) in self.res.items()]
        text += ['', f'[node name="{self.name}" type="Node2D"]\n'] + nodes
        (ROOT / f'scenes/zones/{self.name}.tscn').write_text('\n'.join(text))


def v(x, y): return f'Vector2({x:g}, {y:g})'


def prop_offsets():
    from PIL import Image
    return {p.stem: v(-Image.open(p).width / 2, -Image.open(p).height) for p in (ROOT / 'assets/props').glob('*.png')}


PROP_OFFSET = prop_offsets()
