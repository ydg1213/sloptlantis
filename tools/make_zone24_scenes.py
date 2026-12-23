"""
Builds the six boss scenes of zones 2 to 4. Overwrites them: do not run after editing them in Godot.
Run make_zone24_bosses.py (art) before and wire_boss_sounds.py after. Usage: python3 make_zone24_scenes.py <project>
"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
os.chdir(sys.argv[1])
from scenekit import S, P, A, scene

F, B = dict(Fighter=P('../../Fighter')), dict(Body=P('../../Body'))
text = lambda t: '"' + t.replace('"', '\\"') + '"'
lines = lambda *l: 'PackedStringArray(' + ', '.join(map(text, l)) + ')'
vec = lambda x, y: f'Vector2({x}, {y})'
pose = lambda n: f'&"{n}"'
box = lambda name, w, h: f'[sub_resource type="RectangleShape2D" id="{name}"]\nsize = Vector2({w}, {h})\n'
TEXTURE = {'texture_filter': 1}


def start(name, phase, script, title, hp, music, frames, scripts, speaker=''):
    s = S()
    s.sc('BossFight', 'BossBar', script, 'HealthComponent', 'StrikeZone', *scripts)
    s.e('Resource', f'assets/music/{music}.tres', 'music')
    for key, file in frames.items():
        s.e('SpriteFrames', file, key)
    s.root(name, phase)
    s.N[-1] = s.N[-1].replace('Speaker = ""', f'Speaker = {text(speaker)}')
    s.look = dict(Music='ExtResource("music")', visible='false', Title=text(title), Health=P('Health'), RageBelow=0.5)
    s.hp = hp
    return s


def health(s, phase, invincible=0.15):
    s.node('Health', 'Node', phase, 'HealthComponent', MaxHealth=s.hp, InvincibleTime=invincible)


def fighter(s, phase, half, scale, canvas, feet, body, strike, floating='stand', **more):
    """canvas, feet: art size of a frame and where the feet are in it."""
    s.node('Fighter', 'CharacterBody2D', phase, 'BossFighter', ('Phase', 'Sprite', 'Body'), position=vec(110, -half), z_index=2, Phase=P('..'), Sprite=P('Sprite'), Body=P('Body'),
           HalfHeight=float(half), StandAnimation=pose('walk'), IdleAnimation=pose('stand'), FloatAnimation=pose(floating), Leans='false', **more)
    s.node('Shape', 'CollisionShape2D', f'{phase}/Fighter', shape='SubResource("body")', position=vec(0, half - body[1] / 2))
    s.node('Sprite', 'AnimatedSprite2D', f'{phase}/Fighter', position=vec(0, half + 1), scale=vec(scale, scale), sprite_frames='ExtResource("calm")', animation=pose('stand'),
           offset=vec(canvas[0] - 2 * feet[0], canvas[1] - 2 * feet[1]), **TEXTURE)
    s.node('Body', 'Area2D', f'{phase}/Fighter', 'StrikeZone', position=vec(0, half - strike[1] / 2 - 2), Size=vec(*strike))


def finish(s, name, *subs):
    s.bar()
    scene(f'scenes/boss/{name}.tscn', s.ids.values(), subs, s.N)


# ---- 2 land: the captain who drags an anchor ----------------------------------------------------------------------
s = start('CaptainBoss', 'Captain', 'FormPhase', '닻을 끄는 선장', 36, 'boss_bear',
          {'calm': 'scenes/boss/CaptainFrames.tres', 'rage': 'scenes/boss/CaptainAnchorFrames.tres', 'fx': 'scenes/player/AttackEffects.tres'},
          ('BossFighter', 'AnchorThrowMove', 'ChainSweepMove', 'LeapMove', 'SwingMove', 'PoundMove'), '선장')
s.e('Texture2D', f'{A}captain_anchor.png', 'anchor')
s.node('Captain', 'Node2D', '.', 'FormPhase', ('Fighter', 'Health'), **s.look, Fighter=P('Fighter'), CalmFrames='ExtResource("calm")', RageFrames='ExtResource("rage")',
       RagePose=pose('raise'), ChangeColor='Color(0.6, 0.9, 1, 1)', StartX=120.0, WalkSpeed=36.0, KeepDistance=95.0, StaysAfterFall='true', FallenPose=pose('fallen'), FallenLean=0.0, RageSpeed=1.12, RestTime=0.9,
       OpeningLines=lines('...닻을 올려라.', '아무도 대답하지 않는군. 그럼 네가 닻을 끌어라.'))
health(s, 'Captain')
fighter(s, 'Captain', 34, 0.44, (212, 132), (106, 128), (40, 66), (44, 56), WalkAcceleration=200.0, TurnTime=0.18, StrideSpeed=40.0)
s.node('Swing', 'Area2D', 'Captain/Fighter', 'StrikeZone', position=vec(56, 2), Size=vec(64, 40))
s.node('Moves', 'Node', 'Captain')
s.node('Throw', 'Node', 'Captain/Moves', 'AnchorThrowMove', ('Fighter',), **F, CalmOnly='true', MaxGap=2, AnchorArt='ExtResource("anchor")', AnchorScale=0.44, Hand=vec(29, -9))
s.node('Sweep', 'Node', 'Captain/Moves', 'ChainSweepMove', ('Fighter',), **F, CalmOnly='true')
s.node('Leap', 'Node', 'Captain/Moves', 'LeapMove', ('Fighter',), **F, WarnTime=0.46, AirTime=0.8, WaveSpeed=180.0, Recovery=0.9, WarnPose=pose('crouch'), AirPose=pose('raise'), LandPose=pose('slam'))
s.node('Swing', 'Node', 'Captain/Moves', 'SwingMove', ('Fighter', 'Swing'), **F, EnragedOnly='true', Swing=P('../../Fighter/Swing'), EffectFrames='ExtResource("fx")', EffectColor='Color(0.8, 0.95, 1.25, 1)', EffectScale=0.42,
       ApproachSpeed=90.0, ApproachTime=2.2, Reach=82.0, WarnTime=0.78, Swings=2, EnragedSwings=2, Lunge=110.0, Recovery=0.45, WarnPose=pose('wind'), SwingPose=pose('throw'))
s.node('Pound', 'Node', 'Captain/Moves', 'PoundMove', ('Fighter',), **F, EnragedOnly='true', WarnTime=0.7, EnragedPounds=2, Crushes='true', EnragedShards=0, WarnPose=pose('raise'), PoundPose=pose('slam'), WaveColor='Color(0.6, 0.8, 1, 1)', WaveTheme='&"wave_water"')
finish(s, 'CaptainBoss', box('body', 40, 66))

# ---- 2 water: the hermit crab that wears a wreck -------------------------------------------------------------------
s = start('CrabBoss', 'Crab', 'FormPhase', '난파선을 짊어진 소라게', 34, 'boss_serpent',
          {'calm': 'scenes/boss/CrabFrames.tres', 'rage': 'scenes/boss/CrabSpearFrames.tres'}, ('BossFighter', 'EchoSpot', 'CannonMove', 'PounceMove', 'ShellRollMove', 'SpearLungeMove'))
s.node('Crab', 'Node2D', '.', 'FormPhase', ('Fighter', 'Health'), **s.look, Fighter=P('Fighter'), CalmFrames='ExtResource("calm")', RageFrames='ExtResource("rage")', RagePose=pose('hide'),
       ChangeColor='Color(0.75, 0.6, 0.42, 1)', ChangeShake=7.0, StartX=110.0, WalkSpeed=44.0, KeepDistance=80.0, StaysAfterFall='true', FallenPose=pose('defeated'), FallenLean=0.0, RageSpeed=1.12, RestTime=0.9)
health(s, 'Crab')
fighter(s, 'Crab', 30, 0.46, (170, 128), (85, 124), (62, 54), (64, 44), Gravity=520.0, WalkAcceleration=200.0, TurnTime=0.2, StrideSpeed=44.0)
s.node('Spear', 'Area2D', 'Crab/Fighter', 'StrikeZone', Size=vec(30, 26))
s.node('Ear', 'Node2D', 'Crab/Fighter', 'EchoSpot', Size=vec(80, 60))
s.node('Moves', 'Node', 'Crab')
s.node('Cannon', 'Node', 'Crab/Moves', 'CannonMove', ('Fighter',), **F, Muzzle=vec(-14, -28), WarnPose=pose('brace'), FirePose=pose('recoil'))
s.node('Pounce', 'Node', 'Crab/Moves', 'PounceMove', ('Fighter',), **F, WarnPose=pose('raise'), AirPose=pose('air'), LandPose=pose('slam'))
s.node('Roll', 'Node', 'Crab/Moves', 'ShellRollMove', ('Fighter', 'Ear'), **F, Ear=P('../../Fighter/Ear'), MaxGap=2, Radius=32.0)
s.node('Spear', 'Node', 'Crab/Moves', 'SpearLungeMove', ('Fighter', 'Spear'), **F, EnragedOnly='true', Spear=P('../../Fighter/Spear'), AimPose=pose('aim'), ThrustPose=pose('thrust'))
finish(s, 'CrabBoss', box('body', 62, 54))

# ---- 3 land: the volcano lizard -----------------------------------------------------------------------------------
s = start('LizardBoss', 'Lizard', 'LizardPhase', '분화구의 화산 도마뱀', 42, 'boss_bear',
          {'calm': 'scenes/boss/LizardFrames.tres', 'rage': 'scenes/boss/LizardCutFrames.tres'}, ('BossFighter', 'ClimbMove', 'TongueMove', 'EmberMove'))
s.e('Texture2D', f'{A}lizard_arch.png', 'arch'); s.e('Texture2D', f'{A}lizard_tail.png', 'tail'); s.e('Texture2D', f'{A}lizard_tongue.png', 'tongue')
s.node('Arch', 'Sprite2D', '.', texture='ExtResource("arch")', position=vec(0, -96), scale=vec(0.25, 0.25), z_index=-1, texture_filter=2)     # what it climbs on
s.node('Lizard', 'Node2D', '.', 'LizardPhase', ('Fighter', 'Health'), **s.look, Fighter=P('Fighter'), CalmFrames='ExtResource("calm")', RageFrames='ExtResource("rage")', RagePose=pose('erupt'), TailArt='ExtResource("tail")', TailScale=0.5,
       ChangeColor='Color(1, 0.6, 0.25, 1)', StartX=110.0, WalkSpeed=52.0, KeepDistance=90.0, StaysAfterFall='true', FallenPose=pose('defeated'), FallenLean=0.0, RageSpeed=1.12, RestTime=0.9)
health(s, 'Lizard')
fighter(s, 'Lizard', 22, 0.54, (136, 92), (68, 88), (70, 42), (72, 34), WalkAcceleration=320.0, TurnTime=0.16, StrideSpeed=52.0)
s.node('Moves', 'Node', 'Lizard')
s.node('Climb', 'Node', 'Lizard/Moves', 'ClimbMove', ('Fighter',), **F, MaxGap=2, LandPose=pose('land'), RoofHeight=120.0)
s.node('Tongue', 'Node', 'Lizard/Moves', 'TongueMove', ('Fighter',), **F, Art='ExtResource("tongue")', Mouth=vec(44, -11))
s.node('Ember', 'Node', 'Lizard/Moves', 'EmberMove', ('Fighter',), **F, Muzzle=vec(6, -44), Salvos=2, EnragedSalvos=2, Interval=1.1, WarnPose=pose('erupt'), FirePose=pose('spew'))
finish(s, 'LizardBoss', box('body', 70, 42))

# ---- 3 water: the lord of the tube worms --------------------------------------------------------------------------
s = start('WormBoss', 'Worm', 'VentPhase', '열수공의 관벌레 군주', 40, 'boss_serpent', {'head': 'scenes/boss/WormHeadFrames.tres'},
          ('VentWorm', 'Vent', 'SerpentSkin', 'BossHurtbox', 'EchoSpot', 'VentBurstMove', 'HotJetMove', 'BubbleCurtainMove', 'TripleWormMove'))
for n in ('skin', 'vent', 'rock'):
    s.e('Texture2D', f'{A}worm_{n}.png', n)
VENTS, DECOYS = ('VentA', 'VentB', 'VentC'), ('Decoy1', 'Decoy2')
many = lambda up, names: '[' + ', '.join(P(up + n) for n in names) + ']'
s.node('Worm', 'Node2D', '.', 'VentPhase', ('Worm', 'Decoys', 'Vents', 'Health'), **s.look, Worm=P('Real'), Decoys=many('', DECOYS), Vents=many('', VENTS), RageSpeed=1.12, RestTime=0.7)
health(s, 'Worm', 0.3)
for n, x in zip(VENTS, (-150, 0, 150)):
    s.node(n, 'StaticBody2D', 'Worm', 'Vent', position=vec(x, 0), VentArt='ExtResource("vent")', RockArt='ExtResource("rock")', ArtScale=0.5, MouthHeight=38.0, **TEXTURE)
for n in ('Real', *DECOYS):
    at = f'Worm/{n}'
    s.node(n, 'Node2D', 'Worm', 'VentWorm', ('Head', 'Skin', 'Bite', 'HeadHurtbox', 'Hurtboxes', 'Ear'), z_index=2, Head=P('Head'), Skin=P('Skin'), Bite=P('Bite'), HeadHurtbox=P('HeadHurtbox'), Hurtboxes=P('Hurtboxes'), Ear=P('Ear'))
    s.node('Skin', 'Node2D', at, 'SerpentSkin', Skin='ExtResource("skin")', PixelSize=0.4, Radius=9.6, NeckRadius=8.2, TailRadius=9.6, z_index=2, **TEXTURE)
    s.node('Hurtboxes', 'Node2D', at)
    for i in range(4):
        s.node(f'Part{i + 1}', 'StaticBody2D', f'{at}/Hurtboxes', 'BossHurtbox', ('Phase',), Phase=P('../../..'))
        s.node('Shape', 'CollisionShape2D', f'{at}/Hurtboxes/Part{i + 1}', shape='SubResource("part")')
    s.node('Head', 'AnimatedSprite2D', at, scale=vec(.4, .4), sprite_frames='ExtResource("head")', animation=pose('closed'), offset=vec(104 - 88, 108 - 148), z_index=2, **TEXTURE)
    s.node('Bite', 'Area2D', at, 'StrikeZone', Size=vec(34, 26))
    s.node('HeadHurtbox', 'StaticBody2D', at, 'BossHurtbox', ('Phase',), Phase=P('../..'))
    s.node('Shape', 'CollisionShape2D', f'{at}/HeadHurtbox', shape='SubResource("head_shape")', position=vec(6, -4))
    s.node('Ear', 'Node2D', at, 'EchoSpot', Size=vec(60, 60))
s.node('Moves', 'Node', 'Worm')
W = dict(Worm=P('../../Real'), Vents=many('../../', VENTS))
s.node('Burst', 'Node', 'Worm/Moves', 'VentBurstMove', ('Worm', 'Vents'), **W)
s.node('Jet', 'Node', 'Worm/Moves', 'HotJetMove', ('Worm', 'Vents'), **W)
s.node('Curtain', 'Node', 'Worm/Moves', 'BubbleCurtainMove', ('Worm', 'Vents'), **W)
s.node('Triple', 'Node', 'Worm/Moves', 'TripleWormMove', ('Worm', 'Vents', 'Decoys'), **W, Decoys=many('../../', DECOYS), EnragedOnly='true', MaxGap=2)
finish(s, 'WormBoss', box('part', 26, 20), box('head_shape', 46, 38))

# ---- 4 land: the dancer who copies people -------------------------------------------------------------------------
s = start('DancerBoss', 'Dancer', 'FormPhase', '눈보라의 무희', 46, 'boss_bear',
          {'calm': 'scenes/boss/DancerFrames.tres', 'fx': 'scenes/player/AttackEffects.tres'}, ('BossFighter', 'WhirlwindMove', 'MirrorDanceMove', 'SwingMove', 'DashMove'), '무희')
s.node('Dancer', 'Node2D', '.', 'FormPhase', ('Fighter', 'Health'), **s.look, Fighter=P('Fighter'), RagePose=pose('bow'), ChangeColor='Color(0.85, 0.95, 1, 1)', StartX=100.0, WalkSpeed=40.0, KeepDistance=85.0,
       StaysAfterFall='true', FallenPose=pose('defeated'), FallenLean=0.0, RageSpeed=1.14, RestTime=0.85, OpeningLines=lines('안녕. 안녕. 안녕?', '이렇게... 웃는 거지? 사람은.'))
health(s, 'Dancer')
fighter(s, 'Dancer', 32, 0.42, (152, 124), (76, 120), (28, 62), (30, 54), WalkAcceleration=900.0, TurnTime=0.02, StrideSpeed=40.0)
s.node('Swing', 'Area2D', 'Dancer/Fighter', 'StrikeZone', position=vec(46, 0), Size=vec(48, 44))
s.node('Moves', 'Node', 'Dancer')
s.node('Fan', 'Node', 'Dancer/Moves', 'SwingMove', ('Fighter', 'Swing'), **F, Swing=P('../../Fighter/Swing'), EffectFrames='ExtResource("fx")', EffectColor='Color(0.85, 1, 1.3, 1)', EffectScale=0.36,
       ApproachSpeed=100.0, ApproachTime=2.2, Reach=72.0, WarnTime=0.64, Swings=1, EnragedSwings=2, Lunge=130.0, Recovery=0.55, WarnPose=pose('raise'), SwingPose=pose('sweep'))
s.node('Whirlwind', 'Node', 'Dancer/Moves', 'WhirlwindMove', ('Fighter',), **F, WarnPose=pose('raise'), FirePose=pose('sweep'))
s.node('Spin', 'Node', 'Dancer/Moves', 'DashMove', ('Fighter',), **F, WarnTime=0.68, Speed=290.0, MaxTime=0.95, Recovery=1.1, Dashes=1, EnragedDashes=2, NextWarnTime=0.55, WarnPose=pose('raise'), DashPose=pose('spin'), TiredPose=pose('bow'))
s.node('Mirror', 'Node', 'Dancer/Moves', 'MirrorDanceMove', ('Fighter',), **F, MaxGap=2)
finish(s, 'DancerBoss', box('body', 28, 62))

# ---- 4 water: the narwhal knight ----------------------------------------------------------------------------------
s = start('KnightBoss', 'Knight', 'KnightPhase', '일각고래 기사', 46, 'boss_serpent', {'head': 'scenes/boss/KnightFrames.tres'},
          ('NarwhalBody', 'BossHurtbox', 'SharedAir', 'SerpentChargeMove', 'HornGuardMove', 'IceFallMove', 'BreatheMove'), '일각고래 기사')
s.e('Texture2D', f'{A}knight_ice.png', 'ice')
s.node('Knight', 'Node2D', '.', 'KnightPhase', ('Body', 'Health', 'Holes'), **s.look, Body=P('Body'), Holes=many('', ('AirA', 'AirB')), StartOffset=vec(120, 0), CruiseSpeed=100.0, RageSpeed=1.12, RestTime=0.8,
       OpeningLines=lines('여기까지 헤엄쳐 온 건 나 말고 네가 처음이다.', '나도 너처럼 위에서 내려왔다. 길 끝에서 그들을 만났고, 곁에 서기로 했지.', '이 앞은 내가 고른 바다다. 창을 받아라.'))
health(s, 'Knight', 0.3)
for n, x in (('AirA', -140), ('AirB', 140)):
    s.node(n, 'Node2D', 'Knight', 'SharedAir', position=vec(x, -112))
s.node('Body', 'Node2D', 'Knight', 'NarwhalBody', ('Head', 'Bite', 'Hurtbox'), z_index=2, Head=P('Head'), Bite=P('Bite'), Hurtbox=P('Hurtbox'), HornReach=40.0)
s.node('Head', 'AnimatedSprite2D', 'Knight/Body', scale=vec(.46, .46), sprite_frames='ExtResource("head")', animation=pose('closed'), offset=vec(148 - 136, 116 - 120), **TEXTURE)
s.node('Bite', 'Area2D', 'Knight/Body', 'StrikeZone', Size=vec(38, 16))
s.node('Hurtbox', 'StaticBody2D', 'Knight/Body', 'BossHurtbox', ('Phase',), Phase=P('../..'))
s.node('Shape', 'CollisionShape2D', 'Knight/Body/Hurtbox', shape='SubResource("body")')
s.node('Moves', 'Node', 'Knight')
s.node('Charge', 'Node', 'Knight/Moves', 'SerpentChargeMove', ('Body',), **B, MaxGap=2, LockTime=0.3, DashSpeed=440.0, LeavesAir='false', SticksInFloor='true')
s.node('Guard', 'Node', 'Knight/Moves', 'HornGuardMove', ('Body',), **B)
s.node('Ice', 'Node', 'Knight/Moves', 'IceFallMove', ('Body',), **B, IceArt='ExtResource("ice")', IceScale=0.42)
s.node('Breathe', 'Node', 'Knight/Moves', 'BreatheMove', ('Body', 'Holes'), **B, Holes=many('../../', ('AirA', 'AirB')))
finish(s, 'KnightBoss', box('body', 66, 34))
print('six scenes written')
