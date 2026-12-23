"""
Writes scenes/enemies/<Name>.tscn for the monsters of zones 2 to 5 from the table below.
Usage: python3 -I make_enemies.py <project_dir>
A scene edited by hand is overwritten. The pictures and animations come from make_monsters.py, which reads this table.
"""
import sys
from pathlib import Path

OUT = Path(sys.argv[1] if len(sys.argv) > 1 else '.') / 'scenes/enemies'
S = 'res://scripts/'
WALK, CHARGE, HOP, ROAM, LUNGE, ROOT = 'WalkPatrolBrain', 'ChargeBrain', 'HopBrain', 'SwimBrain', 'LungeBrain', 'RootedBrain'

# name: label, size, health, contact damage, move (walk / fly / swim / still), speed, brain, brain settings, extra parts
MONSTERS = {
    # zone 2, shipwreck coast
    'HermitPirate': ('해적 소라게', (24, 18), 4, 1, 'walk', 35, WALK, {}, {'guard': {'Distance': 17.0}}),
    'Gull': ('난파선 갈매기', (20, 12), 2, 1, 'fly', 60, LUNGE, {'LungeRadius': 130.0, 'LungeSpeed': 230.0, 'LungeTime': 0.6}, {}),
    'GhostSailor': ('유령 선원', (18, 24), 4, 1, 'fly', 45, ROAM, {'ChaseRadius': 130.0, 'Range': 40.0}, {}),
    'Puffer': ('가시복', (18, 16), 3, 1, 'swim', 35, ROAM, {'Range': 50.0}, {'puff': {}}),
    'OctoGunner': ('문어 포수', (24, 22), 4, 1, 'swim', 30, ROAM, {'Range': 30.0},
                   {'shoot': {'OnlyInWater': 'true', 'ShotColor': 'Color(0.25, 0.15, 0.4, 1)', 'ShotRadius': 5.0, 'ShotSpeed': 110.0}}),
    'ReefShark': ('난파선 상어', (36, 14), 5, 2, 'swim', 60, LUNGE, {'LungeRadius': 130.0, 'LungeSpeed': 250.0}, {}),
    # zone 3, volcano
    'Salamander': ('용암 도롱뇽', (30, 14), 5, 2, 'walk', 45, CHARGE, {}, {}),
    'CinderBat': ('불씨 박쥐', (18, 12), 2, 1, 'fly', 70, LUNGE, {'LungeRadius': 120.0, 'LungeSpeed': 250.0, 'RestTime': 1.1}, {}),
    'MagmaSnail': ('화산 달팽이', (24, 20), 6, 1, 'walk', 18, WALK, {},
                   {'shoot': {'ShotGravity': 300.0, 'ShotSpeed': 130.0, 'Interval': 2.6, 'ShotColor': 'Color(1, 0.5, 0.1, 1)', 'ShotRadius': 5.0}}),
    'TubeWorm': ('관벌레', (14, 28), 4, 1, 'still', 0, ROOT, {},
                 {'shoot': {'OnlyInWater': 'true', 'Count': 3, 'SpreadDegrees': 24.0, 'Interval': 2.8, 'ShotSpeed': 95.0, 'ShotColor': 'Color(0.95, 0.85, 0.3, 1)'}}),
    'VentShrimp': ('열수 새우', (20, 12), 3, 1, 'swim', 70, LUNGE,
                   {'LungeRadius': 100.0, 'LungeSpeed': 280.0, 'LungeTime': 0.3, 'WarnTime': 0.35, 'RestTime': 0.8}, {}),
    'SulfurJelly': ('유황 해파리', (22, 24), 3, 2, 'swim', 30, ROAM, {'Range': 12.0, 'WaveHeight': 40.0, 'WaveSpeed': 0.6}, {}),
    # zone 4, glacier
    'SlidePenguin': ('미끄럼 펭귄', (18, 20), 4, 1, 'walk', 40, CHARGE,
                     {'ChargeBoost': 5.0, 'SightRadius': 160.0, 'ChargeTime': 0.8, 'WarnTime': 0.4}, {}),
    'FrostSprite': ('서리 정령', (16, 16), 3, 1, 'fly', 40, ROAM, {'Range': 50.0},
                    {'shoot': {'ShotColor': 'Color(0.75, 0.95, 1, 1)', 'ShotSpeed': 130.0}}),
    'Walrus': ('바다코끼리', (38, 26), 10, 2, 'walk', 30, CHARGE,
               {'ChargeBoost': 3.0, 'SightRadius': 110.0, 'WarnTime': 0.8, 'RestTime': 1.4, 'LedgeProbe': 'Vector2(20, 28)'}, {}),
    'IceSquid': ('얼음 오징어', (18, 26), 4, 1, 'swim', 45, ROAM, {'Range': 60.0, 'WaveHeight': 24.0},
                 {'shoot': {'OnlyInWater': 'true', 'Count': 2, 'SpreadDegrees': 16.0, 'ShotColor': 'Color(0.4, 0.6, 1, 1)', 'ShotSpeed': 130.0}}),
    'Narwhal': ('일각고래', (42, 18), 7, 2, 'swim', 50, LUNGE,
                {'LungeRadius': 170.0, 'LungeSpeed': 300.0, 'LungeTime': 0.7, 'WarnTime': 0.7, 'RestTime': 1.8}, {}),
    'IceJelly': ('얼음 해파리', (22, 26), 4, 2, 'swim', 35, ROAM, {'Range': 12.0, 'WaveHeight': 52.0, 'WaveSpeed': 0.6}, {}),
    # zone 5, abyssal temple
    'StoneGuard': ('석상 파수꾼', (24, 30), 8, 2, 'walk', 30, CHARGE,
                   {'ChargeBoost': 3.5, 'SightRadius': 120.0, 'WarnTime': 0.6, 'LedgeProbe': 'Vector2(14, 28)'}, {'guard': {'Distance': 14.0, 'OpenAbove': 24.0}}),
    'LostLantern': ('떠도는 등불', (16, 20), 4, 1, 'fly', 40, ROAM, {'Range': 50.0},
                    {'shoot': {'Count': 3, 'SpreadDegrees': 22.0, 'Interval': 2.6, 'ShotColor': 'Color(1, 0.75, 0.3, 1)'}}),
    'TempleScorpion': ('신전 전갈', (26, 14), 5, 2, 'walk', 95, HOP, {'LedgeProbe': 'Vector2(46, 26)', 'Interval': 1.0}, {}),
    'Angler': ('심해 아귀', (32, 24), 7, 2, 'swim', 25, LUNGE,
               {'Range': 6.0, 'WaveHeight': 4.0, 'LungeRadius': 110.0, 'LungeSpeed': 300.0, 'LungeTime': 0.45, 'WarnTime': 0.45}, {}),
    'AbyssJelly': ('심연 해파리', (26, 28), 5, 2, 'swim', 40, ROAM, {'Range': 30.0, 'WaveHeight': 60.0, 'WaveSpeed': 0.6}, {}),
    'EelLancer': ('창 곰치', (40, 12), 6, 2, 'swim', 95, ROAM, {'Range': 60.0, 'ChaseRadius': 130.0}, {}),
}


# how far a walker gets in one turn of its walking animation, in world px
STEP = {'HermitPirate': 10.0, 'Salamander': 16.0, 'MagmaSnail': 12.0, 'SlidePenguin': 16.0, 'Walrus': 18.0, 'StoneGuard': 14.0}


def scene(name, m):
    label, (w, h), hp, damage, move, speed, brain, settings, extra = m
    res, body = {}, []

    def ext(path, kind='Script'):
        res.setdefault(path, (kind, str(len(res) + 1)))
        return f'ExtResource("{res[path][1]}")'

    def node(n, typ, parent, script=None, props=None, paths=()):
        head = f'[node name="{n}" type="{typ}"' + (f' parent="{parent}"' if parent else '')
        if paths: head += ' node_paths=PackedStringArray(' + ', '.join(f'"{p}"' for p in paths) + ')'
        lines = [head + ']'] + ([f'script = {ext(S + script)}'] if script else [])
        body.append('\n'.join(lines + [f'{k} = {v}' for k, v in (props or {}).items()]) + '\n')

    node(name, 'CharacterBody2D', '', 'enemies/Enemy.cs', {'z_index': 1, 'Drop': ext('res://scenes/rewards/Shell.tscn', 'PackedScene')})
    node('CollisionShape2D', 'CollisionShape2D', '.', None, {'shape': 'SubResource("body")'})
    node('Visual', 'AnimatedSprite2D', '.', None,
         {'scale': 'Vector2(0.25, 0.25)', 'sprite_frames': ext(f'res://scenes/enemies/frames/{name}.tres', 'SpriteFrames'), 'animation': '&"move"'})
    node('WaterSensor', 'Node', '.', 'components/WaterSensor.cs')
    node('Health', 'Node', '.', 'components/HealthComponent.cs', {'MaxHealth': hp, 'InvincibleTime': 0.2})
    node('Movement', 'Node', '.')
    if move == 'fly':                                       # no gravity, neither in the air nor in water
        for slot in ('Land', 'Swim'): node(slot, 'Node', 'Movement', 'movement/FlyMovement.cs', {'FlySpeed': float(speed)})
    else:
        jump = {'JumpVelocity': -240.0} if brain == HOP else {}
        node('Land', 'Node', 'Movement', 'movement/LandMovement.cs', {'RunSpeed': float(speed), **jump})
        still = {'Buoyancy': 0.0} if move == 'still' else {}
        node('Swim', 'Node', 'Movement', 'movement/SwimMovement.cs', {'SwimSpeed': float(speed if move == 'swim' else 40), 'SwimAccel': 260.0, **still})
    if move == 'fly': settings = {**settings, 'OnlyInWater': 'false'}
    if move == 'walk': settings = {'LedgeProbe': f'Vector2({w // 2 + 2}, {h // 2 + 12})', **settings}
    node('Brain', 'Node', '.', f'enemies/{brain}.cs', settings)
    node('ContactDamage', 'Area2D', '.', 'enemies/ContactDamage.cs', {'Damage': damage})
    node('CollisionShape2D', 'CollisionShape2D', 'ContactDamage', None, {'shape': 'SubResource("body")'})
    if 'shoot' in extra: node('Shooter', 'Node', '.', 'enemies/Shooter.cs', {'Body': 'NodePath("..")', **extra['shoot']}, ['Body'])
    if 'guard' in extra: node('FrontGuard', 'Node2D', '.', 'enemies/FrontGuard.cs', {'Brain': 'NodePath("../Brain")', 'Texture': ext(f'res://assets/sprites/creatures/guard_{name}.png', 'Texture2D'), **extra['guard']}, ['Brain'])
    if 'puff' in extra:
        node('PuffUp', 'Node', '.', 'enemies/PuffUp.cs', {'Body': 'NodePath("..")', 'Contact': 'NodePath("../ContactDamage")', **extra['puff']},
             ['Body', 'Contact'])
    node('EnemyFacing', 'Node', '.', 'enemies/EnemyFacing.cs', {'Brain': 'NodePath("../Brain")', 'Sprite': 'NodePath("../Visual")'}, ['Brain', 'Sprite'])
    step = {'StepLength': STEP[name]} if name in STEP else {}
    node('MonsterAnimator', 'Node', '.', 'enemies/MonsterAnimator.cs', {'Body': 'NodePath("..")', 'Sprite': 'NodePath("../Visual")', **step}, ['Body', 'Sprite'])
    node('ThreatFlash', 'Node', '.', 'enemies/ThreatFlash.cs', {'Target': 'NodePath("../Visual")'}, ['Target'])
    node('DamageBlink', 'Node', '.', 'components/DamageBlink.cs', {'Health': 'NodePath("../Health")', 'Target': 'NodePath("../Visual")'}, ['Health', 'Target'])
    text = [f'[gd_scene format=3]\n'] + [f'[ext_resource type="{k}" path="{p}" id="{i}"]' for p, (k, i) in res.items()]
    text += ['', f'[sub_resource type="RectangleShape2D" id="body"]\nsize = Vector2({w}, {h})\n'] + body
    return '\n'.join(text)


if __name__ == '__main__':
    for name, m in MONSTERS.items(): (OUT / f'{name}.tscn').write_text(scene(name, m))
    print(len(MONSTERS), 'monsters')
