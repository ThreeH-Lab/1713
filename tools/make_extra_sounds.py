"""Placeholder sounds added after the first set, synthesised with numpy and scipy.

    python tools/make_extra_sounds.py Assets/Game/Audio

Three kinds, all stand-ins until real recordings replace them (docs/sound-list.md says what
each should be):

  ui_*    the interface's own small sounds: quiet, short, dry. Heard hundreds of times, so
          nothing bright and nothing with a tune.
  sfx_*   things that happen in the story or to the player's notebook.
  amb_*   the air of a place: 20-second loops that join without a seam.
"""
import sys, os, wave
import numpy as np
from scipy import signal

out = sys.argv[1]; os.makedirs(out, exist_ok=True)
SR = 22050
rng = np.random.default_rng(1713)

def tt(d): return np.arange(int(d * SR)) / SR
def hz(n): return 440.0 * 2 ** ((n - 69) / 12)
def filt(x, kind, f, order=2):
    b, a = signal.butter(order, np.array(f) / (SR / 2), kind)
    return signal.lfilter(b, a, x)
def noise(d): return rng.standard_normal(int(d * SR))
def one(d): return np.zeros(int(d * SR))
def add(buf, at, w, vol=1.0):
    i = int(at * SR); w = w[: max(0, len(buf) - i)]; buf[i:i + len(w)] += w * vol

def save(name, buf, peak, tail=0.02):
    buf = np.asarray(buf, dtype=float)
    buf = buf / (np.max(np.abs(buf)) + 1e-9) * peak
    n = min(len(buf), int(tail * SR))
    if n > 0: buf[-n:] *= np.linspace(1, 0, n)
    with wave.open(os.path.join(out, name + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((buf * 32767).astype('<i2').tobytes())

def loop(name, buf, peak, seam=1.5):
    """A loop that joins itself: the last `seam` seconds are folded over the first."""
    n = int(seam * SR); body = buf[:-n].copy(); ramp = np.linspace(0, 1, n)
    body[:n] = body[:n] * ramp + buf[-n:] * (1 - ramp)
    body = body / (np.max(np.abs(body)) + 1e-9) * peak
    with wave.open(os.path.join(out, name + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((body * 32767).astype('<i2').tobytes())

# ---------------- voices ----------------
def bell(f, d, bright=.3):
    t = tt(d)
    w = np.sin(2 * np.pi * f * t) + bright * np.sin(2 * np.pi * f * 4 * t) * np.exp(-t * 9)
    return w * np.exp(-t * (3.0 / d)) * np.minimum(t / .003, 1)
def soft(f, d):
    t = tt(d)
    return np.sin(2 * np.pi * f * t) * np.exp(-t * (4.0 / d)) * np.minimum(t / .006, 1)
def tap(d, lo, hi, decay):
    t = tt(d)
    return filt(noise(d), 'band', [lo, hi]) * np.exp(-t * decay)
def thump(f0, f1, d, decay):
    t = tt(d)
    return np.sin(2 * np.pi * (f1 + (f0 - f1) * np.exp(-t * 30)) * t) * np.exp(-t * decay)
def pen(d, wobble=23):
    t = tt(d)
    n = filt(noise(d), 'band', [1800, 7000])
    return n * np.minimum(t / .02, 1) * np.exp(-t * (2.4 / d)) * (1 + .6 * np.sin(2 * np.pi * wobble * t))
def page(d, up=True):
    """Paper moving through air: noise whose colour slides."""
    t = tt(d); n = noise(d); steps = 12; buf = np.zeros(len(t)); seg = len(t) // steps
    for k in range(steps):
        x = k / (steps - 1); x = x if up else 1 - x
        lo = 700 + 2600 * x
        piece = filt(n, 'band', [lo, lo * 2.4])
        buf[k * seg:(k + 1) * seg] = piece[k * seg:(k + 1) * seg]
    return buf * np.sin(np.pi * np.minimum(t / d, 1)) ** 1.5

# ---------------- interface ----------------
b = one(.04); add(b, 0, tap(.035, 2500, 6000, 110), .6); add(b, 0, soft(1900, .03), .25)
save('ui_hover', b, .16)
b = one(.07); add(b, 0, tap(.05, 900, 3200, 90)); add(b, 0, thump(260, 170, .05, 70), .7)
save('ui_click', b, .42)
b = one(.09); add(b, 0, tap(.07, 500, 2200, 60), .8); add(b, .004, thump(190, 140, .06, 55), .5)
save('ui_next', b, .26)
b = one(.34); add(b, 0, page(.26, True)); add(b, .2, tap(.08, 400, 1500, 45), .5)
save('ui_notebook_open', b, .40)
b = one(.30); add(b, 0, page(.18, False), .8); add(b, .13, thump(150, 95, .14, 28), .9); add(b, .13, tap(.06, 300, 1200, 60), .5)
save('ui_notebook_close', b, .42)
save('ui_tab', page(.14, True) * .9, .30)
b = one(.14); add(b, 0, tap(.03, 1500, 5000, 120), .6); add(b, .01, thump(420, 300, .1, 38), .8); add(b, .012, soft(880, .09), .15)
save('ui_place', b, .45)
b = one(.12); add(b, 0, thump(300, 420, .08, 45), .7); add(b, 0, tap(.05, 800, 2600, 80), .5)
save('ui_unplace', b, .36)
b = one(.7); add(b, 0, bell(hz(76), .55, .2), .7); add(b, .09, bell(hz(81), .55, .2), .55)
save('ui_hint', b, .34, .1)
b = one(1.1); add(b, 0, tap(.05, 900, 3000, 90), .5); add(b, 0, thump(120, 70, .5, 7)); add(b, .02, bell(hz(57), 1.0, .15), .5); add(b, .02, bell(hz(64), 1.0, .1), .3)
save('ui_start', b, .50, .2)

# ---------------- the notebook and the puzzles ----------------
b = one(.5); add(b, 0, pen(.22), .5); add(b, .05, bell(hz(57), .42, .25))
save('sfx_find', b, .55)

# A question: the pen, then two notes that climb and do not land.
b = one(1.2); add(b, 0, pen(.3, 17), .5); add(b, .22, bell(hz(62), .8, .2), .8); add(b, .40, bell(hz(68), .8, .2), .7)
save('sfx_question', b, .50, .15)

# An answer: an underline drawn hard, then the same climb finishing where the question would not.
b = one(1.9)
add(b, 0, pen(.34, 9), .9); add(b, .30, thump(110, 62, .5, 8), .9)
for k, n in enumerate((62, 69, 74)): add(b, .34 + k * .11, bell(hz(n), 1.3, .3), .9 - k * .1)
add(b, .34, bell(hz(50), 1.4, .1), .6)
save('sfx_answer', b, .70, .25)

# ---------------- the message board ----------------
b = one(.3); add(b, 0, bell(hz(79), .25, .1), .7); add(b, .07, bell(hz(84), .22, .1), .5)
save('sfx_message', b, .32, .05)
b = one(.25); add(b, 0, page(.12, True), .35); add(b, .08, bell(hz(72), .16, .1), .6)
save('sfx_send', b, .30, .05)

# ---------------- the story ----------------
t = tt(.9); buf = np.zeros(len(t))
for at in (0.0, 0.27):
    u = np.clip(t - at, 0, None); on = (t >= at)
    hit = np.sin(2 * np.pi * (95 * np.exp(-u * 6) + 70) * u) * np.exp(-u * 16)
    ring = 0.25 * np.sin(2 * np.pi * 210 * u) * np.exp(-u * 7)
    skin = 0.3 * filt(noise(.9), 'low', 2500) * np.exp(-u * 90)
    buf += (hit + ring + skin) * on
save('sfx_knock', buf, .8)

t = tt(.22)
env = np.minimum(t / .004, 1) * np.minimum((.2 - t).clip(0) / .02, 1)
save('sfx_beep', (np.sin(2 * np.pi * 1760 * t) + .25 * np.sin(2 * np.pi * 2640 * t)) * env, .45)

# A chapter closing: one low drum, a held fifth under it, nothing resolved.
b = one(3.2); add(b, 0, thump(95, 48, 1.6, 3.2)); add(b, 0, filt(noise(.2), 'low', 600) * np.exp(-tt(.2) * 25), .5)
for n, v in ((38, .8), (45, .6), (57, .25)): add(b, .03, soft(hz(n), 3.0), v)
save('sfx_chapter', b, .62, .6)

# ---------------- the air of places ----------------
D = 21.5

def hum(freqs, depth=.15, rate=.07):
    t = tt(D); w = np.zeros(len(t))
    for f, v in freqs: w += v * np.sin(2 * np.pi * f * t + rng.uniform(0, 6.28))
    return w * (1 + depth * np.sin(2 * np.pi * rate * t))

# An office in working hours, far off: ventilation, a room's low hum, a few keys now and then.
air = filt(noise(D), 'band', [120, 900]) * .5 + filt(noise(D), 'low', 180) * .9
b = air * (1 + .12 * np.sin(2 * np.pi * .05 * tt(D))) + hum([(60, .10), (120, .05)])
for at in rng.uniform(1, D - 2, 26):
    for k in range(int(rng.integers(1, 5))): add(b, at + k * rng.uniform(.09, .2), tap(.03, 1800, 5200, 140), rng.uniform(.05, .13))
for at in rng.uniform(2, D - 3, 3): add(b, at, filt(noise(.5), 'band', [300, 1100]) * np.hanning(int(.5 * SR)), .22)
loop('amb_office', b, .30)

# A corridor with nobody in it: the lights, the building, and now and then something settling.
b = filt(noise(D), 'low', 140) * 1.1 + hum([(50, .30), (100, .16), (150, .05)], .25, .04)
b += filt(noise(D), 'band', [3800, 5200]) * .035 * (1 + .5 * np.sin(2 * np.pi * .9 * tt(D)))
for at in rng.uniform(3, D - 4, 3): add(b, at, thump(70, 45, .8, 6), .35)
for at in rng.uniform(2, D - 3, 2): add(b, at, tap(.04, 900, 2600, 90), .12)
loop('amb_corridor', b, .34)

# A room full of machines that never sleep: fans, drives, a relay.
b = filt(noise(D), 'band', [200, 2400]) * .55 + hum([(100, .22), (200, .10), (300, .05), (57, .12)], .08, .11)
for at in np.arange(1.3, D - 1, 3.7): add(b, at, tap(.02, 2500, 6000, 200), .16)
loop('amb_machine', b, .30)

# Outside: wind that comes and goes, the city a long way off.
wind = filt(noise(D), 'band', [150, 700])
gust = .55 + .45 * np.sin(2 * np.pi * .045 * tt(D) + 1.0) * np.sin(2 * np.pi * .11 * tt(D))
b = wind * gust + filt(noise(D), 'low', 110) * .7
loop('amb_outside', b, .32)

print('extra sounds written to', out)
