#!/usr/bin/env python3
"""Music of Bust Wars: composes and renders every loop, from notes written below (no samples, no AI model).

    python -X utf8 tools/music.py

Needs numpy, scipy and ffmpeg (libvorbis). Writes the .ogg files of unity/Assets/_Project/Audio/Music/.
The three match layers share their length, tempo and chords, so the game can stack them
(Scripts/Audio/MusicPlayer.cs). Everything wraps around the end of the loop, echo included: no click.
"""
import pathlib
import subprocess
import sys

import numpy as np
from scipy.signal import butter, sosfilt

RATE = 44100
BPM = 112
BEAT = 60 * RATE // BPM          # 23625 samples, exact
OUT = pathlib.Path(__file__).resolve().parent.parent / "unity/Assets/_Project/Audio/Music"
NAMES = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}
RNG = np.random.default_rng(7)

CHORDS = {"Dm": "D F A", "D": "D F# A", "C": "C E G", "F": "F A C", "G": "G B D", "Am": "A C E", "A": "A C# E",
          "Gm": "G Bb D", "Bb": "Bb D F"}

# 32 bars, one chord each: A A' B A'
SONG = ("Dm Dm C Dm F C Am Dm " "Dm G C Dm F C A Dm "
        "F F C C G G Am A " "Dm G C Dm Bb C A Dm").split()

# note:beats, "-" is a rest
TUNE_A1 = ("D5:1.5 E5:.5 F5:1 A5:1  A5:.5 F5:.5 E5:1 D5:2  E5:1.5 D5:.5 C5:1 E5:1  D5:2 A4:2 "
           "F5:1.5 G5:.5 A5:1 C6:1  G5:1.5 F5:.5 E5:1 C5:1  E5:.5 F5:.5 E5:.5 D5:.5 C5:1 E5:1  D5:3 -:1 ")
TUNE_A2 = ("D5:1.5 E5:.5 F5:1 A5:1  B5:1 A5:.5 G5:.5 D5:2  E5:1.5 D5:.5 C5:1 G5:1  F5:1 E5:1 D5:2 "
           "A5:1.5 G5:.5 F5:1 A5:1  G5:1 E5:1 C5:2  C#5:.5 E5:.5 A5:1 G5:1 E5:1  D5:3 -:1 ")
TUNE_B = ("A5:2 F5:1 A5:1  C6:2 A5:2  G5:2 E5:1 G5:1  E5:3 -:1 "
          "D5:1 G5:1 B5:1 A5:1  G5:2 D5:2  A5:1 G5:1 E5:1 C5:1  E5:2 C#5:2 ")
TUNE_A3 = ("D5:1.5 E5:.5 F5:1 A5:1  B5:1 A5:.5 G5:.5 D5:2  E5:1.5 D5:.5 C5:1 G5:1  F5:1 E5:1 D5:2 "
           "F5:1 D5:1 Bb4:1 D5:1  E5:1 G5:1 C6:1 G5:1  A5:1 E5:1 C#5:1 E5:1  D5:3 -:1 ")
WIN_CHORDS = "D C G D D C A D".split()
WIN = ("D5:.5 D5:.5 D5:.5 F#5:.5 A5:2  G5:1 E5:1 C5:1 E5:1  D5:.5 G5:.5 B5:1 A5:1 G5:1  F#5:2 A5:2 "
       "D6:1.5 A5:.5 F#5:1 A5:1  G5:1 E5:1 C6:1 G5:1  E5:.5 F#5:.5 G5:.5 A5:.5 C#6:1 A5:1  D6:3 -:1 ")
LOSE_CHORDS = "Dm Gm A Dm Bb Gm A Dm".split()
LOSE = ("D4:1.5 C#4:.5 D4:2  Bb3:1.5 A3:.5 G3:2  E4:1 D4:1 C#4:1 Bb3:1  A3:3 -:1 "
        "F4:1.5 E4:.5 D4:2  Bb3:1 C4:1 D4:1 Bb3:1  A3:1 G3:1 E3:1 C#4:1  D3:3 -:1 ")


def midi(note, octave=None):
    letter, rest = note[0], note[1:]
    shift = NAMES[letter]
    while rest[:1] in ("#", "b"):
        shift += 1 if rest[0] == "#" else -1
        rest = rest[1:]
    return 12 * ((int(rest) if rest else octave) + 1) + shift


def hz(m):
    return 440.0 * 2 ** ((m - 69) / 12)


def chord(name, octave):
    """Chord notes going up from the octave of the root."""
    notes = [midi(n, octave) for n in CHORDS[name].split()]
    for i in range(1, len(notes)):
        while notes[i] < notes[i - 1]:
            notes[i] += 12
    return notes


# ---- Instruments: each returns a mono array ----

def time(sec):
    return np.arange(int(sec * RATE)) / RATE


def soft_end(x, sec=0.02):
    n = min(len(x), int(sec * RATE))
    x[-n:] *= np.linspace(1, 0, n)
    return x


def lyre(m, vel=1.0):
    t, f = time(1.6), hz(m)
    x = sum(np.sin(2 * np.pi * f * k * (1 + 0.0004 * k * k) * t) * np.exp(-t * (2.6 + 1.5 * k)) / k ** 1.2
            for k in range(1, 11) if f * k < 12000)
    return soft_end(x * np.minimum(1, t * 400)) * vel


def pizz(m, vel=1.0):
    t, f = time(0.8), hz(m)
    x = sum(np.sin(2 * np.pi * f * k * t) * np.exp(-t * (5 + 2.2 * k)) / k for k in range(1, 9))
    return soft_end(x * np.minimum(1, t * 250)) * vel


def flute(m, sec, vel=1.0):
    t, f = time(sec + 0.12), hz(m)
    vib = 0.005 * np.sin(2 * np.pi * 5.2 * t) * np.clip((t - 0.2) * 4, 0, 1)
    ph = 2 * np.pi * np.cumsum(f * (1 + vib)) / RATE
    breath = sosfilt(butter(2, [f, min(f * 3, 15000)], "band", fs=RATE, output="sos"), RNG.standard_normal(len(t)))
    x = np.sin(ph) + 0.28 * np.sin(2 * ph) + 0.1 * np.sin(3 * ph) + 0.05 * breath
    env = np.minimum(1, t / 0.05) * np.clip((sec + 0.1 - t) / 0.12, 0, 1) * (1 - 0.15 * t / (sec + 0.12))
    return x * env * vel * 0.7


def brass(m, sec, vel=1.0, dark=1.0):
    """Old horn: the brightness follows the loudness."""
    t, f = time(sec + 0.1), hz(m)
    env = np.minimum(1, t / 0.045) * np.clip((sec + 0.08 - t) / 0.1, 0, 1) * (0.75 + 0.25 * np.exp(-t * 6))
    ph = 2 * np.pi * np.cumsum(f * (1 - 0.02 * np.exp(-t * 35) + 0.003 * np.sin(2 * np.pi * 4.8 * t))) / RATE
    x = sum(np.sin(k * ph) * env ** (1 + 0.35 * k * dark) / k ** 0.9 for k in range(1, 14) if f * k < 9000)
    return x * vel * 0.5


def strings(m, sec, vel=1.0):
    t, f = time(sec + 0.05), hz(m)
    x = 0
    for d in (-0.004, 0, 0.005):
        x = x + sum(np.sin(2 * np.pi * f * (1 + d) * k * t + d * 900 + k) / k for k in range(1, 12) if f * k < 7000)
    env = np.minimum(1, t / 0.02) * np.clip((sec + 0.04 - t) / 0.06, 0, 1) * np.exp(-t * 3)
    return x * env * vel * 0.4


def drum(f=90.0, sec=0.5, vel=1.0):
    t = time(sec)
    body = np.sin(2 * np.pi * np.cumsum(f * (1 + 0.9 * np.exp(-t * 40))) / RATE) * np.exp(-t * 9)
    skin = sosfilt(butter(2, 900, fs=RATE, output="sos"), RNG.standard_normal(len(t))) * np.exp(-t * 45)
    return soft_end(body + 0.7 * skin) * vel


def tambourine(vel=1.0):
    t = time(0.16)
    return soft_end(sosfilt(butter(2, 5500, "high", fs=RATE, output="sos"), RNG.standard_normal(len(t))) * np.exp(-t * 32)) * vel * 0.6


# ---- Track: a stereo loop that everything wraps around ----

class Track:
    def __init__(self, bars):
        self.bars = bars
        self.n = bars * 4 * BEAT
        self.dry = np.zeros((2, self.n))
        self.wet = np.zeros((2, self.n))

    def add(self, sound, beat, gain, pan=0.0, echo=0.3):
        at = np.arange(len(sound)) + int(beat * BEAT)
        for side, g in enumerate((np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4))):
            np.add.at(self.dry[side], at % self.n, sound * g * gain)
            np.add.at(self.wet[side], at % self.n, sound * g * gain * echo)

    def tune(self, text, beat, play, gain, pan=0.0, echo=0.35, shift=0):
        for token in text.split():
            note, length = token.split(":")
            length = float(length)
            if note != "-":
                self.add(play(midi(note) + shift, length * BEAT / RATE * 0.92), beat, gain, pan, echo)
            beat += length
        return beat

    def mix(self):
        # Stone hall: decaying noise, convolved in a circle so the tail comes back at the start.
        t = time(1.5)
        out = self.dry.copy()
        for side in range(2):
            hall = np.zeros(self.n)
            hall[:len(t)] = np.random.default_rng(side).standard_normal(len(t)) * np.exp(-t * 4.5)
            hall[:len(t)] = sosfilt(butter(1, 4500, fs=RATE, output="sos"), hall[:len(t)])
            hall /= np.sqrt((hall ** 2).sum())
            out[side] += np.fft.irfft(np.fft.rfft(self.wet[side]) * np.fft.rfft(hall), self.n)
        return out


def bass_line(track, chords, gain, march=False):
    for b, name in enumerate(chords):
        c = chord(name, 2)
        root, fifth = c[0], c[2] if c[2] < 48 else c[2] - 12
        for beat, m in ((0, root), (2, fifth)) if not march else ((0, root), (1, root + 12), (2, fifth), (3, root + 12)):
            track.add(pizz(m), b * 4 + beat, gain, 0, 0.15)
        if b % 4 == 3:
            track.add(pizz(fifth, 0.8), b * 4 + 3.5, gain, 0, 0.15)


def lyre_line(track, chords, gain, pan=-0.35):
    pattern = (0, 1, 2, 1, 3, 2, 1, 2)
    for b, name in enumerate(chords):
        c = chord(name, 4)
        c.append(c[0] + 12)
        for i, p in enumerate(pattern):
            if b % 8 == 7 and i > 4:
                continue  # breathe at the end of a phrase
            track.add(lyre(c[p], 1.0 if i % 4 == 0 else 0.65), b * 4 + i * 0.5, gain, pan + 0.12 * p, 0.4)


def drums(track, bars, gain, heavy=False):
    for b in range(bars):
        for beat, v in ((0, 1), (1.5, 0.5), (2, 0.8), (3, 0.45), (3.5, 0.45)):
            track.add(drum(62 if heavy else 105, 0.7 if heavy else 0.4, v), b * 4 + beat, gain, 0.1, 0.3)


def base_layer():
    """Light: plucked bass and lyre, a distant flute in the middle parts only (it loops for 13 minutes)."""
    t = Track(32)
    bass_line(t, SONG, 0.30)
    lyre_line(t, SONG, 0.17)
    t.tune(TUNE_A2, 32, flute, 0.13, 0.35, 0.6)
    t.tune(TUNE_B, 64, flute, 0.13, 0.35, 0.6)
    return t.mix()


def tension_layer():
    """Frame drum, tambourine, nervous strings."""
    t = Track(32)
    drums(t, 32, 0.34)
    for i in range(32 * 8):
        t.add(tambourine(1.0 if i % 4 == 2 else 0.4), i * 0.5, 0.17, 0.45, 0.2)
    for b, name in enumerate(SONG):
        c = chord(name, 3)
        for i, p in enumerate((0, 0, 2, 0, 1, 0, 2, 1)):
            t.add(strings(c[p], 0.2, 1.0 if i % 4 == 0 else 0.7), b * 4 + i * 0.5, 0.15, -0.2, 0.25)
    return t.mix()


def sudden_layer():
    """Big drum, low horns, trembling high strings."""
    t = Track(32)
    drums(t, 32, 0.40, heavy=True)
    for b, name in enumerate(SONG):
        c = chord(name, 2)
        for beat, sec in ((0, 0.7), (1.5, 0.2), (2, 0.5)):
            for m, pan in ((c[0], -0.3), (c[2], 0.3)):
                t.add(brass(m, sec), b * 4 + beat, 0.17, pan, 0.4)
        top = chord(name, 5)[0]
        for i in range(16):
            t.add(strings(top + (1 if i % 2 and b % 2 else 0), 0.1, 0.6 + 0.4 * i / 16), b * 4 + i * 0.25, 0.055, 0.5, 0.4)
        if b % 8 == 7:
            for i in range(8):  # roll into the next part
                t.add(drum(140, 0.2, 0.4 + 0.08 * i), b * 4 + 2 + i * 0.25, 0.30, -0.2, 0.3)
    return t.mix()


def menu():
    """The whole march, pompous: this is Bustus's empire."""
    t = Track(32)
    bass_line(t, SONG, 0.28, march=True)
    lyre_line(t, SONG, 0.12)
    drums(t, 32, 0.17)
    t.tune(TUNE_A1, 0, brass, 0.17, 0.15, 0.4, shift=-12)
    t.tune(TUNE_A2, 32, brass, 0.16, 0.15, 0.4, shift=-12)
    t.tune(TUNE_A2, 32, flute, 0.11, -0.3, 0.5)
    t.tune(TUNE_B, 64, flute, 0.17, -0.2, 0.5)
    t.tune(TUNE_A3, 96, brass, 0.17, 0.15, 0.4, shift=-12)
    t.tune(TUNE_A3, 96, flute, 0.11, -0.3, 0.5)
    return t.mix()


def victory():
    t = Track(8)
    bass_line(t, WIN_CHORDS, 0.28, march=True)
    lyre_line(t, WIN_CHORDS, 0.12)
    drums(t, 8, 0.26)
    t.tune(WIN, 0, brass, 0.17, 0.2, 0.4, shift=-12)
    t.tune(WIN, 0, flute, 0.12, -0.3, 0.5)
    return t.mix()


def defeat():
    """A lonely horn that takes itself very seriously."""
    t = Track(8)
    bass_line(t, LOSE_CHORDS, 0.30)
    t.tune(LOSE, 0, lambda m, s: brass(m, s, dark=1.6), 0.26, 0.1, 0.5)
    for b, name in enumerate(LOSE_CHORDS):
        for m in chord(name, 4)[1:]:
            t.add(pizz(m, 0.7), b * 4 + 1, 0.12, -0.4, 0.4)
            t.add(pizz(m, 0.7), b * 4 + 3, 0.12, -0.4, 0.4)
    return t.mix()


def check(name, tune, chords):
    """A tune must fill its bars, and land on a note of the chord on every first beat."""
    beat = 0.0
    for token in tune.split():
        note, length = token.split(":")
        if note != "-" and beat % 4 == 0:
            in_chord = {m % 12 for m in chord(chords[int(beat // 4)], 4)}
            assert midi(note) % 12 in in_chord, f"{name}: {note} clashes in bar {int(beat // 4) + 1}"
        beat += float(length)
    assert beat == len(chords) * 4, f"{name}: {beat} beats for {len(chords)} bars"


def loudness(x):
    return 20 * np.log10(np.sqrt((x ** 2).mean()) + 1e-9)


def save(name, x):
    seam = np.abs(x[:, 0] - x[:, -1]).max()
    print(f"{name:14s} {x.shape[1] / RATE:6.2f} s  peak {np.abs(x).max():.2f}  rms {loudness(x):6.1f} dB  seam {seam:.4f}")
    pcm = (np.clip(x, -1, 1).T * 32767).astype("<i2").tobytes()
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "s16le", "-ar", str(RATE), "-ac", "2", "-i", "-",
                    "-c:a", "libvorbis", "-q:a", "4", "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact",
                    str(OUT / f"{name}.ogg")], input=pcm, check=True)


def main():
    for name, tune, chords in (("A1", TUNE_A1, SONG[:8]), ("A2", TUNE_A2, SONG[8:16]), ("B", TUNE_B, SONG[16:24]),
                               ("A3", TUNE_A3, SONG[24:]), ("win", WIN, WIN_CHORDS), ("lose", LOSE, LOSE_CHORDS)):
        check(name, tune, chords)
    OUT.mkdir(parents=True, exist_ok=True)
    layers = [base_layer(), tension_layer(), sudden_layer()]
    # One gain for the three layers: at full intensity their sum just stays under the limit.
    gain = 0.89 / np.abs(sum(layers)).max()
    print(f"match gain {gain:.2f}; stacked rms {loudness(sum(layers) * gain):.1f} dB")
    for name, x in zip(("Match_Base", "Match_Tension", "Match_Sudden"), layers):
        save(name, x * gain)
    for name, x in (("Menu", menu()), ("Victory", victory()), ("Defeat", defeat())):
        save(name, x * min(0.89 / np.abs(x).max(), 10 ** ((-19 - loudness(x)) / 20)))
    return 0


if __name__ == "__main__":
    sys.exit(main())
