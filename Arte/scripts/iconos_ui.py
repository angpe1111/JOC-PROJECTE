"""Iconos de la interfaz (blanco sobre transparente, 128 x 128): los tiñe el juego. Uso: python iconos_ui.py carpeta_salida"""
import math, os, sys
from PIL import Image, ImageDraw
N, K = 128, 4
SAL = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "TallerInformatico", "Assets", "_Juego", "Resources", "UI")
G = 11   # grosor de línea


class L:
    def __init__(s):
        s.im = Image.new("L", (N * K, N * K), 0); s.d = ImageDraw.Draw(s.im)
    def _p(s, ps): return [(x * K, y * K) for x, y in ps]
    def linea(s, *ps, g=G, c=255):
        q = s._p(ps); s.d.line(q, fill=c, width=int(g * K), joint="curve")
        for x, y in q: s.d.ellipse([x - g * K / 2, y - g * K / 2, x + g * K / 2, y + g * K / 2], fill=c)
    def poli(s, *ps, c=255): s.d.polygon(s._p(ps), fill=c)
    def caja(s, x0, y0, x1, y1, r=8, c=255): s.d.rounded_rectangle([x0 * K, y0 * K, x1 * K, y1 * K], r * K, fill=c)
    def marco(s, x0, y0, x1, y1, r=10, g=G): s.caja(x0, y0, x1, y1, r); s.caja(x0 + g, y0 + g, x1 - g, y1 - g, max(1, r - g / 2), 0)
    def disco(s, x, y, r, c=255): s.d.ellipse([(x - r) * K, (y - r) * K, (x + r) * K, (y + r) * K], fill=c)
    def aro(s, x, y, r, g=G): s.disco(x, y, r); s.disco(x, y, r - g, 0)
    def arco(s, x, y, r, a0, a1, g=G, c=255):
        n = 40; s.linea(*[(x + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), y + r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)], g=g, c=c)


def jugar(i): i.poli((40, 24), (40, 104), (106, 64)); i.linea((40, 26), (40, 102), (104, 64), (40, 26), g=8)
def gente(i):
    i.disco(84, 46, 15); i.d.pieslice([58 * K, 68 * K, 112 * K, 142 * K], 180, 360, fill=255)
    i.disco(46, 42, 25, 0); i.d.pieslice([6 * K, 60 * K, 86 * K, 156 * K], 180, 360, fill=0)
    i.disco(46, 42, 19); i.d.pieslice([12 * K, 68 * K, 80 * K, 150 * K], 180, 360, fill=255); i.d.rectangle([0, 108 * K, 512, 512], fill=0)
def persona(i): i.disco(64, 42, 23); i.d.pieslice([22 * K, 72 * K, 106 * K, 164 * K], 180, 360, fill=255); i.d.rectangle([0, 112 * K, 512, 512], fill=0)
def tienda(i):
    i.linea((14, 26), (30, 26), (44, 80), (98, 80), (110, 42), (36, 42)); i.poli((36, 42), (110, 42), (98, 80), (44, 80)); i.disco(52, 102, 10); i.disco(92, 102, 10)
def trofeo(i):
    i.poli((36, 18), (92, 18), (88, 60), (76, 76), (52, 76), (40, 60)); i.arco(36, 38, 16, 90, 270, g=9); i.arco(92, 38, 16, -90, 90, g=9); i.caja(58, 70, 70, 98, 2); i.caja(38, 96, 90, 110, 5)
def ajustes(i):
    for y, x in ((32, 84), (64, 44), (96, 74)):
        i.linea((20, y), (108, y), g=9); i.disco(x, y, 18, 0); i.disco(x, y, 14)
def mando(i):
    i.marco(10, 32, 118, 98, 12)
    for y in (48, 64):
        for k in range(5): i.caja(27 + k * 16, y - 1, 37 + k * 16, y + 8, 2)
    i.caja(43, 79, 85, 87, 3)
def libro(i):
    i.poli((14, 28), (58, 36), (58, 104), (14, 94)); i.poli((114, 28), (70, 36), (70, 104), (114, 94))
    for y in (50, 66): i.linea((26, y), (46, y + 4), g=5, c=0); i.linea((102, y), (82, y + 4), g=5, c=0)
def salir(i): i.linea((62, 22), (24, 22), (24, 106), (62, 106)); i.linea((54, 64), (106, 64)); i.linea((86, 42), (108, 64), (86, 86))
def reloj(i): i.aro(64, 64, 50); i.linea((64, 38), (64, 66), (82, 76), g=9)
def pulso(i): i.linea((10, 68), (36, 68), (50, 28), (72, 102), (86, 56), (94, 68), (118, 68), g=10)
def termometro(i):
    i.linea((64, 26), (64, 88), g=32); i.disco(64, 92, 27); i.linea((64, 28), (64, 86), g=15, c=0); i.disco(64, 92, 18, 0); i.linea((64, 58), (64, 88), g=8); i.disco(64, 92, 13)
def estrella(i):
    i.poli(*[(64 + (54 if k % 2 == 0 else 23) * math.sin(k * math.pi / 5), 68 - (54 if k % 2 == 0 else 23) * math.cos(k * math.pi / 5)) for k in range(10)])
def candado(i): i.arco(64, 48, 22, 180, 360); i.linea((42, 48), (42, 60)); i.linea((86, 48), (86, 60)); i.caja(28, 56, 100, 108, 9); i.disco(64, 78, 8, 0); i.caja(60, 78, 68, 94, 2, 0)
def hecho(i): i.linea((24, 68), (52, 96), (104, 34), g=16)
def llama(i):
    i.poli((66, 10), (92, 44), (102, 74), (92, 104), (64, 118), (36, 104), (26, 78), (38, 52), (48, 62), (56, 38)); i.poli((66, 62), (82, 86), (76, 106), (64, 110), (50, 104), (48, 88), (58, 80), c=0)
def llave(i): i.linea((30, 100), (78, 50), g=20); i.disco(86, 42, 28); i.poli((86, 42), (84, 4), (126, 4), (124, 44), c=0); i.disco(32, 98, 5, 0)
def aviso(i): i.poli((64, 14), (118, 108), (10, 108)); i.linea((64, 18), (114, 106), (14, 106), (64, 18), g=8); i.linea((64, 48), (64, 74), g=10, c=0); i.disco(64, 91, 6.5, 0)
def tareas(i):
    i.marco(24, 20, 104, 114, 10, 9); i.caja(46, 10, 82, 30, 6)
    for y in (52, 72, 92): i.disco(44, y, 5); i.linea((58, y), (86, y), g=7)
def corona(i): i.poli((14, 38), (40, 62), (64, 24), (88, 62), (114, 38), (102, 92), (26, 92)); i.caja(26, 98, 102, 110, 4)
def moneda(i): i.aro(64, 64, 50); i.arco(70, 64, 20, 50, 310, g=9); i.linea((36, 58), (66, 58), g=6); i.linea((36, 70), (66, 70), g=6)
def red(i): i.caja(46, 14, 82, 42, 5); i.caja(12, 84, 48, 112, 5); i.caja(80, 84, 116, 112, 5); i.linea((64, 40), (64, 64), g=8); i.linea((30, 86), (30, 64), (98, 64), (98, 86), g=8)
def casa(i): i.linea((14, 64), (64, 20), (114, 64)); i.poli((28, 60), (64, 30), (100, 60), (100, 108), (28, 108)); i.caja(54, 74, 74, 110, 2, 0)
def repetir(i): i.arco(64, 66, 40, -40, 250); i.poli((82, 14), (112, 44), (76, 52))
def pausa(i): i.caja(32, 24, 54, 104, 5); i.caja(74, 24, 96, 104, 5)

def ventilador(i):
    i.marco(12, 12, 116, 116, 14, 9)
    for k in range(4):
        a = k * 90; i.d.pieslice([(64 - 40) * K, (64 - 40) * K, (64 + 40) * K, (64 + 40) * K], a, a + 52, fill=255)
    i.disco(64, 64, 15, 0); i.disco(64, 64, 10)
def bateria(i): i.marco(12, 36, 106, 92, 9, 9); i.caja(108, 52, 118, 76, 3); i.poli((66, 42), (42, 68), (58, 68), (52, 88), (78, 60), (62, 60))
def zapatilla(i): i.poli((14, 38), (44, 34), (60, 58), (98, 70), (112, 80), (114, 90), (14, 90)); i.caja(12, 94, 116, 104, 4); i.linea((52, 62), (62, 52), g=5, c=0); i.linea((64, 67), (73, 58), g=5, c=0)

os.makedirs(SAL, exist_ok=True)
for n, f in [(k, v) for k, v in list(globals().items()) if callable(v) and getattr(v, "__module__", "") == "__main__" and k not in ("L",)]:
    i = L(); f(i); a = i.im.resize((N, N), Image.LANCZOS)
    im = Image.new("RGBA", (N, N), (255, 255, 255, 0)); im.putalpha(a); im.save(os.path.join(SAL, f"ico_{n}.png"), optimize=True)
