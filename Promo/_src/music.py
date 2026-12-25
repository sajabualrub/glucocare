"""Original calm 'medical explainer' bed: soft pads, bell arpeggio, warm bass. Fully synthesized (no samples).
usage: music.py DUR SRC_MP4 DST_MP4 [BPM]"""
import os, sys, subprocess, wave
import numpy as np
import imageio_ffmpeg

SR = 44100
DUR = float(sys.argv[1])
SRC, DST = sys.argv[2], sys.argv[3]
BPM = int(sys.argv[4]) if len(sys.argv) > 4 else 84
BEAT = 60 / BPM
BAR = 4 * BEAT
N = int(SR * DUR)

def hz(m): return 440.0 * 2 ** ((m - 69) / 12)

# I – V – vi – IV in C major, then a vi – IV – I – V variation for the second half
PROG_A = [[48, 60, 64, 67, 72], [43, 59, 62, 67, 71], [45, 60, 64, 69, 72], [41, 60, 65, 69, 72]]
PROG_B = [[45, 60, 64, 69, 76], [41, 60, 65, 69, 77], [48, 60, 64, 67, 76], [43, 59, 62, 67, 74]]

L = np.zeros(N); R = np.zeros(N)

def add(sig, start, pan=0.0, gain=1.0):
    i0 = int(start * SR)
    if i0 >= N: return
    sig = sig[: N - i0] * gain
    L[i0:i0 + len(sig)] += sig * np.sqrt(0.5 * (1 - pan))
    R[i0:i0 + len(sig)] += sig * np.sqrt(0.5 * (1 + pan))

def env(n, a, r):
    e = np.ones(n); na, nr = int(a * SR), int(r * SR)
    e[:na] = np.linspace(0, 1, na); e[-nr:] *= np.linspace(1, 0, nr); return e

def pad(m, length):
    n = int(length * SR); t = np.arange(n) / SR; f = hz(m)
    s = sum(np.sin(2 * np.pi * f * d * t + ph) for d, ph in ((1, 0), (1.003, 1.1), (0.997, 2.3)))
    s += 0.25 * np.sin(2 * np.pi * 2 * f * t)
    return s / 3.3 * env(n, 0.9, 1.2)

def bell(m, length=1.8):
    n = int(length * SR); t = np.arange(n) / SR; f = hz(m)
    s = np.sin(2 * np.pi * f * t) + 0.35 * np.sin(4 * np.pi * f * t) * np.exp(-t * 6) + 0.12 * np.sin(2 * np.pi * 3.01 * f * t) * np.exp(-t * 9)
    return s * np.exp(-t * 2.8) * np.minimum(1, t / 0.006)

def bass(m, length):
    n = int(length * SR); t = np.arange(n) / SR; f = hz(m)
    return (np.sin(2 * np.pi * f * t) + 0.2 * np.sin(4 * np.pi * f * t)) * env(n, 0.05, 0.6) * np.exp(-t * 0.35)

bars = int(np.ceil(DUR / BAR)) + 1
half = bars // 2
ARP = [2, 3, 4, 3, 1, 3, 4, 3]
for b in range(bars):
    ch = (PROG_A if b < half or b >= bars - 3 else PROG_B)[b % 4]
    st = b * BAR
    for m in ch[1:4]: add(pad(m, BAR + 1.2), st, gain=0.16)
    add(bass(ch[0], BAR), st, gain=0.30)
    if b >= 2:  # arpeggio enters after the story opening
        for k, idx in enumerate(ARP):
            add(bell(ch[idx] + 12), st + k * BEAT / 2, pan=-0.35 if k % 2 else 0.35, gain=0.10 if k % 4 else 0.14)
    if b >= 4 and b % 2 == 1:
        add(bell(ch[4] + 12, 3.0), st + 2 * BEAT, pan=0.1, gain=0.09)

ir_n = int(1.8 * SR); ir_t = np.arange(ir_n) / SR
def rev(x, seed):
    ir = np.random.default_rng(seed).standard_normal(ir_n) * np.exp(-ir_t * 3.2); ir /= np.sqrt((ir ** 2).sum())
    size = 1 << int(np.ceil(np.log2(len(x) + ir_n)))
    return np.fft.irfft(np.fft.rfft(x, size) * np.fft.rfft(ir, size), size)[: len(x)]
L = 0.78 * L + 0.32 * rev(L, 1); R = 0.78 * R + 0.32 * rev(R, 2)

fi, fo = int(1.2 * SR), int(3.0 * SR)
g = np.ones(N); g[:fi] = np.linspace(0, 1, fi); g[-fo:] = np.linspace(1, 0, fo) ** 1.5
L *= g; R *= g
peak = max(np.abs(L).max(), np.abs(R).max()); L, R = L / peak * 0.6, R / peak * 0.6

wav = os.path.join(os.path.dirname(os.path.abspath(__file__)), "music_reel.wav")
with wave.open(wav, "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes((np.stack([L, R], axis=1) * 32767).astype(np.int16).tobytes())
subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), "-y", "-loglevel", "error", "-i", SRC, "-i", wav, "-map", "0:v", "-map", "1:a",
                "-c:v", "copy", "-c:a", "aac", "-b:a", "192k", "-shortest", "-movflags", "+faststart", DST], check=True)
print("ok", DST, os.path.getsize(DST))
