"""Placeholder sound effects added after the first set, synthesised with numpy.

    python tools/make_extra_sounds.py Assets/Game/Audio

sfx_find   one of several things found on a puzzle board: a pen stroke and a low soft note
sfx_knock  knuckles on a wall that is hollow behind: two dull thumps with a little ring
sfx_beep   a staff card read by a reader: one short clean tone

They stand in until real sounds replace them. docs/sound-list.md says what each should be.
"""
import sys, os, wave
import numpy as np

out = sys.argv[1]; os.makedirs(out, exist_ok=True)
SR = 22050
rng = np.random.default_rng(1713)

def tt(d): return np.arange(int(d * SR)) / SR

def save(name, buf, peak):
    buf = buf / (np.max(np.abs(buf)) + 1e-9) * peak
    n = len(buf); fade = min(n, int(0.02 * SR))
    buf[-fade:] *= np.linspace(1, 0, fade)
    with wave.open(os.path.join(out, name + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((buf * 32767).astype('<i2').tobytes())

def lowpass(x, k):
    y = np.zeros_like(x); acc = 0.0
    for i in range(len(x)):
        acc += (x[i] - acc) * k; y[i] = acc
    return y

# sfx_find: a quick pen stroke (filtered noise) with a low vibraphone-like note under it.
t = tt(0.5)
stroke = lowpass(rng.standard_normal(len(t)), 0.35) * np.exp(-((t - 0.06) / 0.05) ** 2)
note = (np.sin(2 * np.pi * 220 * t) + 0.3 * np.sin(2 * np.pi * 880 * t) * np.exp(-t * 9)) * np.exp(-t * 6) * np.minimum(t / 0.004, 1)
save('sfx_find', 0.5 * stroke + note, 0.55)

# sfx_knock: two thumps on a hollow wall.
t = tt(0.9); buf = np.zeros(len(t))
for at in (0.0, 0.27):
    u = np.clip(t - at, 0, None); on = (t >= at)
    thump = np.sin(2 * np.pi * (95 * np.exp(-u * 6) + 70) * u) * np.exp(-u * 16)
    ring = 0.25 * np.sin(2 * np.pi * 210 * u) * np.exp(-u * 7)
    click = 0.3 * lowpass(rng.standard_normal(len(t)), 0.6) * np.exp(-u * 90)
    buf += (thump + ring + click) * on
save('sfx_knock', buf, 0.8)

# sfx_beep: a card reader. One clean tone, a hair of a second one above it.
t = tt(0.22)
env = np.minimum(t / 0.004, 1) * np.minimum((0.2 - t).clip(0) / 0.02, 1)
save('sfx_beep', (np.sin(2 * np.pi * 1760 * t) + 0.25 * np.sin(2 * np.pi * 2640 * t)) * env, 0.45)
print('extra sounds written to', out)
