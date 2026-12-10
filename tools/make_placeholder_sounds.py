"""Placeholder music and sound effects for 1713호, synthesised with numpy.

    python tools/make_placeholder_sounds.py Assets/Game/Audio

Direction (user, 2026-12-10): mystery-anime style score with an office feel. Small ensemble:
pizzicato and sustained strings, vibraphone, celesta, electric piano, upright bass, light
drums, and a clock tick that stands for the office. Every loop ends where it begins.
"""
import sys, os, wave
import numpy as np
from scipy import signal

out = sys.argv[1]; os.makedirs(out, exist_ok=True)
SR = 22050
rng = np.random.default_rng(1713)

def hz(n): return 440.0 * 2 ** ((n - 69) / 12)
def tt(d): return np.arange(int(d * SR)) / SR
def filt(x, kind, f, order=2):
    b, a = signal.butter(order, np.array(f) / (SR / 2), kind)
    return signal.lfilter(b, a, x)

# ---------------- instruments: (frequency, seconds) -> samples ----------------
def piano(f, d):
    t = tt(d); w = 0
    for k, a in ((1, 1), (2, .5), (3, .28), (4, .16), (5, .08), (6, .05)):
        w = w + a * np.sin(2 * np.pi * f * k * (1 + .0004 * k * k) * t) * np.exp(-t * (1.3 + .7 * k))
    return w * np.minimum(t / .005, 1) * np.minimum((d - t) / .05, 1)
def epiano(f, d):
    t = tt(d)
    w = np.sin(2 * np.pi * f * t + 1.6 * np.exp(-t * 3) * np.sin(2 * np.pi * f * t)) + .15 * np.sin(2 * np.pi * f * 7 * t) * np.exp(-t * 18)
    return w * np.exp(-t * 1.6) * np.minimum(t / .004, 1) * np.minimum((d - t) / .06, 1)
def vibes(f, d):
    t = tt(d)
    w = np.sin(2 * np.pi * f * t) + .35 * np.sin(2 * np.pi * f * 4 * t) * np.exp(-t * 7) + .12 * np.sin(2 * np.pi * f * 10 * t) * np.exp(-t * 14)
    return w * np.exp(-t * 1.1) * (1 + .22 * np.sin(2 * np.pi * 5.2 * t)) * np.minimum(t / .003, 1) * np.minimum((d - t) / .08, 1)
def celesta(f, d):
    t = tt(d)
    w = np.sin(2 * np.pi * f * t) + .5 * np.sin(2 * np.pi * f * 3 * t) * np.exp(-t * 9) + .2 * np.sin(2 * np.pi * f * 6.3 * t) * np.exp(-t * 20)
    return w * np.exp(-t * 2.6) * np.minimum(t / .002, 1) * np.minimum((d - t) / .05, 1)
def marimba(f, d):
    t = tt(d)
    w = np.sin(2 * np.pi * f * t) + .3 * np.sin(2 * np.pi * f * 4 * t) * np.exp(-t * 25) + .1 * np.sin(2 * np.pi * f * 9.2 * t) * np.exp(-t * 40)
    return w * np.exp(-t * 6) * np.minimum(t / .002, 1)
def pizz(f, d):
    t = tt(min(d, .7)); w = 0
    for k in range(1, 9): w = w + np.sin(2 * np.pi * f * k * t) / k * np.exp(-t * (6 + 2.2 * k))
    return w * np.minimum(t / .003, 1)
def _saw(f, t, n=10, det=0.0):
    w = 0
    for k in range(1, n + 1):
        if f * k > SR * .45: break
        w = w + np.sin(2 * np.pi * f * (1 + det) * k * t + k) / k
    return w
def strings(f, d):
    t = tt(d); vib = 1 + .004 * np.sin(2 * np.pi * 5.3 * t) * np.minimum(t / .5, 1)
    ph = np.cumsum(vib) / SR
    w = _saw(f, ph, 9) + _saw(f, ph, 9, .004) + _saw(f, ph, 9, -.003)
    a = min(.35, d * .3)
    return filt(w, 'low', min(2600, f * 6), 1) * np.minimum(t / a, 1) * np.minimum((d - t) / min(.5, d * .4), 1)
def stacc(f, d):
    t = tt(min(d, .35))
    w = _saw(f, t, 10) + _saw(f, t, 10, .004)
    return filt(w, 'low', min(3500, f * 8), 1) * np.minimum(t / .008, 1) * np.exp(-t * 11)
def tremolo(f, d):
    t = tt(d)
    return strings(f, d) * (.6 + .4 * np.sign(np.sin(2 * np.pi * 11 * t)) * .5 + .2)
def horn(f, d):
    t = tt(d)
    w = sum(np.sin(2 * np.pi * f * k * t) * a for k, a in ((1, 1), (2, .5), (3, .3), (4, .12), (5, .06)))
    return w * np.minimum(t / min(.18, d * .3), 1) * np.minimum((d - t) / min(.4, d * .4), 1) * (1 + .03 * np.sin(2 * np.pi * 4.8 * t))
def bass(f, d):
    t = tt(d)
    w = np.sin(2 * np.pi * f * t) + .5 * np.sin(2 * np.pi * f * 2 * t) * np.exp(-t * 4) + .25 * np.sin(2 * np.pi * f * 3 * t) * np.exp(-t * 8)
    return w * np.exp(-t * 2.4) * np.minimum(t / .006, 1) * np.minimum((d - t) / .04, 1)
def guitar(f, d):
    t = tt(d); w = 0
    for k in range(1, 11):
        if f * k > SR * .45: break
        w = w + np.sin(2 * np.pi * f * k * t) / k ** 1.2 * np.exp(-t * (1.4 + .9 * k))
    return w * np.minimum(t / .003, 1) * np.minimum((d - t) / .05, 1)
def pad(f, d):
    t = tt(d)
    w = np.sin(2 * np.pi * f * t) + .3 * np.sin(2 * np.pi * f * 2 * t + 1) + .1 * np.sin(2 * np.pi * f * 3 * t + 2) + np.sin(2 * np.pi * f * 1.004 * t)
    return w * np.minimum(t / (d * .35), 1) * np.minimum((d - t) / (d * .4), 1)

def kick():
    t = tt(.3); return np.sin(2 * np.pi * (45 * t + 65 / 22 * (1 - np.exp(-t * 22)))) * np.exp(-t * 14)
def heart():
    t = tt(.4); return np.sin(2 * np.pi * (38 * t + 30 / 18 * (1 - np.exp(-t * 18)))) * np.exp(-t * 10)
def snare():
    t = tt(.2); return (filt(rng.standard_normal(len(t)), 'band', [900, 6000]) * np.exp(-t * 24) + .5 * np.sin(2 * np.pi * 185 * t) * np.exp(-t * 30))
def rim():
    t = tt(.06); return np.sin(2 * np.pi * 1700 * t) * np.exp(-t * 90) + .4 * filt(rng.standard_normal(len(t)), 'high', 3000) * np.exp(-t * 120)
def hat():
    t = tt(.06); return filt(rng.standard_normal(len(t)), 'high', 7000) * np.exp(-t * 75)
def brush():
    t = tt(.22); return filt(rng.standard_normal(len(t)), 'band', [1500, 7000]) * np.minimum(t / .03, 1) * np.exp(-t * 16)
def tick():
    t = tt(.03); return np.sin(2 * np.pi * 2300 * t) * np.exp(-t * 260) + .5 * np.sin(2 * np.pi * 4100 * t) * np.exp(-t * 400)
def tock():
    t = tt(.03); return np.sin(2 * np.pi * 1600 * t) * np.exp(-t * 260) + .5 * np.sin(2 * np.pi * 3000 * t) * np.exp(-t * 400)
def timp(f):
    t = tt(1.6); return (np.sin(2 * np.pi * f * t) + .5 * np.sin(2 * np.pi * f * 1.5 * t) * np.exp(-t * 5) + .3 * np.sin(2 * np.pi * f * 1.98 * t) * np.exp(-t * 7)) * np.exp(-t * 2.6) * np.minimum(t / .004, 1)

# ---------------- a looping track ----------------
class Track:
    def __init__(self, bpm, beats):
        self.beat = 60.0 / bpm
        self.n = int(round(beats * self.beat * SR))
        self.dry = np.zeros(self.n); self.wet = np.zeros(self.n)
    def put(self, at_beat, w, vol=1.0, send=.25):
        i = int(round(at_beat * self.beat * SR)) % self.n
        idx = (i + np.arange(len(w))) % self.n          # a tail past the end wraps to the start
        np.add.at(self.dry, idx, w * vol); np.add.at(self.wet, idx, w * vol * send)
    def note(self, inst, at, n, length, vol=1.0, send=.25):
        self.put(at, inst(hz(n), length * self.beat), vol, send)
    def line(self, inst, notes, vol=1.0, send=.25, up=0, ring=1.0):
        for at, n, length in notes: self.note(inst, at, n + up, length * ring, vol, send)
    def chord(self, inst, at, notes, length, vol=1.0, send=.25):
        for n in notes: self.note(inst, at, n, length, vol / len(notes) ** .5, send)
    def render(self, name, peak=.75, room=1.9, wetmix=.9):
        ir = rng.standard_normal(int(room * SR)) * np.exp(-tt(room) * (6.2 / room))
        ir = filt(ir, 'low', 4200, 1); ir[: int(.012 * SR)] = 0
        pad_ir = np.zeros(max(self.n, len(ir))); pad_ir[: len(ir)] = ir
        reps = int(np.ceil(len(pad_ir) / self.n)); folded = np.zeros(self.n)
        for r in range(reps):
            part = pad_ir[r * self.n:(r + 1) * self.n]; folded[: len(part)] += part
        wet = np.real(np.fft.ifft(np.fft.fft(self.wet) * np.fft.fft(folded)))   # circular: the echo wraps too
        wet = wet / (np.abs(wet).max() + 1e-9) * np.abs(self.dry).max()
        mix = self.dry + wet * wetmix
        mix = np.tanh(mix / (np.abs(mix).max() + 1e-9) * 1.4)
        save(name, mix, peak)

def save(name, buf, peak=.7, fade=False):
    buf = buf / (np.abs(buf).max() + 1e-9) * peak
    if fade:
        n = int(.01 * SR); buf[-n:] *= np.linspace(1, 0, n)
    with wave.open(os.path.join(out, name + '.wav'), 'wb') as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR)
        f.writeframes((buf * 32767).astype('<i2').tobytes())
    print(name, '%.1fs' % (len(buf) / SR))

CH = {  # chord tones around middle C: root first
    'Dm9': [50, 53, 57, 60, 64], 'Bbmaj7': [46, 50, 53, 57], 'A7b9': [45, 49, 52, 55, 58], 'G13': [43, 47, 53, 59, 64],
    'A7#5': [45, 49, 53, 55], 'Am': [45, 48, 52, 57], 'AmM7': [45, 48, 52, 56], 'F': [41, 45, 48, 53], 'Fmaj7#11': [41, 45, 52, 59],
    'E7': [40, 44, 47, 50], 'E7b9': [40, 44, 50, 53], 'Dm': [38, 41, 45, 50], 'Dm6': [38, 41, 45, 47], 'Gm': [43, 46, 50, 55],
    'Gm6': [43, 46, 50, 52], 'Gm9': [43, 46, 50, 53, 57], 'A7': [45, 49, 52, 55], 'Bb': [46, 50, 53, 58], 'Ebmaj7': [39, 43, 46, 50],
    'C': [48, 52, 55, 60], 'Cm': [36, 43, 48, 51], 'Ab': [32, 44, 48, 51], 'Fm': [29, 41, 44, 48], 'Fm6': [29, 41, 44, 50],
    'G': [43, 47, 50, 55], 'G7': [31, 43, 47, 53], 'Em': [40, 47, 52, 55], 'D': [38, 45, 50, 54], 'Dsus': [38, 45, 50, 55],
    'Dsus2': [50, 52, 57, 62], 'Asus4': [45, 50, 52, 57], 'C69': [48, 52, 57, 62], 'Bm': [47, 50, 54, 59], 'A': [45, 49, 52, 57],
    'D/F#': [42, 50, 54, 57], 'Dm/A': [45, 50, 53, 57], 'D/A': [45, 50, 54, 57],
}
def up(notes, n=12): return [x + n for x in notes]
def clock(t, beats, vol=.10):
    for b in range(beats): t.put(b, tick() if b % 2 == 0 else tock(), vol, .1)

# ---------------- bgm_office: the day shift, with something slightly off ----------------
t = Track(104, 32)
prog = ['Dm9', 'Dm9', 'Bbmaj7', 'A7b9', 'Dm9', 'G13', 'Bbmaj7', 'A7#5']
walk = [[38, 41, 45, 43], [38, 45, 41, 40], [34, 38, 41, 45], [33, 37, 40, 43], [38, 41, 45, 48], [43, 47, 50, 47], [34, 41, 38, 36], [33, 40, 37, 33]]
for bar, name in enumerate(prog):
    c = up(CH[name]); o = bar * 4
    for i, k in enumerate([0, 1, 2, 1, 3, 1, 2, 1]): t.note(pizz, o + i * .5, c[k % len(c)], .5, .55 if i % 2 == 0 else .4, .2)
    for i, n in enumerate(walk[bar]): t.note(bass, o + i, n, 1, .9, .08)
    t.chord(epiano, o + 1.5, c[1:], 1.2, .45, .3); t.chord(epiano, o + 3.5, c[1:], .5, .35, .3)
    for i in range(8): t.put(o + i * .5, hat(), .10 if i % 2 else .06, .1)
    t.put(o, kick(), .5, .05); t.put(o + 2.5, kick(), .35, .05); t.put(o + 1, rim(), .25, .2); t.put(o + 3, rim(), .25, .2)
clock(t, 32, .12)
mel = [(0, 69, 1.5), (1.5, 65, .5), (2, 64, 1), (3, 62, 1), (4, 61, .5), (4.5, 62, .5), (5, 65, 1), (6, 69, 2),
       (8, 70, 1.5), (9.5, 69, .5), (10, 65, 1), (11, 62, 1), (12, 61, 1), (13, 64, 1), (14, 67, .5), (14.5, 70, .5), (15, 69, 1),
       (16, 69, 1.5), (17.5, 65, .5), (18, 64, 1), (19, 62, 1), (20, 71, .5), (20.5, 69, .5), (21, 67, 1), (22, 64, 2),
       (24, 65, 1), (25, 62, 1), (26, 58, 1), (27, 62, 1), (28, 61, 1.5), (29.5, 64, .5), (30, 57, 2)]
t.line(vibes, mel, .7, .35, ring=2.0); t.line(marimba, mel, .35, .2, up=12)
t.render('bgm_office', .6)

# ---------------- bgm_title: a music-box question over held strings ----------------
t = Track(72, 32)
for bar, name in enumerate(['AmM7', 'AmM7', 'Fmaj7#11', 'E7', 'AmM7', 'AmM7', 'Dm6', 'E7b9']):
    c = CH[name]; o = bar * 4
    t.chord(strings, o, up(c), 4.3, .5, .5); t.note(bass, o, c[0] - 12 if c[0] > 40 else c[0], 4, .8, .1)
    t.note(pizz, o + 2, c[0] + 12, .5, .25, .4)
clock(t, 32, .16)
mel = [(0, 76, 1), (1, 72, 1), (2, 75, 2), (4, 76, 1), (5, 81, 1), (6, 80, 2), (8, 77, 1), (9, 72, 1), (10, 76, 2), (12, 74, 1), (13, 71, 1), (14, 68, 2),
       (16, 76, 1), (17, 72, 1), (18, 75, 2), (20, 76, 1), (21, 81, 1), (22, 80, 2), (24, 84, 1), (25, 83, 1), (26, 80, 1), (27, 76, 1), (28, 75, 2), (30, 76, 2)]
t.line(celesta, mel, .8, .5, ring=2.5); t.line(vibes, mel, .3, .5, up=-12, ring=2)
t.render('bgm_title', .6, room=2.6)

# ---------------- bgm_corridor: the 17th floor by day, nearly empty ----------------
t = Track(60, 32)
for bar in range(8):
    o = bar * 4; low = [45, 52, 58] if bar % 2 == 0 else [44, 51, 57]
    t.chord(pad, o, low, 4.6, .55, .4); t.chord(tremolo, o, [76 if bar % 2 == 0 else 75], 4.2, .10, .6)
t.note(bass, 0, 33, 6, .7, .2); t.note(bass, 16, 32, 6, .7, .2)
for at, n in ((2, 76), (5, 70), (11, 75), (14, 69), (18, 77), (21, 70), (27, 73), (29, 68)): t.note(vibes, at, n, 3.5, .55, .6)
for at, n in ((7, 88), (23, 87)): t.note(celesta, at, n, 2, .3, .7)
clock(t, 32, .18)
t.render('bgm_corridor', .5, room=3.0)

# ---------------- bgm_night: Thursday night, a held breath ----------------
t = Track(66, 32)
for bar, name in enumerate(['Dm', 'Dm', 'Ebmaj7', 'Dm', 'Dm', 'Bb', 'Gm6', 'A7']):
    c = CH[name]; r = c[0]; r = r if r <= 43 else r - 12; o = bar * 4
    for i, d in enumerate([0, 0, 3, 0, -1, 0, 6, 0]): t.note(pizz, o + i * .5, r + d, .5, .7 if i % 2 == 0 else .45, .25); 
    t.note(bass, o, r, 4, .7, .05)
    t.put(o, heart(), .9, .05); t.put(o + .34, heart(), .55, .05); t.put(o + 2, heart(), .5, .05)
    t.chord(tremolo, o, [74, 75] if bar % 4 != 3 else [73, 76], 4.2, .16, .6)
    t.chord(strings, o, up(c[1:]), 4.2, .22, .5)
for at, n, l in ((6, 86, 1), (7, 85, 1), (14, 81, 2), (22, 86, 1), (23, 89, 1), (30, 85, 2)): t.note(celesta, at, n, l * 2, .4, .7)
clock(t, 32, .08)
t.render('bgm_night', .6, room=2.6)

# ---------------- bgm_room / bgm_truth: her waltz, alone and then in the open ----------------
def waltz(name, prog, mel, full):
    t = Track(84, 48)
    for bar, ch in enumerate(prog):
        c = CH[ch]; o = bar * 3; r = c[0] if c[0] <= 46 else c[0] - 12
        t.note(piano, o, r, 2.8, .7, .3); t.chord(piano, o + 1, up(c[1:]), 1, .35, .3); t.chord(piano, o + 2, up(c[1:]), 1, .3, .3)
        if full or bar >= 8: t.chord(strings, o, up(c[1:]), 3.2, .35 if full else .2, .5)
        if full:
            t.note(pizz, o, r + 12, .5, .5, .3); t.note(bass, o, r, 2.5, .6, .1)
            t.put(o + 1, brush(), .12, .3); t.put(o + 2, brush(), .10, .3)
    t.line(piano, mel, .95, .4, ring=1.3)
    if full: t.line(celesta, mel, .35, .5, up=12, ring=2); t.line(horn, [(a, n, l) for a, n, l in mel if l >= 2], .18, .5, up=-12)
    t.render(name, .65, room=2.4)
waltz('bgm_room', ['Dm', 'Dm', 'Gm', 'A7', 'Dm', 'Bb', 'Gm', 'A7', 'F', 'C', 'Dm', 'Bb', 'Gm', 'Dm/A', 'A7', 'Dm'],
      [(0, 69, 2), (2, 74, 1), (3, 77, 2), (5, 76, 1), (6, 74, 2), (8, 70, 1), (9, 69, 3), (12, 69, 2), (14, 74, 1), (15, 77, 2), (17, 79, 1),
       (18, 82, 2), (20, 79, 1), (21, 81, 3), (24, 84, 2), (26, 81, 1), (27, 79, 2), (29, 76, 1), (30, 77, 2), (32, 74, 1), (33, 74, 1), (34, 70, 1), (35, 74, 1),
       (36, 70, 2), (38, 67, 1), (39, 69, 2), (41, 65, 1), (42, 64, 1), (43, 67, 1), (44, 73, 1), (45, 74, 3)], False)
waltz('bgm_truth', ['D', 'D', 'G', 'A', 'D', 'Bm', 'G', 'A', 'D/F#', 'A', 'Bm', 'G', 'Em', 'D/A', 'A7', 'D'],
      [(0, 69, 2), (2, 74, 1), (3, 78, 2), (5, 76, 1), (6, 74, 2), (8, 71, 1), (9, 69, 3), (12, 69, 2), (14, 74, 1), (15, 78, 2), (17, 79, 1),
       (18, 83, 2), (20, 79, 1), (21, 81, 3), (24, 86, 2), (26, 81, 1), (27, 81, 2), (29, 76, 1), (30, 78, 2), (32, 74, 1), (33, 74, 1), (34, 71, 1), (35, 74, 1),
       (36, 71, 2), (38, 67, 1), (39, 69, 2), (41, 66, 1), (42, 64, 1), (43, 69, 1), (44, 73, 1), (45, 74, 3)], True)

# ---------------- bgm_chairman: the top floor, heavy and unhurried ----------------
t = Track(56, 32)
for bar, name in enumerate(['Cm', 'Ab', 'Fm', 'G', 'Cm', 'Ab', 'Fm6', 'G7']):
    c = CH[name]; o = bar * 4
    t.chord(strings, o, c, 4.4, .7, .45); t.chord(strings, o, up(c[1:]), 4.4, .3, .5)
    t.put(o, timp(hz(c[0] if c[0] >= 36 else c[0] + 12)), .8, .4)
    if bar % 2 == 1: t.put(o + 3.5, timp(hz(43)), .4, .4)
    t.note(pizz, o + 2, c[0] + 12, .5, .3, .4); t.note(pizz, o + 3, c[2], .5, .25, .4)
t.line(horn, [(0, 67, 3), (3, 63, 1), (4, 68, 3), (7, 67, 1), (8, 65, 2), (10, 68, 2), (12, 67, 4), (16, 72, 3), (19, 70, 1), (20, 68, 2), (22, 63, 2),
              (24, 65, 2), (26, 62, 2), (28, 59, 2), (30, 62, 2)], .5, .5)
clock(t, 32, .06)
t.render('bgm_chairman', .6, room=2.8)

# ---------------- bgm_confront: pressing someone, statement by statement ----------------
t = Track(138, 32)
for bar, name in enumerate(['Am', 'Am', 'F', 'E7', 'Am', 'Dm', 'F', 'E7']):
    c = up(CH[name]); r = CH[name][0]; r = r if r <= 45 else r - 12; o = bar * 4
    for i, k in enumerate([0, 0, 1, 0, 2, 0, 1, 0]): t.note(stacc, o + i * .5, c[k], .5, .5 if i % 2 == 0 else .36, .2)
    for i in range(8): t.note(bass, o + i * .5, r + (12 if i in (3, 7) else 0), .5, .8, .05)
    for b in (0, 1.5, 2): t.put(o + b, kick(), .8, .05)
    t.put(o + 1, snare(), .45, .25); t.put(o + 3, snare(), .5, .25)
    for i in range(8): t.put(o + i * .5, hat(), .16 if i % 2 else .10, .1)
    t.chord(piano, o, up(c[1:]), .6, .5, .25); t.chord(piano, o + 2.5, up(c[1:]), .5, .4, .25)
    if bar % 4 == 3: t.chord(tremolo, o, up(c, 12), 4, .16, .4)
mel = [(0, 76, .5), (.5, 75, .5), (1, 76, .5), (1.5, 72, .5), (2, 69, 1), (3, 71, .5), (3.5, 72, .5), (4, 74, .5), (4.5, 72, .5), (5, 71, .5), (5.5, 69, .5), (6, 68, 1), (7, 64, 1),
       (8, 77, 1), (9, 76, .5), (9.5, 72, .5), (10, 69, 1), (11, 72, 1), (12, 71, .5), (12.5, 68, .5), (13, 64, .5), (13.5, 68, .5), (14, 71, 1), (15, 74, 1),
       (16, 76, .5), (16.5, 75, .5), (17, 76, .5), (17.5, 72, .5), (18, 69, 1), (19, 71, .5), (19.5, 72, .5), (20, 77, .5), (20.5, 74, .5), (21, 69, .5), (21.5, 74, .5), (22, 77, 1), (23, 76, 1),
       (24, 72, 1), (25, 69, .5), (25.5, 65, .5), (26, 69, 1), (27, 72, 1), (28, 71, 1), (29, 68, 1), (30, 64, .5), (30.5, 68, .5), (31, 71, .5), (31.5, 74, .5)]
t.line(vibes, mel, .75, .3, ring=1.6); t.line(celesta, mel, .35, .3, up=12, ring=1.5)
t.render('bgm_confront', .65, room=1.4, wetmix=.6)

# ---------------- bgm_grave: outside, the father ----------------
t = Track(70, 32)
for bar, name in enumerate(['Em', 'C', 'G', 'D', 'Em', 'C', 'Am', 'Dsus']):
    c = CH[name]; o = bar * 4; tones = [c[0], c[1], c[2], c[3], c[2], c[3] + 12 if c[3] < 60 else c[3], c[2], c[1]]
    for i, n in enumerate(tones): t.note(guitar, o + i * .5, n + 12 if n < 48 else n, 2.2, .6 if i == 0 else .42, .35)
    t.note(bass, o, c[0] if c[0] <= 43 else c[0] - 12, 3.8, .5, .1); t.chord(pad, o, up(c[1:]), 4.4, .22, .5)
for at, n in ((2, 71), (6, 76), (10, 74), (14, 69), (18, 71), (22, 79), (26, 76), (30, 74)): t.note(vibes, at, n, 3, .45, .6)
t.render('bgm_grave', .6, room=2.6)

# ---------------- bgm_ending: decides nothing ----------------
t = Track(64, 32)
for bar, name in enumerate(['Dsus2', 'Bbmaj7', 'Gm9', 'Asus4', 'Dsus2', 'Bbmaj7', 'C69', 'Asus4']):
    c = CH[name]; o = bar * 4; r = c[0] if c[0] <= 46 else c[0] - 12
    t.chord(epiano, o, up(c) if c[0] < 48 else c, 4, .6, .45); t.chord(strings, o, up(c[1:]), 4.4, .3, .55); t.note(bass, o, r, 4, .7, .1)
    t.note(epiano, o + 2.5, (up(c) if c[0] < 48 else c)[2], 1.5, .3, .5)
t.line(vibes, [(1, 74, 1), (2, 76, 2), (5, 77, 1), (6, 74, 2), (9, 70, 1), (10, 74, 2), (13, 76, 1), (14, 69, 2), (17, 74, 1), (18, 81, 2), (21, 77, 1), (22, 74, 2),
               (25, 76, 1), (26, 79, 2), (29, 76, 1), (30, 74, 2)], .6, .6, ring=2.2)
clock(t, 32, .07)
t.render('bgm_ending', .6, room=2.8)

# ---------------- effects ----------------
def one(d): return np.zeros(int(d * SR))
def add(buf, at, w, vol=1.0):
    i = int(at * SR); w = w[: len(buf) - i]; buf[i:i + len(w)] += w * vol

b = one(.5)                                     # evidence: a pencil stroke and a small bell
n = filt(rng.standard_normal(int(.3 * SR)), 'band', [1800, 7000]); t_ = tt(.3)
add(b, 0, n[: len(t_)] * np.minimum(t_ / .02, 1) * np.exp(-t_ * 8) * (1 + .6 * np.sin(2 * np.pi * 23 * t_)))
add(b, .26, celesta(hz(88), .22), .5)
save('sfx_evidence', b, .6, True)

b = one(1.3)                                    # solved: three notes up on the vibraphone
for i, n in enumerate((69, 76, 81)): add(b, i * .1, vibes(hz(n), 1.0)); add(b, i * .1, celesta(hz(n + 12), .6), .4)
save('sfx_solved', b, .6, True)

b = one(.6)                                     # wrong: a low pizzicato, not a punishment
add(b, 0, pizz(hz(45), .5)); add(b, 0, pizz(hz(46), .5), .5); add(b, 0, bass(hz(33), .5), .5)
save('sfx_wrong', b, .55, True)

b = one(.7)                                     # contradiction: one hard stamp and a string stab
add(b, 0, kick(), 1.0); add(b, 0, rim(), .6)
for n in (57, 60, 64, 68): add(b, .02, stacc(hz(n), .3), .35)
save('sfx_contradiction', b, .8, True)

b = one(1.3)                                    # move: a lift arriving
add(b, 0, vibes(hz(79), 1.1), .8); add(b, .18, vibes(hz(74), 1.1))
save('sfx_move', b, .5, True)
