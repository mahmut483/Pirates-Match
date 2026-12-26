"""Oyunun kısa seslerini hazırlar: python3 ArtSource/SFX/build.py
Kaynak: Mixkit'in hazır kayıtları (Sound Effects Free License, ticari oyunda serbest). Ham dosyalar
lisans gereği repoya girmez; src/ boşsa SOURCES listesinden yeniden iner.
Burada yalnızca kesilir, birleştirilir ve seviyelenir.
Eşleşme sesleri (Assets/SFX/Match, SuperMatch) buradan çıkmaz. LEVEL: seslerin birbirine göre yüksekliği."""
import os, urllib.request, wave
import numpy as np

SR = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, 'src')
OUT = os.path.join(HERE, '..', '..', 'Assets', 'SFX', 'Game')
URL = 'https://assets.mixkit.co/active_storage/sfx/{0}/{0}.wav'

SOURCES = {223: 'Arcade retro jump', 773: 'Horror impact', 830: 'Hammer hit on wood', 931: 'Service bell',
           1349: 'Fast ignition fire', 1461: 'Short wind swoosh', 1469: 'Flying fast swoosh', 1508: 'Lightning whip',
           1616: 'Truck crash with explosion', 1693: 'Shatter shot explosion', 1694: 'Short explosion', 1705: 'Fuel explosion',
           1714: 'Fast rocket whoosh', 2025: 'Losing marimba', 2047: 'Martial arts fast punch', 2059: 'Game level completed',
           2147: 'Karate fighter hitting', 2148: 'Weak hit impact', 2149: 'Cartoon punch', 2150: 'Impact of a blow',
           2182: 'Wood hard hit', 2568: 'Cool interface click tone', 2590: 'Fire match lighting',
           2598: 'Futuristic electricity sparks', 2603: 'Electric welding and sparkles', 2629: 'Magic astral sweep effect',
           2633: 'Sweeping sparkle presentation intro', 2638: 'Magic transition sweep presentation',
           2651: 'Flickering insect whoosh', 2782: 'Epic impact afar explosion', 3082: 'Magic sparkle poof hit',
           3104: 'Small firework explosion'}

# En yüksek 100 ms'nin seviyesi (dB), telefon hoparlörünün verebildiği 250 Hz üstünde ölçülür.
LEVEL = dict(swap=-29, swap_back=-29, bomb=-13, super_fuse=-22, super_bomb=-10.5,
             rocket=-16, rocket_charge=-21, cross=-13, prop_launch=-21, prop_hit=-17, ball_charge=-21, zap=-26,
             ball_burst=-14, board_clear=-11.5, hammer=-14, cannon=-13, click=-25, last_moves=-19, win=-15, lose=-18)
NOTES = [0, 2, 4, 5, 7, 9, 11, 12]   # majör dizi, yarım ton

_raw = {}
def read(path):
    """Tek kanal, SR hızında, -1..1."""
    with wave.open(path) as w: n, sw, sr, b = w.getnchannels(), w.getsampwidth(), w.getframerate(), w.readframes(w.getnframes())
    if sw == 2: x = np.frombuffer(b, '<i2') / 32768
    else: r = np.frombuffer(b, 'u1').reshape(-1, 3).astype(np.int32); x = ((r[:, 0] | r[:, 1] << 8 | r[:, 2] << 16) << 8 >> 8) / 2 ** 23
    x = x.reshape(-1, n).mean(1)
    return x if sr == SR else np.interp(np.arange(0, len(x) - 1, sr / SR), np.arange(len(x)), x)

def rec(i, start=0.0, length=9.0, semi=0.0, fade=.04, rise=0.0):
    """Kayıttan kesit: baştaki sessizlik atılır, tepe 1'e gelir, sonu yumuşakça kapanır.
    i: Mixkit numarası ya da oyunun kendi sesi (Assets/SFX/i.wav); diğerleri onun tonuna oturur."""
    if i not in _raw:
        p = os.path.join(SRC, f'{i}.wav') if isinstance(i, int) else os.path.join(HERE, '..', '..', 'Assets', 'SFX', i + '.wav')
        if not os.path.exists(p): os.makedirs(SRC, exist_ok=True); urllib.request.urlretrieve(URL.format(i), p)
        x = read(p)
        _raw[i] = x[max(0, np.argmax(np.abs(x) > .03 * np.abs(x).max()) - 40):]
    x = _raw[i][int(start * SR):]
    if semi: x = np.interp(np.arange(0, len(x) - 1, 2 ** (semi / 12)), np.arange(len(x)), x)
    x = x[:int(length * SR)].copy(); f = min(len(x), int(fade * SR))
    x[-f:] *= np.cos(np.linspace(0, np.pi / 2, f)) ** 2
    if rise: r = int(rise * SR); x[:r] *= np.linspace(0, 1, r)
    return x / np.abs(x).max()

def mix(*layers):
    """(ses, kazanç, başlangıç) katmanlarını toplar."""
    y = np.zeros(max(int(a * SR) + len(x) for x, _, a in layers))
    for x, g, a in layers: i = int(a * SR); y[i:i + len(x)] += g * x
    return y

# Patlamalar aynı kalıpta: tok gövde (yumruk) + kısa patlama + üstte parıltı, uzun kuyruk yok.
def swap(v): return rec(1461, .02, .16, [4, 6, 2][v], .06, .01)
def swap_back(v): return rec(1461, .02, .18, 0, .07, .01)   # takas sesinin pesi: taş geri döner
def bomb(v): s = [0, 1, -1, .5][v]; return mix((rec(2047, .0, .22, s, .1), 1, 0), (rec(1694, 0, .34, s - 3, .16), .9, .02), (rec(1714, .82, .30, s, .16), .35, .03), (rec(3082, 0, .30, s + 2, .2), .2, .12))
def super_bomb(v): s = [0, 1][v]; return mix((rec(2147, .55, .25, s - 2, .1), 1, 0), (rec(1616, .05, .8, s - 4, .5), 1, 0), (rec(2633, .84, .8, s, .5), .4, .08))
def super_fuse(v): return mix((rec(2590, 0, .30, -3, .2), 1, 0), (rec(2598, .05, .95, -4, .015, .12), .7, .05), (rec(2603, .55, .95, 0, .015, .3), .55, .05))
def rocket(v): s = [0, 1, -1][v]; return mix((rec(2149, 0, .16, s - 2, .08), .8, 0), (rec(1693, 0, .22, s - 4, .12), .7, 0), (rec(1469, .10, .40, s, .22), .8, .03))
def rocket_charge(v): return mix((rec(2590, 0, .25, 0, .15), .7, 0), (rec(1349, .05, .44, 7, .012, .05), 1, 0), (rec(2598, .05, .44, -4, .012, .2), .4, 0))
def cross(v): s = [0, 1][v]; return mix((rec(1693, 0, .6, s - 3, .35), 1, 0), (rec(1705, .04, .5, s - 5, .3), .7, .1))
def cannon(v): s = [0, 1][v]; return mix((rec(2047, 0, .25, s - 6, .12), 1, 0), (rec(2782, 0, .5, s, .35), 1, 0))
def hammer(v): s = [0, 1.5][v]; return mix((rec(830, semi=s), 1, 0), (rec(2182, semi=s - 2), .8, 0), (rec(3104, 0, .1, 0), .08, .01))
def prop_launch(v): s = [0, 1.5][v]; return mix((rec(773, 0, .2, s + 7, .12), 1, 0), (rec(223, .09, .4, s - 2, .2), .5, 0), (rec(2651, .16, .6, s + 2, .3), .4, .04))
def prop_hit(v): s = [0, 1.5, -1.5][v]; return mix((rec(1616, .09, .2, s + 7, .1), 1, 0), (rec(2150, .1, .15, s - 5, .08), .5, .04))
def ball_charge(v): return rec(2638, 0, 1.2, 5, .2, .1)
def zap(v): return rec(1508, 0, .16, NOTES[v] / 2, .1)
def ball_burst(v): return mix((rec(2148, 0, .22, -2, .1), 1, 0), (rec(1694, 0, .30, 0, .15), .5, .02), (rec(3082, 0, .8, 4, .45), .8, .09))
def board_clear(v): return mix((rec(1693, 0, .8, -2, .5), 1, 0), (rec(2629, .1, 1.0, 5, .5), .7, .05))
def click(v): return rec(2568, semi=[0, 1][v])
def last_moves(v): return mix((rec(931, 0, .5, fade=.2), 1, 0), (rec(931, 0, .7, fade=.3), .9, .22))
def win(v): return rec(2059, 0, 2.6, fade=.5)
def lose(v): return rec(2025, 0, 2.3, fade=.4)

def above(x, hz, order=4):
    n = len(x) + 8192; f = np.fft.rfftfreq(n, 1 / SR)
    return np.fft.irfft(np.fft.rfft(x, n) * (f ** order / (f ** order + hz ** order)), n)[:len(x)]
def level(x):
    y = above(np.pad(x, (0, SR // 10)), 250) ** 2; c = np.cumsum(np.r_[0, y]); w = SR // 10
    return 10 * np.log10(((c[w:] - c[:-w]) / w).max() + 1e-12)
def finish(x, target):
    x = above(x, 70); n = min(len(x), 200); x[-n:] *= np.linspace(1, 0, n); x[:44] *= np.linspace(0, 1, 44)
    c = 10 ** (-1.5 / 20); k = .6 * c
    for _ in range(4):   # hedef seviye; tepeler yumuşakça -1.5 dB'de tutulur
        x = x * 10 ** ((target - level(x)) / 20); a = np.abs(x)
        x = np.where(a > k, np.sign(x) * (k + (c - k) * np.tanh((a - k) / (c - k))), x)
    return x

COUNT = dict(zap=8, swap=3, bomb=4, super_bomb=2, rocket=3, cross=2, cannon=2, hammer=2, prop_launch=2, prop_hit=3, click=2)

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for name, target in LEVEL.items():
        for v in range(COUNT.get(name, 1)):
            x = finish(globals()[name](v), target); file = name + (f'_{v + 1}' if name in COUNT else '')
            with wave.open(os.path.join(OUT, file + '.wav'), 'wb') as w:
                w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).round().astype('<i2').tobytes())
            if v: continue
            h = SR // 50; e = np.sqrt(np.add.reduceat(x ** 2, np.arange(0, len(x), h)) / h); db = 20 * np.log10(e / e.max() + 1e-6)
            S = np.abs(np.fft.rfft(x)) ** 2; f = np.fft.rfftfreq(len(x), 1 / SR); q = lambda a, b: round(100 * S[(f >= a) & (f < b)].sum() / S.sum())
            print(f"{file:15}{len(x)/SR:5.2f}s sv{level(x):6.1f} tepe{20*np.log10(np.abs(x).max()):6.1f} -20dB {np.nonzero(db > -20)[0][-1]*20:4}ms  {q(0,150)}/{q(150,500)}/{q(500,2000)}/{q(2000,2e4)}")
