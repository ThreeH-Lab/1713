import sys, os, wave
import numpy as np
out = sys.argv[1]; os.makedirs(out, exist_ok=True)
SR = 22050
rng = np.random.default_rng(1713)

def hz(n):  # midi note -> Hz
    return 440.0 * 2 ** ((n - 69) / 12)

def tone(f, dur, kind='piano'):
    t = np.arange(int(dur * SR)) / SR
    if kind == 'piano':
        w = sum(a * np.sin(2 * np.pi * f * k * t) * np.exp(-t * (1.6 + 0.9 * k)) for k, a in ((1, 1), (2, .45), (3, .22), (4, .1)))
        env = np.minimum(t / 0.006, 1)
    elif kind == 'mallet':
        w = sum(a * np.sin(2 * np.pi * f * k * t) * np.exp(-t * (5 + 3 * k)) for k, a in ((1, 1), (4, .25)))
        env = np.minimum(t / 0.003, 1)
    elif kind == 'pluck':
        w = sum(a * np.sin(2 * np.pi * f * k * t) * np.exp(-t * (2.2 + 1.4 * k)) for k, a in ((1, 1), (2, .5), (3, .3), (5, .1)))
        env = np.minimum(t / 0.004, 1)
    elif kind == 'pad':
        w = sum(a * np.sin(2 * np.pi * f * k * t + p) for k, a, p in ((1, 1, 0), (2, .3, 1), (3, .12, 2)))
        env = np.minimum(t / (dur * 0.35), 1) * np.minimum((dur - t) / (dur * 0.45), 1)
    elif kind == 'string':
        w = sum(np.sin(2 * np.pi * f * k * t) / k for k in range(1, 7))
        env = np.minimum(t / (dur * 0.3), 1) * np.minimum((dur - t) / (dur * 0.4), 1)
    elif kind == 'pulse':
        w = sum(np.sin(2 * np.pi * f * k * t) / k for k in (1, 2, 3)) * np.exp(-t * 9)
        env = np.minimum(t / 0.004, 1)
    return w * env

def loop(length):
    return np.zeros(int(length * SR))

def put(buf, at, w, vol=1.0):
    """Mix a note in; a tail that runs past the end wraps to the start, so the loop has no seam."""
    i = int(at * SR) % len(buf)
    idx = (i + np.arange(len(w))) % len(buf)
    np.add.at(buf, idx, w * vol)

def drone(buf, f, vol, wobble=0.0, beats=1):
    n = len(buf); t = np.arange(n) / SR; L = n / SR
    f = round(f * L) / L                       # whole number of cycles in the loop
    w = np.sin(2 * np.pi * f * t) * (1 + wobble * np.sin(2 * np.pi * beats / L * t))
    buf += w * vol

def save(name, buf, peak=0.7, loops=True):
    buf = buf / (np.abs(buf).max() + 1e-9) * peak
    if not loops:
        n = int(0.01 * SR); buf[-n:] *= np.linspace(1, 0, n)
    with wave.open(os.path.join(out, name + '.wav'), 'wb') as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR)
        f.writeframes((buf * 32767).astype('<i2').tobytes())
    print(name, '%.1fs' % (len(buf) / SR))

def seq(buf, notes, step, kind, dur, vol=1.0, start=0.0):
    for i, n in enumerate(notes):
        if n is None: continue
        for m in (n if isinstance(n, tuple) else (n,)):
            put(buf, start + i * step, tone(hz(m), dur, kind), vol)

# ---- music ----
b = loop(24)                                    # title: slow, lonely piano that does not resolve
seq(b, [57, None, 64, None, 69, None, 72, None, 71, None, 64, None, 55, None, 62, None, 67, None, 71, None, 69, None, None, None], 1.0, 'piano', 5.0)
seq(b, [45, None, None, None, None, None, None, None, None, None, None, None, 43, None, None, None, None, None, None, None, None, None, None, None], 1.0, 'piano', 7.0, .7)
save('bgm_title', b, .6)

b = loop(16)                                    # office: light, regular, not bright
pat = [60, 67, 64, 67, 62, 67, 64, 69, 60, 67, 64, 67, 59, 67, 62, 65]
seq(b, pat * 2, 0.5, 'mallet', 1.2)
seq(b, [48, None, None, None, None, None, None, None, 45, None, None, None, None, None, None, None, 41, None, None, None, None, None, None, None, 43, None, None, None, None, None, None, None], 0.5, 'pad', 4.0, .5)
save('bgm_office', b, .5)

b = loop(20)                                    # corridor: almost empty
drone(b, 55, .5, .25, 2); drone(b, 82.4, .3, .3, 3); drone(b, 110.3, .12, .5, 5)
for at, n in ((3, 76), (9.5, 71), (15, 79)): put(b, at, tone(hz(n), 5, 'piano'), .25)
save('bgm_corridor', b, .45)

b = loop(19.2)                                  # night: lower, with a slow beat
drone(b, 43.65, .6, .3, 2); drone(b, 65.4, .3, .4, 3); drone(b, 46.25, .15, .6, 4)
t = np.arange(int(.35 * SR)) / SR
thump = np.sin(2 * np.pi * (70 - 60 * t) * t) * np.exp(-t * 14)
for k in range(16):
    put(b, k * 1.2, thump, .9); put(b, k * 1.2 + .28, thump, .5)
save('bgm_night', b, .55)

room = [62, 65, 69, 74, 72, 69, 65, 69, 60, 64, 67, 72, 70, 67, 64, 67, 58, 62, 65, 70, 69, 65, 62, 65, 57, 61, 64, 69, 67, 64, 61, None]
bass = [38, None, None, None, None, None, None, None, 36, None, None, None, None, None, None, None, 34, None, None, None, None, None, None, None, 33, None, None, None, None, None, None, None]
b = loop(24)                                    # room: the piano she plays alone
seq(b, room, 0.75, 'piano', 3.5); seq(b, bass, 0.75, 'piano', 6.0, .8)
save('bgm_room', b, .65)

b = loop(24)                                    # chairman: heavy, unhurried
for i, ch in enumerate(((36, 43, 51), (34, 41, 50), (32, 39, 48), (31, 43, 47))):
    for n in ch: put(b, i * 6, tone(hz(n), 6.6, 'string'), .5)
save('bgm_chairman', b, .5)

b = loop(14.5454545)                            # confront: tight and quick, 132 bpm
step = 60 / 132 / 2
ost = [57, 57, 60, 57, 64, 57, 60, 57, 55, 55, 59, 55, 62, 55, 59, 55, 53, 53, 57, 53, 60, 53, 57, 53, 52, 52, 56, 52, 59, 52, 62, 64]
seq(b, ost * 2, step, 'pulse', .4)
seq(b, [33, None, None, None, None, None, None, None, 31, None, None, None, None, None, None, None, 29, None, None, None, None, None, None, None, 28, None, None, None, None, None, None, None] * 2, step, 'string', step * 8.4, .35)
save('bgm_confront', b, .5)

b = loop(24)                                    # grave: open air, few notes
seq(b, [55, None, 62, None, 59, None, None, 67, None, None, 64, None, 52, None, 59, None, 55, None, None, 64, None, None, 62, None], 1.0, 'pluck', 4.5)
drone(b, 98, .06, .5, 2)
save('bgm_grave', b, .55)

b = loop(24)                                    # ending: decides nothing
for i, ch in enumerate(((50, 57, 62, 64), (48, 55, 62, 67), (46, 53, 60, 62), (45, 52, 59, 64))):
    for n in ch: put(b, i * 6, tone(hz(n), 7.0, 'pad'), .5)
for at, n in ((2, 74), (8, 72), (14, 69), (20, 71)): put(b, at, tone(hz(n), 5, 'piano'), .35)
save('bgm_ending', b, .5)

b = loop(24)                                    # truth: the room's tune, out in the open, in major
maj = [n + (1 if n % 12 in (5, 10) and False else 0) for n in room[:-1]] + [None]
maj = [62, 66, 69, 74, 73, 69, 66, 69, 59, 62, 66, 71, 69, 66, 62, 66, 55, 59, 62, 67, 66, 62, 59, 62, 57, 61, 64, 69, 67, 64, 61, None]
seq(b, maj, 0.75, 'piano', 3.5)
for i, ch in enumerate(((38, 50, 57), (35, 47, 54), (31, 43, 50), (33, 45, 52))):
    for n in ch: put(b, i * 6, tone(hz(n), 6.8, 'pad'), .45)
save('bgm_truth', b, .6)

# ---- effects ----
def one(dur): return np.zeros(int(dur * SR))
def add(buf, at, w, vol=1.0):
    i = int(at * SR); w = w[:len(buf) - i]; buf[i:i + len(w)] += w * vol

b = one(.45)                                    # evidence: a pencil stroke
n = rng.standard_normal(int(.32 * SR)); n = np.convolve(n, np.ones(6) / 6, 'same') - np.convolve(n, np.ones(60) / 60, 'same')
t = np.arange(len(n)) / SR
add(b, 0, n * np.minimum(t / .02, 1) * np.exp(-t * 7) * (1 + .6 * np.sin(2 * np.pi * 23 * t)))
add(b, .3, tone(hz(84), .12, 'mallet'), .4)
save('sfx_evidence', b, .6, False)

b = one(1.1)                                    # solved: three notes up
for i, n in enumerate((72, 76, 81)): add(b, i * .11, tone(hz(n), .8, 'piano'))
save('sfx_solved', b, .6, False)

b = one(.6)                                     # wrong: one low note, not a punishment
add(b, 0, tone(hz(45), .55, 'piano')); add(b, 0, tone(hz(46), .55, 'piano'), .4)
save('sfx_wrong', b, .55, False)

b = one(.5)                                     # contradiction: one hard stamp
t = np.arange(int(.4 * SR)) / SR
add(b, 0, np.sin(2 * np.pi * (120 - 150 * t).clip(40) * t) * np.exp(-t * 16))
add(b, 0, rng.standard_normal(int(.03 * SR)) * np.linspace(1, 0, int(.03 * SR)), .6)
save('sfx_contradiction', b, .8, False)

b = one(1.2)                                    # move: a lift arriving
add(b, 0, tone(hz(79), 1.0, 'piano'), .8); add(b, .16, tone(hz(74), 1.0, 'piano'))
save('sfx_move', b, .5, False)
