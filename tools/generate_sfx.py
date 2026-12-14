import math
import os
import random
import struct
import wave

OUT_DIR = r"D:\GameDev\MergeDefence\Assets\_Project\Audio\SFX"
SAMPLE_RATE = 44100


def write_wav(filename, samples):
    path = os.path.join(OUT_DIR, filename)
    peak = max((abs(s) for s in samples), default=1.0)
    scale = 0.85 / max(peak, 1e-6) if peak > 0.85 else 1.0
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SAMPLE_RATE)
        frames = bytearray()
        for s in samples:
            val = max(-1.0, min(1.0, s * scale))
            frames.extend(struct.pack("<h", int(val * 32767)))
        wf.writeframes(bytes(frames))


def synth_samples(duration_sec, fn):
    n = int(SAMPLE_RATE * duration_sec)
    return [fn(i / SAMPLE_RATE, duration_sec) for i in range(n)]


def make_pop():
    # Crisp BTD-style bubble pop: rapid upward-downward pitch snap
    def fn(t, dur):
        env = math.exp(-t * 36.0)
        freq = 320.0 + 950.0 * math.exp(-t * 45.0)
        return env * (0.75 * math.sin(2 * math.pi * freq * t) + 0.25 * math.sin(2 * math.pi * freq * 1.9 * t))
    return synth_samples(0.11, fn)


def make_summon():
    # Bouncy wooden dice clack + bright chime
    def fn(t, dur):
        env = math.exp(-t * 16.0)
        f1 = 523.25 if t < 0.06 else 659.25
        click = math.exp(-t * 80.0) * (random.uniform(-0.4, 0.4))
        return env * 0.65 * math.sin(2 * math.pi * f1 * t) + click
    return synth_samples(0.18, fn)


def make_merge():
    # Ascending major triad arpeggio chime (C5 -> E5 -> G5 -> C6)
    notes = [523.25, 659.25, 783.99, 1046.50]
    def fn(t, dur):
        idx = min(len(notes) - 1, int(t / 0.065))
        local_t = t - idx * 0.065
        env = math.exp(-local_t * 12.0) * math.exp(-t * 2.5)
        f = notes[idx]
        return env * (0.7 * math.sin(2 * math.pi * f * t) + 0.3 * math.sin(2 * math.pi * f * 2.0 * t))
    return synth_samples(0.36, fn)


def make_joker():
    # Shimmering magical chord sweep
    freqs = [587.33, 739.99, 880.00, 1174.66]
    def fn(t, dur):
        env = math.sin(math.pi * min(1.0, t / dur)) * math.exp(-t * 4.0)
        vib = 1.0 + 0.015 * math.sin(2 * math.pi * 14.0 * t)
        val = sum(math.sin(2 * math.pi * f * vib * t) for f in freqs) / len(freqs)
        return env * val * 0.9
    return synth_samples(0.38, fn)


def make_relocate():
    # Quick soft slide whoosh + tap
    def fn(t, dur):
        env = math.exp(-t * 22.0)
        freq = 300.0 + 280.0 * (t / dur)
        return env * 0.65 * math.sin(2 * math.pi * freq * t)
    return synth_samples(0.14, fn)


def make_shuffle():
    # Fast 4-step dice tumble rattle
    def fn(t, dur):
        step = int(t / 0.055)
        lt = t - step * 0.055
        env = math.exp(-lt * 28.0)
        freq = 340.0 + (step % 3) * 110.0
        noise = random.uniform(-0.2, 0.2) * math.exp(-lt * 45.0)
        return env * 0.55 * math.sin(2 * math.pi * freq * t) + noise
    return synth_samples(0.26, fn)


def make_bomb():
    # Punchy low thump + filtered noise burst
    rng = random.Random(101)
    def fn(t, dur):
        thump = math.exp(-t * 14.0) * math.sin(2 * math.pi * (140.0 * math.exp(-t * 10.0) + 42.0) * t)
        noise = math.exp(-t * 11.0) * rng.uniform(-0.55, 0.55)
        return 0.7 * thump + 0.45 * noise
    return synth_samples(0.30, fn)


def make_ice():
    # Crystalline high shimmer + crisp chime
    rng = random.Random(202)
    def fn(t, dur):
        env = math.exp(-t * 10.0)
        f1 = 1320.0 + 300.0 * math.exp(-t * 20.0)
        f2 = 1980.0
        sparkle = 0.5 * math.sin(2 * math.pi * f1 * t) + 0.35 * math.sin(2 * math.pi * f2 * t)
        frost = 0.22 * rng.uniform(-1.0, 1.0) * math.exp(-t * 18.0)
        return env * (sparkle + frost)
    return synth_samples(0.24, fn)


def make_lightning():
    # Electric zap sweep + crackle
    rng = random.Random(303)
    def fn(t, dur):
        env = math.exp(-t * 16.0)
        freq = 900.0 + 500.0 * math.sin(2 * math.pi * 65.0 * t)
        sq = 1.0 if math.sin(2 * math.pi * freq * t) >= 0 else -1.0
        crackle = rng.uniform(-0.3, 0.3)
        return env * (0.45 * sq + 0.35 * crackle)
    return synth_samples(0.18, fn)


def make_boss_warn():
    # Two-pulse cartoon alarm siren
    def fn(t, dur):
        pulse = (t % 0.35) / 0.35
        env = math.sin(math.pi * pulse) * 0.85
        freq = 440.0 + 220.0 * math.sin(math.pi * pulse)
        return env * (0.65 * math.sin(2 * math.pi * freq * t) + 0.25 * math.sin(2 * math.pi * freq * 1.5 * t))
    return synth_samples(0.70, fn)


def make_victory():
    # Cheerful 4-note fanfare (C5 E5 G5 C6 held)
    notes = [(0.00, 0.14, 523.25), (0.14, 0.14, 659.25), (0.28, 0.14, 783.99), (0.42, 0.50, 1046.50)]
    def fn(t, dur):
        val = 0.0
        for start, length, f in notes:
            if start <= t <= start + length + 0.18:
                lt = t - start
                env = min(1.0, lt / 0.015) * math.exp(-lt * (5.5 if f < 1000 else 3.2))
                val += env * (0.7 * math.sin(2 * math.pi * f * t) + 0.25 * math.sin(2 * math.pi * f * 2.0 * t))
        return val * 0.75
    return synth_samples(0.95, fn)


def make_gameover():
    # Descending sad trombone-style 3-note cue
    notes = [(0.00, 0.22, 392.00), (0.22, 0.22, 349.23), (0.44, 0.45, 293.66)]
    def fn(t, dur):
        val = 0.0
        for start, length, f in notes:
            if start <= t <= start + length + 0.1:
                lt = t - start
                drop = 1.0 - (0.08 * lt if f < 300 else 0.0)
                env = min(1.0, lt / 0.02) * math.exp(-lt * 3.8)
                val += env * (0.75 * math.sin(2 * math.pi * f * drop * t) + 0.25 * math.sin(2 * math.pi * f * 2.0 * t))
        return val * 0.8
    return synth_samples(0.92, fn)


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    clips = {
        "sfx_pop.wav": make_pop(),
        "sfx_summon.wav": make_summon(),
        "sfx_merge.wav": make_merge(),
        "sfx_joker.wav": make_joker(),
        "sfx_relocate.wav": make_relocate(),
        "sfx_shuffle.wav": make_shuffle(),
        "sfx_bomb.wav": make_bomb(),
        "sfx_ice.wav": make_ice(),
        "sfx_lightning.wav": make_lightning(),
        "sfx_boss_warn.wav": make_boss_warn(),
        "sfx_victory.wav": make_victory(),
        "sfx_gameover.wav": make_gameover(),
    }
    for name, data in clips.items():
        write_wav(name, data)
        print(f"Generated {name} ({len(data)} samples)")


if __name__ == "__main__":
    main()
