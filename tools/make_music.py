"""
Turns the raw music files into tracks that repeat without a seam.
Usage: python3 -I make_music.py <dir with zone0.wav ... final_3.wav> <project_dir>
For each track it finds two places that sound alike (A early, B before the ending), blends the run-up to A into the last moments
before B and cuts there. Playback runs from the start to the end of the file, then jumps back to A.
Writes assets/music/<name>.ogg and assets/music/<name>.tres (MusicTrack with the jump-back time).
"""
import subprocess, sys
from multiprocessing import Pool
from pathlib import Path
import numpy as np

RATE, HOP, WIN = 44100, 1024, 4096
LOUD = {'zone': -20.0, 'boss': -17.0, 'final': -16.5}            # LUFS, battles a little louder than walking about
BLEND = 0.35                                                     # seconds of crossfade at the seam


def read(path):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', path, '-ac', '2', '-ar', str(RATE), '-f', 'f32le', '-'], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).reshape(-1, 2)


def features(x):
    m = x.mean(1); n = (len(m) - WIN) // HOP; w = np.hanning(WIN).astype(np.float32)
    S = np.abs(np.fft.rfft(np.stack([m[i * HOP:i * HOP + WIN] * w for i in range(n)]), axis=1)); f = np.fft.rfftfreq(WIN, 1 / RATE)
    edges = np.geomspace(60, 12000, 49); bands = np.stack([S[:, (f >= a) & (f < max(b, a + 11))].sum(1) for a, b in zip(edges, edges[1:])], 1)
    pitch = np.round(12 * np.log2(np.maximum(f, 1) / 440)).astype(int) % 12; ok = (f > 100) & (f < 4000)
    chroma = np.stack([S[:, ok & (pitch == k)].sum(1) for k in range(12)], 1)
    L = np.log1p(bands * 4); hit = np.maximum(0, np.diff(L, axis=0, prepend=L[:1]))
    unit = lambda a: a / (np.linalg.norm(a, axis=1, keepdims=True) + 1e-6)
    return np.concatenate([unit(L - L.mean(0)), 1.2 * unit(chroma - chroma.mean(0) * .5), 1.2 * unit(hit)], 1).astype(np.float32), np.log10((x ** 2).mean(1)[:n * HOP].reshape(n, HOP).mean(1) + 1e-9) * 10


def loop_points(x):
    F, level = features(x); fps = RATE / HOP; n = len(F)
    body = np.median(level); smooth = np.convolve(level, np.ones(43) / 43, 'same')
    end = n - 1
    while smooth[end] < body - 9: end -= 1                        # leave out the fade or the final ring
    end -= int(.6 * fps); half = int(2.5 * fps); G = F @ F.T; best = (-1e9, 0, 0)
    first, last = max(half, int(2.6 * fps)), min(end, n - half - 1)
    for lag in range(int(45 * fps), last - first):               # B - A = lag
        d = np.diagonal(G, lag); c = np.concatenate([[0], np.cumsum(d)]); a = np.arange(first, last - lag); a = a[a < 34 * fps]
        if len(a) == 0: continue
        score = (c[a + half] - c[a - half]) / (2 * half) + .0016 * lag / fps; k = int(score.argmax())
        if score[k] > best[0]: best = (float(score[k]), int(a[k]), int(a[k]) + lag)
    A, B = best[1] * HOP + WIN // 2, best[2] * HOP + WIN // 2      # then line the waves up to the sample
    m = x.mean(1); size = int(.5 * RATE); reach = 1400; ref = m[A - size:A + size]; seg = m[B - size - reach:B + size + reach]
    if len(seg) == 2 * (size + reach):
        N = 1 << 17; corr = np.fft.irfft(np.fft.rfft(seg, N) * np.conj(np.fft.rfft(ref, N)), N)[:2 * reach + 1]; B += int(corr.argmax()) - reach
    return A, B, best[0]


def loudness(x):
    out = subprocess.run(['ffmpeg', '-nostats', '-f', 'f32le', '-ar', str(RATE), '-ac', '2', '-i', '-', '-af', 'ebur128', '-f', 'null', '-'], input=x.astype(np.float32).tobytes(), capture_output=True).stderr.decode()
    return float(out.rsplit('I:', 1)[1].split('LUFS')[0])


def make(job):
    src, out = job; name = src.stem; x = read(src); A, B, score = loop_points(x); k = int(BLEND * RATE)
    t = np.linspace(0, 1, k, dtype=np.float32)[:, None]; y = x[:B].copy()
    p, q = x[B - k:B], x[A - k:A]; r = float((p * q).sum() / np.sqrt((p ** 2).sum() * (q ** 2).sum() + 1e-9))
    a, b = np.cos(t * np.pi / 2), np.sin(t * np.pi / 2); y[B - k:] = (p * a + q * b) / np.sqrt(1 + 2 * max(r, 0) * a * b)      # even loudness through the blend
    y *= 10 ** ((LOUD[name.rstrip('0123456789').split('_')[0]] - loudness(y)) / 20); peak = np.abs(y).max()
    if peak > .97: y = np.tanh(y / .97 * 1.0) * .97 if peak > 1.5 else y * (.97 / peak)
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(RATE), '-ac', '2', '-i', '-', '-c:a', 'libvorbis', '-q:a', '5', out / f'{name}.ogg'], input=y.tobytes(), check=True)
    (out / f'{name}.tres').write_text(f'''[gd_resource type="Resource" script_class="MusicTrack" format=3]

[ext_resource type="AudioStream" path="res://assets/music/{name}.ogg" id="1"]
[ext_resource type="Script" path="res://scripts/audio/MusicTrack.cs" id="2"]

[resource]
script = ExtResource("2")
Stream = ExtResource("1")
LoopStart = {A / RATE:.5f}
''')
    # how big the step is at the seam compared with ordinary music: spectrum just before the end against just after A, and the same pair in the original
    spec = lambda s: np.log1p(np.abs(np.fft.rfft(s.mean(1) * np.hanning(len(s)))))[:4000]
    return f'{name:13} A {A / RATE:6.2f}  B {B / RATE:6.2f}  length {(B - A) / RATE:5.1f}  match {score:.2f}  wave r {r:+.2f}  peak {peak:.2f}  jump {float(np.abs(y[-1] - y[A]).max()):.3f}'


if __name__ == '__main__':
    out = Path(sys.argv[2]) / 'assets/music'; out.mkdir(exist_ok=True)
    with Pool(4) as pool:
        for line in pool.imap(make, [(p, out) for p in sorted(Path(sys.argv[1]).glob('*.wav'))]): print(line, flush=True)
