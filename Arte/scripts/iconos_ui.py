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

# ---- acciones y cosas del taller (carteles sin letras, teclas y minimapa) ----
def mano(i):
    for x, y in ((45, 30), (60, 18), (75, 20), (90, 34)): i.linea((x, y), (x, 70), g=12)
    i.caja(39, 56, 96, 112, 22); i.linea((44, 88), (22, 66), g=13)
    for x in (52.5, 67.5, 82.5): i.linea((x, 30), (x, 62), g=2.4, c=0)
def meter(i): i.linea((64, 14), (64, 66)); i.linea((42, 48), (64, 70), (86, 48)); i.linea((18, 68), (18, 108), (110, 108), (110, 68))
def soltar(i): i.linea((64, 16), (64, 76)); i.linea((40, 54), (64, 78), (88, 54)); i.linea((20, 108), (108, 108))
def flecha(i): i.linea((18, 64), (100, 64), g=15); i.linea((70, 30), (106, 64), (70, 98), g=15)
def rayo(i): i.poli((76, 6), (24, 72), (56, 72), (46, 122), (104, 50), (68, 50)); i.linea((76, 8), (26, 70), (58, 70), (48, 118), (102, 52), (68, 52), (76, 8), g=4)
def telefono(i):
    i.caja(12, 26, 116, 46, 10); i.caja(10, 28, 38, 58, 8); i.caja(90, 28, 118, 58, 8); i.poli((44, 54), (84, 54), (106, 104), (22, 104)); i.caja(22, 98, 106, 112, 6); i.disco(64, 80, 14, 0); i.disco(64, 80, 6)
def impresora(i):
    i.caja(36, 12, 92, 50, 4); i.caja(12, 42, 116, 92, 9); i.caja(28, 68, 100, 128, 4, 0); i.caja(36, 74, 92, 116, 4); i.linea((48, 88), (80, 88), g=5, c=0); i.linea((48, 101), (70, 101), g=5, c=0); i.disco(100, 56, 5, 0)
def papel(i):
    i.poli((28, 12), (76, 12), (100, 36), (100, 116), (28, 116)); i.poli((74, 8), (104, 38), (74, 38), c=0); i.poli((80, 16), (97, 33), (80, 33))
    for y, x in ((56, 86), (73, 86), (90, 66)): i.linea((42, y), (x, y), g=6, c=0)
def gota(i): i.poli((64, 8), (95, 62), (33, 62)); i.disco(64, 78, 36); i.linea((64, 12), (92, 60), g=5); i.linea((64, 12), (36, 60), g=5); i.arco(64, 78, 22, 95, 170, g=7, c=0)
def escalera(i):
    i.linea((42, 12), (32, 118)); i.linea((86, 12), (96, 118))
    for k, y in enumerate((30, 53, 76, 99)): i.linea((40 - k * 2, y), (88 + k * 2, y), g=9)
def furgoneta(i):
    i.caja(6, 30, 82, 94, 8); i.poli((80, 46), (102, 46), (122, 70), (122, 94), (80, 94)); i.poli((89, 54), (99, 54), (110, 70), (89, 70), c=0); i.linea((82, 34), (82, 92), g=4, c=0)
    for x in (32, 98): i.disco(x, 95, 17, 0); i.disco(x, 95, 12)
def reciclar(i):
    i.linea((22, 34), (106, 34), g=10); i.marco(48, 14, 80, 36, 6, 8); i.poli((30, 46), (98, 46), (90, 116), (38, 116))
    for a, b in ((49, 52), (64, 64), (79, 76)): i.linea((a, 60), (b, 102), g=6, c=0)
def cafe(i):
    i.caja(20, 46, 86, 104, 14); i.arco(88, 70, 17, -95, 95, g=9); i.linea((14, 114), (96, 114), g=8)
    for x in (38, 54, 70): i.linea((x, 12), (x - 5, 20), (x + 3, 27), (x - 1, 35), g=6)
def hackear(i): i.marco(8, 20, 120, 108, 10, 9); i.linea((30, 46), (50, 64), (30, 82), g=10); i.linea((62, 84), (94, 84), g=10)
def senalar(i): i.disco(64, 46, 36); i.poli((32, 62), (96, 62), (64, 122)); i.disco(64, 46, 14, 0)
def mover(i):
    i.linea((64, 20), (64, 108), g=9); i.linea((20, 64), (108, 64), g=9)
    i.poli((64, 6), (46, 28), (82, 28)); i.poli((64, 122), (46, 100), (82, 100)); i.poli((6, 64), (28, 46), (28, 82)); i.poli((122, 64), (100, 46), (100, 82))
def mapa(i): i.poli((10, 32), (44, 18), (44, 98), (10, 112)); i.poli((50, 18), (78, 32), (78, 112), (50, 98)); i.poli((84, 32), (118, 18), (118, 98), (84, 112))
def carro(i): i.linea((12, 20), (32, 20), (32, 90), (114, 90), g=10); i.disco(46, 108, 11); i.disco(100, 108, 11); i.caja(48, 44, 98, 78, 5); i.caja(69, 44, 77, 58, 1, 0)
def caja(i): i.poli((64, 10), (114, 32), (64, 54), (14, 32)); i.poli((12, 42), (59, 63), (59, 118), (12, 94)); i.poli((116, 42), (69, 63), (69, 118), (116, 94))
def cruz(i): i.linea((30, 30), (98, 98), g=18); i.linea((98, 30), (30, 98), g=18)
def escudo(i): i.poli((64, 8), (110, 24), (110, 62), (98, 92), (64, 120), (30, 92), (18, 62), (18, 24)); i.linea((42, 62), (59, 79), (88, 44), g=11, c=0)
def sistema(i): i.marco(8, 16, 120, 88, 10, 10); i.caja(52, 86, 76, 104, 1); i.caja(34, 102, 94, 113, 5); i.poli((52, 34), (52, 70), (84, 52))
def raton(i): i.marco(28, 8, 100, 120, 35, 9); i.d.pieslice([28 * K, 8 * K, 100 * K, 80 * K], 180, 270, fill=255); i.d.rectangle([28 * K, 44 * K, 60 * K, 56 * K], fill=255); i.linea((64, 14), (64, 56), g=5); i.linea((34, 58), (94, 58), g=5)
def raton2(i): i.marco(28, 8, 100, 120, 35, 9); i.d.pieslice([28 * K, 8 * K, 100 * K, 80 * K], 270, 360, fill=255); i.d.rectangle([68 * K, 44 * K, 100 * K, 56 * K], fill=255); i.linea((64, 14), (64, 56), g=5); i.linea((34, 58), (94, 58), g=5)
def clon(i): i.marco(10, 10, 84, 84, 10, 10); i.caja(38, 38, 122, 122, 14, 0); i.caja(46, 46, 118, 118, 10)

# ---- cómo se juega y la música de los bailes ----
def ayuda(i): i.disco(64, 64, 54); i.arco(64, 49, 17, 190, 395, g=11, c=0); i.linea((76, 60), (64, 70), (64, 78), g=11, c=0); i.disco(64, 96, 7.5, 0)
def nota(i): i.poli((44, 34), (108, 18), (108, 38), (44, 54)); i.linea((48, 36), (48, 98), g=9); i.linea((104, 24), (104, 84), g=9); i.disco(35, 98, 18); i.disco(91, 85, 18)


# ---- el reparto por la ciudad ----
def volante(i):
    i.aro(64, 64, 54, 13); i.disco(64, 66, 17); i.linea((18, 60), (54, 64), g=12); i.linea((110, 60), (74, 64), g=12); i.linea((64, 76), (64, 110), g=13)
def salto(i):
    i.poli((8, 112), (72, 112), (72, 84)); i.caja(76, 106, 122, 112, 2)
    i.poli((30, 50), (84, 24), (98, 32), (106, 46), (102, 56), (40, 86), (32, 72)); i.disco(50, 82, 11, 0); i.disco(50, 82, 8); i.disco(94, 61, 11, 0); i.disco(94, 61, 8)
    i.linea((12, 60), (22, 55), g=6); i.linea((10, 76), (22, 70), g=6); i.linea((14, 44), (24, 39), g=6)
def derrape(i):
    i.poli((44, 8), (78, 4), (98, 14), (104, 50), (94, 62), (60, 66), (48, 56)); i.poli((56, 20), (86, 16), (90, 28), (59, 32), c=0)
    for x in (0, 30):
        i.linea(*[(60 + x - 44 * (k / 10) ** 1.7, 72 + 46 * (k / 10)) for k in range(4)], g=9); i.linea(*[(60 + x - 44 * (k / 10) ** 1.7, 72 + 46 * (k / 10)) for k in range(5, 8)], g=9); i.linea(*[(60 + x - 44 * (k / 10) ** 1.7, 72 + 46 * (k / 10)) for k in range(9, 11)], g=9)
def roce(i):
    i.caja(8, 18, 46, 110, 14); i.caja(15, 34, 39, 48, 3, 0); i.caja(15, 84, 39, 94, 3, 0); i.caja(82, 18, 120, 110, 14); i.caja(89, 34, 113, 48, 3, 0); i.caja(89, 84, 113, 94, 3, 0)
    i.poli((70, 30), (55, 68), (64, 68), (58, 100), (75, 58), (65, 58))
def turbo(i):
    i.poli((14, 34), (58, 64), (14, 94), (28, 64)); i.poli((62, 26), (118, 64), (62, 102), (78, 64))
def bocina(i):
    i.poli((14, 50), (38, 50), (78, 22), (78, 106), (38, 78), (14, 78)); i.arco(74, 64, 24, -46, 46, g=9); i.arco(74, 64, 42, -46, 46, g=9)
def camara(i): i.caja(10, 36, 82, 96, 10); i.poli((88, 58), (118, 38), (118, 94), (88, 74)); i.disco(30, 24, 12); i.disco(62, 24, 12)
def servidor(i):
    for y in (12, 48, 84): i.caja(16, y, 112, y + 30, 6); i.disco(32, y + 15, 5.5, 0); i.disco(48, y + 15, 5.5, 0); i.caja(68, y + 11, 100, y + 19, 2, 0)

def iman(i):
    i.arco(64, 60, 34, 180, 360, g=24); i.linea((30, 60), (30, 78), g=24); i.linea((98, 60), (98, 78), g=24); i.caja(16, 70, 44, 74, 0, 0); i.caja(84, 70, 112, 74, 0, 0); i.caja(18, 78, 42, 100, 2); i.caja(86, 78, 110, 100, 2); i.caja(16, 92, 44, 128, 0, 0); i.caja(84, 92, 112, 128, 0, 0); i.caja(18, 80, 42, 96, 2); i.caja(86, 80, 110, 96, 2)
    for x in (18, 30, 42, 86, 98, 110): i.linea((x, 106), (x, 116), g=5)
def gigante(i):
    i.caja(48, 48, 80, 80, 5)
    for sx in (-1, 1):
        for sy in (-1, 1): i.linea((64 + sx * 26, 64 + sy * 26), (64 + sx * 46, 64 + sy * 46), g=10); i.linea((64 + sx * 24, 64 + sy * 50), (64 + sx * 50, 64 + sy * 50), (64 + sx * 50, 64 + sy * 24), g=10)
def patata(i):
    i.disco(52, 58, 38); i.disco(78, 74, 36); i.poli((30, 88), (66, 24), (110, 60), (76, 110), (48, 100)); i.linea((60, 24), (54, 8), g=7); i.linea((72, 26), (80, 12), g=7)
    i.linea((36, 48), (54, 56), g=7, c=0); i.linea((90, 48), (72, 56), g=7, c=0); i.disco(48, 66, 6.5, 0); i.disco(78, 66, 6.5, 0); i.arco(63, 96, 15, 210, 330, g=7, c=0)
def fragil(i):
    i.poli((36, 12), (92, 12), (88, 50), (76, 68), (64, 72), (52, 68), (40, 50)); i.linea((64, 68), (64, 106), g=10); i.linea((42, 112), (86, 112), g=11); i.linea((70, 10), (60, 28), (72, 38), (62, 54), g=6, c=0)
def bomba(i):
    i.disco(54, 78, 40); i.caja(60, 26, 84, 48, 4); i.linea((78, 32), (86, 18), (102, 18), g=8); i.arco(54, 78, 26, 190, 250, g=7, c=0)
    for a in (-60, -15, 30, 75): i.linea((106 + 9 * math.cos(math.radians(a)), 20 + 9 * math.sin(math.radians(a))), (106 + 18 * math.cos(math.radians(a)), 20 + 18 * math.sin(math.radians(a))), g=5)
def garaje(i):
    i.poli((64, 8), (120, 42), (120, 54), (8, 54), (8, 42)); i.caja(14, 48, 114, 118, 4); i.caja(28, 62, 100, 118, 3, 0); i.caja(34, 68, 94, 76, 2); i.caja(34, 82, 94, 90, 2); i.caja(34, 96, 94, 104, 2); i.caja(34, 110, 94, 118, 2)

def pato(i):
    i.disco(60, 84, 36); i.poli((26, 70), (10, 58), (18, 92)); i.poli((90, 60), (120, 76), (92, 108), (60, 118), (30, 100)); i.disco(84, 40, 25); i.poli((104, 34), (124, 42), (104, 52)); i.disco(91, 34, 5, 0); i.arco(62, 84, 18, 20, 150, g=7, c=0)
def surf(i):
    i.poli((64, 4), (80, 22), (90, 50), (90, 80), (80, 106), (64, 124), (48, 106), (38, 80), (38, 50), (48, 22)); i.linea((64, 18), (64, 112), g=5, c=0); i.linea((40, 58), (88, 58), g=6, c=0); i.linea((40, 72), (88, 72), g=6, c=0)
def cuernos(i):
    i.poli((44, 62), (84, 62), (80, 96), (64, 116), (48, 96)); i.linea((46, 64), (24, 60), (12, 44), (12, 18), g=14); i.linea((82, 64), (104, 60), (116, 44), (116, 18), g=14); i.disco(54, 82, 5, 0); i.disco(74, 82, 5, 0); i.linea((57, 103), (71, 103), g=5, c=0)
def cohete(i):
    i.poli((64, 4), (82, 26), (88, 56), (84, 90), (44, 90), (40, 56), (46, 26)); i.poli((42, 62), (18, 88), (18, 104), (44, 90)); i.poli((86, 62), (110, 88), (110, 104), (84, 90)); i.disco(64, 48, 12, 0); i.poli((50, 96), (78, 96), (70, 112), (64, 126), (58, 112))
def sirena(i):
    i.caja(22, 96, 106, 114, 5); i.caja(36, 52, 92, 92, 4); i.disco(64, 54, 28); i.linea((64, 62), (64, 82), g=9, c=0)
    for a in (200, 235, 270, 305, 340): i.linea((64 + 40 * math.cos(math.radians(a)), 54 + 40 * math.sin(math.radians(a))), (64 + 54 * math.cos(math.radians(a)), 54 + 54 * math.sin(math.radians(a))), g=8)
def humo(i):
    i.disco(36, 80, 24); i.disco(66, 62, 30); i.disco(96, 82, 22); i.caja(30, 76, 100, 104, 14); i.disco(24, 40, 9); i.disco(44, 24, 6)

def farmacia(i): i.caja(46, 14, 82, 114, 8); i.caja(14, 46, 114, 82, 8)
def pan(i):
    i.poli((14, 78), (22, 50), (50, 30), (84, 22), (110, 34), (116, 54), (104, 78), (76, 98), (42, 106), (20, 98))
    for x in (40, 62, 84): i.linea((x - 6, 46), (x + 8, 78), g=7, c=0)

def helado(i):
    i.disco(64, 42, 30); i.disco(42, 54, 14); i.disco(86, 54, 14); i.disco(64, 58, 16); i.poli((36, 70), (92, 70), (64, 124)); i.linea((50, 76), (74, 104), g=4, c=0); i.linea((78, 76), (54, 104), g=4, c=0)
def p(i):
    i.caja(12, 12, 116, 116, 18); i.linea((50, 98), (50, 32), g=15, c=0); i.arco(62, 50, 19, -90, 90, g=14, c=0); i.linea((50, 32), (64, 32), g=14, c=0); i.linea((50, 69), (64, 69), g=14, c=0)

os.makedirs(SAL, exist_ok=True)
for n, f in [(k, v) for k, v in list(globals().items()) if callable(v) and getattr(v, "__module__", "") == "__main__" and k not in ("L",)]:
    i = L(); f(i); a = i.im.resize((N, N), Image.LANCZOS)
    im = Image.new("RGBA", (N, N), (255, 255, 255, 0)); im.putalpha(a); im.save(os.path.join(SAL, f"ico_{n}.png"), optimize=True)
