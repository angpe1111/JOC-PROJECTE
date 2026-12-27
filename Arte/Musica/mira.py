# mira.py [clips...]: comprueba las pistas sin escucharlas: costura del bucle, huecos, estéreo y un dibujo de cada una.
import sys, os, glob, wave
import numpy as np
from PIL import Image, ImageDraw
aqui = os.path.dirname(os.path.abspath(__file__)); os.makedirs(os.path.join(aqui, "dibujos"), exist_ok=True)
FOT = dict(Baile_Pantallazo=(3, 10), Baile_Reiniciar=(3, 9), Baile_Pollo=(4, 8), Baile_Gusano=(8, 2), Baile_Robot=(4, 8), Baile_Giro=(4, 8), Saludar=(8, 4), Celebrar=(4, 8), Baile_67=(8, 4), Baile_Caballito=(4, 8), Baile_Rebote=(8, 4), Baile_Lunar=(4, 8), Baile_Cosaco=(4, 8), Baile_Onda=(4, 8), Baile_Tornillo=(6, 8), Baile_Flamenco=(4, 8), Baile_Sardana=(4, 8), Baile_DJ=(4, 8), Paseo=(1, 10.3226), Victoria=(1, 64), Reparto=(1, 232), RepartoFin=(1, 25.17))

def lee(r):
    w = wave.open(r); n = w.getnframes(); b = np.frombuffer(w.readframes(n), np.uint8).reshape(-1, 3).astype(np.int32)
    v = b[:, 0] | b[:, 1] << 8 | b[:, 2] << 16; v = np.where(v >= 1 << 23, v - (1 << 24), v) / (1 << 23); return v.reshape(-1, 2), w.getframerate()

def dibuja(nombre, x, sr, vueltas, pulsos):
    m = np.concatenate([x.mean(1), x.mean(1)[:4096]]); W, H = 1500, 260; n = 4096; cols = np.linspace(0, len(x) - 1, W).astype(int); vent = np.hanning(n)
    esp = np.abs(np.fft.rfft(np.stack([m[np.arange(c - n // 2, c + n // 2) % len(m)] * vent for c in cols]), axis=1)); f = np.fft.rfftfreq(n, 1 / sr)
    fr = 40 * (14000 / 40) ** (np.arange(H) / H); idx = np.clip(np.searchsorted(f, fr), 1, len(f) - 1); s = 20 * np.log10(np.maximum(esp[:, idx], 1e-6)); s = np.clip((s - (s.max() - 75)) / 75, 0, 1) ** 1.3
    im = np.zeros((H, W, 3)); im[..., 0] = s.T[::-1] ** 0.7; im[..., 1] = s.T[::-1] ** 1.3 * 0.9; im[..., 2] = 0.25 * (1 - s.T[::-1]) * (s.T[::-1] > 0.02) + s.T[::-1] ** 4
    g = Image.new("RGB", (W, H + 70), (18, 18, 22)); g.paste(Image.fromarray((im * 255).astype(np.uint8)), (0, 0)); d = ImageDraw.Draw(g)
    e = np.array([np.sqrt((x[int(i * len(x) / W):int((i + 1) * len(x) / W) + 1] ** 2).mean()) for i in range(W)])
    for i, v in enumerate(e): d.line([(i, H + 68), (i, H + 68 - int(min(v, 0.6) / 0.6 * 64))], fill=(230, 226, 210))
    tot = vueltas * pulsos
    for b in range(int(tot) + 1): d.line([(b * W / tot, H), (b * W / tot, H + (12 if b % pulsos else 70))], fill=(255, 120, 30) if b % pulsos == 0 else (120, 120, 130))
    d.text((6, 4), nombre, fill=(255, 255, 255)); return g

ims = []
for r in sorted(glob.glob(os.path.join(aqui, "salida", "*.wav"))):
    c = os.path.splitext(os.path.basename(r))[0]
    if len(sys.argv) > 1 and not any(a.lower() in c.lower() for a in sys.argv[1:]): continue
    x, sr = lee(r); v, p = FOT[c]; m = x.mean(1); d = np.abs(np.diff(np.concatenate([m, m[:1]]))); cost = d[-1] / np.percentile(d, 99.9)
    a, b = m[-2048:], m[:2048]; seg = len(m) / sr; rm = np.array([np.sqrt((t ** 2).mean()) for t in np.array_split(m, int(seg * 20))]); hueco = (rm < 10 ** (-45 / 20)).mean() * 100
    l, q = x[:, 0], x[:, 1]; cor = (l * q).sum() / np.sqrt((l ** 2).sum() * (q ** 2).sum()); eq = 10 * np.log10((l ** 2).sum() / (q ** 2).sum())
    vu = np.array([20 * np.log10(np.sqrt((t ** 2).mean()) + 1e-9) for t in np.array_split(m, v)])
    print("%-17s %6.2f s  costura %.2f  silencio %4.1f%%  correlacion %.2f  izq-der %+.1f dB  continua %.4f  vueltas %s" % (c, seg, cost, hueco, cor, eq, m.mean(), " ".join("%.0f" % k for k in vu)))
    ims.append(dibuja(c, x, sr, v, p))
for k in range(0, len(ims), 3):
    t = ims[k:k + 3]; g = Image.new("RGB", (1500, 336 * len(t)), (0, 0, 0))
    for i, im in enumerate(t): g.paste(im, (0, i * 336))
    g.save(os.path.join(aqui, "dibujos", "hoja%d.png" % (k // 3 + 1)))
