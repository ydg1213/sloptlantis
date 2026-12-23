"""
Carves a zone out of rock from a small map of rooms (see build_world.py) and fills it: ledges, spikes, enemies, shells, air.
A map is drawn with letters, one letter per cell of CW x CH tiles; cells with the same letter form one room. Rows above '~' are
land, rows below are sea. Links are written 'A-B' (side by side) or 'A^B' (one above the other), with ':X' when ability X is needed:
F fountain jump, N sonar, D current dash, W wall climb, P pressure scale, T water shot, V poison resistance, M tail slam.
"""
import random
import re, subprocess, tempfile, os
import numpy as np
from scipy import ndimage as ndi
from zonekit import Zone, T, MONSTERS

CW, CH, TOP = 26, 15, 4
ABILITY = {'F': 'FountainJump', 'N': 'Sonar', 'D': 'CurrentDash', 'W': 'WallClimb', 'P': 'PressureScale', 'T': 'WaterShot',
           'V': 'PoisonResist', 'M': 'TailSlam'}
WALK, LEAP, CLIMB, FALL, SWIM, RUSH, SINK, RISE = range(8)
REACH = os.environ.get('REACH', '/tmp/lvl/reach')
# Rooms with a finished boss: (zone, room letter) -> scene in scenes/boss. Every other boss room stays an empty place.
BOSS_SCENES = {('Zone1', 'X'): 'BearBoss', ('Zone1', 'y'): 'SerpentBoss', ('Zone5', 'D'): 'FinalBoss',
               ('Zone2', 'Y'): 'CaptainBoss', ('Zone2', 'y'): 'CrabBoss', ('Zone3', 'Q'): 'LizardBoss', ('Zone3', 'm'): 'WormBoss',
               ('Zone4', 'B'): 'DancerBoss', ('Zone4', 'b'): 'KnightBoss'}
SHOT = 13                                       # how far (tiles) a switch may be from the shooter


class Room:
    def __init__(self, name, cells):
        self.name, self.cells = name, cells
        xs, ys = [c[0] for c in cells], [c[1] for c in cells]
        self.x0, self.x1 = min(xs) * CW, (max(xs) + 1) * CW - 1
        self.y0, self.y1 = min(ys) * CH, (max(ys) + 1) * CH - 1
        self.land = min(ys) < 0
        self.bay = self.land and max(ys) >= 0
        self.ix0, self.ix1 = self.x0 + 2, self.x1 - 2      # inside
        self.floor = self.y1 - 1                            # first solid row under the room
        self.plain = False                                  # True: no extra ledges or bumps


class Layout(Zone):
    def __init__(self, name, rows, land, sea, seed):
        up = rows.index('~')
        cells = {}
        for r, row in enumerate(rows):
            if row == '~': continue
            cy = r - up if r < up else r - up - 1
            for cx, k in enumerate(row.split()):
                if k != '.': cells.setdefault(k, []).append((cx, cy))
        cols = len(rows[0].split())
        super().__init__(name, cols * CW, -up * CH - TOP, (len(rows) - up - 1) * CH + 3, land, sea, seed)
        self.g[:] = True
        self.rooms = {k: Room(k, c) for k, c in cells.items()}
        for r in self.rooms.values():
            if r.land and not r.bay:
                w, h = (r.x1 - r.x0 + 1) // CW, (r.y1 - r.y0 + 1) // CH
                assert w * h == len(r.cells), (name, r.name, 'is not a rectangle')
        self.air = np.zeros_like(self.g)                    # must stay open
        self.openings = {k: [] for k in cells}              # (x, y) in the middle of each doorway
        self.ledges, self.starts, self.exits, self.items, self.blocks, self.bosses = [], [], [], [], [], []
        self.saves = []
        self.links, self.holes = [], []
        self.arenas = []                                 # boss fights, in tiles
        for r in self.rooms.values(): self.carve(r)

    # ---- rock ----
    def carve(self, r):
        for cx, cy in r.cells:
            x0, y0 = cx * CW, cy * CH
            same = lambda dx, dy: (cx + dx, cy + dy) in r.cells
            left, right = x0 + (0 if same(-1, 0) else 2), x0 + CW - 1 - (0 if same(1, 0) else 2)
            up = y0 + (0 if same(0, -1) else 1 if cy < 0 else 2)
            down = y0 + CH - 1 - (0 if same(0, 1) else 2 if cy < 0 else 1)
            self.dig(left, right, up, down)

    def open(self, x0, x1, y0, y1):
        self.dig(x0, x1, y0, y1)
        self.air[y0 - self.top:y1 - self.top + 1, x0:x1 + 1] = True

    def is_air(self, x0, x1, y0, y1): return bool(self.air[y0 - self.top:y1 - self.top + 1, x0:x1 + 1].any())

    def ledge(self, x0, x1, y):
        if not self.is_air(x0, x1, y, y): self.fill(x0, x1, y, y); self.ledges.append((x0, x1, y))

    def stairs(self, r, x, row, away, first=0, width=5):
        """Ledges in room r that lead from its floor up to something at height `row` near column x."""
        rise = r.floor - row
        n = -(-rise // 3)
        for i in range(1, n):
            y = row + round(i * rise / n)
            off = first + (0 if i % 2 else width + 2)
            a = x + away * off
            b = a + away * (width - 1)
            a, b = min(a, b), max(a, b)
            if a < r.ix0: a, b = r.ix0, r.ix0 + width - 1
            if b > r.ix1: a, b = r.ix1 - width + 1, r.ix1
            self.ledge(a, b, y)

    # ---- doorways ----
    def link(self, text):
        path, _, need = text.partition(':')
        side = '^' in path
        a, b = (self.rooms[k] for k in path.replace('^', '-').split('-'))
        self.links.append((a.name, b.name, need))
        self.near = a.name                                  # the first letter is the side the player comes from
        if side:
            if (a.y0 > b.y0 and a.y0 > b.y1) or not any((x, y + 1) in b.cells for x, y in a.cells): a, b = b, a
            spots = [(x, y) for x, y in a.cells if (x, y + 1) in b.cells]
            assert spots, (self.name, text, 'are not neighbours')
            (self.down_land if a.land and b.land else self.down_sea)(a, b, need, spots)
        else:
            if not any((x + 1, y) in b.cells for x, y in a.cells): a, b = b, a
            spots = [(x, y) for x, y in a.cells if (x + 1, y) in b.cells]
            assert spots, (self.name, text, 'are not neighbours')
            (self.side_land if min(y for _, y in spots) < 0 else self.side_sea)(a, b, need, spots)

    def side_land(self, a, b, need, spots):
        spots = [s for s in spots if s[1] < 0]
        floors = [r.floor if not r.bay else -2 for r in (a, b)]
        f = min(floors)
        assert any(s[1] * CH <= f < (s[1] + 1) * CH for s in spots), (self.name, a.name, b.name, 'floors do not meet')
        x = (spots[0][0] + 1) * CW                          # first column of b
        for r in (a, b):
            r_f = r.floor
            if r.bay or r_f == f: continue
            away = -1 if r is a else 1
            edge = r.ix1 if r is a else r.ix0
            if need == 'F':
                assert r_f - f >= 8
                self.stairs(r, edge, f + 8, away, 1); self.ledge(*sorted((edge + away * 1, edge + away * 5)), f + 8); r.plain = True
            elif need == 'W': assert r_f - f >= 15; r.plain = True
            else: self.stairs(r, edge, f, away, 2)
        self.open(x - 2, x + 1, f - 4, f - 1)
        self.air[f - 4 - self.top:f - self.top, x - 4:x + 4] = True
        self.openings[a.name].append((x - 3, f - 1)); self.openings[b.name].append((x + 2, f - 1))
        self.holes.append((x - 2, x + 1, f - 4, f - 1))
        self.block(need, x - 2, x + 1, f - 4, f - 1, a, b, side=True)

    def side_sea(self, a, b, need, spots):
        spots = [s for s in spots if s[1] >= 0]
        cx, cy = self.rng.choice(spots)
        x = (cx + 1) * CW
        y = cy * CH + self.rng.randint(4, 8)
        self.open(x - 2, x + 1, y, y + 3)
        self.air[y - self.top:y + 4 - self.top, x - 5:x + 5] = True
        self.openings[a.name].append((x - 3, y + 2)); self.openings[b.name].append((x + 2, y + 2))
        self.holes.append((x - 2, x + 1, y, y + 3))
        self.block(need, x - 2, x + 1, y, y + 3, a, b, side=True)

    def down_land(self, a, b, need, spots):
        f = a.floor
        lo = max(a.ix0, b.ix0, min(s[0] for s in spots) * CW + 2)
        hi = min(a.ix1, b.ix1, (max(s[0] for s in spots) + 1) * CW - 3) - 3
        left = self.rng.random() < 0.5
        if need == 'W':
            sides = [s for s in (b.ix0, b.ix1 - 3) if lo <= s <= hi]
            assert sides, (self.name, a.name, b.name, 'no wall under the hole')
            h = self.rng.choice(sides); b.plain = True
        else:
            for _ in range(60):                             # keep clear of the other doorways of the upper room
                h = self.rng.randint(lo + (0 if lo > a.ix0 else 4), hi - (0 if hi + 3 < a.ix1 else 4))
                if all(abs(h + 1 - ox) > 7 for ox, oy in self.openings[a.name] + self.openings[b.name] if abs(oy - f) < 8): break
        self.open(h, h + 3, f, f + 2)
        self.air[f + 3 - self.top:f + 5 - self.top, h:h + 4] = True
        self.air[f - 4 - self.top:f - self.top, h - 1:h + 5] = True
        away = -1 if h + 2 > (b.ix0 + b.ix1) / 2 else 1
        base = h + 1 if away < 0 else h + 2
        if need == 'F':
            self.stairs(b, base, f + 8, away, -1); self.fill(*sorted((base - away, base + away * 4)), f + 8, f + 8); b.plain = True
        elif need != 'W':
            y = f + 3
            x0, x1 = (h - 3, h + 1) if away < 0 else (h + 2, h + 6)
            self.fill(max(x0, b.ix0 - 1), min(x1, b.ix1 + 1), y, y); self.ledges.append((x0, x1, y))
            rise = b.floor - y
            n = -(-rise // 3)
            for i in range(1, n):                           # zigzag under the hole
                ly = y + round(i * rise / n)
                lx = (x1 + 2 if away < 0 else x0 - 2 - 4) if i % 2 else (x0 if away < 0 else x1 - 4)
                lx = min(max(lx, b.ix0), b.ix1 - 4)
                self.fill(lx, lx + 4, ly, ly); self.ledges.append((lx, lx + 4, ly))
        self.openings[a.name].append((h + 1, f - 1)); self.openings[b.name].append((h + 1, f + 5))
        self.holes.append((h, h + 3, f, f + 2))
        self.block(need, h, h + 3, f, f + 2, a, b, side=False)

    def down_sea(self, a, b, need, spots):
        cx, cy = self.rng.choice(spots)
        x = cx * CW + self.rng.randint(4, CW - 9)
        y0 = cy * CH + CH - (2 if cy < 0 else 1)
        y1 = (cy + 1) * CH + 1
        if a.bay or cy >= 0: y0 = cy * CH + CH - 1
        self.open(x, x + 4, y0, y1)
        self.air[y0 - 4 - self.top:y1 + 5 - self.top, x - 1:x + 6] = True
        self.openings[a.name].append((x + 2, y0 - 2)); self.openings[b.name].append((x + 2, y1 + 2))
        self.holes.append((x, x + 4, y0, y1))
        self.block(need, x, x + 4, y0, y1, a, b, side=False)

    def block(self, need, x0, x1, y0, y1, a, b, side):
        """What closes a doorway until the ability is there."""
        if need in ('', 'F', 'W'): return
        spots = []
        if need == 'N': self.hidden(x0, x1, y0, y1)
        elif need == 'D':                                   # flows out towards the side the player comes from
            s = -1 if self.near == a.name else 1
            self.current(x0, x1, y0, y1, (260 * s, 0) if side else (0, 260 * s))
        elif need in 'PV': self.barrier(x0, x1, y0, y1, ABILITY[need], 0 if need == 'P' else 1)
        elif need == 'M': self.cracked(x0, x1, y0, y0); y1 = y0; spots = [(x, y0 - 1) for x in range(x0, x1 + 1)]
        elif need == 'T':
            spots = self.switch(x0, x1, y0, y1, a, b, side)
        self.blocks.append((need, (x0, x1, y0, y1), spots))

    def switch(self, x0, x1, y0, y1, a, b, side, near=None):
        """Hangs a switch from the ceiling of the near room, where a shot straight up from below hits it."""
        r = self.rooms[near or self.near]
        dx = -1 if (x0 + x1) / 2 > (r.x0 + r.x1) / 2 else 1
        if side: sx = (x0 if dx < 0 else x1) + dx * 6
        else: sx = min(max((x0 - 6 if dx < 0 else x1 + 6), r.ix0 + 2), r.ix1 - 2)
        y = (y0 + y1) // 2 if side else (y0 - 3 if r is a else y1 + 4)
        while not self.solid(sx, y - 1): y -= 1
        self.shot_door(x0 + (1 if side else 0), x1 - (1 if side else 0), y0, y1, sx, y)
        self.air[y - self.top:y + SHOT - self.top, sx - 1:sx + 2] |= ~self.g[y - self.top:y + SHOT - self.top, sx - 1:sx + 2]
        r.plain = True
        spots = []
        for d in range(1, SHOT):
            if self.solid(sx, y + d): break
            spots.append((sx, y + d))
        return spots

    # ---- ways to other zones ----
    def way(self, gid, target, room, side, way, label, need=''):
        r = self.rooms[room]
        r_open = self.openings[room]
        if side in ('left', 'right'):
            s = 1 if side == 'left' else -1
            col = (lambda i: i) if side == 'left' else (lambda i: self.w - 1 - i)
            assert (r.x0 == 0) if side == 'left' else (r.x1 == self.w - 1), (self.name, room, 'is not at the edge')
            y1 = r.floor - 1 if r.land else r.y0 + 9
            y0 = y1 - 3
            top, bottom = (y1 - 7, r.floor) if r.land else (r.y0 + 2, r.y0 + CH - 2)
            self.fill(*sorted((col(0), col(6))), top, bottom)
            self.open(*sorted((col(0), col(9))), y0, y1)
            x = min(col(0), col(1))
            block = (*sorted((col(3), col(6))), y0, y1)
            arrive = (s * 9.5, (y1 + 1 - 0.75) - (y0 + 2) if r.land else 0)
            self.passage(gid, target, way, (-s, 0), x, y0, 2, 4, arrive, label)
            area = (x, y0, x + 2, y1 + 1)
            r_open.append((col(8), y1))
            if need == 'D': self.current(*block, (s * 260, 0))
            elif need == 'N': self.hidden(*block)
            elif need in ('P', 'V'): self.barrier(*block, ABILITY[need], 0 if need == 'P' else 1)
            spots = []
            if need == 'T':
                spots = self.switch(*block, r, r, True, room)
            if need: self.blocks.append((need, block, spots))
            self.start(gid, x + 1 + arrive[0], y0 + 2 + arrive[1])
        elif side == 'up':
            lid = r.y0 if r.land else 0
            wall = need == 'W'
            x = r.ix0 if wall else (r.ix0 + r.ix1) // 2 - 2
            if r.land:
                self.open(x, x + 4, lid - 3, lid)
                gy, gh = lid - 2, 2
                step = {'': 4, 'F': 9}.get(need)
                if step:
                    row = lid + 1 + step
                    away = 1
                    self.stairs(r, x + 1, row, away, 0); self.fill(x, x + 5, row, row); self.ledges.append((x, x + 5, row))
                    if need: r.plain = True
                else: r.plain = True
                self.air[lid + 1 - self.top:lid + 5 - self.top, x:x + 5] = True
                arrive = (0, 5.2)
            else:
                self.open(x, x + 4, 0, 1); gy, gh, arrive = 0, 1.5, (0, 4)
            self.passage(gid, target, way, (0, -1), x, gy, 5, gh, arrive, label)
            area = (x, gy, x + 5, gy + gh)
            r_open.append((x + 2, r.y0 + 4))
            self.start(gid, x + 2.5 + arrive[0], gy + gh / 2 + arrive[1])
        else:
            if r.land:
                x = (r.ix0 + r.ix1) // 2 - 2
                f = r.floor
                self.open(x, x + 4, f, f + 2)
                self.air[f - 5 - self.top:f - self.top, x - 5:x + 10] = True
                gy, arrive = f + 1, (5.5, -2 - 0.75)
                if need == 'M': self.cracked(x, x + 4, f, f); self.blocks.append((need, (x, x + 4, f, f), [(i, f - 1) for i in range(x, x + 5)]))
            else:
                x = (r.ix0 + r.ix1) // 2 - 2
                bed = r.y1
                self.fill(x - 3, x + 7, bed - 4, bed - 1)
                self.open(x, x + 4, bed - 4, bed + 2)
                self.air[bed - 8 - self.top:bed - 4 - self.top, x - 3:x + 8] = True
                if need: self.barrier(x, x + 4, bed - 4, bed - 1, ABILITY[need], 0); self.blocks.append((need, (x, x + 4, bed - 4, bed - 1), []))
                gy, arrive = bed + 1, (0, -8.5)
            self.passage(gid, target, way, (0, 1), x, gy, 5, 2, arrive, label)
            area = (x, gy, x + 5, gy + 2)
            r_open.append((x + 2, (r.floor - 1) if r.land else r.y1 - 5))
            self.start(gid, x + 2.5 + arrive[0], gy + 1 + arrive[1])
        self.exits.append((gid, area))

    def start(self, gid, x, y):
        self.starts.append((gid, x, y))
        self.keep.append((int(x) - 3, int(x) + 3))

    # ---- filling the rooms ----
    def flat(self, r, n, clear=4, tries=80, gap=3):
        """Leftmost column of a flat stretch of n floor tiles in a land room with nothing on it."""
        for _ in range(tries):
            if r.ix1 - n - 1 <= r.ix0 + 1: return None
            x = self.rng.randint(r.ix0 + 1, r.ix1 - n)
            f = r.floor
            if all(self.solid(i, f) and not any(self.solid(i, f - k) for k in range(1, clear + 1)) for i in range(x, x + n)) \
                    and not self.is_air(x, x + n - 1, f - 1, f - 1) and not any(a - gap <= i <= b + gap for a, b in self.busy(r) for i in (x, x + n - 1, x + n // 2)):
                return x

    def busy(self, r): return self.taken.setdefault(r.name, [])

    # three kinds each: a list of another length would change every drawing (SEEDS in build_world.py)
    walkers, swimmers = ('Crab', 'Crab', 'Boar'), ('Fish', 'Fish', 'Eel')

    def fliers(self, kinds, bosses, per_cell=0.7):
        """Monsters in the open air of the land rooms, away from doorways, save points and items."""
        rng = random.Random(f'{self.name} fliers')          # leaves the drawing of the rooms alone
        for r in self.rooms.values():
            if not r.land or r.name in bosses: continue
            for cx, cy in r.cells:
                if cy >= 0 or rng.random() > per_cell: continue
                for _ in range(40):
                    x, y = rng.randint(cx * CW + 4, cx * CW + CW - 5), rng.randint(max(cy * CH + 3, r.y0 + 3), min(cy * CH + CH - 5, -5))
                    if self.g[y - 2 - self.top:y + 3 - self.top, x - 3:x + 4].any(): continue
                    if any(abs(x - a) + abs(y - b) < 14 for a, b in [s[1:] for s in self.starts] + self.saves + self.openings[r.name]): continue
                    if any(abs(x - i[1]) + abs(y - i[2]) < 6 for i in self.items): continue
                    self.enemy(rng.choice(kinds), x, y)
                    break

    def quiet_places(self):
        """Takes away monsters that would reach the player at a save point or right after coming into the zone."""
        spots = [(x + .5, y) for x, y in self.saves] + [(x, y) for _, x, y in self.starts]
        def seen(a, b):
            n = int(max(abs(a[0] - b[0]), abs(a[1] - b[1])) * 2) + 1
            return not any(self.solid(int(a[0] + (b[0] - a[0]) * i / n), int((a[1] + (b[1] - a[1]) * i / n) // 1)) for i in range(n + 1))
        gone = 0
        for i, text in enumerate(self.nodes):
            m = re.match(r'\[node name="([A-Za-z]+)\d*" parent="Enemies".*?position = Vector2\((.*?), (.*?)\)', text, re.S)
            if not m or m[1] not in MONSTERS: continue
            x, y = float(m[2]) / T, float(m[3]) / T
            _, _, _, _, _, move, _, brain, how, extra = MONSTERS[m[1]]
            sight = max(how.get('LungeRadius', 120 if brain == 'LungeBrain' else 0), how.get('ChaseRadius', 0), how.get('SightRadius', 130 if brain == 'ChargeBrain' else 0),
                        170 if 'shoot' in extra else 0, 40) / T + 1
            roam = (0 if move == 'still' else how.get('Range', 80 if move == 'walk' else 70)) / T
            if any(abs(x + k * roam - a) ** 2 + (y - b) ** 2 < sight ** 2 and seen((x, y), (x + k * roam, y)) and seen((x + k * roam, y), (a, b - .3))
                   for a, b in spots for k in (-1, -.5, 0, .5, 1)):
                self.nodes[i] = ''; gone += 1
        print(f'    {self.name}: {gone} monsters taken away from save points and entrances')

    def finish(self, saves, bosses, merchant, items, calm=()):
        self.taken = {}
        for name in bosses:
            r = self.rooms[name]; r.plain = True
            y0, y1 = r.y0 + (1 if r.land else 2), (r.floor if r.land else r.y1) - 1
            doors = [(x0 + 1, a, b - a + 1) for x0, x1, a, b in self.holes if (x0 + 2 in (r.x0, r.x1 + 1)) and y0 <= a <= y1]
            assert len(doors) == 2, (self.name, name, 'needs two side doors', doors)
            fight = BOSS_SCENES.get((self.name, name))
            if fight:
                self.boss_fight(fight, r.x0 + 6, y0, r.x1 - r.x0 - 11, y1 - y0 + 1)
                mid = int(r.x0 + 6 + (r.x1 - r.x0 - 11) / 2); self.arenas.append((mid - 16, y0, mid + 16, y1 + 1))
            else: self.boss_room(doors, r.x0 + 6, y0, r.x1 - r.x0 - 11, y1 - y0 + 1)
        for r in self.rooms.values():                       # objects that need a quiet flat place first
            n = saves.count(r.name)
            if n: self.put_save(r)
        r = self.rooms[merchant]
        x = self.flat(r, 5)
        assert x is not None, 'no place for the merchant'
        self.npc('MapMerchant', x + 2, r.floor - 1, ['지도는 줬잖아. {map} 키로 펴 봐.', '이 아래는 더 깊다더라. 난 안 가.'], 'MapMerchant')
        self.busy(r).append((x - 1, x + 6))
        for r in self.rooms.values():
            if not r.land: self.reef(r, r.name in bosses)
            elif r.bay: self.bay(r)
            else: self.cave(r, r.name in bosses)
        for name, kind in items: self.put_item(self.rooms[name], kind)

    def put_save(self, r):
        if r.land and not r.bay:
            x = self.flat(r, 5)
            assert x is not None, (self.name, r.name, 'no place for a save point')
            x += 2; y = r.floor - 1
            self.busy(r).append((x - 3, x + 3))
        else:                                               # a shelf in the sea
            for _ in range(200):
                cx, cy = self.rng.choice([c for c in r.cells if c[1] >= 0 and (c[0], c[1] + 1) not in r.cells])
                x = cx * CW + self.rng.randint(5, CW - 6)
                y = cy * CH + CH - 2
                if not self.is_air(x - 2, x + 2, y - 3, y) and all(self.solid(i, y + 1) for i in range(x - 2, x + 3)): break
            else: raise AssertionError((self.name, r.name, 'no place for a save point'))
            self.air[y - 5 - self.top:y + 1 - self.top, x - 3:x + 4] = True
        self.saves.append((x, y))
        self.keep.append((x - 1, x + 1))
        self.node('Save', 'Area2D', 'SavePoints', {'position': f'Vector2({x * T + 8}, {(y + 1) * T})'}, 'save')

    def cave(self, r, boss):
        rng = self.rng
        cells = len(r.cells)
        if not r.plain:
            for right in (False, True):                     # uneven walls
                y = r.y0 + 2
                while y < r.floor - 2:
                    n = rng.randint(2, 4)
                    x = r.ix1 + 1 if right else r.ix0 - 1
                    if rng.random() < 0.5 and y + n < r.floor and not self.is_air(x - 1, x + 1, y - 1, y + n): self.dig(x, x, y, y + n - 1)
                    y += n
            for _ in range(cells + 1):                      # hills, up to three steps high
                n = rng.randint(6, 13)
                x = self.flat(r, n, 6)
                if x is None: continue
                self.busy(r).append((x, x + n - 1))
                a, b = x, x + n - 1
                for k in range(1, rng.randint(1, 3) + 1):
                    if b - a < 2 or any(self.solid(i, r.floor - k - q) for i in range(a, b + 1) for q in range(4)): break
                    self.fill(a, b, r.floor - k, r.floor - k)
                    a += rng.randint(1, 3); b -= rng.randint(1, 3)
            for _ in range(cells * 5):                      # floating ledges
                n = rng.randint(3, 6)
                x = rng.randint(r.ix0, r.ix1 - n)
                y = rng.randint(max(r.y0 + 5, r.floor - 22), r.floor - 4)
                box = (x - 2, x + n + 1, y - 3, y + 3)
                if box[0] < r.x0 or box[1] > r.x1 or self.g[box[2] - self.top:box[3] - self.top + 1, box[0]:box[1] + 1].any(): continue
                if self.is_air(x - 1, x + n, y - 1, y + 2): continue
                self.ledge(x, x + n - 1, y)
                k = rng.random()
                if k < 0.25 and n >= 4: self.under(x + 1, x + n - 2, y)
                elif k < 0.5: self.shells(x, y - 1, min(3, n // 2 + 1))
            x = r.ix0                                       # uneven ceiling
            while x < r.ix1:
                n, h = rng.randint(3, 6), rng.randint(0, 2)
                for i in range(x, min(x + n, r.ix1 + 1)):
                    for k in range(h):
                        y = r.y0 + 1 + k
                        if self.is_air(i - 1, i + 1, y, y + 3) or any(self.solid(i + d, y + q) for q in (1, 2, 3) for d in (-1, 0, 1)): break
                        self.fill(i, i, y, y)
                x += n
        if boss: return
        for _ in range(cells):
            n = rng.choice((2, 2, 3))
            x = self.flat(r, n + 6, 5)
            if x is not None and rng.random() < 0.75: self.spikes(x + 3, x + n + 2, r.floor - 1); self.busy(r).append((x + 1, x + n + 4))
        for _ in range(1 + cells):
            x = self.flat(r, 7, 3, gap=2)
            if x is None: continue
            self.enemy(rng.choice(self.walkers), x + 3, r.floor - 1)
            self.busy(r).append((x + 1, x + 5))

    def bay(self, r):
        rng = self.rng
        x = r.ix0 + 4
        while x < r.ix1 - 6:                                # stepping stones over the water
            n = rng.randint(3, 5)
            y = rng.randint(-4, -2)
            if not self.is_air(x, x + n - 1, y, y): self.ledge(x, x + n - 1, y); self.shells(x, y - 1, 2)
            x += n + rng.randint(3, 4)
        self.reef(r, False)

    def reef(self, r, boss):
        rng = self.rng
        cells = [c for c in r.cells if c[1] >= 0]
        for cx, cy in cells:
            x0, y0 = cx * CW, cy * CH
            for up in (True, False):                        # uneven bed and ceiling
                if (cx, cy + (1 if up else -1)) in r.cells or (not up and cy == 0 and r.bay): continue
                row = y0 + CH - 2 if up else y0 + 2
                x = x0 + 2
                while x < x0 + CW - 2:
                    n, h = rng.randint(3, 6), rng.randint(0, 1 if boss else 3)
                    for i in range(x, min(x + n, x0 + CW - 2)):
                        for k in range(h):
                            y = row - k if up else row + k
                            if not self.is_air(i, i, y, y) and self.solid(i, y + (1 if up else -1)): self.fill(i, i, y, y)
                    x += n
            if boss: continue
            for _ in range(5):                              # rocks in the open water
                w, h = rng.randint(3, 8), rng.randint(2, 4)
                x, y = rng.randint(x0 + 2, x0 + CW - w - 2), rng.randint(y0 + 5, y0 + CH - h - 4)
                a, b = y - 3 - self.top, y + h + 3 - self.top
                if self.g[a:b, max(0, x - 3):x + w + 3].any() or self.is_air(x, x + w - 1, y, y + h - 1): continue
                self.fill(x, x + w - 1, y, y + h - 1)
                self.dig(x, x, y, y) if w > 4 else None
                pick = rng.random()
                if pick < 0.35 and w >= 4: self.under(x + 1, x + w - 2, y + h - 1)
                elif pick < 0.6 and h >= 3: self.wall(x + w - 1, y + 1, y + h - 1, True)
                elif pick < 0.85: self.shells(x + 1, y - 1.2, min(3, w // 2))
            for _ in range(2):
                n = rng.randint(2, 4)
                x = rng.randint(x0 + 3, x0 + CW - n - 3)
                y = y0 + CH - 4
                if (cx, cy + 1) in r.cells or self.is_air(x - 1, x + n, y - 3, y0 + CH - 1) or rng.random() < 0.35: continue
                if any(self.solid(i, y - k) for i in range(x, x + n) for k in range(4)): continue
                self.spikes(x, x + n - 1, y)
            for _ in range(rng.choice((1, 1, 2))):
                x, y = rng.randint(x0 + 4, x0 + CW - 5), rng.randint(y0 + 5, y0 + CH - 5)
                if self.g[y - 1 - self.top:y + 2 - self.top, x - 2:x + 3].any() or any(abs(x - s[1]) + abs(y - s[2]) < 12 for s in self.starts) \
                        or any(abs(x - s[0]) + abs(y - s[1]) < 9 for s in self.saves): continue
                self.enemy(rng.choice(self.swimmers), x, y)

    def put_item(self, r, kind):
        """In the corner that is farthest from every doorway."""
        best = None
        for x in range(r.ix0, r.ix1 + 1):
            for y in ([r.floor - 1, r.floor - 2] if r.land else [y for y in range(max(r.y0, 1), r.y1 + 1)]):
                if self.solid(x, y) or self.solid(x, y - 1) or not self.solid(x, y + 1) or not r.x0 < x < r.x1: continue
                if not r.land and (x // CW, y // CH) not in r.cells: continue
                if any(x0 - 20 < x * T + 8 < x1 + 20 and y0 - 30 < y * T < y1 + 30 for x0, y0, x1, y1 in self.hazards): continue
                d = min([abs(x - a) + abs(y - b) for a, b in self.openings[r.name]] + [abs(x - a) * 2 for a, b in self.saves if r.ix0 <= a <= r.ix1] + [99])
                if best is None or d > best[0]: best = (d, x, y)
        assert best, (self.name, r.name, 'no place for', kind)
        _, x, y = best
        self.items.append((kind, x, y - 0.3, r.name))
        self.place(kind, x, y - 0.3)
        self.keep.append((x - 1, x + 1))

    def place(self, kind, x, y): self.reward(kind, x, y)

    # ---- air in the sea ----
    def add_air(self, far=60):
        """Puts breath holes so that no place in the sea is more than `far` tiles of swimming away from air."""
        sea = ~self.g[-self.top:]
        surface = np.zeros_like(sea)
        surface[0] = sea[0] & ~self.g[-self.top - 1]
        air = np.argwhere(surface).tolist()
        holes = []
        body = sea.copy(); body[1:] &= sea[:-1]
        start = np.zeros_like(sea)
        for _, x, y in self.starts:
            if y > 0: start[int(y), int(x)] = True
        for x, y in air: start[x, y] = True
        area, _ = ndi.label(sea)
        while True:
            dist = np.full(sea.shape, 10 ** 6)
            front = np.zeros_like(sea)
            for y, x in air: front[y, x] = True; dist[y, x] = 0
            n = 0
            seen = front.copy()
            while front.any():
                n += 1
                front = ndi.binary_dilation(front) & sea & ~seen
                seen |= front; dist[front] = n
            d = np.where(sea, dist, 0)
            if d.max() <= far: return holes, d
            y, x = np.unravel_index(d.argmax(), d.shape)    # the farthest place, then the roomiest tile near it
            room = ndi.distance_transform_edt(sea)
            ys, xs = np.mgrid[:sea.shape[0], :sea.shape[1]]
            near = (abs(ys - y) + abs(xs - x) < 26) & sea & (area == area[y, x])
            for x0, y0, x1, y1 in self.hazards: near[max(0, y0 // T - 1):y1 // T + 2, max(0, x0 // T - 2):x1 // T + 3] = False
            for x0, y0, x1, y1 in self.arenas: near[max(0, y0):max(0, y1), x0:x1] = False   # a permanent hole would spoil the one-use air of a boss fight
            score = np.where(near, np.minimum(room, 3) + 0.001 * d.clip(0, 999), -1)
            y, x = np.unravel_index(score.argmax(), score.shape)
            holes.append((x, y)); air.append([y, x])
            self.breath(x + 0.5, y + 0.5)
            assert len(holes) < 80

    # ---- checks ----
    def reach(self, abilities, starts, generous, goals=()):
        grid = self.g.astype(np.uint8)
        for need, (x0, x1, y0, y1), spots in self.blocks:
            code = 1
            if need == 'D': code = self.flow_code(x0, x1, y0, y1)
            if need not in abilities['open'] and (need, x0, y0) not in abilities['open']: grid[y0 - self.top:y1 - self.top + 1, x0:x1 + 1] = code
        S = abilities['have']
        sp = [] if generous else [(a, b - self.top * T, c, d - self.top * T) for a, b, c, d in self.hazards]
        head = np.array([self.w, self.g.shape[0], self.top, int(generous), 'F' in S, 'W' in S, len(starts), len(sp), len(goals), 0], np.int32)
        px = lambda pts: np.array([(x * T, (y - self.top) * T) for x, y in pts], np.int32).tobytes()
        with tempfile.TemporaryDirectory() as d:
            with open(d + '/i', 'wb') as f:
                f.write(head.tobytes() + grid.tobytes() + px(starts) + np.array(sp, np.int32).reshape(-1, 4).tobytes() + px(goals))
            text = subprocess.run([REACH, d + '/i', d + '/o'], capture_output=True, text=True).stdout
            dx = 5 if generous else 4
            out = np.fromfile(d + '/o', np.uint8).reshape(self.g.shape[0] * T, self.w * T // dx)
        assert 'STATES' in text, text
        return out, dx, [l for l in text.splitlines() if not l.startswith('STATES')]

    def flow_code(self, x0, x1, y0, y1):
        flow = self.flows[(x0, y0)]
        return 10 if flow[0] > 0 else 11 if flow[0] < 0 else 12 if flow[1] < 0 else 13

    def current(self, x0, x1, y0, y1, flow):
        self.flows = {**getattr(self, 'flows', {}), (x0, y0): flow}
        super().current(x0, x1, y0, y1, flow)

    def explore(self, have, starts=None, generous=False, orbs=None, goals=()):
        """Plays the zone from `starts` with abilities `have`, picking up abilities on the way. Returns what was reached."""
        have = set(have)
        pts = [(x, y) for g, x, y in self.starts if starts is None or g in starts]
        opened = set()
        while True:
            passable = {k for k in have if k in 'DPV'}
            out, dx, notes = self.reach({'have': have, 'open': passable | opened}, pts, generous, goals)
            hit = lambda x0, y0, x1, y1: bool(out[max(0, int((y0 - self.top) * T)):int((y1 - self.top) * T) + 1, max(0, int(x0 * T) // dx):int(x1 * T) // dx + 1].any())
            got = {(k, r) for k, x, y, r in self.items if hit(x + 0.5 - 0.6, y - 0.9, x + 0.5 + 0.6, y + 0.6)}
            new = {o for o in ABILITY if any(k == o for k, _ in got)} - have
            more = set()
            for need, (x0, x1, y0, y1), spots in self.blocks:
                if need not in have or need in 'DPV' or (need, x0, y0) in opened: continue
                if need == 'N': ok = hit(x0 - 4, y0 - 4, x1 + 5, y1 + 5)
                else: ok = any(hit(x + 0.1, y, x + 0.9, y + 0.9) for x, y in spots)
                if ok: more.add((need, x0, y0))
            if not new and not more: break
            have |= new; opened |= more
        ways = {g for g, (x0, y0, x1, y1) in self.exits if hit(x0 - 0.2, y0 - 0.6, x1 + 0.2, y1 + 0.6)}
        return have, got, ways, notes, out
