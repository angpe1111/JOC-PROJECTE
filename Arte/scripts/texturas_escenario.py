"""Texturas del escenario (suelos, estuco de las paredes, persiana del muelle y franjas de peligro).

Todas son repetibles (el ruido se hace con FFT, que es periódico) y se guardan en
TallerInformatico/Assets/_Juego/Escenario/Texturas. Uso:  python texturas_escenario.py
"""
import os
import numpy as np
from PIL import Image

AQUI = os.path.dirname(os.path.abspath(__file__))
DESTINO = os.path.normpath(os.path.join(AQUI, "..", "..", "TallerInformatico", "Assets", "_Juego", "Escenario", "Texturas"))
N = 1024
rng = np.random.default_rng(7)


def ruido(escala, n=N):
    """Ruido suave repetible en [-1, 1]; escala = tamaño de la mancha en píxeles."""
    f = np.fft.fftfreq(n)
    fx, fy = np.meshgrid(f, f)
    filtro = np.exp(-(fx ** 2 + fy ** 2) * (escala ** 2) * 6.0)
    r = np.real(np.fft.ifft2(np.fft.fft2(rng.standard_normal((n, n))) * filtro))
    r -= r.mean()
    return r / (np.abs(r).max() + 1e-9)


def color(rgb, n=N):
    return np.ones((n, n, 3)) * np.array(rgb, float)


def guardar(nombre, img):
    img = np.clip(img, 0, 1)
    Image.fromarray((img * 255).astype(np.uint8)).save(os.path.join(DESTINO, nombre + ".png"))
    print("ok", nombre)


yy, xx = np.mgrid[0:N, 0:N]


def rejilla(celdas, junta):
    """Máscara de juntas (1 en la junta) y el índice de cada baldosa."""
    lado = N / celdas
    lx, ly = xx % lado, yy % lado
    d = np.minimum(np.minimum(lx, lado - 1 - lx), np.minimum(ly, lado - 1 - ly))
    return d, (xx // lado).astype(int), (yy // lado).astype(int), lado


# --- taller y pasillo: gres porcelánico de 60 cm (la textura cubre 1,2 m: 2x2 baldosas) ---
d, ix, iy, lado = rejilla(2, 3)
base = color((0.80, 0.78, 0.74))
tono = rng.uniform(-0.035, 0.035, (2, 2))[iy, ix]
img = base + tono[..., None] + ruido(60)[..., None] * 0.03 + ruido(3)[..., None] * 0.015
bisel = np.clip(d / 6.0, 0, 1)[..., None]
img = img * (0.86 + 0.14 * bisel)
img[d < 2.5] = (0.42, 0.40, 0.38)
guardar("T_Suelo_Ceramica", img)

# --- servidores: suelo técnico de 60 cm; una de cada cuatro placas es rejilla de ventilación ---
d, ix, iy, lado = rejilla(2, 3)
img = color((0.70, 0.72, 0.75)) + ruido(4)[..., None] * 0.02 + rng.uniform(-0.02, 0.02, (2, 2))[iy, ix][..., None]
borde = (d < 14)
img[borde] = img[borde] * 0.88
img[d < 3] = (0.22, 0.23, 0.26)
rej = (ix == 1) & (iy == 0) & (d > 30)
paso = 18
hx, hy = (xx % paso) - paso / 2, (yy % paso) - paso / 2
agujero = rej & ((hx ** 2 + hy ** 2) < 5.2 ** 2)
img[rej] = img[rej] * 0.94
img[agujero] = (0.10, 0.11, 0.13)
guardar("T_Suelo_Tecnico", img)

# --- almacén y muelle: hormigón pulido con juntas de corte (textura = 3 m, junta cada 1,5 m) ---
img = color((0.60, 0.60, 0.58))
img += ruido(140)[..., None] * 0.06 + ruido(25)[..., None] * 0.03
arido = rng.random((N, N)) > 0.985
img[arido] += rng.uniform(-0.12, 0.08, arido.sum())[:, None]
mancha = np.clip(ruido(90) - 0.45, 0, 1)[..., None]
img = img * (1 - mancha * 0.5)
d, _, _, _ = rejilla(2, 2)
img[d < 1.5] = img[d < 1.5] * 0.55
guardar("T_Suelo_Pulido", img)

# --- laboratorio: vinilo en damero de 30 cm (textura = 1,2 m: 4x4 losetas) ---
d, ix, iy, lado = rejilla(4, 1)
a, b = np.array((0.86, 0.87, 0.84)), np.array((0.44, 0.60, 0.52))
par = ((ix + iy) % 2 == 0)[..., None]
img = np.where(par, a, b) + ruido(20)[..., None] * 0.02
pinta = (rng.random((N, N)) > 0.992)
img[pinta] *= 0.9
img[d < 1.2] *= 0.8
guardar("T_Suelo_Vinilo", img)

# --- paredes: estuco blanco roto (se mezcla en gris: el color lo pone el shader) ---
e = 0.92 + ruido(30) * 0.035 + ruido(4) * 0.02 + ruido(200) * 0.03
guardar("T_Pared_Estuco", np.repeat(e[..., None], 3, axis=2))

# --- persiana del muelle: 8 lamas onduladas por textura ---
lama = (yy % (N / 8)) / (N / 8)
perfil = 0.72 + 0.22 * np.sin(lama * np.pi) - 0.25 * np.clip(1 - lama * 14, 0, 1)
img = color((0.70, 0.72, 0.76)) * perfil[..., None] + ruido(3)[..., None] * 0.015
rayado = ruido(1.5)
img += (np.abs(rayado) < 0.02)[..., None] * 0.02
guardar("T_Persiana", img)

# --- franjas de peligro amarillas y negras (en diagonal) para el suelo del muelle ---
banda = ((xx + yy) // (N // 8)) % 2 == 0
img = np.where(banda[..., None], np.array((0.95, 0.74, 0.08)), np.array((0.10, 0.10, 0.11)))
img = img * (0.94 + ruido(8)[..., None] * 0.05)
desgaste = np.clip(ruido(12) - 0.55, 0, 1)[..., None]
img = img * (1 - desgaste) + np.array((0.55, 0.55, 0.53)) * desgaste
guardar("T_Peligro", img)
