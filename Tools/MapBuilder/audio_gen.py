"""Tổng hợp nhạc nền + hiệu ứng kiểu chiptune (tự sáng tác) -> Assets/_Project/Audio/*.wav
Chạy: python audio_gen.py"""
import os, wave
import numpy as np

SR = 22050
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', '_Project', 'Audio')


def midi(n):
    return 440.0 * 2 ** ((n - 69) / 12)


def tone(freq, dur, kind='tri', vol=0.5, attack=0.01, release=0.08):
    n = int(SR * dur)
    t = np.arange(n) / SR
    p = (t * freq) % 1.0
    if kind == 'tri':
        w = 4 * np.abs(p - 0.5) - 1
    elif kind == 'square':
        w = np.where(p < 0.25, 1.0, -1.0) * 0.6
    else:
        w = np.sin(2 * np.pi * p)
    env = np.ones(n)
    a, r = min(n, int(SR * attack)), min(n, int(SR * release))
    env[:a] = np.linspace(0, 1, a)
    env[n - r:] *= np.linspace(1, 0, r)
    return w * env * vol


def put(buf, at, sig):
    i = int(SR * at)
    end = min(len(buf), i + len(sig))
    buf[i:end] += sig[:end - i]
    rest = len(sig) - (end - i)          # đuôi tràn thì vòng về đầu để loop liền mạch
    if rest > 0:
        buf[:rest] += sig[end - i:]


def save(name, data):
    os.makedirs(OUT, exist_ok=True)
    data = np.clip(data, -1, 1)
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR)
        f.writeframes((data * 32767).astype('<i2').tobytes())


def song(name, bpm, chords, melody, lead='square', lead_vol=0.14):
    beat = 60 / bpm
    buf = np.zeros(int(SR * beat * 4 * len(chords)))
    for bar, ch in enumerate(chords):
        t0 = bar * 4 * beat
        put(buf, t0, tone(midi(ch[0] - 12), beat * 1.8, 'tri', 0.28))
        put(buf, t0 + 2 * beat, tone(midi(ch[0] - 12 + 7), beat * 1.8, 'tri', 0.22))
        for k, step in enumerate([0, 1, 2, 1, 0, 1, 2, 1]):   # rải hợp âm
            put(buf, t0 + k * beat / 2, tone(midi(ch[step]), beat * 0.55, 'sine', 0.11, release=0.2))
        at = t0
        for note, beats in melody[bar % len(melody)]:
            if note:
                put(buf, at, tone(midi(note), beat * beats * 0.95, lead, lead_vol, 0.02, 0.12))
            at += beats * beat
    save(name, buf)


C, G, Am, F, Dm, Em = [60, 64, 67], [55, 59, 62], [57, 60, 64], [53, 57, 60], [50, 53, 57], [52, 55, 59]

# menu chính: chậm, ấm
song('music_title', 84, [C, G, Am, F, C, Em, F, G],
     [[(76, 1.5), (79, .5), (84, 2)], [(83, 1), (79, 1), (74, 2)], [(76, 1), (81, 1), (84, 1), (83, 1)], [(81, 3), (0, 1)],
      [(79, 1.5), (76, .5), (72, 2)], [(71, 1), (76, 1), (79, 2)], [(81, 1), (79, 1), (77, 1), (76, 1)], [(74, 3), (0, 1)]],
     lead='tri', lead_vol=0.24)
# trong game: thư thả bên bờ nước
song('music_game', 96, [F, C, Dm, Am, F, C, G, C],
     [[(72, .5), (0, .5), (77, 1), (81, 2)], [(79, 1), (76, 1), (72, 2)], [(74, .5), (77, .5), (81, 1), (77, 2)], [(76, 2), (0, 2)],
      [(81, 1), (79, .5), (77, .5), (72, 2)], [(76, 1), (79, 1), (84, 2)], [(83, 1), (81, .5), (79, .5), (74, 2)], [(72, 2), (0, 2)]],
     lead='tri', lead_vol=0.16)


def seq(notes, kind='square', vol=0.3):
    return np.concatenate([tone(midi(n), d, kind, vol, 0.005, d * 0.5) for n, d in notes])


def noise(dur, vol, smooth):
    rng = np.random.default_rng(7)
    x = rng.uniform(-1, 1, int(SR * dur))
    x = np.convolve(x, np.ones(smooth) / smooth, mode='same')
    env = np.linspace(1, 0, len(x)) ** 2
    return x * env * vol


save('sfx_click', seq([(84, 0.04), (91, 0.06)], 'square', 0.22))
save('sfx_cast', np.concatenate([tone(300, 0.12, 'sine', 0.2), noise(0.35, 1.4, 14)]))
save('sfx_bite', seq([(88, 0.08), (0 + 76, 0.05), (88, 0.14)], 'square', 0.3))
save('sfx_catch', seq([(72, 0.1), (76, 0.1), (79, 0.1), (84, 0.35)], 'tri', 0.45))
save('sfx_fail', seq([(64, 0.14), (60, 0.14), (55, 0.3)], 'tri', 0.45))
print('ok')
