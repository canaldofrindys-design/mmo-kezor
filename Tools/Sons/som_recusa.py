#!/usr/bin/env python3
"""
Sintetiza o som de recusa da interface (ui_error): um "não" seco de dois toques graves, curto e sem buzina
(design/ux/interaction-patterns.md, Sound Standards). Som 100% sintetizado aqui, sem gravação de terceiros.

Uso:
    python som_recusa.py <pasta-Assets/Resources/Audio/Sfx>
Precisa de numpy e do ffmpeg no PATH. Grava ui_error_0.ogg (48 kHz, mono).
"""
import os
import subprocess
import sys
import tempfile
import wave

import numpy as np

SR = 48000


def toque(freq, dur, nivel):
    """Toque de madeira grave: senoide com queda de altura, harmônico e um estalo de ruído filtrado no ataque."""
    t = np.arange(int(SR * dur)) / SR
    f = freq * (1.0 - 0.18 * t / dur)                  # cai um pouco: soa como "não"
    fase = 2 * np.pi * np.cumsum(f) / SR
    corpo = np.sin(fase) + 0.35 * np.sin(2 * fase) + 0.12 * np.sin(3 * fase)
    env = np.exp(-t * 26.0) * (1 - np.exp(-t * 900.0))
    rng = np.random.default_rng(7)                      # fixo: o arquivo sai igual a cada execução
    ruido = rng.standard_normal(t.size)
    ruido = np.convolve(ruido, np.ones(12) / 12, mode="same") * np.exp(-t * 180.0)
    return nivel * (corpo * env + 0.5 * ruido)


def main(pasta):
    a = toque(196.0, 0.11, 1.0)
    b = toque(147.0, 0.16, 0.85)
    pausa = np.zeros(int(SR * 0.025))
    som = np.concatenate([a, pausa, b, np.zeros(int(SR * 0.04))])
    som = som / np.max(np.abs(som)) * 0.5               # pico em -6 dBFS; o volume final é o canal "interface"
    pcm = (som * 32767).astype(np.int16)
    with tempfile.TemporaryDirectory() as tmp:
        wav = os.path.join(tmp, "ui_error.wav")
        with wave.open(wav, "wb") as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
        saida = os.path.join(pasta, "ui_error_0.ogg")
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-c:a", "libvorbis", "-q:a", "6", saida], check=True)
    print("gravado:", saida)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "Assets/Resources/Audio/Sfx")
