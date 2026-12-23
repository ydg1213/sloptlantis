"""
Connects the sounds of make_sounds.py to the moves and phases of the bosses. Safe to run again.
Run it after make_zone1_scenes.py and make_zone24_scenes.py, which write the bosses of zones 1 to 4 anew.
Usage: python3 -I wire_boss_sounds.py <project_dir>
"""
import re, sys
from pathlib import Path

ROOT = Path(sys.argv[1])
# scene: node path (parent/name): property -> sound
BOSSES = {
    'BearBoss': {
        './Bear': dict(RageSound='bear_roar', FallSound='bear_fall'),
        'Claw': dict(WarnSound='bear_claw', StrikeSound='bear_swipe'), 'Charge': dict(WarnSound='bear_snort', StrikeSound='bear_run'),
        'Pound': dict(WarnSound='bear_rise', StrikeSound='bear_pound'), 'GlitchStep': dict(WarnSound='glitch_mark', StrikeSound='glitch_land')},
    'SerpentBoss': {
        './Serpent': dict(RageSound='serpent_rage', FallSound='serpent_fall'),
        'Charge': dict(AimSound='serpent_charge', WarnSound='serpent_lock', StrikeSound='serpent_dash', BrokenSound='serpent_stun'),
        'Bite': dict(WarnSound='serpent_open', StrikeSound='serpent_bite'), 'Spit': dict(WarnSound='serpent_gather', StrikeSound='serpent_spit')},
    'CaptainBoss': {
        './Captain': dict(RageSound='captain_rage', FallSound='captain_fall'),
        'Throw': dict(WarnSound='captain_wind', StrikeSound='captain_throw', BrokenSound='captain_free'), 'Sweep': dict(WarnSound='captain_whip', StrikeSound='captain_wave'),
        'Leap': dict(WarnSound='captain_jump', StrikeSound='captain_land'), 'Swing': dict(WarnSound='captain_whip', StrikeSound='captain_swing'),
        'Pound': dict(WarnSound='captain_wind', StrikeSound='captain_land')},
    'CrabBoss': {
        './Crab': dict(RageSound='crab_rage', FallSound='crab_fall'),
        'Cannon': dict(WarnSound='crab_aim', StrikeSound='crab_cannon'), 'Pounce': dict(WarnSound='crab_crouch', StrikeSound='crab_pounce'),
        'Roll': dict(WarnSound='crab_hide', StrikeSound='crab_roll', BrokenSound='crab_expel'), 'Spear': dict(WarnSound='crab_spear_aim', StrikeSound='crab_spear')},
    'LizardBoss': {
        './Lizard': dict(RageSound='lizard_rage', FallSound='lizard_fall'),
        'Climb': dict(WarnSound='lizard_crawl', StrikeSound='lizard_drop', BrokenSound='lizard_slip'), 'Tongue': dict(WarnSound='lizard_puff', StrikeSound='lizard_tongue'),
        'Ember': dict(WarnSound='lizard_erupt', StrikeSound='lizard_ember')},
    'WormBoss': {
        './Worm': dict(RageSound='worm_rage', FallSound='worm_fall'),
        'Burst': dict(WarnSound='worm_peek', StrikeSound='worm_burst'), 'Jet': dict(WarnSound='worm_charge', StrikeSound='worm_jet'),
        'Curtain': dict(WarnSound='worm_simmer', StrikeSound='worm_curtain'), 'Triple': dict(WarnSound='worm_peek', StrikeSound='worm_burst')},
    'DancerBoss': {
        './Dancer': dict(RageSound='dancer_rage', FallSound='dancer_fall'),
        'Fan': dict(WarnSound='dancer_pose', StrikeSound='dancer_fan'), 'Whirlwind': dict(WarnSound='dancer_wind', StrikeSound='dancer_gust'),
        'Spin': dict(WarnSound='dancer_twirl', StrikeSound='dancer_spin'), 'Mirror': dict(WarnSound='dancer_twirl', StrikeSound='dancer_spin', BrokenSound='dancer_found')},
    'KnightBoss': {
        './Knight': dict(RageSound='knight_rage', FallSound='knight_fall'),
        'Charge': dict(AimSound='knight_ready', WarnSound='knight_lock', StrikeSound='knight_dash', BrokenSound='knight_stuck'),
        'Guard': dict(WarnSound='knight_thrust_aim', StrikeSound='knight_thrust', ParrySound='knight_parry'), 'Ice': dict(WarnSound='ice_crack')},
    'FinalBoss': {
        './ArmorPhase': dict(FallSound='armor_fall'), './KrakenPhase': dict(RageSound='kraken_rage', FallSound='kraken_fall'), './HumanPhase': dict(RageSound='human_rage', FallSound='human_fall'),
        'Dash': dict(WarnSound='armor_dash', StrikeSound='armor_ram'), 'Fan': dict(WarnSound='armor_aim', StrikeSound='armor_shot'), 'Drop': dict(WarnSound='armor_drop', StrikeSound='armor_land'),
        'Slam': dict(WarnSound='kraken_slam', StrikeSound='kraken_strike'), 'Sweep': dict(WarnSound='kraken_sweep', StrikeSound='kraken_reach'),
        'Beam': dict(AimSound='kraken_aim', WarnSound='kraken_lock', StrikeSound='kraken_beam'), 'Rain': dict(WarnSound='kraken_rain'),
        'Swing': dict(WarnSound='human_swing', StrikeSound='human_slash'), 'Leap': dict(WarnSound='human_leap', StrikeSound='human_land'), 'Geysers': dict(WarnSound='human_call', StrikeSound='geyser')},
}


def wire(path, nodes):
    text = path.read_text()
    used = sorted({s for props in nodes.values() for s in props.values()})
    text = re.sub(r'\[ext_resource [^\n]*path="res://assets/sounds/[^\n]*\n', '', text)
    text = re.sub(r'\n(?:Warn|Strike|Aim|Broken|Parry|Rage|Fall)Sound = [^\n]*', '', text)
    last = list(re.finditer(r'\[ext_resource [^\n]*\n', text))[-1].end()
    text = text[:last] + ''.join(f'[ext_resource type="Resource" path="res://assets/sounds/{s}.tres" id="snd_{s}"]\n' for s in used) + text[last:]
    for node, props in nodes.items():
        name = node.split('/')[-1]; parent = r'parent="\."' if node.startswith('./') else r'parent="[^"]*Moves"'
        head = re.search(rf'\[node name="{name}" [^\n]*{parent}[^\n]*\]\nscript = [^\n]*\n', text)
        assert head, (path.name, node)
        text = text[:head.end()] + ''.join(f'{k} = ExtResource("snd_{v}")\n' for k, v in props.items()) + text[head.end():]
    path.write_text(text)


for scene, nodes in BOSSES.items(): wire(ROOT / f'scenes/boss/{scene}.tscn', nodes)
print('wired', ', '.join(BOSSES))
