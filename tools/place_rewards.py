"""
Adds the skill point chests, the hidden charms and the boss relics to the finished zones without rebuilding them, and puts
the shop behind its keeper. Does nothing in a zone that already has them. Usage: python3 place_rewards.py <project>
The spots were found with the same checker that proves the zones can be finished (roomkit.explore): every one can be reached
with the abilities of the zone itself, away from spikes, save points and other chests.
"""
import re, sys
from pathlib import Path

ROOT = Path(sys.argv[1])
T = 16
S = 'SkillPoint'
CHESTS = {                                                  # tile of the chest, its floor is one tile below
    0: [(S, 63, 27), (S, 103, 29), (S, 139, -2)],
    1: [('SeahorseGlass', 4, -33), (S, 76, -18), (S, 256, 57), (S, 306, -32), (S, 165, 58), (S, 118, -36)],
    2: [('FoamAmulet', 113, 73), (S, 260, 73), (S, 66, -3), (S, 29, 71), (S, 287, -33), (S, 120, 27)],
    3: [('SleepyCucumber', 109, -33), (S, 45, -3), (S, 274, 13), (S, 15, -51), (S, 94, 41), (S, 198, -54)],
    4: [('MantaCloak', 171, 57), (S, 278, 11), (S, 4, -4), (S, 215, 27), (S, 306, -42), (S, 4, 71)],
    5: [(S, 108, -33), (S, 139, 11), (S, 197, -33), (S, 219, 11), (S, 322, 12)],
}
RELICS = {1: {'BearBoss': 'GlitchHorn', 'SerpentBoss': 'SerpentFang'}, 2: {'CaptainBoss': 'GhostAnchor', 'CrabBoss': 'HermitShell'},
          3: {'LizardBoss': 'EmberHeart', 'WormBoss': 'WormColony'}, 4: {'DancerBoss': 'BrokenMirror', 'KnightBoss': 'KnightTusk'}, 5: {'FinalBoss': 'FriendGear'}}
v = lambda x, y: f'Vector2({x:g}, {y:g})'

for n in range(6):
    path = ROOT / f'scenes/zones/Zone{n}.tscn'; text = path.read_text()
    if 'SkillPoint.tscn' in text: print(path.name, 'has them already'); continue
    ext, nodes = {}, []
    def use(kind, file): return ext.setdefault(file, (kind, f'reward{len(ext)}'))[1]
    def charm(name, node, at, category=True):
        prefix = 'charm' if category else 'relic'
        nodes.append(f'[node name="{node}" parent="Rewards" instance=ExtResource("{use("PackedScene", "scenes/rewards/Charm.tscn")}")]\nposition = {at}\n' + ('' if category else 'Category = ""\nRadius = 16.0\n') + f'CharmName = &"{name}"\n\n'
                     f'[node name="Visual" parent="Rewards/{node}" index="0"]\ntexture = ExtResource("{use("Texture2D", f"assets/items/{prefix}_{name}.png")}")\n')
    for i, (what, x, y) in enumerate(CHESTS[n]):
        x, y = x * T + 8, (y + 1) * T; node = f'Hidden{i + 1}'
        if what == S: nodes.append(f'[node name="{node}" parent="Rewards" instance=ExtResource("{use("PackedScene", "scenes/rewards/SkillPoint.tscn")}")]\nposition = {v(x + 3, y - 20.8)}\n')
        else: charm(what, node, v(x + 3, y - 20.8))
        nodes.append(f'[node name="HiddenChest{i + 1}" parent="Rewards" node_paths=PackedStringArray("Contents") instance=ExtResource("{use("PackedScene", "scenes/rewards/Chest.tscn")}")]\nposition = {v(x, y)}\nContents = NodePath("../{node}")\n')
    for boss, name in RELICS.get(n, {}).items():
        block = re.search(rf'\[node name="{boss}" parent="Boss"[^\n]*\n(?:[^\n\[]+\n)+', text)[0]
        x, y = map(float, re.search(r'Vector2\(([-\d.]+), ([-\d.]+)\)', block).groups()); room = re.search(r'Room = NodePath\("\.\./(\w+)"\)', block)[1]
        charm(name, f'{name}Relic', v(x, y - 22), False)
        nodes.append(f'[node name="{name}Trophy" type="Node2D" parent="Rewards" node_paths=PackedStringArray("Room", "Reward")]\nscript = ExtResource("{use("Script", "scripts/relics/BossTrophy.cs")}")\nposition = {v(x, y)}\nRoom = NodePath("../../Boss/{room}")\nReward = NodePath("../{name}Relic")\n')
    if n == 0:
        shop = f'[node name="ShopHouse" type="Sprite2D" parent="Props"]\ntexture_filter = 1\nposition = {v(600, -91.5)}\nscale = Vector2(0.25, 0.25)\ntexture = ExtResource("{use("Texture2D", "assets/props/shop.png")}")\n\n'
        text = text.replace('[node name="Prop" ', shop + '[node name="Prop" ', 1)
        text = re.sub(r'(\[node name="Shop" parent="Npcs"[^\n]*\nposition = [^\n]*\n)Lines = [^\n]*\n', r'\1', text)
    if n == 1: text = re.sub(r'(\[node name="MapMerchant" parent="Npcs"[^\n]*\n)', r'\1', text)
    last = list(re.finditer(r'\[ext_resource [^\n]*\n', text))[-1].end()
    text = text[:last] + ''.join(f'[ext_resource type="{k}" path="res://{f}" id="{i}"]\n' for f, (k, i) in ext.items()) + text[last:]
    path.write_text(text.rstrip() + '\n\n' + '\n'.join(nodes)); print(path.name, len(CHESTS[n]), 'chests')
