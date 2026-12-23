"""
Draws every zone of the game, checks that it can be played as designed, and writes scenes/zones/Zone0..5.tscn.
Usage: g++ -O2 -o /tmp/lvl/reach reach.cpp && python3 -I build_world.py <project_dir> [--only 1,2] [--preview <dir>] [--tries N]
WARNING: it overwrites the zone scenes. Once a zone has been edited by hand in the Godot editor, do not run it again for that zone.

What is checked for every zone N (see check()):
 1. from either entrance, the abilities of zone N-1 are enough to get both abilities of zone N and to reach both ways out;
 2. without either one of the abilities of zone N-1 neither ability of zone N can be had, whatever else the player owns;
 3. a way out stays shut without its own ability;
 4. the abilities of zone N do not collect everything, but together with those of zone N+1 they do (zones 4 and 5: their own are enough);
 5. there is a way back to a save point from everywhere, and nothing needs touching a spike.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
from zonekit import Zone, ROOT, T
from roomkit import Layout, ABILITY, WALK, LEAP, CLIMB, FALL, SWIM, RUSH, SINK, RISE

ORBS = {
    'D': ('수류 대시', '{dash} 키를 누르면 물속에서 빠르게 돌진한다. 강한 해류도 거슬러 갈 수 있다.'),
    'W': ('벽타기', '벽 쪽으로 누르면 달라붙는다. {move_up}, {move_down} 키로 오르내리고, 점프로 뛰어오른다.'),
    'P': ('압력 비늘', '깊은 바다의 수압을 견딘다.'),
    'T': ('물방울 탄', '{shoot} 키로 물방울을 쏜다. {move_up} 키를 누르고 있으면 위로 쏜다.'),
    'V': ('독 저항', '해파리의 독이 듣지 않는다.'),
    'M': ('꼬리 내려찍기', '공중에서 {move_down} 키와 공격을 함께 누르면 내려찍는다. 금 간 바닥이 부서진다.'),
}
CHARMS = {'c:Compass': '보물 나침반', 'c:QuickCharge': '소용돌이 구슬', 'c:Healing': '산호의 숨결', 'c:Fortune': '행운의 진주', 'c:HardScale': '단단한 비늘',
          'c:SharkTooth': '상어 이빨', 'c:TwinDrop': '쌍둥이 물방울', 'c:DeepHeart': '심해의 심장',
          'c:PufferSpine': '가시복의 심술', 'c:LastWave': '마지막 파도', 'c:TurtleShell': '거북 등딱지'}


class Map(Layout):
    def place(self, kind, x, y):
        if kind == 'N': self.reward('SonarOrb', x, y)
        elif kind == 'F': self.reward('FountainOrb', x, y)
        elif kind in ORBS: self.orb(ABILITY[kind], *ORBS[kind], x, y)
        elif kind in CHARMS: self.charm(kind[2:], CHARMS[kind], x, y)
        else: self.reward({'H': 'HealthPiece', 'B': 'BreathPiece'}[kind], x, y)


def zone0():
    z = Zone('Zone0', 170, -24, 35, (0, 'village', 'zone0_land'), (1, 'sea', 'zone0_sea'), 3)
    z.map_open = True
    # sea floor and the cave under the village first, so that the ground covers their rough edges
    z.fill(4, 137, 30, 34)
    z.rough(12, 132, 30, True)
    z.rough(14, 108, 5, False)
    z.fill(84, 90, 6, 18); z.fill(66, 72, 17, 29); z.fill(44, 50, 6, 20); z.fill(28, 32, 13, 29)
    z.fill(19, 24, 16, 18); z.fill(98, 104, 21, 23); z.fill(54, 60, 13, 14); z.fill(76, 80, 11, 12)
    # village
    z.fill(0, 3, -24, 34)
    z.fill(4, 96, -4, 5)
    z.fill(97, 101, -3, 5); z.fill(102, 106, -2, 5); z.fill(107, 111, -1, 4)
    z.dig(7, 12, -4, 5); z.fill(11, 12, -2, 5)                       # well: the way back up from the cave
    z.fill(56, 61, -7, -7); z.fill(64, 68, -10, -10); z.fill(71, 78, -13, -13)
    z.fill(84, 88, -6, -5)
    # east cape, with the road to zone 1
    z.fill(138, 169, -1, 34); z.fill(142, 169, -2, -2); z.fill(146, 169, -4, -3); z.fill(168, 169, -24, -9)
    z.dig(154, 157, -4, -3)
    z.save(18, -6); z.npc('Shop', 36, -6,
                          ['...왔냐. 물건은 아직 준비 중이다.', '살 게 없으면 비켜. 바람 막힌다.'], 'Shopkeeper')
    z.spikes(154, 157, -4); z.spikes(149, 150, -6); z.spikes(90, 91, -6); z.spikes(73, 74, -14)
    z.enemy('Crab', 104, -6); z.enemy('Crab', 150, -6); z.enemy('Crab', 162, -6)
    z.shells(57, -8, 3); z.shells(65, -11, 2); z.shells(85, -7, 2); z.shells(120, -1, 3); z.shells(160, -5, 2)
    z.reward('HealthPiece', 77, -14.2); z.charm('ShellMagnet', '조개 자석', 152.5, -5.2)
    # tutorial sea
    z.save(118, 20)
    for p in ((126, 20), (95, 14), (80, 24), (62, 9), (38, 24), (15, 12)): z.breath(*p)
    z.spikes(74, 77, 20); z.spikes(53, 56, 20); z.spikes(34, 36, 20)
    z.under(85, 88, 18); z.under(45, 48, 20); z.under(99, 102, 23); z.under(55, 58, 14)
    z.wall(66, 20, 23, False); z.wall(32, 17, 20, True); z.wall(90, 11, 14, True); z.wall(44, 11, 14, False)
    for p in ((114, 12), (94, 25), (78, 17), (58, 22), (38, 14), (16, 25)): z.enemy('Fish', *p)
    z.shells(110, 25, 3); z.shells(99, 19.5, 3); z.shells(68, 14, 3); z.shells(55, 11, 3); z.shells(20, 14.5, 3); z.shells(40, 27, 2)
    z.reward('BreathPiece', 25, 27); z.charm('SharpFin', '날카로운 지느러미', 134, 26.5)
    z.passage('0-1', '1-1', WALK, (1, 0), 168, -8, 2, 4, (-9, 1.25), '1구역')
    z.fill(81, 85, -21, -21); z.reward('HealthPiece', 83, -22.2)                     # only with the fountain jump
    z.dig(138, 152, 14, 18); z.dig(142, 152, 12, 19); z.hidden(138, 141, 14, 18)     # behind a wall that needs the sonar
    z.reward('BreathPiece', 150, 18.7); z.shells(144, 18, 3)
    z.charm('TidePearl', '밀물 진주', 4, -5.3); z.reward('HealthPiece', 5, 28.7)     # the far corners of the village and of the sea
    return z


SEEDS = {1: 3, 2: 1, 3: 1, 4: 1, 5: 1}                # the drawings that passed every check
ZONES = {
    1: dict(title='산호 숲', land=(2, 'mangrove', 'zone1_land'), sea=(3, 'coral', 'zone1_sea'), prev='', own='NF', next='DW', rows=[
        'I I J J K K X X X N N N',
        'I I G G K K F F W P U U',
        'E E G G D D F F V P U U',
        'A A B B C O O H H S S S',
        '~',
        'a a b b b O O c c c d d',
        'e a f f b g h c c i i d',
        'e e f j j g h h k i i l',
        'm m n n j o o q k p p l',
        'm z z r y y y t s s p p'],
        links='A-B B-C C-O O-H H-S A^E E-G G-D D^C G^J J-I J-K K^D K-X X-N N^U N^P U-P P^S F-K D-F F^H H^V:F V^W:W '
              'A^a C^b H^c S^d O-b O-c O^g a-b a^e a-f b^j f-j f^n e^m j^n m-z:N n^r r-y y-t t^q:N g^o j-o o-q h^q h-k g-h c^k c-i i^p k^s:D d^l p-l',
        ways=[('1-1', '0-1', 'A', 'left', WALK, '0구역', ''), ('1-1-top', '2-1', 'I', 'up', LEAP, '2구역', 'F'),
              ('1-2', '2-2', 'l', 'right', SWIM, '2구역', 'N')],
        saves='BKSNbeqpr', bosses='Xy', merchant='H',
        items=[('I', 'H'), ('F', 'c:Compass'), ('U', 'c:QuickCharge'), ('V', 'B'), ('W', 'H'), ('N', 'N'), ('z', 'H'), ('s', 'B'), ('m', 'c:Healing'),
               ('i', 'c:Fortune'), ('t', 'F')]),
    2: dict(title='난파선 해안', land=(2, 'wreck_land', 'zone2_land'), sea=(3, 'wreck_sea', 'zone2_sea'), prev='NF', own='DW', next='PT', rows=[
        'T T C Y Y Y L R R . U U',
        'T T C D D Q L M M . U U',
        'A A E E E Q G G G V H H',
        '. . B B J J J K K V S S',
        '~',
        'a a b b b c c c v . w w',
        'a d d b e e c f v . w x',
        'g g d h h e f f i i j x',
        'k g p h y y y l l i j j',
        'k k p m m . n n l q q o'],
        links='T^A A-E E^B B-J J-K K-V V-H:F H^S H^U:W E^C:F C-Y Y-L L-R:N L^G:F Q-D:T E-Q Q-G G^M B^b K^c S^w '
              'a-b a-d a^g b^h b-c c^e e-f c-f f^l f-i i-j g^k g-p d^p k-p p-m h^m h-y y-l l-n:N l-q j^q q-o c-v:P w^x:N j^x:D',
        ways=[('2-1', '1-1-top', 'A', 'down', FALL, '1구역', ''), ('2-1-top', '3-1', 'T', 'up', CLIMB, '3구역', 'W'),
              ('2-2', '1-2', 'k', 'left', SWIM, '1구역', ''), ('2-2-end', '3-2', 'o', 'right', RUSH, '3구역', 'D')],
        saves='ACKSRkhjl', bosses='Yy', merchant='J',
        items=[('R', 'D'), ('x', 'W'), ('M', 'c:HardScale'), ('U', 'H'), ('n', 'B'), ('v', 'B'), ('d', 'H'), ('D', 'H')]),
    3: dict(title='열수 화산대', land=(2, 'lava_land', 'zone3_land'), sea=(3, 'lava_sea', 'zone3_sea'), prev='DW', own='PT', next='VM', rows=[
        'P P H Q Q Q R R . . S S',
        'P P H G G G R R F F S S',
        'K K W J J J E E D D C C',
        'N N L L L . E E B B A A',
        '~',
        'y y x x x b b c . d d d',
        'y e e f f b g c c h h d',
        'e e i i f g g j j h k k',
        't i i l l m m m n n k w',
        't t u u l . o o o n q q'],
        links='A-B A^C C-D D-E B-E D^F C^S:W F-R:T x^L L^J:W J^G G-H H^W:M H-P P^K K^N N^y H-Q Q-R '
              'e^x:D y-e:T B^d E^b t-i t-u i^e e-f f-b f^l f-g l-m m-n g-j b-c c^j c-h d^h h-k n-k k-w:V n^o:N n-q u-l',
        ways=[('3-1', '2-1-top', 'A', 'down', FALL, '2구역', ''), ('3-1-end', '4-1', 'K', 'left', WALK, '4구역', 'T'),
              ('3-2', '2-2-end', 't', 'left', RUSH, '2구역', ''), ('3-2-deep', '4-2', 'q', 'down', SINK, '4구역', 'P')],
        saves='AELHKtfnh', bosses='Qm', merchant='B',
        items=[('R', 'P'), ('y', 'T'), ('S', 'H'), ('W', 'H'), ('w', 'B'), ('o', 'B'), ('F', 'c:SharkTooth'), ('u', 'H')]),
    4: dict(title='빙하 해협', land=(2, 'ice_land', 'zone4_land'), sea=(3, 'ice_sea', 'zone4_sea'), prev='PT', own='VM', next='', rows=[
        'R B B B C D D D . E E E',
        'R G G G C H H Y . E E E',
        'I I F F F H H J J J J .',
        'X X X K K K L L M M A A',
        '~',
        'a a k k k . l l c c c g',
        'a h h k d d l e e c g g',
        'h h i i d p p e f f f g',
        'q r b b b n n s s f j j',
        'q r r . n n o o s v v v'],
        links='A-M M-L A^J J-H L^H J^E H^D D-C C-B B-R D^Y:M K-X K^F F-I:T F^G K^k L^l '
              'a-k a^h h-k k^d h-i:V h^r r-b b-n h^q:T n-o:P p-d:P p-e l^p l-e e-c l-c c-g c^f e^s f-s s-o f-j g-f j^v s-v',
        ways=[('4-1', '3-1-end', 'A', 'right', WALK, '3구역', ''), ('4-1-low', '5-1', 'X', 'down', FALL, '5구역', 'M'),
              ('4-2', '3-2-deep', 'c', 'up', RISE, '3구역', ''), ('4-2-end', '5-2', 'v', 'right', SWIM, '5구역', 'V')],
        saves='AHCKlhfsr', bosses='Bb', merchant='M',
        items=[('I', 'V'), ('q', 'M'), ('R', 'H'), ('Y', 'H'), ('E', 'c:TwinDrop'), ('i', 'B'), ('n', 'B'), ('G', 'H')]),
    5: dict(title='심해 신전', land=(2, 'temple_land', 'zone5_land'), sea=(3, 'temple_sea', 'zone5_sea'), prev='VM', own='', next='', rows=[
        'A A G W C C D D D F V K K H',
        'A A G W C C E E E E V K K H',
        'B B B W I I I Y Y Y V L L L',
        'S S S W J J J Z Z Z V O O O',
        '~',
        'a a a W j j j z z z V b b b',
        'c c d W e f f g g h V i i b',
        'c k d l e e f f g h m i n n',
        'k k p q q q r r s s m t t n',
        'o o p u u u x x x m m m t w'],
        links='A^B A-G G^B B^S S-W L^O L^K K-H H^L V-O J^I:F I-Y:T Y^E:W E-C C-D D-F Y^Z:M S^a O^b J^j '
              'W^l V^m a^c a^d c-d c-k k-p d-l p-q q-r r^f f^j f-e:D f-g g^z g-h:N r-s p-u u-x:P x-m m-i i-b i^t t-n n^w:V k^o',
        ways=[('5-1', '4-1-low', 'A', 'up', CLIMB, '4구역', ''), ('5-2', '4-2-end', 'c', 'left', SWIM, '4구역', '')],
        saves='BSOJEckirt', bosses='qD', merchant='S',
        items=[('H', 'H'), ('Z', 'c:DeepHeart'), ('e', 'B'), ('h', 'H'), ('w', 'B')]),
}


# monsters of each zone: on the ground, in the sea (three each), in the air
MONSTERS_OF = {
    2: (('HermitPirate', 'GhostSailor', 'HermitPirate'), ('Puffer', 'OctoGunner', 'ReefShark'), ('Gull', 'Gull', 'GhostSailor')),
    3: (('Salamander', 'MagmaSnail', 'Salamander'), ('VentShrimp', 'TubeWorm', 'SulfurJelly'), ('CinderBat',)),
    4: (('SlidePenguin', 'SlidePenguin', 'Walrus'), ('IceSquid', 'Narwhal', 'IceJelly'), ('FrostSprite',)),
    5: (('TempleScorpion', 'StoneGuard', 'TempleScorpion'), ('Angler', 'AbyssJelly', 'EelLancer'), ('LostLantern',)),
}


# more to find, in corners that had nothing
EXTRAS = {1: [('E', 'H'), ('d', 'B')], 2: [('C', 'c:PufferSpine'), ('w', 'B')], 3: [('C', 'c:LastWave'), ('d', 'H')],
          4: [('g', 'B'), ('J', 'H')], 5: [('K', 'c:TurtleShell'), ('o', 'B')]}


def draw(n, seed):
    d = ZONES[n]
    z = Map(f'Zone{n}', d['rows'], d['land'], d['sea'], seed)
    if n in MONSTERS_OF: z.walkers, z.swimmers, air = MONSTERS_OF[n]
    z.title = f'{n}구역 {d["title"]}'
    if n > 1:
        z.tiles, z.ground = f'ZoneTiles{n}', f'ground_{n}'
        z.props_tint, z.water_tint = TINTS[n]
    for w in d['ways']: z.way(*w)
    for l in d['links'].split(): z.link(l)
    z.finish(d['saves'], d['bosses'], d['merchant'], d['items'])
    if n in MONSTERS_OF: z.fliers(air, d['bosses']); z.quiet_places()
    holes, dist = z.add_air()
    for name, kind in EXTRAS[n]: z.put_item(z.rooms[name], kind)      # last, so that the drawing stays as it was
    return z


TINTS = {2: ('0.95, 0.85, 0.75, 1', '0.12, 0.42, 0.55, 0.2'), 3: ('1, 0.7, 0.62, 1', '0.4, 0.18, 0.3, 0.18'),
         4: ('0.8, 0.95, 1, 1', '0.45, 0.75, 0.95, 0.16'), 5: ('0.8, 0.72, 1, 1', '0.2, 0.14, 0.5, 0.24')}


def check(n, z, full=True):
    d = ZONES[n]
    before = set('NFDWPTVM'[:2 * (n - 1)]) if d['own'] else set('NFDWPTVM')
    own, bad = set(d['own']), []
    everything = {(k, r) for k, x, y, r in z.items}
    all_ways = {g for g, _ in z.exits}
    saves = [(x + 0.5, y + 0.3) for x, y in z.saves]
    doors = [w[0] for w in d['ways'] if w[1][0] == str(n - 1)]       # the ways in from the zone before
    have, got, ways, notes, out = z.explore(before, doors, goals=saves)
    if not own <= have or ways != all_ways: return [f'1 all doors: have {sorted(have)} ways {sorted(ways)} missing {sorted(all_ways - ways)}'], got, out
    bad += [f'5 {t}' for t in notes]
    if bad or not full: return bad, got, out
    for g in doors:                                         # one entrance at a time
        have1, _, ways1, _, _ = z.explore(before, [g])
        if not own <= have1 or ways1 != all_ways: bad.append(f'1 from {g}: {sorted(have1)} missing {sorted(all_ways - ways1)}')
    last = before | own | set(d['next'])
    _, got_all, _, notes, _ = z.explore(last, goals=saves)
    if got_all != everything: bad.append(f'4 never collected: {sorted(everything - got_all)}')
    bad += [f'5 late {t}' for t in notes]
    if bad: return bad, got, out
    for p in d['prev']:
        have2, *_ = z.explore(before - {p}, doors, generous=True)
        if own & have2: bad.append(f'2 without {p}: gets {sorted(own & have2)}')
    for g, _, room, side, way, label, need in d['ways']:
        if not need: continue
        blocked, orbs = (before | own) - {need}, [i for i in z.items]
        z.items = [i for i in z.items if i[0] != need]
        _, _, ways3, _, _ = z.explore(blocked, doors, generous=True)
        z.items = orbs
        if g in ways3: bad.append(f'3 {g} opens without {need}')
    for q in d['next']:
        _, got4, *_ = z.explore(last - {q}, doors, generous=True)
        left = everything - got4
        print(f'    items that wait for {q}: {sorted(left)}')
        if not left: bad.append(f'4 nothing needs {q}')
    if n in (4,):
        for q in d['own']:
            z_items = z.items; z.items = [i for i in z.items if i[0] != q]
            _, got4, *_ = z.explore(last - {q}, doors, generous=True)
            z.items = z_items
            print(f'    items that wait for {q}: {sorted(everything - got4 - {(q, r) for _, r in everything})}')
    return bad, got, out


def preview(z, folder, out=None):
    from PIL import Image
    s = 4
    img = np.where(z.g[..., None], (90, 70, 60), (190, 220, 245)).astype(np.uint8)
    sea = img[-z.top:]; sea[z.g[-z.top:]] = (60, 60, 95); sea[~z.g[-z.top:]] = (80, 140, 215)
    img = np.repeat(np.repeat(img, s, 0), s, 1)
    if out is not None:
        ys = (np.arange(img.shape[0]) * T // s); xs = (np.arange(img.shape[1]) * out.shape[1] // img.shape[1])
        img[(out[ys][:, xs] & 1) == 1] = (img[(out[ys][:, xs] & 1) == 1] * 0.6 + np.array((255, 255, 160)) * 0.4).astype(np.uint8)
    def box(x0, y0, x1, y1, c): img[max(0, int((y0 - z.top) * s)):int((y1 - z.top) * s), max(0, int(x0 * s)):int(x1 * s)] = c
    for a, b, c, d in z.hazards: box(a / T, b / T, c / T, d / T, (230, 40, 40))
    for need, (x0, x1, y0, y1), sp in getattr(z, 'blocks', []): box(x0, y0, x1 + 1, y1 + 1, {'N': (250, 240, 90), 'D': (0, 255, 255), 'P': (20, 20, 120), 'V': (200, 60, 230), 'T': (255, 150, 30), 'M': (150, 90, 20)}[need])
    for x, y in getattr(z, 'saves', []): box(x, y - 1, x + 1, y + 1, (0, 255, 120))
    for k, x, y, r in getattr(z, 'items', []): box(x - .5, y - 1, x + 1.5, y + 1, (255, 0, 255) if k in ORBS or k in 'NF' else (255, 215, 0))
    for g, (x0, y0, x1, y1) in getattr(z, 'exits', []): box(x0, y0, x1, y1, (255, 255, 255))
    Image.fromarray(img).save(Path(folder) / f'{z.name}.png')


def opt(name, default=None): return sys.argv[sys.argv.index(name) + 1] if name in sys.argv else default


if __name__ == '__main__':
    only = [int(i) for i in opt('--only', '0,1,2,3,4,5').split(',')]
    if 0 in only:
        z = zone0(); z.check_spikes(); z.write(); print('Zone0 written')
        if opt('--preview'): preview(z, opt('--preview'))
    for n in only:
        if not n: continue
        first = int(opt('--seed', SEEDS.get(n, 1) if 'SEEDS' in globals() else 1))
        for seed in range(first, first + int(opt('--tries', 1))):
            try: z = draw(n, seed)
            except AssertionError as e: print(n, seed, 'draw:', e); continue
            bad, got, out = check(n, z, '--quick' not in sys.argv)
            print(n, 'seed', seed, 'OK' if not bad else bad[:8], flush=True)
            if opt('--preview'): preview(z, opt('--preview'), out)
            if not bad:
                if '--quick' not in sys.argv: z.write(); print(f'Zone{n} written: {z.w}x{z.g.shape[0]} tiles, {len(z.items)} items, seed {seed}')
                break
