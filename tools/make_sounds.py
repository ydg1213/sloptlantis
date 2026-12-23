"""
Makes every short sound of the game from scratch (no recordings): Fisola's voice, hits, and what the bosses give away before they strike.
Usage: python3 make_sounds.py <project_dir> [name ...]     Writes assets/sounds/<name>_<n>.wav and assets/sounds/<name>.tres (SoundEffect).
Needs numpy and scipy. Every sound has its own fixed random seed, so running it again gives the same files.
"""
import sys, zlib
from pathlib import Path
import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 44100
rng = np.random.default_rng(1)


def t_(d): return np.arange(round(d * SR)) / SR
def curve(d, *points):
    """A value over time through (moment 0..1, value) points, smoothly."""
    x = np.linspace(0, 1, round(d * SR)); px, py = zip(*points); i = np.clip(np.searchsorted(px, x, 'right') - 1, 0, len(px) - 2)
    px, py = np.array(px, float), np.array(py, float); u = np.clip((x - px[i]) / (px[i + 1] - px[i]), 0, 1); u = u * u * (3 - 2 * u)
    return py[i] + (py[i + 1] - py[i]) * u
def phase(f): return 2 * np.pi * np.cumsum(f) / SR
def tone(f, parts): p = phase(f); return sum(a * np.sin(k * p) for k, a in parts)
def saw(f, top=9000):
    p = phase(f); n = int(max(1, min(60, top / max(f.max(), 20)))); return sum(np.sin(k * p) / k for k in range(1, n + 1)) * .6
def noise(d): return rng.standard_normal(round(d * SR)) * .4
def band(x, lo, hi, order=2): return signal.sosfilt(signal.butter(order, [lo, min(hi, SR * .45)], 'band', fs=SR, output='sos'), x)
def low(x, f, order=2): return signal.sosfilt(signal.butter(order, f, fs=SR, output='sos'), x)
def high(x, f, order=2): return signal.sosfilt(signal.butter(order, f, 'high', fs=SR, output='sos'), x)
def sweep(x, f, q=2.5):
    """A band-pass whose middle moves along f (state variable filter)."""
    out = np.empty_like(x); lo = bd = 0.; g = 2 * np.sin(np.pi * np.minimum(f, SR / 7) / SR); d = 1 / q
    for i in range(len(x)):
        lo += g[i] * bd; hi = x[i] - lo - d * bd; bd += g[i] * hi; out[i] = bd
    return out
def fall(d, tau, attack=.002): t = t_(d); return np.minimum(1, t / attack) * np.exp(-t / tau)
def swell(d, up=.2, down=.3): return curve(d, (0, 0), (up, 1), (1 - down, 1), (1, 0))
def formants(x, *f): return sum(a * band(x, c * .86, c * 1.16) for c, a in f)
def mix(*layers):
    n = max(int(at * SR) + len(x) for at, x in layers); out = np.zeros(n)
    for at, x in layers: i = int(at * SR); out[i:i + len(x)] += x
    return out
def room(x, size=.35, wet=.25, dark=2600):
    tail = low(noise(size) * np.exp(-t_(size) / (size / 4)), dark); tail /= np.sqrt((tail ** 2).sum()) + 1e-9
    w = signal.fftconvolve(x, tail); w[:len(x)] += x / max(wet, 1e-6); return w * wet
def rough(x, rate, depth): return x * (1 - depth + depth * (.5 + .5 * np.sin(2 * np.pi * rate * t_(len(x) / SR)[:len(x)] + 2 * low(noise(len(x) / SR)[:len(x)], 12))))
def crush(x, hold, levels):
    i = (np.arange(len(x)) // hold) * hold; return np.round(x[i] * levels) / levels
def drive(x, k): return np.tanh(x * k) / np.tanh(k)


# ---- Fisola: a small whale. Pure, gliding tones with a soft breath ----
def hum_note(d, *points, breath=.05):
    f = curve(d, *points) * (1 + .012 * np.sin(2 * np.pi * 5.4 * t_(d)) * curve(d, (0, 0), (.4, 1), (1, 1)))
    v = tone(f, ((1, 1), (2, .32), (3, .1), (4, .05))) + tone(f * 1.004, ((1, .25),))
    return (v + breath * band(noise(d), 700, 2600)) * swell(d, .18, .42)
def hum(*notes): return room(mix(*notes), .7, .32, 2200)
def fisola_calm(i):
    return [lambda: hum((0, hum_note(.42, (0, 392), (.5, 494), (1, 440))), (.36, hum_note(.62, (0, 440), (.35, 523), (1, 349)))),
            lambda: hum((0, hum_note(.8, (0, 349), (.4, 466), (.7, 440), (1, 330)))),
            lambda: hum((0, hum_note(.3, (0, 440), (1, 523))), (.25, hum_note(.3, (0, 523), (1, 440))), (.5, hum_note(.5, (0, 440), (.4, 466), (1, 392))))][i]()
def fisola_ask(i):
    return [lambda: hum((0, hum_note(.34, (0, 440), (1, 415))), (.3, hum_note(.55, (0, 415), (.4, 494), (1, 740)))),
            lambda: hum((0, hum_note(.7, (0, 392), (.45, 440), (1, 698))))][i]()
def fisola_shout(i):
    return [lambda: hum((0, hum_note(.22, (0, 523), (1, 784), breath=.1)), (.19, hum_note(.55, (0, 784), (.25, 880), (1, 587), breath=.1))),
            lambda: hum((0, hum_note(.55, (0, 587), (.3, 932), (1, 659), breath=.1)))][i]()
def fisola_hurt(i):
    top = (1040, 1120, 980)[i]; d = .24
    f = curve(d, (0, top * .72), (.18, top), (1, top * .46)); v = drive(tone(f, ((1, 1), (2, .45), (3, .22), (5, .06))), 1.4) * fall(d, .1, .006)
    return room(mix((0, v), (0, .9 * thump(.16, 210, 80, .05)), (0, .35 * band(noise(.05), 900, 4000) * fall(.05, .015))), .25, .4)
def fisola_faint(i):
    d = 1.1; f = curve(d, (0, 700), (.15, 780), (1, 185)); return room(tone(f, ((1, 1), (2, .3), (3, .1))) * curve(d, (0, 0), (.06, 1), (.5, .7), (1, 0)), .9, .4)


# ---- hits ----
def thump(d, f0, f1, tau): return tone(f1 + (f0 - f1) * np.exp(-t_(d) / (tau * .5)), ((1, 1), (2, .18))) * fall(d, tau)
def drop(at, f, d=.07): return at, .28 * tone(curve(d, (0, f), (1, f * 1.7)), ((1, 1),)) * fall(d, .025, .004)
def strike(i):
    f = (1., 1.12, .92, 1.05)[i]
    slap = sweep(noise(.14), curve(.14, (0, 3300 * f), (1, 600 * f)), 1.6) * fall(.14, .032)
    return mix((0, 1.1 * slap), (0, .95 * thump(.16, 230 * f, 85 * f, .05)), drop(.05, 900 * f), drop(.09, 1300 * f, .05))
def strike_heavy(i):
    f = (1., .92)[i]
    slap = sweep(noise(.4), curve(.4, (0, 2600 * f), (1, 260 * f)), 1.4) * fall(.4, .09)
    return room(mix((0, 1.2 * slap), (0, 1.3 * drive(thump(.42, 190 * f, 46 * f, .13), 2)), (0, .4 * high(noise(.03), 2500) * fall(.03, .008)), drop(.1, 700), drop(.16, 1000), drop(.2, 1400, .05)), .4, .5)
def blocked(i):
    f = (1180, 1290, 1090)[i]; d = .34; t = t_(d)
    ring = sum(a * np.sin(2 * np.pi * f * k * t) * np.exp(-t / tau) for k, a, tau in ((1, .6, .11), (2.76, .42, .07), (5.4, .22, .035), (.52, .35, .05), (1.51, .22, .09)))
    return mix((0, ring), (0, .7 * high(noise(.02), 3000) * fall(.02, .004)), (0, .5 * thump(.08, 330, 180, .025)))


# ---- building blocks of the bosses ----
def growl(d, *pitch, formant=(330, 850), rate=27, breath=.25):
    f = curve(d, *pitch); x = saw(f, 5000) + breath * noise(d)
    return drive(rough(formants(x, (formant[0], 1.3), (formant[1], .7), (2300, .15)) + .35 * low(x, 190), rate, .55), 2.4)
def whoosh(d, lo, hi, peak=.55, q=1.7): return sweep(noise(d), curve(d, (0, lo), (peak, hi), (1, lo * 1.2)), q) * curve(d, (0, 0), (peak, 1), (1, 0))
def boom(d=.6, f=95, tau=.17): return mix((0, 1.3 * drive(thump(d, f * 1.9, f * .42, tau), 2.4)), (0, .8 * low(noise(d), 700) * fall(d, tau * .55)), (0, .4 * band(noise(.05), 900, 3500) * fall(.05, .012)))
def servo(d, f0, f1): f = curve(d, (0, f0), (1, f1)); return (.55 * low(saw(f), 2600) + .35 * tone(f * 3.02, ((1, 1),)) * (.6 + .4 * np.sin(2 * np.pi * 38 * t_(d)))) * swell(d, .12, .15)
def click(f=2400): return band(noise(.03), f * .6, f * 1.6) * fall(.03, .005) * 1.6
def voice(d, *pitch, shape=((720, 1.), (1180, .7), (2500, .25)), breath=.18): x = saw(curve(d, *pitch), 7000) + breath * noise(d); return drive(formants(x, *shape) + .2 * low(x, 260), 1.8)
def bubbles(d, n, lo, hi):
    at = np.sort(rng.uniform(0, d * .8, n)); return mix(*[(a, rng.uniform(.25, .7) * tone(curve(.09, (0, f), (1, f * 1.8)), ((1, 1), (2, .1))) * fall(.09, .03, .006)) for a, f in zip(at, rng.uniform(lo, hi, n))])


# ---- the bear ----
def bear_claw(i): return growl(.42, (0, 88), (.5, 128), (1, 104)) * curve(.42, (0, 0), (.12, .8), (.85, 1), (1, 0))
def bear_swipe(i): return mix((0, 1.4 * whoosh(.24, 380, 1700, .35)), (.02, .5 * growl(.2, (0, 140), (1, 90)) * fall(.2, .07)))
def bear_snort(i): return mix(*[(a, 1.1 * formants(noise(.17), (420, 1.4), (1100, .8)) * swell(.17, .15, .6) + .5 * growl(.17, (0, 78), (1, 66)) * swell(.17, .15, .5)) for a in (0, .24)])
def bear_run(i): return mix((0, growl(.6, (0, 105), (.3, 150), (1, 95)) * curve(.6, (0, 0), (.08, 1), (1, 0))), *[(a, .8 * thump(.14, 120, 50, .045)) for a in (0, .14, .28, .42)])
def bear_rise(i): return growl(.6, (0, 70), (1, 170), formant=(380, 980)) * curve(.6, (0, 0), (.8, 1), (1, .1))
def bear_pound(i): return room(boom(.7, 85, .2), .5, .5)
def bear_roar(i): return room(mix((0, growl(1.3, (0, 95), (.25, 185), (.6, 160), (1, 70), formant=(480, 1150), rate=33, breath=.45) * curve(1.3, (0, 0), (.1, 1), (.65, .9), (1, 0))), (.85, .8 * stutter(.55, 300))), .9, .45)
def bear_fall(i): return room(mix((0, growl(1.1, (0, 130), (.2, 150), (1, 48)) * curve(1.1, (0, 0), (.08, 1), (1, 0))), (.7, .8 * boom(.5, 80, .15))), .8, .45)
def stutter(d, f):
    n = int(d / .045) + 1; steps = np.repeat(rng.choice((.5, 1, 1.5, 2, 3, 4.02), n), int(.045 * SR))[:round(d * SR)] * f
    gate = np.repeat(rng.choice((1, 1, 1, 0), n), int(.045 * SR))[:round(d * SR)]
    return low(crush(np.sign(np.sin(phase(steps))) * .5 + .3 * noise(d), 9, 5) * gate, 6500) * curve(d, (0, 0), (.05, 1), (.8, .8), (1, 0))
def glitch_mark(i): return stutter(.5, 420)
def glitch_land(i): return mix((0, boom(.5, 100, .13)), (0, .5 * stutter(.3, 180)))


# ---- the sea serpent ----
def hiss(d, lo=2600, hi=7200, flutter=31): return rough(band(noise(d), lo, hi), flutter, .5) * 1.5
def serpent_charge(i):
    d = 1.15; f = curve(d, (0, 210), (.7, 520), (1, 900)); m = tone(f, ((1, 1), (1.5, .3), (2, .35), (3, .2)))
    return room(rough(m, 19, .4) * curve(d, (0, 0), (.3, .5), (.95, 1), (1, 0)), .5, .4, 1800)
def serpent_lock(i): return mix((0, .9 * tone(curve(.13, (0, 1250), (1, 1320)), ((1, 1), (2, .4))) * fall(.13, .06)), (.14, 1.0 * tone(curve(.16, (0, 1650), (1, 1760)), ((1, 1), (2, .4))) * fall(.16, .08)))
def serpent_dash(i): return room(mix((0, 1.3 * whoosh(.55, 220, 1500, .2, 1.3)), (0, .7 * voice(.45, (0, 520), (.2, 760), (1, 240), shape=((900, 1), (1900, .8)), breath=.5) * fall(.45, .16, .01))), .5, .4, 1800)
def serpent_open(i): return mix((0, hiss(.38) * curve(.38, (0, 0), (.6, 1), (1, .1))), (0, .4 * voice(.38, (0, 170), (1, 330), shape=((650, 1), (1500, .5))) * swell(.38)))
def serpent_bite(i): return mix((0, whoosh(.2, 500, 1900, .4)), (.03, 1.1 * click(1800)), (.05, .8 * thump(.12, 260, 110, .04)))
def serpent_gather(i): return bubbles(.3, 7, 260, 560) * 1.3
def serpent_spit(i): return mix((0, .9 * tone(curve(.16, (0, 620), (1, 190)), ((1, 1), (2, .3))) * fall(.16, .06)), (0, .7 * band(noise(.1), 700, 2600) * fall(.1, .03)))
def serpent_rage(i): return room(voice(1., (0, 260), (.3, 640), (.6, 560), (1, 210), shape=((800, 1), (1700, .9), (3100, .35)), breath=.6) * curve(1., (0, 0), (.1, 1), (.6, .9), (1, 0)), .8, .45, 2400)
def serpent_stun(i): return room(mix((0, blocked(0)), (0, strike_heavy(0)), (.05, .7 * voice(.6, (0, 700), (1, 170), shape=((800, 1), (1700, .7))) * fall(.6, .22, .01))), .5, .5)
def serpent_fall(i): return room(voice(1.3, (0, 520), (.15, 600), (1, 90), shape=((700, 1), (1500, .7)), breath=.4) * curve(1.3, (0, 0), (.06, 1), (1, 0)), 1., .45, 1700)


# ---- the man in armour ----
def armor_dash(i): return mix((0, .9 * servo(.42, 130, 420)), (0, .6 * click()), (.36, .5 * click(1500)))
def armor_ram(i): return mix((0, 1.4 * whoosh(.5, 200, 1300, .16, 1.2)), (0, .8 * boom(.35, 120, .08)))
def armor_aim(i): return mix((0, click(1900)), (.09, click(2600)), (.08, .7 * servo(.3, 300, 760)))
def armor_shot(i): return mix((0, 1.1 * drive(tone(curve(.16, (0, 1500), (.3, 480), (1, 160)), ((1, 1), (2, .5), (3, .25))) * fall(.16, .05), 2)), (0, .9 * band(noise(.12), 700, 5000) * fall(.12, .03)), (0, .7 * thump(.14, 200, 70, .04)))
def armor_drop(i): d = .36; return .9 * tone(curve(d, (0, 480), (1, 1250)), ((1, 1), (2.01, .4), (3.02, .2))) * curve(d, (0, 0), (.85, 1), (1, 0)) + .4 * whoosh(d, 500, 2400, .85)
def armor_land(i): return room(mix((0, boom(.6, 100, .16)), (0, .45 * blocked(2))), .5, .5)
def armor_fall(i): return room(mix((0, servo(.9, 420, 60)), (.1, .6 * blocked(1)), (.55, .8 * boom(.5, 90, .14)), (.7, .4 * blocked(2))), .6, .5)


# ---- the mechanical kraken ----
def leviathan(d, *pitch, open_=(260, 620), throb=9, breath=.35):
    """The voice of something the size of a hill: a throat far below ours, two more an octave and a fifth apart under it, all a little out of tune."""
    f = curve(d, *pitch) * (1 + .02 * low(noise(d), 7) / .02 * .35)
    throat = sum(a * saw(f * k * (1 + .006 * np.sin(2 * np.pi * r * t_(d))), 4200) for k, a, r in ((1, 1., 3.1), (1.007, .8, 2.3), (.5, .9, 1.7), (1.498, .35, 2.9)))
    air = band(noise(d), 60, 420) * 2.2
    x = rough(throat + breath * air, throb, .55); mouth = curve(d, (0, 0), (.4, 1), (1, .15))
    vowel = formants(x, (open_[0] * .6, 1.), (open_[0], .9)) * (1 - .6 * mouth) + formants(x, (open_[0], .8), (open_[1], .75), (open_[1] * 1.9, .22)) * mouth
    return drive(.55 * low(x, 170) + 2.6 * vowel + .5 * band(x, 700, 2400), 2.6)
def deep_room(x, size, wet, dark):
    """A room whose tail leaves the deepest part to the sound itself, so that a blow keeps its edge."""
    tail = room(x, size, 1., dark); tail[:len(x)] -= x; return mix((0, x), (.02, wet * high(tail, 130)))
def abyss(x, size=1.4, wet=.5): return deep_room(x, size, wet, 1500)
def quake(d, f=52): return drive(tone(curve(d, (0, f * 1.5), (.2, f), (1, f * .7)), ((1, 1), (2, .5), (3, .22))), 1.8) * fall(d, d * .35, .012)
def kraken_slam(i): d = .7; return abyss(mix((0, leviathan(d, (0, (52, 58)[i]), (.7, (86, 94)[i]), (1, 80), throb=11) * curve(d, (0, 0), (.15, .6), (.85, 1), (1, 0))), (0, .5 * quake(.5, 48))), .9, .4)
def kraken_strike(i): return mix((0, 1.1 * whoosh(.18, 500, 1800, .3)), (.06, boom(.5, (95, 86)[i], .13)))
def kraken_sweep(i): d = .95; return abyss(mix((0, leviathan(d, (0, 88), (.35, 74), (1, 44), open_=(220, 520), throb=7) * swell(d, .12, .25)), (.05, .55 * sweep(noise(.8), curve(.8, (0, 110), (.6, 380), (1, 160)), 1.1) * swell(.8, .4, .2))), 1., .42)
def kraken_reach(i): return 1.5 * whoosh(.45, 260, 1200, .25, 1.1) + .5 * low(noise(.45), 260) * fall(.45, .15, .02)
def kraken_aim(i): d = .95; f = curve(d, (0, 240), (1, 980)); return (tone(f, ((1, .8), (2, .3))) + .4 * tone(f * 1.012, ((1, 1),))) * curve(d, (0, 0), (.3, .5), (.95, 1), (1, 0))
def kraken_lock(i): return mix(*[(a, .9 * tone(np.full(int(.07 * SR), 1480.), ((1, 1), (3, .3))) * fall(.07, .035)) for a in (0, .1, .2)])
def kraken_beam(i): d = .55; return mix((0, drive(.8 * saw(curve(d, (0, 340), (.1, 210), (1, 170)), 6000) + .8 * band(noise(d), 1200, 6000), 1.6) * curve(d, (0, 0), (.03, 1), (.75, .85), (1, 0))), (0, boom(.35, 120, .08)))
def kraken_rain(i): d = .95; return abyss(mix((0, leviathan(d, (0, 42), (.4, 60), (1, 38), open_=(180, 400), throb=5.5, breath=.6) * swell(d, .2, .3)), (.1, .5 * low(bubbles(.7, 9, 60, 150), 500))), 1.1, .45)
def kraken_rage(i): d = 2.3; return abyss(mix((0, leviathan(d, (0, 46), (.18, 104), (.6, 92), (1, 38), open_=(320, 760), throb=13, breath=.6) * curve(d, (0, 0), (.1, 1), (.65, .95), (1, 0))), (0, .9 * quake(1.1, 46)), (.35, .4 * leviathan(1.7, (0, 70), (.3, 139), (1, 56), open_=(420, 950), throb=17) * swell(1.7, .2, .5))), 2., .5)
def kraken_fall(i): d = 2.8; return abyss(mix((0, leviathan(d, (0, 98), (.12, 110), (.5, 66), (1, 26), open_=(300, 700), throb=8, breath=.6) * curve(d, (0, 0), (.05, 1), (.5, .8), (1, 0))), *[(a, .8 * boom(.6, rng.uniform(55, 85), .17)) for a in (.15, .6, 1.05, 1.6)], (2.1, 1.2 * quake(1.2, 42))), 2.2, .5)


# ---- the man himself ----
def iron(d, f, tau=.25): return sum(a * tone(np.full(round(d * SR), f * k), ((1, 1),)) * fall(d, tau / (1 + .12 * n), .003) for n, (k, a) in enumerate(((1, 1), (1.52, .8), (2.31, .8), (2.76, .8), (3.93, .7), (5.18, .55), (6.7, .4), (8.9, .25))))
def heave(d, lo, hi, peak=.5):
    """A slab of steel pushing the air aside: a low, wide rush that beats, and the metal humming inside it."""
    push = sweep(noise(d), curve(d, (0, lo), (peak, hi), (1, lo)), 1.2) + .7 * sweep(noise(d), curve(d, (0, lo * .5), (peak, hi * .4), (1, lo * .5)), 1.5)
    hum = tone(curve(d, (0, 74), (peak, 98), (1, 66)), ((1, .6), (1.52, .5), (2.76, .5), (3.93, .4), (5.18, .3), (6.7, .2)))
    return (1.5 * push + .45 * hum + .5 * sweep(noise(d), curve(d, (0, hi), (peak, hi * 3), (1, hi)), 1.)) * curve(d, (0, 0), (peak, 1), (1, 0))
def human_swing(i): return deep_room(mix((0, .8 * iron(.42, 118, .16)), (0, .5 * band(noise(.3), 500, 1700) * swell(.3, .2, .6)), (.06, 1. * heave(.44, 90, 300, .75))), .35, .35, 1800)
def human_slash(i): return deep_room(mix((0, 1.5 * heave(.42, 130, (760, 660)[i], .28)), (.05, .8 * thump(.3, 125, 44, .1)), (.09, .5 * iron(.6, (96, 88)[i], .24))), .5, .42, 1900)
def human_leap(i): return deep_room(mix((0, .5 * iron(.4, 132, .14)), (0, .7 * thump(.2, 120, 50, .06)), (.04, 1.1 * heave(.42, 100, 420, .6))), .35, .35, 1800)
def human_land(i): return deep_room(mix((0, 1. * boom(.7, 82, .16)), (0, .8 * click(1500)), (.004, .8 * iron(.9, 92, .3)), (.004, .5 * iron(.4, 213, .1)), (.05, .35 * low(noise(.5), 420) * fall(.5, .16, .01))), .8, .48, 2000)
def human_call(i): return deep_room(mix((0, .6 * iron(.55, 104, .24)), (0, 1. * heave(.5, 80, 260, .8)), (.3, .5 * quake(.35, 50))), .5, .42, 1700)
def geyser(i): return mix((0, 1.2 * sweep(noise(.42), curve(.42, (0, 500), (.2, (1700, 1450)[i]), (1, 500)), 1.) * fall(.42, .13, .012)), (0, .6 * thump(.2, 150, 60, .06)))
def human_rage(i): return room(mix((0, voice(1.1, (0, 150), (.2, 260), (.7, 245), (1, 130), breath=.35) * curve(1.1, (0, 0), (.06, 1), (.7, .9), (1, 0))), (0, .8 * whoosh(1., 200, 1500, .3, 1.))), .8, .45)
def human_fall(i): return room(voice(.9, (0, 230), (.2, 215), (1, 85), breath=.4) * curve(.9, (0, 0), (.05, 1), (1, 0)), .9, .45)


# ---- zones 2 to 4 ----
def chain(d, n, lo=1500, hi=3400): return mix(*[(a, rng.uniform(.4, .9) * tone(curve(.06, *[(k, f) for f in [rng.uniform(lo, hi)] for k in (0, 1)]), ((1, 1), (2.76, .5))) * fall(.06, .014)) for a in np.linspace(0, d, n)])
def clang(f, d=.5): return tone(curve(d, (0, f), (1, f)), ((1, 1), (2.76, .6), (5.4, .3), (.5, .4))) * fall(d, d * .25)
def chime(f, d=.5): return tone(curve(d, (0, f), (1, f)), ((1, 1), (2.01, .3), (3.9, .22))) * fall(d, d * .3, .003)
def wood(f): return mix((0, tone(curve(.12, (0, f), (1, f)), ((1, 1), (2.4, .5), (3.9, .25))) * fall(.12, .03)), (0, .4 * click(f * 4)))
def ghost(d, *pitch): return voice(d, *pitch, shape=((360, 1), (760, .7), (2200, .15)), breath=.7)
def captain_wind(i): return mix((0, .8 * ghost(.6, (0, 92), (1, 138)) * swell(.6, .2, .2)), (0, .8 * chain(.5, 9)))
def captain_throw(i): return room(mix((0, 1.2 * whoosh(.4, 200, 1100, .3)), (0, .5 * chain(.35, 12)), (.24, .9 * clang(210, .45)), (.24, boom(.4, 95, .1))), .4, .45)
def captain_free(i): return room(mix((0, clang(470, .7)), (.02, .8 * strike_heavy(0)), (.1, chain(.6, 16, 1100, 2600))), .6, .5)
def captain_whip(i): return mix((0, chain(.45, 14)), (0, .5 * ghost(.4, (0, 110), (1, 80)) * swell(.4)))
def captain_wave(i): return mix((0, 1.1 * whoosh(.35, 300, 1500, .25)), (.03, .8 * chain(.3, 14, 900, 2300)), (0, .7 * thump(.2, 150, 60, .06)))
def captain_jump(i): return mix((0, ghost(.42, (0, 84), (1, 170)) * curve(.42, (0, 0), (.8, 1), (1, 0))), (.05, .5 * chain(.3, 6)))
def captain_land(i): return room(mix((0, boom(.65, 82, .18)), (.02, .5 * clang(160, .4))), .5, .5)
def captain_swing(i): return mix((0, 1.4 * whoosh(.3, 260, 1500, .35, 1.3)), (.05, .35 * clang(320, .3)))
def captain_rage(i): return room(mix((0, ghost(1.2, (0, 80), (.3, 190), (.7, 170), (1, 70)) * curve(1.2, (0, 0), (.1, 1), (.7, .9), (1, 0))), (.15, .6 * clang(180, .9)), (.1, .5 * chain(.8, 18))), 1., .5)
def captain_fall(i): return room(mix((0, ghost(1.4, (0, 160), (.2, 150), (1, 46)) * curve(1.4, (0, 0), (.05, 1), (1, 0))), (.5, .7 * chain(.5, 14)), (.75, .8 * boom(.5, 80, .14))), 1., .45)

def crab_aim(i): return mix(*[(a, wood(f)) for a, f in ((0, 330), (.09, 410), (.18, 520))], (.05, .5 * rough(band(noise(.4), 700, 1900), 22, .8) * swell(.4)))
def crab_cannon(i): return room(mix((0, boom(.45, (120, 108)[i], .1)), (0, .5 * bubbles(.35, 8, 200, 480))), .4, .4, 1500)
def crab_crouch(i): return mix(*[(a, .8 * wood(f)) for a, f in ((0, 240), (.07, 280), (.14, 330), (.21, 390))], (0, .5 * growl(.4, (0, 70), (1, 120)) * swell(.4)))
def crab_pounce(i): return mix((0, 1.2 * whoosh(.4, 200, 1000, .25)), (0, .6 * thump(.18, 170, 70, .05)))
def crab_hide(i): return mix((0, .8 * wood(200)), (.12, .7 * wood(180)), (.1, .8 * tone(curve(.32, (0, 420), (1, 880)), ((1, 1), (2, .3))) * swell(.32, .2, .2)))
def crab_roll(i): return mix((0, rough(low(noise(.7), 500), 17, .9) * fall(.7, .25, .02) * 1.4), *[(a, .7 * wood(rng.uniform(150, 260))) for a in (0, .13, .27, .42)])
def crab_expel(i): return room(mix((0, chime(1320, .4)), (.04, .8 * wood(300)), (.06, bubbles(.5, 16, 300, 900)), (.05, .8 * whoosh(.4, 300, 1600, .3))), .5, .45, 2000)
def crab_spear_aim(i): return mix((0, wood(420)), (.1, .8 * tone(curve(.26, (0, 520), (1, 1040)), ((1, 1), (2, .3))) * swell(.26, .2, .15)))
def crab_spear(i): return mix((0, 1.4 * whoosh(.24, 500, 2300, .25)), (.02, .6 * wood(260)))
def crab_rage(i): return room(mix(*[(a, 1.1 * wood(rng.uniform(130, 330))) for a in (0, .06, .11, .19, .24, .33)], (.05, growl(.9, (0, 90), (.3, 170), (1, 80)) * swell(.9, .1, .4))), .7, .45, 2200)
def crab_fall(i): return room(mix((0, growl(1., (0, 120), (1, 45)) * fall(1., .4, .04)), *[(a, wood(rng.uniform(110, 260))) for a in (.2, .33, .45, .6, .72)], (.7, .7 * boom(.4, 80, .1))), .8, .45, 1800)

def lizard_crawl(i): return mix((0, .9 * rough(hiss(.4, 1800, 5200), 26, .7) * swell(.4)), (.02, .6 * growl(.36, (0, 90), (1, 150)) * swell(.36)))
def lizard_drop(i): return room(mix((0, boom(.6, 88, .17)), (0, .5 * hiss(.35, 1500, 6000) * fall(.35, .1))), .5, .45)
def lizard_slip(i): return room(mix((0, .9 * hiss(.6, 2200, 8000) * fall(.6, .22, .01)), (0, .8 * growl(.5, (0, 210), (1, 90)) * fall(.5, .2, .01)), (.35, .7 * boom(.35, 95, .09))), .5, .45)
def lizard_puff(i): return mix((0, rough(tone(curve(.45, (0, 120), (1, 235)), ((1, 1), (2, .6), (3, .3))), 31, .6) * curve(.45, (0, 0), (.85, 1), (1, 0))), (0, .4 * low(noise(.45), 600) * swell(.45)))
def lizard_tongue(i): return mix((0, 1.3 * whoosh(.18, 600, 3000, .25)), (.07, 1.1 * click(2000)), (.07, .5 * thump(.1, 280, 120, .03)))
def lizard_erupt(i): return mix((0, low(noise(.55), 300) * curve(.55, (0, 0), (.9, 1), (1, .2)) * 1.6), (0, .6 * growl(.55, (0, 60), (1, 140)) * curve(.55, (0, 0), (.9, 1), (1, 0))))
def lizard_ember(i): return mix((0, boom(.4, (125, 112)[i], .09)), (.02, .5 * hiss(.4, 1200, 5000) * fall(.4, .14)))
def lizard_rage(i): return room(mix((0, growl(1.2, (0, 90), (.25, 210), (.7, 180), (1, 70), formant=(520, 1400), rate=39, breath=.5) * curve(1.2, (0, 0), (.08, 1), (.7, .9), (1, 0))), (.05, .5 * boom(.6, 90, .16))), .8, .45)
def lizard_fall(i): return room(mix((0, growl(1.2, (0, 170), (1, 48), formant=(460, 1200)) * curve(1.2, (0, 0), (.06, 1), (1, 0))), (.6, .7 * hiss(.7, 1500, 5000) * fall(.7, .25, .05)), (.7, .7 * boom(.4, 78, .12))), .8, .45)

def worm_peek(i): return mix((0, .8 * servo(.3, 180, 420)), (.02, .9 * bubbles(.35, 9, 200, 480)))
def worm_burst(i): return room(mix((0, boom(.4, 100, .1)), (0, 1.1 * whoosh(.4, 240, 1500, .2, 1.2)), (.03, .5 * voice(.35, (0, 300), (1, 150), shape=((700, 1), (1600, .7)), breath=.5) * fall(.35, .13, .01))), .4, .4, 1900)
def worm_charge(i): return mix((0, .9 * servo(.5, 220, 900)), (.1, click(2300)), (.25, click(2700)), (.4, click(3100)))
def worm_jet(i): d = .55; return mix((0, sweep(noise(d), curve(d, (0, 900), (.15, 2600), (1, 1300)), 1.) * curve(d, (0, 0), (.04, 1), (.75, .8), (1, 0)) * 1.4), (0, .7 * boom(.35, 110, .09)))
def worm_simmer(i): return bubbles(.6, 18, 160, 420) * 1.3
def worm_curtain(i): return mix((0, bubbles(.5, 26, 260, 900)), (0, .9 * sweep(noise(.5), curve(.5, (0, 400), (.3, 1500), (1, 600)), 1.) * fall(.5, .2, .02)))
def worm_clogged(i): return room(mix((0, boom(.6, 105, .14)), (.02, .8 * clang(290, .5)), (.12, .8 * voice(.6, (0, 420), (1, 130), shape=((700, 1), (1600, .7)), breath=.5) * fall(.6, .24, .01)), (.2, .6 * stutter(.3, 300))), .6, .45)
def worm_rage(i): return room(mix((0, voice(1.1, (0, 150), (.3, 330), (.7, 290), (1, 120), shape=((600, 1), (1400, .8), (2700, .3)), breath=.5) * curve(1.1, (0, 0), (.1, 1), (.7, .9), (1, 0))), (0, .7 * servo(1.1, 110, 640))), .8, .45, 2200)
def worm_fall(i): return room(mix((0, servo(1.2, 620, 50)), (0, .8 * voice(1.2, (0, 340), (1, 70), shape=((600, 1), (1400, .7)), breath=.5) * fall(1.2, .5, .04)), (.6, .7 * boom(.4, 85, .12)), (.3, .6 * bubbles(.8, 14, 140, 380))), .9, .45, 1800)

def music_box(*notes, step=.11, bend=1.): return mix(*[(i * step, chime(f * bend ** i, .55)) for i, f in enumerate(notes)])
def dancer_pose(i): return music_box(1047, 1319, 1245, step=.12, bend=.985)
def dancer_fan(i): return mix((0, 1.4 * whoosh(.24, 700, 3600, (.3, .4)[i])), (.04, .35 * chime((2093, 1865)[i], .3)))
def dancer_wind(i): return mix((0, 1.1 * whoosh(.55, 500, 2200, .7, 1.3)), (0, .5 * music_box(1568, 1480, step=.14)))
def dancer_gust(i): return mix((0, 1.3 * sweep(rough(noise(.6), 13, .6), curve(.6, (0, 700), (.3, 1900), (1, 800)), 1.4) * fall(.6, .24, .02)))
def dancer_twirl(i): return music_box(1319, 1568, 1976, 1865, step=.075, bend=.99)
def dancer_spin(i): return mix((0, 1.2 * sweep(rough(noise(.6), 9, .8), curve(.6, (0, 800), (.4, 2600), (1, 900)), 1.5) * swell(.6, .1, .3)), (0, .35 * music_box(1319, 1245, 1319, step=.12)))
def dancer_found(i): return room(mix((0, strike_heavy(0)), (0, .9 * chime(2637, .5)), (.05, .8 * chime(1760, .6)), *[(a, .6 * chime(rng.uniform(1500, 3600), .25)) for a in (.08, .13, .19, .27, .36)]), .7, .5)
def dancer_rage(i): return room(mix((0, music_box(1047, 1319, 1245, 988, 932, step=.15, bend=.97)), (.1, .6 * voice(1., (0, 330), (.5, 392), (.7, 300), (1, 415), shape=((850, 1), (1300, .8), (2900, .3)), breath=.3) * swell(1., .2, .3))), 1., .5)
def dancer_fall(i): return room(mix((0, music_box(1319, 1245, 1109, 988, 831, 659, step=.2, bend=.965)), (1.1, .5 * chime(440, .8))), 1.2, .5)

def knight_ready(i): return mix((0, .8 * clang(620, .3)), (.06, .8 * tone(curve(.85, (0, 260), (.7, 420), (1, 780)), ((1, 1), (2, .4), (3, .15))) * curve(.85, (0, 0), (.4, .5), (.95, 1), (1, 0))))
def knight_lock(i): return mix((0, clang(1180, .25)), (.12, clang(1570, .3)))
def knight_dash(i): return room(mix((0, 1.4 * whoosh(.5, 260, 1800, .18, 1.3)), (0, .6 * voice(.4, (0, 260), (1, 170), breath=.4) * fall(.4, .15, .01))), .4, .4, 2200)
def knight_stuck(i): return room(mix((0, clang(780, .6)), (0, strike_heavy(1)), (.2, .8 * boom(.45, 95, .1)), (.22, .6 * chime(2100, .5))), .6, .5)
def knight_thrust_aim(i): return mix((0, clang(930, .22)), (.05, .7 * tone(curve(.3, (0, 500), (1, 1000)), ((1, 1), (2, .35))) * swell(.3, .2, .15)))
def knight_thrust(i): return mix((0, 1.5 * whoosh(.24, 600, 2900, .25)), (.02, .35 * clang(1250, .25)))
def knight_parry(i): return room(mix((0, clang(1480, .5)), (0, .7 * clang(990, .5)), (0, .7 * click(3000))), .3, .4)
def ice_crack(i): return mix(*[(a, .9 * click(rng.uniform(1800, 4200))) for a in (0, .04, .11, .15, .24)], (0, .5 * chime((1760, 1975)[i], .4)))
def knight_rage(i): return room(mix((0, voice(1.1, (0, 180), (.25, 330), (.7, 300), (1, 160), shape=((560, 1), (1150, .8), (2600, .25)), breath=.3) * curve(1.1, (0, 0), (.1, 1), (.7, .9), (1, 0))), *[(a, .6 * chime(rng.uniform(1300, 2900), .4)) for a in (.5, .57, .66, .74, .85)]), .9, .5, 2600)
def knight_fall(i): return room(mix((0, voice(1.4, (0, 300), (.2, 330), (1, 110), shape=((500, 1), (1050, .7)), breath=.3) * curve(1.4, (0, 0), (.08, 1), (1, 0))), (.5, .4 * clang(520, .7)), (.95, .3 * clang(415, .8))), 1.1, .5, 2200)


# name: (maker, how many versions, loudness (dB of the loudest 50 ms), random pitch spread)
SOUNDS = {
    'fisola_calm': (fisola_calm, 3, -19, .03), 'fisola_ask': (fisola_ask, 2, -19, .03), 'fisola_shout': (fisola_shout, 2, -17, .03),
    'fisola_hurt': (fisola_hurt, 3, -20, .04), 'fisola_faint': (fisola_faint, 1, -17, 0), 'strike': (strike, 4, -16, .06), 'strike_heavy': (strike_heavy, 2, -12, .04), 'blocked': (blocked, 3, -17, .04),
    'bear_claw': (bear_claw, 1, -15, .05), 'bear_swipe': (bear_swipe, 1, -16, .05), 'bear_snort': (bear_snort, 1, -15, .04), 'bear_run': (bear_run, 1, -15, .04), 'bear_rise': (bear_rise, 1, -15, .04),
    'bear_pound': (bear_pound, 1, -12, .04), 'bear_roar': (bear_roar, 1, -12, 0), 'bear_fall': (bear_fall, 1, -13, 0), 'glitch_mark': (glitch_mark, 2, -19, .05), 'glitch_land': (glitch_land, 1, -13, .04),
    'serpent_charge': (serpent_charge, 1, -17, .02), 'serpent_lock': (serpent_lock, 1, -16, 0), 'serpent_dash': (serpent_dash, 1, -13, .04), 'serpent_open': (serpent_open, 1, -17, .05), 'serpent_bite': (serpent_bite, 1, -15, .05),
    'serpent_gather': (serpent_gather, 1, -17, .05), 'serpent_spit': (serpent_spit, 1, -16, .06), 'serpent_rage': (serpent_rage, 1, -13, 0), 'serpent_stun': (serpent_stun, 1, -12, 0), 'serpent_fall': (serpent_fall, 1, -14, 0),
    'armor_dash': (armor_dash, 1, -16, .03), 'armor_ram': (armor_ram, 1, -13, .04), 'armor_aim': (armor_aim, 1, -16, .03), 'armor_shot': (armor_shot, 1, -14, .05), 'armor_drop': (armor_drop, 1, -17, .02), 'armor_land': (armor_land, 1, -12, .04), 'armor_fall': (armor_fall, 1, -14, 0),
    'kraken_slam': (kraken_slam, 2, -14, .04), 'kraken_strike': (kraken_strike, 2, -14, .05), 'kraken_sweep': (kraken_sweep, 1, -13, .03), 'kraken_reach': (kraken_reach, 1, -14, .04), 'kraken_aim': (kraken_aim, 1, -19, 0), 'kraken_lock': (kraken_lock, 1, -17, 0),
    'kraken_beam': (kraken_beam, 1, -13, .03), 'kraken_rain': (kraken_rain, 1, -13, .05), 'kraken_rage': (kraken_rage, 1, -11, 0), 'kraken_fall': (kraken_fall, 1, -11, 0),
    'human_swing': (human_swing, 1, -15, .04), 'human_slash': (human_slash, 2, -12, .05), 'human_leap': (human_leap, 1, -15, .04), 'human_land': (human_land, 1, -12, .04), 'human_call': (human_call, 1, -15, .03),
    'captain_wind': (captain_wind, 1, -16, 0.04), 'captain_throw': (captain_throw, 1, -13, 0.04), 'captain_free': (captain_free, 1, -13, 0.04), 'captain_whip': (captain_whip, 1, -16, 0.04),
    'captain_wave': (captain_wave, 1, -13, 0.04), 'captain_jump': (captain_jump, 1, -16, 0.04), 'captain_land': (captain_land, 1, -13, 0.04), 'captain_swing': (captain_swing, 1, -15, 0.04),
    'captain_rage': (captain_rage, 1, -13, 0), 'captain_fall': (captain_fall, 1, -13, 0), 'crab_aim': (crab_aim, 1, -16, 0.04), 'crab_cannon': (crab_cannon, 2, -13, 0.04),
    'crab_crouch': (crab_crouch, 1, -16, 0.04), 'crab_pounce': (crab_pounce, 1, -15, 0.04), 'crab_hide': (crab_hide, 1, -16, 0.04), 'crab_roll': (crab_roll, 1, -15, 0.04),
    'crab_expel': (crab_expel, 1, -13, 0.04), 'crab_spear_aim': (crab_spear_aim, 1, -16, 0.04), 'crab_spear': (crab_spear, 1, -15, 0.04), 'crab_rage': (crab_rage, 1, -13, 0),
    'crab_fall': (crab_fall, 1, -13, 0), 'lizard_crawl': (lizard_crawl, 1, -16, 0.04), 'lizard_drop': (lizard_drop, 1, -13, 0.04), 'lizard_slip': (lizard_slip, 1, -13, 0.04),
    'lizard_puff': (lizard_puff, 1, -16, 0.04), 'lizard_tongue': (lizard_tongue, 1, -15, 0.04), 'lizard_erupt': (lizard_erupt, 1, -16, 0.04), 'lizard_ember': (lizard_ember, 2, -15, 0.04),
    'lizard_rage': (lizard_rage, 1, -13, 0), 'lizard_fall': (lizard_fall, 1, -13, 0), 'worm_peek': (worm_peek, 1, -16, 0.04), 'worm_burst': (worm_burst, 1, -13, 0.04),
    'worm_charge': (worm_charge, 1, -16, 0.04), 'worm_jet': (worm_jet, 1, -13, 0.04), 'worm_simmer': (worm_simmer, 1, -16, 0.04), 'worm_curtain': (worm_curtain, 1, -15, 0.04),
    'worm_clogged': (worm_clogged, 1, -13, 0.04), 'worm_rage': (worm_rage, 1, -13, 0), 'worm_fall': (worm_fall, 1, -13, 0), 'dancer_pose': (dancer_pose, 1, -16, 0.04),
    'dancer_fan': (dancer_fan, 2, -15, 0.04), 'dancer_wind': (dancer_wind, 1, -16, 0.04), 'dancer_gust': (dancer_gust, 1, -15, 0.04), 'dancer_twirl': (dancer_twirl, 1, -16, 0.04),
    'dancer_spin': (dancer_spin, 1, -15, 0.04), 'dancer_found': (dancer_found, 1, -13, 0.04), 'dancer_rage': (dancer_rage, 1, -13, 0), 'dancer_fall': (dancer_fall, 1, -13, 0),
    'knight_ready': (knight_ready, 1, -16, 0.04), 'knight_lock': (knight_lock, 1, -16, 0.04), 'knight_dash': (knight_dash, 1, -13, 0.04), 'knight_stuck': (knight_stuck, 1, -13, 0.04),
    'knight_thrust_aim': (knight_thrust_aim, 1, -16, 0.04), 'knight_thrust': (knight_thrust, 1, -15, 0.04), 'knight_parry': (knight_parry, 1, -15, 0.04), 'ice_crack': (ice_crack, 2, -16, 0.04),
    'knight_rage': (knight_rage, 1, -13, 0), 'knight_fall': (knight_fall, 1, -13, 0),
    'geyser': (geyser, 2, -17, .06), 'human_rage': (human_rage, 1, -13, 0), 'human_fall': (human_fall, 1, -14, 0),
}


def finish(x, db):
    x = high(x, 35); end = np.nonzero(np.abs(x) > np.abs(x).max() * .004)[0][-1] + 1; x = x[:end]
    n = min(300, len(x) // 4); x[-n:] *= np.linspace(1, 0, n); x[:20] *= np.linspace(0, 1, 20)
    w = int(.05 * SR); loud = np.sqrt(np.convolve(x ** 2, np.ones(w) / w, 'same').max()); x = x * 10 ** (db / 20) / loud
    peak = np.abs(x).max(); return x if peak < .89 else np.tanh(x / .89 * .95) * .89 / np.tanh(max(peak / .89 * .95, 1))


def main():
    global rng
    only = sys.argv[2:]
    out = Path(sys.argv[1]) / 'assets/sounds'; out.mkdir(parents=True, exist_ok=True)
    for name, (make, count, db, spread) in SOUNDS.items():
        if only and name not in only: continue
        files = []
        for i in range(count):
            rng = np.random.default_rng(zlib.crc32(f'{name}{i}'.encode())); x = finish(np.asarray(make(i), float), db)
            files.append(f'{name}_{i}.wav'); wavfile.write(out / files[-1], SR, (x * 32767).astype(np.int16))
        lines = ['[gd_resource type="Resource" script_class="SoundEffect" format=3]', '', '[ext_resource type="Script" path="res://scripts/audio/SoundEffect.cs" id="1"]']
        lines += [f'[ext_resource type="AudioStream" path="res://assets/sounds/{f}" id="s{i}"]' for i, f in enumerate(files)]
        lines += ['', '[resource]', 'script = ExtResource("1")', 'Takes = [' + ', '.join(f'ExtResource("s{i}")' for i in range(count)) + ']', f'PitchSpread = {float(spread)}']
        if name.startswith('fisola') and name not in ('fisola_hurt', 'fisola_faint'): lines.append('Speech = true')
        (out / f'{name}.tres').write_text('\n'.join(lines) + '\n')
    print(len(only or SOUNDS), 'sounds')


if __name__ == '__main__': main()
