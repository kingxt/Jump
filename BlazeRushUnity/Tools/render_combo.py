"""Render the short Perfect impact effects offline. Requires numpy and scipy."""
from pathlib import Path
import wave

import numpy as np
from scipy.signal import butter, sosfilt

ROOT = Path(__file__).resolve().parents[1]
RATE = 48000


def wavelet(cycles):
    return np.sin(2 * np.pi * cycles)


def strike(t, decay, attack=.001):
    u = np.maximum(t, 0)
    return (1 - np.exp(-u / attack)) * np.exp(-u / decay)


def air(t, rng, low, high):
    filt = butter(2, (low, high), fs=RATE, btype='bandpass', output='sos')
    noise = sosfilt(filt, rng.standard_normal(len(t)))
    return noise / noise.std()


def fire(t, f, step, rng):
    # A snappy ignition, a rising swallow whistle and short, scattered embers.
    sweep = f * (2.65 * t - .084 * (1 - np.exp(-20 * t)))
    flare = air(t, rng, 270, 2800) * strike(t, .062, .01)
    sound = .61 * flare + .56 * wavelet(sweep) * strike(t, .065, .009)
    sound += .56 * wavelet(.57 * f * t + 1.7 * (1 - np.exp(-96*t))) * strike(t, .036)
    for i in range(2 + step * 2):
        u = t - rng.uniform(.028, .075 + step * .028)
        sound += .37 * strike(u, .005, .0003) * air(t, rng, 1800, 6500)
    return sound


def sonar(t, f, step, rng):
    # Curved downward pings, with a separate, quieter return for each hit.
    sound = 0
    for i in range(step + 1):
        u = np.maximum(0, t - i * .061)
        phase = 1.7 * f * u + .023 * f * (1 - np.exp(-80 * u))
        sound += .64 ** i * strike(u, .023, .002) * (wavelet(phase) + .18 * wavelet(2*phase))
    return sound


def blade(t, f, step, rng):
    # A feather swish with the bright, slightly detuned ring of a drawn blade.
    sound = .67 * air(t, rng, 1200, 5400) * strike(t, .026, .003)
    u = t - .013
    for ratio, amp in [(1, .48), (2.71, .34), (4.15, .23), (6.37, .12)]:
        phase = ratio * f * (u + .0022 * np.exp(-50*u))
        sound += amp * strike(u, .093, .004) * (wavelet(phase) + .52 * wavelet(phase + 6*u))
    sound += .12 * step * air(t, rng, 540, 2100) * strike(t - .074, .036, .014)
    return sound


def cloud(t, f, step, rng):
    # A soft drumhead falls in pitch, then springs back up with a rubbery pop.
    phase = .52 * f * t + 2.65 * (1 - np.exp(-66*t))
    sound = strike(t, .055) * (wavelet(phase) + .48 * wavelet(2*phase))
    u = np.maximum(0, t - .085)
    hop = f * (1.65*u - .034*(1 - np.exp(-28*u)))
    sound += (.47 + .14 * step) * strike(u, .041, .004) * wavelet(hop)
    return sound


def lantern(t, f, step, rng):
    # Glass wind bell, quiet clapper and one water bead per lit window.
    sound = .16 * air(t, rng, 2200, 5900) * strike(t, .008)
    for ratio, amp, decay in [(2, .46, .134), (2.009, .17, .132), (4.9, .2, .098), (7.4, .085, .058)]:
        sound += amp * strike(t, decay, .002) * wavelet(ratio*f*t)
    for i in range(step):
        u = np.maximum(0, t - .046 - i*.063)
        sound += .49 * strike(u, .022, .003) * wavelet(f*((1.25 + .42*i)*u + 9*u*u))
    return sound


def render(effect, step):
    t = np.arange(round(RATE * (.23 + step*.042))) / RATE
    f = 261.63 * 2 ** ((4, 7, 12)[step-1] / 12)
    # Keep the original Perfect attack under the character-specific texture.
    body = (wavelet(f*t) + .48 * wavelet(2*f*t)) * strike(t, .034, .0007)
    cue = effect(t, f, step, np.random.default_rng(704 + step)) + .51 * body
    cue *= np.clip((t[-1] - t) / .036, 0, 1) ** 2
    cue = np.tanh(.38 * cue / np.std(cue[:RATE//10]))
    return .78 * cue / np.max(np.abs(cue))


def save(path, audio):
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), 'wb') as out:
        out.setparams((1, 2, RATE, 0, 'NONE', 'PCM'))
        out.writeframes(np.rint(audio * 32767).astype('<i2').tobytes())


if __name__ == '__main__':
    preview = []
    for runner, effect in [('Kane', fire), ('Mio', sonar), ('Saku', blade),
                           ('Dongdong', cloud), ('Akari', lantern)]:
        for step in (1, 2, 3):
            cue = render(effect, step)
            save(ROOT / 'Assets/_Game/Resources/Combo' / f'{runner}-{step}.wav', cue)
            preview.append(np.pad(cue * (.5 if step == 3 else .56), (0, int(.53*RATE) - len(cue))))
        preview.append(np.zeros(round(.41*RATE)))
    save(ROOT / 'Docs/Combo.wav', np.concatenate(preview))
