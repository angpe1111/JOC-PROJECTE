"""Accesorios de la tienda (gorras, gafas, cosas para la espalda...). Todo hecho aquí, sin modelos de fuera.
Uso: blender --background --factory-startup --python accesorios_tienda.py -- <salida.fbx>
Medidas en los ejes del personaje en reposo (Blender: +X su izquierda, -Y delante, +Z arriba), con la cabeza de Artem de molde;
Vestidor.cs los ajusta a la cabeza de cada uno. Color en los vértices; en las UV: (metal, brillo), (luz, tinte), (vuelo, -).
tinte: 1 = color del jugador, 2 = luces RGB que van cambiando. Los objetos que acaban en _giroN dan vueltas solos."""
import bpy, bmesh, math, sys
import numpy as np
from mathutils import Vector, Matrix, noise
from mathutils.bvhtree import BVHTree
PI = math.pi; TAU = 2 * PI
def V(*a): return np.array(a, float)
def col(h, metal=0., brillo=.35, luz=0., tinte=0.): return ((h >> 16 & 255) / 255, (h >> 8 & 255) / 255, (h & 255) / 255, metal, brillo, luz, tinte)
NEGRO, GRIS, BLANCO = col(0x17191C, 0, .5), col(0x4A5057, .2, .45), col(0xEDE8DC, 0, .3)
ORO, ACERO, FORRO = col(0xF7C64B, .55, .80), col(0xCBD2D8, .55, .72), col(0x16181B, 0, .1)
COSAS = {}

class Cosa:
    def __init__(s, nombre, centro=(0, 0, 0)): s.n, s.c, s.v, s.f, s.m, s.w = nombre, V(*centro), [], [], [], []; COSAS[nombre] = s
    def mete(s, P, F, mat, liso=True, vuelo=0.):
        b = len(s.v); P = np.asarray(P, float); s.v += [tuple(p) for p in P]; s.w += [vuelo(p) if callable(vuelo) else vuelo for p in P]
        for f in F: s.f.append(tuple(b + i for i in f)); s.m.append((mat(P[list(f)].mean(0)) if callable(mat) else mat, liso))
        return s
# ------------------------------------------------------------------ formas
def rejilla(nu, nv, fn, cu=False, cv=False, gira=False):
    P = [fn(i / (nu if cu else nu - 1), j / (nv if cv else nv - 1)) for j in range(nv) for i in range(nu)]
    F = [(j * nu + i, j * nu + (i + 1) % nu, ((j + 1) % nv) * nu + (i + 1) % nu, ((j + 1) % nv) * nu + i) for j in range(nv if cv else nv - 1) for i in range(nu if cu else nu - 1)]
    return np.array(P, float), [f[::-1] for f in F] if gira else F
def lamina(nu, nv, fn, g, cu=False):
    """superficie con grosor: la de fuera, la de dentro y los cantos"""
    P, F = rejilla(nu, nv, fn, cu); N = np.zeros_like(P)
    for f in F:
        a, b, c, d = P[list(f)]; n = np.cross(c - a, d - b)
        for i in f: N[i] += n
    N /= np.maximum(np.linalg.norm(N, axis=1), 1e-9)[:, None]; m = len(P); Q = np.concatenate([P, P - N * g]); G = list(F) + [tuple(m + i for i in f)[::-1] for f in F]; e = set()
    for f in F:
        for a, b in zip(f, f[1:] + f[:1]): e ^= {(a, b)} if (b, a) not in e else {(b, a)}
    return Q, G + [(b, a, m + a, m + b) for a, b in e]
def curva(Q, n, cerrada=False):
    Q = np.asarray(Q, float); k = len(Q); T = np.linspace(0, k if cerrada else k - 1, n, endpoint=not cerrada); R = []
    for t in T:
        i = min(int(t), k - (1 if cerrada else 2)); f = t - i; q = [Q[(i + j) % k] if cerrada else Q[max(0, min(k - 1, i + j))] for j in (-1, 0, 1, 2)]
        R.append(.5 * (2 * q[1] + (q[2] - q[0]) * f + (2 * q[0] - 5 * q[1] + 4 * q[2] - q[3]) * f * f + (3 * q[1] - q[0] - 3 * q[2] + q[3]) * f ** 3))
    return np.array(R)
def tubo(Q, r, n=10, cerrado=False, chafa=None, ref=(1, 0, 0), rb=None):
    """tubo por la polilínea Q; r y rb pueden cambiar a lo largo; ref: hacia dónde mira el radio r"""
    Q = np.asarray(Q, float); m = len(Q); r = np.broadcast_to(np.asarray(r, float), (m,)); rb = r * (chafa or 1) if rb is None else np.broadcast_to(np.asarray(rb, float), (m,))
    T = np.roll(Q, -1, 0) - np.roll(Q, 1, 0) if cerrado else np.gradient(Q, axis=0); T /= np.maximum(np.linalg.norm(T, axis=1), 1e-9)[:, None]; P = []; a = V(*ref)
    for i in range(m):
        a = a - T[i] * (a @ T[i])
        if np.linalg.norm(a) < 1e-4: a = np.cross(T[i], (0, 1, .1))
        a /= np.linalg.norm(a); b = np.cross(T[i], a); P += [Q[i] + a * math.cos(TAU * j / n) * r[i] + b * math.sin(TAU * j / n) * rb[i] for j in range(n)]
    F = [(i * n + j, i * n + (j + 1) % n, ((i + 1) % m) * n + (j + 1) % n, ((i + 1) % m) * n + j) for i in range(m if cerrado else m - 1) for j in range(n)]
    if not cerrado: F += [tuple(range(n))[::-1], tuple((m - 1) * n + j for j in range(n))]
    return np.array(P), F
def torno(perfil, centro=(0, 0, 0), eje=(0, 0, 1), n=28, sx=1., sy=1.):
    e = V(*eje); e /= np.linalg.norm(e); a = np.cross(e, (0, 1, 0) if abs(e[1]) < .9 else (1, 0, 0)); a /= np.linalg.norm(a); b = np.cross(e, a); c = V(*centro)
    P = [c + e * z + a * r * sx * math.cos(TAU * j / n) + b * r * sy * math.sin(TAU * j / n) for r, z in perfil for j in range(n)]; m = len(perfil)
    return np.array(P), [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(m - 1) for j in range(n)]
def bola(c, r, n=18, m=11, fn=None):
    r = V(*r) if np.ndim(r) else V(r, r, r); c = V(*c)
    def f(u, v):
        d = V(math.cos(TAU * u) * math.sin(PI * v), math.sin(TAU * u) * math.sin(PI * v), -math.cos(PI * v)); return c + d * r * (fn(d) if fn else 1)
    return rejilla(n, m, f, True)
def caja(c, s, bisel=.006, R=None, seg=2):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts: v.co = Vector((v.co.x * s[0], v.co.y * s[1], v.co.z * s[2]))
    if bisel: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(bisel, min(s) * .45), segments=seg, affect='EDGES', profile=.6)
    bm.verts.index_update(); P = np.array([v.co for v in bm.verts]); F = [tuple(v.index for v in f.verts) for f in bm.faces]; bm.free()
    if R is not None: P = P @ np.array(R).T
    return P + V(*c), F
def rot(x=0, y=0, z=0): return np.array((Matrix.Rotation(z, 3, 'Z') @ Matrix.Rotation(y, 3, 'Y') @ Matrix.Rotation(x, 3, 'X')))
CY = -.112
class Domo:
    """casquete de sombrero: rx, ry en el borde (z0) y alto h; k más grande, más cuadrado"""
    def __init__(s, rx, ry, z0, h, k=2.4, cy=CY): s.rx, s.ry, s.z0, s.h, s.k, s.cy = rx, ry, z0, h, k, cy
    def p(s, a, t, off=0.):
        """a = ángulo desde el frente (hacia su izquierda), t = 0 borde, 1 cima"""
        c, z = max(0, math.cos(t * PI / 2)) ** (2 / s.k), max(0, math.sin(t * PI / 2)) ** (2 / s.k); q = V(s.rx * c * math.sin(a), s.cy - s.ry * c * math.cos(a), s.z0 + s.h * z)
        n = V(math.sin(a) * c / s.rx, -math.cos(a) * c / s.ry, z / s.h); return q + n / np.linalg.norm(n) * off
    def z(s, x, y): r = min(1, math.hypot(x / s.rx, (y - s.cy) / s.ry)); return s.z0 + s.h * (1 - r ** s.k) ** (1 / s.k)
    def malla(s, n=56, m=15, dentro=False): e = .008 if dentro else 0; return rejilla(n, m, lambda u, v: s.p(-TAU * u, v, -e), True, gira=not dentro)
def elipse(rx, ry, z, n=64, cy=CY): return [V(rx * math.sin(TAU * i / n), cy - ry * math.cos(TAU * i / n), z(TAU * i / n) if callable(z) else z) for i in range(n)]
def rj45(c, Q, d, arriba=(0, 0, 1), k=1.):
    """conector de red en el punto Q mirando hacia d"""
    d = V(*d); d /= np.linalg.norm(d); a = np.cross(d, V(*arriba)); a /= np.linalg.norm(a); b = np.cross(a, d); R = np.stack([a, d, b], 1); Q = V(*Q)
    c.mete(*caja(Q + d * .017 * k, (.021 * k, .034 * k, .015 * k), .002, R), col(0xCFE3EA, 0, .85)); c.mete(*caja(Q + d * .020 * k - b * .009 * k, (.009 * k, .026 * k, .003 * k), .001, R), col(0xB7CDD6, 0, .8))
    for i in range(4): c.mete(*caja(Q + d * .029 * k + b * .0072 * k + a * (i - 1.5) * .0046 * k, (.0026 * k, .011 * k, .002 * k), 0, R), ORO)
# ------------------------------------------------------------------ cabeza
def gorra():
    c = Cosa("gorra"); d = Domo(.240, .292, 1.762, .196, 2.5); azul, vis = col(0x1F5F80, 0, .22), col(0xF0AE30, 0, .25)
    c.mete(*d.malla(), azul); c.mete(*d.malla(dentro=True), FORRO); c.mete(*tubo(elipse(.2405, .2925, 1.766), .0055, 8, True), col(0x17485F, 0, .2))
    for i in range(6): c.mete(*tubo([d.p(i * TAU / 6 + .5236, t, .0006) for t in np.linspace(.03, .97, 16)], .0024, 6), col(0x174B66, 0, .2))
    c.mete(*bola((0, CY, 1.958), (.016, .016, .009)), vis)
    def v(u, w):
        x = 2 * u - 1; a = x * 1.12; q = d.p(a, .012); s = V(math.sin(a) * .42, -1, 0); s /= np.linalg.norm(s); return q + s * (.178 * max(0, 1 - abs(x) ** 2.6) ** .55 * w) + V(0, 0, .004 - .030 * w * w - .062 * x * x * (.35 + .65 * w))
    c.mete(*lamina(34, 10, v, .008), lambda p: vis)
    c.mete(*lamina(16, 10, lambda u, w: d.p((u - .5) * .62 * (1 - .10 * abs(2 * w - 1) ** 6), .17 + .40 * w, .005), .006), col(0xEFE7D4, 0, .25)); g = lambda x, y: d.p(x * .62, .37 + y * .40, .0065)
    for L in ([(-.16, .22), (-.36, 0), (-.16, -.22)], [(.16, .22), (.36, 0), (.16, -.22)], [(.07, .28), (-.07, -.28)]): c.mete(*tubo([g(*(V(*L[i]) * (1 - f) + V(*L[i + 1]) * f)) for i in range(len(L) - 1) for f in np.linspace(0, 1, 7)[(i > 0):]], .0052, 8), col(0x1B2A33, 0, .3))
def casco():
    c = Cosa("casco"); d = Domo(.254, .306, 1.765, .212, 2.2); am = col(0xF4B51E, 0, .62); osc = col(0xD99A10, 0, .55)
    c.mete(*d.malla(), am); c.mete(*d.malla(dentro=True), FORRO)
    def ala(u, w): a = TAU * u; q = d.p(a, 0); f = max(0, math.cos(a)); s = V(math.sin(a) / d.rx, -math.cos(a) / d.ry, 0); s /= np.linalg.norm(s); L = .026 + .056 * f ** 2.5; return q + s * L * w + V(0, 0, .006 - .016 * w * w - .012 * f * w)
    P, F = lamina(72, 5, ala, .009, True); c.mete(P, F, am)
    for x0, an, al in ((-.074, .015, .010), (0, .021, .014), (.074, .015, .010)):
        def nervio(u, w, x0=x0, an=an, al=al):
            y = CY - d.ry * (.74 - 1.50 * w); f = min(1, w * 9, (1 - w) * 9) ** .5; k = 2 * u - 1; x = x0 + an * k * (.55 + .45 * f); return V(x, y, d.z(x, y) - .004 + (al + .004) * f * (1 - k ** 4))
        c.mete(*rejilla(9, 34, nervio, gira=False), am if x0 == 0 else osc)
    for t0, t1, m in ((.055, .15, col(0xE9EDF0, .3, .8)),): c.mete(*rejilla(72, 3, lambda u, w: d.p(-TAU * u, t0 + (t1 - t0) * w, .0016), True, gira=True), m)
    q = d.p(0, .36, .0); e = V(0, -1, .12); c.mete(*torno([(.001, -.02), (.040, -.02), (.042, .020), (.040, .030), (.034, .032), (.032, .026)], q, e, 26), NEGRO); c.mete(*torno([(.032, .025), (.020, .029), (.001, .031)], q, e, 26), col(0xFFF3CF, 0, .9, 1.))
    for s in (1, -1): c.mete(*caja(d.p(s * .33, .34, .004), (.045, .012, .022), .004, rot(z=s * .30)), NEGRO)
def navidad():
    c = Cosa("navidad"); rojo = col(0xB3201F, 0, .12); pel = col(0xF5F1E8, 0, .08); d = V(0, 0, 0)
    n = lambda p, k: 1 + k * noise.noise(Vector(p) * 38)
    E = elipse(.246, .298, 1.780, 72); c.mete(*rejilla(72, 16, lambda u, w: (lambda q, s: q + (s * math.cos(TAU * w) * .036 + V(0, 0, 1) * math.sin(TAU * w) * .043) * n(q + s * math.cos(TAU * w) * .05 + V(0, 0, math.sin(TAU * w) * .05), .28))(E[int(round(u * 72)) % 72], (E[int(round(u * 72)) % 72] - V(0, CY, 1.78)) / np.linalg.norm(E[int(round(u * 72)) % 72] - V(0, CY, 1.78))), True, True, gira=False), pel)
    Q = curva([(0, CY, 1.775), (0, CY + .004, 1.88), (.012, CY + .018, 1.985), (.075, CY + .050, 2.066), (.165, CY + .100, 2.060), (.232, CY + .140, 1.985), (.262, CY + .155, 1.890)], 34); t = np.linspace(0, 1, 34); ar = 1 + .035 * np.sin(t * 34) * np.clip(t * 4, 0, 1)
    c.mete(*tubo(Q, np.interp(t, [0, .17, .36, .55, .8, 1], [.238, .222, .165, .102, .050, .026]) * ar, 40, rb=np.interp(t, [0, .17, .36, .55, .8, 1], [.290, .268, .190, .108, .050, .026]) * ar), rojo)
    c.mete(*bola(Q[-1] - V(0, 0, .022), .050, 22, 14, lambda q: 1 + .16 * noise.noise(Vector(q) * 5.5)), pel)
def corona():
    c = Cosa("corona"); rx, ry = .226, .276
    def alto(u): x = abs((u * 8) % 1 - .5) * 2; return .052 + .072 * x ** 1.35
    c.mete(*lamina(160, 9, lambda u, w: (lambda a: V((rx + .016 * w) * math.sin(a), CY - (ry + .016 * w) * math.cos(a), 1.800 + alto(u) * w))(-TAU * u), .008, True), ORO)
    for z, r in ((1.803, .0085), (1.838, .0045)): c.mete(*tubo(elipse(rx + .004, ry + .004, z, 96), r, 8, True), ORO)
    G = [col(0xC81D3B, .1, .95, .12), col(0x1D62C8, .1, .95, .12), col(0x1FA463, .1, .95, .12), col(0x8A35C9, .1, .95, .12)]
    for i in range(8):
        a = TAU * i / 8; s = V(math.sin(a), -math.cos(a), 0); q = V((rx + .017) * s[0], CY + (ry + .017) * s[1], 1.932); c.mete(*bola(q, .0135, 14, 9), ORO)
        b = a + TAU / 16; g = V((rx + .006) * math.sin(b), CY - (ry + .006) * math.cos(b), 1.821); R = rot(z=b); P, F = bola((0, 0, 0), (.0125, .0085, .0125), 10, 6); c.mete(P @ R.T + g, F, G[i % 4], False)
        g = V((rx + .010) * s[0], CY + (ry + .010) * s[1], 1.858); P, F = bola((0, 0, 0), (.0115, .007, .017), 10, 7); c.mete(P @ rot(z=a).T + g, F, G[(i + 1) % 4], False)
def cascos():
    c = Cosa("cascos"); rgb = col(0xFFFFFF, 0, .6, 1., 2.); ne = col(0x1B1E23, 0, .42)
    t = np.linspace(0, PI, 46); Q = [V(.283 * math.cos(a), -.085, 1.560 + .402 * math.sin(a) ** .92) for a in t]; w = .020 + .013 * np.sin(t); c.mete(*tubo(Q, .0085, 12, rb=w, ref=(1, 0, 0)), ne)
    Q2 = [V(.271 * math.cos(a), -.085, 1.560 + .389 * math.sin(a) ** .92) for a in t[9:-9]]; c.mete(*tubo(Q2, .010, 10, rb=.030, ref=(1, 0, 0)), col(0x34383F, 0, .15)); Q3 = [V(.2925 * math.cos(a), -.085, 1.560 + .4115 * math.sin(a) ** .92) for a in t[8:-8]]; c.mete(*tubo(Q3, .0028, 6, rb=.0055, ref=(1, 0, 0)), rgb)
    for s in (1, -1):
        o = V(s * .246, -.078, 1.540); e = V(s, 0, 0); c.mete(*torno([(.040, .000), (.066, .000), (.078, .010), (.079, .022), (.070, .032)], o, e, 32, 1, 1.14), col(0x2A2D33, 0, .12)); c.mete(*torno([(.070, .028), (.075, .034), (.075, .056), (.066, .068), (.048, .071)], o, e, 32, 1, 1.14), ne)
        c.mete(*torno([(.0485, .0700), (.0440, .0745), (.0385, .0700)], o, e, 32, 1, 1.14), rgb); c.mete(*torno([(.0390, .069), (.030, .066), (.001, .066)], o, e, 32, 1, 1.14), col(0x121417, .3, .7))
        for k in (0, 1, 2): R = rot(x=k * PI / 3); c.mete(*caja(o + e * .0675, (.004, .010, .058), .001, R), rgb)
        c.mete(*caja(V(s * .287, -.085, 1.635), (.016, .030, .070), .006), GRIS)
    M = curva([(.300, -.105, 1.500), (.300, -.200, 1.450), (.262, -.320, 1.410), (.185, -.425, 1.395), (.105, -.482, 1.397)], 26); c.mete(*tubo(M, .0055, 8), ne); c.mete(*bola(M[-1], (.022, .017, .017), 14, 9), col(0x24272C, 0, .05)); c.mete(*bola((.306, -.105, 1.500), (.012, .020, .020), 12, 8), GRIS)
def pato():
    c = Cosa("pato"); am = col(0xFFCE1F, 0, .72); na = col(0xF07A14, 0, .6); y0, z0 = -.095, 1.968
    def cu(q): return 1 + (.42 * max(0, q[1]) ** 3 * (q[2] > -.2) if q[1] > 0 else 0)
    P, F = bola((0, 0, 0), (.082, .104, .064), 28, 18, cu); P[:, 2] += np.where(P[:, 1] > .05, (P[:, 1] - .05) * .95, 0); P[:, 2] = np.maximum(P[:, 2], -.052); c.mete(P + V(0, y0, z0), F, am)
    h = V(0, y0 - .058, z0 + .092); c.mete(*bola(h, (.056, .058, .055), 24, 16), am); c.mete(*tubo([V(0, y0 - .045, z0 + .035), V(0, y0 - .052, z0 + .065)], [.052, .046], 20), am)
    for dz, e in ((.004, .010), (-.007, .006)): P, F = bola((0, 0, 0), (.027 if dz > 0 else .021, .034 if dz > 0 else .027, e), 16, 9); P[:, 2] += np.where(P[:, 1] < -.01, -(P[:, 1] + .01) * (.35 if dz > 0 else -.05), 0); c.mete(P + h + V(0, -.060, -.008 + dz), F, na)
    for s in (1, -1):
        c.mete(*bola(h + V(s * .0265, -.0445, .016), (.0095, .0075, .0115), 12, 8), col(0x101010, 0, .9)); c.mete(*bola(h + V(s * .0285, -.0510, .0205), .0030, 8, 6), col(0xFFFFFF, 0, .9, .4))
        P, F = bola((0, 0, 0), (.017, .056, .034), 18, 11); P[:, 2] += np.where(P[:, 1] > 0, P[:, 1] * .55, 0); c.mete(P @ rot(z=s * -.12).T + V(s * .080, y0 + .012, z0 + .008), F, am)
def helice():
    c = Cosa("helice"); d = Domo(.240, .292, 1.766, .182, 2.3); K = [col(0xD7332C, 0, .2), col(0xF3C02B, 0, .2), col(0x2671C9, 0, .2), col(0x37A35A, 0, .2)]
    c.mete(*d.malla(64, 15), lambda p: K[int(((math.atan2(p[0] / d.rx, -(p[1] - CY) / d.ry) / TAU) % 1) * 8) % 4]); c.mete(*d.malla(dentro=True), FORRO)
    for i in range(8): c.mete(*tubo([d.p(i * TAU / 8, t, .0005) for t in np.linspace(.02, .98, 16)], .0026, 6), BLANCO)
    c.mete(*tubo(elipse(.242, .294, 1.770), .0090, 10, True), K[2]); c.mete(*torno([(.026, -.004), (.020, .008), (.009, .013), (.007, .052), (.001, .053)], (0, CY, 1.944), n=16), ACERO)
    g = Cosa("helice_giro1", (0, CY, 1.999))
    for i in range(3):
        R = rot(z=i * TAU / 3); P, F = lamina(12, 7, lambda u, w: V((w - .5) * .052 * math.sin(PI * min(1, .18 + u * .92)) ** .6, .010 + .128 * u, (w - .5) * .026 * (1 - .4 * u)), .0045); g.mete(P @ R.T, F, K[(0, 1, 2)[i]])
    g.mete(*torno([(.001, .013), (.010, .010), (.014, .002), (.012, -.006), (.001, -.008)][::-1], n=16), ORO)
def chistera():
    c = Cosa("chistera"); ne = col(0x1A1B20, 0, .58); rx, ry = .236, .288
    def ala(u, w): a = TAU * u; r = 1 + (.36 * w); return V(rx * r * math.sin(a), CY - ry * (1 + .29 * w) * math.cos(a), 1.772 + .052 * math.sin(a) ** 2 * w ** 1.8 - .012 * math.cos(a) ** 2 * w)
    c.mete(*lamina(80, 9, ala, .009, True), ne); c.mete(*tubo([ala(i / 80, 1) - V(0, 0, .004) for i in range(80)], .0065, 8, True), ne)
    k = [(1., 1.770), (.985, 1.80), (.955, 1.87), (.965, 1.95), (1.03, 2.045), (1.045, 2.062), (1.03, 2.072), (.80, 2.077), (.4, 2.079), (.001, 2.079)]
    P, F = torno([(r, z) for r, z in k], (0, CY, 0), n=64, sx=rx, sy=ry); c.mete(P, F, ne); c.mete(*torno([(.98, 1.765), (.93, 1.87), (.90, 1.95)][::-1], (0, CY, 0), n=48, sx=rx, sy=ry), FORRO)
    c.mete(*torno([(.999, 1.782), (1.008, 1.785), (.986, 1.838), (.975, 1.840)], (0, CY, 0), n=64, sx=rx, sy=ry), col(0x1E7A8C, 0, .45)); ca = col(0xF2B21F, 0, .5)
    H = []
    for i in range(150): a = 1.1 + 2.15 * TAU * i / 149; z = 1.796 + .028 * i / 149; r = 1.012 - (z - 1.782) * .42 + .012; H.append(V(rx * r * math.sin(a), CY - ry * r * math.cos(a), z))
    a = H[-1]; n = (a - V(0, CY, a[2])) / np.linalg.norm(a - V(0, CY, a[2])); H += list(curva([a, a + n * .014 + V(0, 0, .022), a + n * .016 + V(0, 0, .065)], 9)[1:]); c.mete(*tubo(H, .0062, 8), ca); rj45(c, H[-1], (n[0] * .25, n[1] * .25, 1), tuple(n), 1.25)
def orejas():
    c = Cosa("orejas"); ne = col(0x202228, 0, .4); luz = col(0xFF5FA8, 0, .5, .9, 0); y = -.125
    A = lambda a, k=0: V((.262 + k) * math.cos(a), y, 1.590 + (.352 + k) * math.sin(a) ** .92); t = np.linspace(.02, PI - .02, 48); c.mete(*tubo([A(a) for a in t], .0065, 10, rb=.013), ne); c.mete(*tubo([A(a, .0068) for a in t[10:-10]], .0022, 6, rb=.0036), col(0xFFFFFF, 0, .5, 1., 2.))
    for s in (1, -1):
        a = PI / 2 - s * .60; o = A(a); e = V(math.cos(a) * .80, 0, math.sin(a)); e /= np.linalg.norm(e); l = V(e[2], 0, -e[0])
        def f(k, prof):
            def g(u, w): x = 2 * u - 1; q = 1 - w; an = .062 * q ** .82 * k; return o + l * (x * an) + e * (-.012 + .150 * w * k + .010 * (1 - k)) + V(0, prof - .034 * (1 - x * x) * q ** .6 * -1 - .020 * w, 0)
            return g
        c.mete(*lamina(15, 12, f(1., .0), .010), ne); P, F = rejilla(13, 10, lambda u, w: f(.70, -.0022)(u, w) + e * .012); c.mete(P, F, luz); c.mete(P, [q[::-1] for q in F], luz)
def carton():
    c = Cosa("carton"); ca = col(0xB98C58, 0, .1); ca2 = col(0xA67A49, 0, .1); x, y0, y1, z0, z1, g = .318, -.525, .212, 1.318, 1.968, .012; cy = (y0 + y1) / 2; ly = y1 - y0; cz = (z0 + z1) / 2; lz = z1 - z0; tinta = col(0x231C16, 0, .15)
    c.mete(*caja((0, y0, cz), (2 * x, g, lz), .004), ca); c.mete(*caja((0, y1, cz), (2 * x, g, lz), .004), ca2)
    for s in (1, -1): c.mete(*caja((s * x, cy, cz), (g, ly, lz), .004), ca2); c.mete(*caja((0, cy + s * ly / 4, z1 + (0 if s > 0 else .006)), (2 * x, ly / 2, g * .8), .003, rot(x=0 if s > 0 else .018)), ca)
    ci = col(0xD9C08A, 0, .6); c.mete(*caja((0, cy, z1 + .0095), (.066, ly + .016, .003), .001), ci); c.mete(*caja((0, y0 - .0070, z1 - .055), (.066, .003, .135), .001), ci); c.mete(*caja((0, y1 + .0070, z1 - .055), (.066, .003, .135), .001), ci); f = y0 - .0072
    for s in (1, -1): c.mete(*lamina(20, 5, lambda u, w: V(s * .112 + .058 * w * math.cos(TAU * u) * (1 + .12 * math.sin(TAU * u)), f, 1.640 + .070 * w * math.sin(TAU * u)), .002, True), col(0x0D0B0A, 0, .05)); c.mete(*bola((s * .112 + .016, f - .002, 1.664), (.016, .003, .019), 14, 9), col(0xFFFFFF, 0, .6, .75)); c.mete(*tubo(curva([(s * .052, f, 1.752), (s * .110, f, 1.782), (s * .172, f, 1.748)], 12), .0085, 8, chafa=.35, ref=(0, 0, 1)), tinta)
    c.mete(*tubo(curva([(-.125, f, 1.500), (-.070, f, 1.452), (0, f, 1.437), (.070, f, 1.452), (.125, f, 1.500)], 24), .0085, 8, chafa=.35, ref=(0, 0, 1)), tinta)
    for s, yy in ((1, -.30), (1, -.14)):        # flechas de «este lado arriba»
        q = x + .0072; c.mete(*tubo([(q, yy, 1.43), (q, yy, 1.60)], .010, 6, chafa=.3, ref=(0, 1, 0)), tinta); c.mete(*tubo([(q, yy - .045, 1.560), (q, yy, 1.612), (q, yy + .045, 1.560)], .010, 6, chafa=.3, ref=(0, .7, .7)), tinta)
    c.mete(*tubo([(x + .0072, -.36, 1.395), (x + .0072, -.08, 1.395)], .007, 6, chafa=.3, ref=(0, 0, 1)), tinta); q = -x - .0068; c.mete(*caja((q, -.20, 1.52), (.003, .23, .15), .001), col(0xF1EFE8, 0, .3)); r = np.random.RandomState(4); y_ = -.29
    while y_ < -.12: w = r.choice([.004, .007, .011]); c.mete(*caja((q - .002, y_ + w / 2, 1.535), (.002, w, .080), 0), tinta); y_ += w + r.choice([.005, .008])
# ------------------------------------------------------------------ cara
YO = -.394      # plano de unas gafas delante de los ojos de Artem
def cara_y(x): return YO + 2.2 * max(0, abs(x) - .05) ** 2
def patillas(c, m, z=1.622, r=.0066, chafa=1.7, x0=.176):
    for s in (1, -1): Q = curva([(s * x0, cara_y(x0) + .004, z), (s * .206, -.300, z), (s * .226, -.180, z + .001), (s * .238, -.080, z + .002), (s * .240, -.030, z - .006), (s * .238, .000, z - .045)], 26); c.mete(*tubo(Q, r * .62, 8, rb=r * chafa, ref=(1, 0, 0)), m)
def sol():
    c = Cosa("sol"); ne = col(0x111215, 0, .82); se = lambda t, k: math.copysign(abs(t) ** (2 / k), t)
    for s in (1, -1):
        def b(a, e=1., d=0.): u, v = se(math.cos(a), 3.0), se(math.sin(a), 2.7); x = .094 + u * .076 * e * (1 + .10 * v); return V(s * x, cara_y(x) - d, 1.606 + v * .055 * e + (.006 * u if v > 0 else 0))
        def m(p): k = max(0, min(1, (p[2] - 1.552) / .108)); return (.20 - .17 * k, .13 - .105 * k, .08 - .055 * k, .25, .96, 0, 0)
        P, F = rejilla(40, 7, lambda u, w: b(TAU * u * s, max(.001, w)) - V(0, .006 * (1 - w * w), 0), True); c.mete(P, F, m); c.mete(P + V(0, .003, 0), [q[::-1] for q in F], m); B = [b(TAU * i / 48) for i in range(48)]; c.mete(*tubo(B, [.0078 + .0036 * max(0, math.sin(TAU * i / 48)) for i in range(48)], 8, True, rb=.0092, ref=(0, 0, 1)), ne)
        for dz in (0, .010): c.mete(*bola(b(.62) + V(s * .002, -.0095, dz - .004), (.0042, .003, .0032), 8, 6), ACERO)
    c.mete(*tubo(curva([(-.026, cara_y(0) - .001, 1.612), (0, cara_y(0) - .006, 1.625), (.026, cara_y(0) - .001, 1.612)], 11), .0072, 8), ne); patillas(c, ne, 1.630, .0080, 1.55, .180)
def pixel():
    c = Cosa("pixel"); L = .0245; ne = col(0x0C0D10, 0, .55); bl = col(0xF4F6F8, 0, .6, .25); B = ["XXXXXXXXXXXXXXXX", ".XoXoXX..XoXoXX.", ".XXoXoX..XXoXoX.", "..XXXX....XXXX.."]; y = -.425
    for j, f in enumerate(B):
        for i, k in enumerate(f):
            if k != ".": c.mete(*caja(((i - 7.5) * L, y, 1.655 - j * L), (L * 1.001, .024, L * 1.001), 0), bl if k == "o" else ne, False)
    for s in (1, -1):
        for i in range(15): c.mete(*caja((s * (.196 + .044 * min(1, i / 10)), y + .012 + (i + .5) * L, 1.655), (.014, L * 1.001, L), 0), ne, False)
        c.mete(*caja((s * .240, y + .012 + 14.5 * L, 1.655 - L), (.014, L, L), 0), ne, False)
def visor():
    c = Cosa("visor"); gr = col(0xE4E7EA, 0, .5); ne = col(0x14161A, 0, .88); rgb = col(0x39D7F2, 0, .5, 1.); sg = lambda t, k: math.copysign(abs(t) ** k, t); o = V(0, -.405, 1.608)
    def su(k, sx, sy, sz): return lambda u, v: o + V(sx * sg(math.cos(TAU * u), k) * math.sin(PI * v) ** k, sy * sg(math.sin(TAU * u), k) * math.sin(PI * v) ** k, -sz * sg(math.cos(PI * v), k))
    P, F = rejilla(44, 25, su(.42, .190, .098, .092), True); c.mete(P, F, gr); P, F = rejilla(40, 21, su(.36, .174, .012, .076), True); c.mete(P + V(0, -.092, 0), F, ne); t = np.linspace(0, TAU, 65)[:-1]; c.mete(*tubo([o + V(.178 * sg(math.cos(a), .36), -.0965, .080 * sg(math.sin(a), .36)) for a in t], .0042, 8, True, ref=(0, 1, 0)), rgb)
    for x in (-.075, .075): c.mete(*torno([(.001, .004), (.013, .004), (.015, .000)][::-1], o + V(x, -.1035, .020), (0, -1, 0), 18), col(0x2A3036, .4, .9))
    te = col(0x2B3038, 0, .12); c.mete(*lamina(72, 4, lambda u, w: (lambda a: V(.258 * math.sin(a), CY - .294 * math.cos(a), 1.590 + .046 * w + .012 * math.cos(a)))(-TAU * u), .009, True), te); T = curva([(0, -.36, 1.715), (0, -.335, 1.830), (0, -.245, 1.910), (0, -.112, 1.934), (0, .030, 1.898), (0, .130, 1.800), (0, .184, 1.640)], 34); c.mete(*tubo(T, .021, 10, rb=.0058, ref=(1, 0, 0)), te)
    for s in (1, -1): c.mete(*caja((s * .216, -.330, 1.610), (.020, .070, .050), .008, rot(z=s * .42)), gr); c.mete(*bola((s * .240, -.268, 1.612), (.012, .017, .017), 14, 9), GRIS)
def bigote():
    c = Cosa("bigote"); K = [col(0x3A2415, 0, .3), col(0x4A2F1B, 0, .32), col(0x2E1C10, 0, .28)]
    for s in (1, -1):
        for i, (dy, dz, r) in enumerate(((0, 0, 1.), (-.007, .006, .72), (.004, -.008, .74), (-.005, -.004, .66), (.002, .009, .66))):
            Q = curva([(s * .004, -.474 + dy, 1.474 + dz), (s * .045, -.470 + dy, 1.466 + dz * .9), (s * .092, -.440 + dy, 1.450 + dz * .7), (s * .134, -.402 + dy * .5, 1.458 + dz * .4), (s * .157, -.380, 1.488), (s * .146, -.382, 1.511), (s * .131, -.388, 1.503)], 30); t = np.linspace(0, 1, 30); c.mete(*tubo(Q, np.interp(t, [0, .12, .35, .7, 1], [.011, .0165, .0155, .0075, .0018]) * r, 9), K[i % 3])
def careta():
    c = Cosa("careta"); gr = col(0x33393F, .35, .5); am = col(0xF0A51E, 0, .5); o = V(0, -.190, 0)
    def f(u, w): a = (u - .5) * 2.72; z = 1.272 + .545 * w; k = 1 - .16 * max(0, .32 - w) / .32 - .10 * max(0, w - .80) / .20; return o + V(.285 * k * math.sin(a), -.352 * k * math.cos(a) * (1 - .03 * math.cos(2 * a)), z)
    c.mete(*lamina(48, 26, lambda u, w: f(1 - u, w), .011), gr); g = lambda x, z, k=1.03: o + V(.285 * k * math.sin(x), -.352 * k * math.cos(x) * (1 - .03 * math.cos(2 * x)), z)
    c.mete(*lamina(20, 8, lambda u, w: g(.62 - 1.24 * u, 1.545 + .140 * w, 1.040), .016), NEGRO); c.mete(*lamina(20, 8, lambda u, w: g(.52 - 1.04 * u, 1.568 + .094 * w, 1.052), .006), col(0x2E9C63, 0, .96, .45)); c.mete(*lamina(20, 4, lambda u, w: g(.62 - 1.24 * u, 1.690 + .014 * w, 1.045), .010), am)
    for i in range(4): c.mete(*tubo([g(x, 1.355 + i * .034, 1.004) for x in np.linspace(-.26, .26, 14)], .0062, 7), NEGRO)
    c.mete(*lamina(64, 4, lambda u, w: (lambda a: V(.252 * math.sin(a), CY - .296 * math.cos(a), 1.735 + .034 * w))(-TAU * u), .008, True), col(0x24282D, 0, .15))
    for s in (1, -1): c.mete(*torno([(.001, .034), (.022, .034), (.027, .026), (.027, .004), (.034, .0)][::-1], (s * .258, -.140, 1.700), (s, 0, 0), 22), am)
# ------------------------------------------------------------------ espalda
def capa():
    c = Cosa("capa"); rojo, den = col(0xB01E28, 0, .30), col(0x5C1016, 0, .25)
    def f(u, w):
        x = 2 * u - 1; a = x * 1.95; arr = V(.232 * math.sin(a), -.066 + .150 * math.cos(a) - .020 * abs(x) ** 3, 1.182 - .020 * abs(math.sin(a)) - .030 * max(0, abs(x) - .75) / .25)
        ab = V(x * .345, .205 + .040 * math.cos(x * 9.4) + .015 * math.cos(x * 23), .300 + .020 * math.cos(x * 9.4)); me = V(x * .262, .185 + .022 * math.cos(x * 9.4), .74); k = w
        return arr * (1 - k) ** 2 + 2 * k * (1 - k) * (me * 1.0) + ab * k * k
    P, F = lamina(54, 26, f, .007); n = len(P) // 2; vu = lambda p: max(0, min(1, (1.16 - p[2]) / .86)) ** 1.5
    c.mete(P[:], F, rojo, vuelo=vu); m = len(c.m); 
    for i, q in enumerate(F):
        if min(q) >= n: c.m[m - len(F) + i] = (den, True)
    for s in (1, -1): c.mete(*torno([(.001, .012), (.024, .011), (.031, .003), (.028, -.012)][::-1], (s * .205, -.205, 1.120), (s * .45, -1, .35), 22), ORO)
def torre():
    c = Cosa("torre"); ne = col(0x1D2026, .25, .45); o = V(0, .172, .930); rgb = col(0xFFFFFF, 0, .5, 1., 2.)
    c.mete(*caja(o, (.350, .176, .450), .014, seg=3), ne); c.mete(*caja(o + V(0, .0885, .0), (.312, .006, .412), .004), col(0x0C0E12, .1, .2)); f = o[1] + .094
    for s in (1, -1): c.mete(*caja((s * .162, f - .002, .930), (.012, .010, .424), .003), GRIS); c.mete(*caja((0, f - .002, .930 + s * .208), (.336, .010, .012), .003), GRIS)
    for i, z in enumerate((.826, 1.034)):
        q = V(-.052, f - .004, z); c.mete(*torno([(.096, -.008), (.098, .004), (.090, .006), (.086, .002), (.086, -.010)], q, (0, 1, 0), 40), NEGRO); c.mete(*torno([(.0905, .0050), (.0880, .0086), (.0855, .0050)], q, (0, 1, 0), 40), rgb)
        g = Cosa(f"torre_giro{i + 1}", q + V(0, -.004, 0)); g.mete(*torno([(.026, -.006), (.026, .006), (.020, .009), (.001, .009)], (0, 0, 0), (0, 1, 0), 20), GRIS)
        for k in range(7):
            a0 = TAU * k / 7
            def pa(u, w): r = .024 + .058 * u; a = a0 + .55 * u + (w - .5) * (.62 - .10 * u); return V(r * math.cos(a), (w - .5) * .012, r * math.sin(a))
            P, F = lamina(8, 6, pa, .002); g.mete(P, F, col(0xDCE6EA, 0, .6, .22, 2.))
    c.mete(*caja((.108, f - .002, .930), (.072, .012, .360), .004), col(0x2A2F37, .3, .4))
    for k in range(4): c.mete(*caja((.108, f + .0055, .800 + k * .052), (.054, .004, .030), .002), col(0x14181D, .2, .6)); c.mete(*caja((.128, f + .0082, .800 + k * .052), (.006, .002, .006), 0), col(0x5AD28F, 0, .5, 1.))
    c.mete(*caja((.108, f + .0060, 1.050), (.054, .006, .080), .003), col(0x9AA3AA, .8, .5)); c.mete(*torno([(.001, .004), (.011, .004), (.013, .0)][::-1], (-.140, o[1], 1.155), (0, 0, 1), 18), rgb); c.mete(*tubo(curva([(-.070, o[1], 1.150), (-.066, o[1], 1.186), (0, o[1], 1.192), (.066, o[1], 1.186), (.070, o[1], 1.150)], 20), .0085, 10), GRIS)
def cohete():
    c = Cosa("cohete"); ro = col(0xC9201C, .1, .78); y = .150
    c.mete(*caja((0, y - .040, .940), (.150, .040, .200), .010), GRIS); c.mete(*caja((0, y - .012, .990), (.090, .030, .050), .006), NEGRO); c.mete(*caja((0, y + .005, .990), (.030, .010, .012), .002), col(0x5AD28F, 0, .5, 1.))
    for s in (1, -1):
        o = V(s * .098, y, .760); c.mete(*torno([(.040, -.004), (.060, .004), (.070, .022), (.071, .290), (.066, .322), (.046, .352), (.026, .364), (.024, .378)], o, n=34), ro); c.mete(*torno([(.0716, .150), (.0722, .152), (.0722, .235), (.0716, .237)], o, n=34), col(0xF2EFE6, 0, .4)); c.mete(*torno([(.0722, .060), (.0726, .062), (.0726, .078), (.0722, .080)], o, n=34), ORO)
        c.mete(*torno([(.026, .372), (.030, .376), (.030, .392), (.018, .398), (.016, .420), (.001, .421)], o, n=20), NEGRO); c.mete(*caja(o + V(s * .010, 0, .430), (.075, .020, .012), .004, rot(y=s * -.22)), NEGRO); c.mete(*bola(o + V(0, .066, .392 - .012), .014, 14, 9), col(0xF2EFE6, 0, .8))
        c.mete(*torno([(.020, .010), (.022, -.012), (.032, -.030), (.052, -.078), (.056, -.080), (.050, -.078), (.030, -.030), (.001, -.024)], o, n=28), ACERO); c.mete(*torno([(.031, -.0315), (.001, -.0300)], o, n=20), col(0xFF9A2E, 0, .3, 1.))
        c.mete(*caja((s * .058, y - .030, .850), (.060, .012, .022), .003), GRIS); c.mete(*caja((s * .058, y - .030, 1.050), (.060, .012, .022), .003), GRIS)
    c.mete(*tubo(curva([(-.098, y - .010, 1.176), (-.070, y - .020, 1.215), (0, y - .022, 1.226), (.070, y - .020, 1.215), (.098, y - .010, 1.176)], 24), .0085, 10), NEGRO)
def alas():
    c = Cosa("alas"); K = [col(h, 0, .5) for h in (0x2D7DD2, 0xF2B21F, 0xD7332C, 0x37A35A, 0xEDE8DC, 0x8A4FC9, 0xF07A14)]; o = V(0, .098, 1.000)
    c.mete(*caja(o, (.190, .050, .140), .008), NEGRO); c.mete(*caja(o + V(0, .026, 0), (.168, .006, .118), .003), GRIS)
    for i in range(5):
        for j in (0, 1): q = o + V(-.062 + .031 * i, .0295, -.026 + .052 * j); c.mete(*caja(q, (.021, .003, .018), .001), col(0x0B0C0E, 0, .2)); c.mete(*caja(q + V(0, .001, .015), (.006, .002, .004), 0), col(0x5AD28F if (i + j) % 3 else 0xF2B134, 0, .5, 1.))
    for s in (1, -1):
        for fila, (n, L0, L1, a0, a1, y1) in enumerate(((8, .700, .430, .30, 1.98, .235), (7, .450, .270, .42, 1.90, .190))):
            for i in range(n):
                t = i / (n - 1); a = a0 + (a1 - a0) * t; L = L0 + (L1 - L0) * t ** .8; d = V(s * math.sin(a), 0, math.cos(a)); e = V(s * math.cos(a), 0, -math.sin(a)); p0 = V(s * (.045 + .035 * (1 - t)), .118, 1.045 - .085 * t)
                Q = curva([p0, p0 + d * .10 + V(0, .040, .018), p0 + d * L * .52 - e * .050 + V(0, y1 - .10, .03), p0 + d * L * .84 - e * .022 + V(0, y1 - .12, .01), p0 + d * L + V(0, y1 - .15, -.015)], 24); c.mete(*tubo(Q, .0098 - .001 * fila, 8), K[(i * 3 + fila * 2) % 7]); u = Q[-1] - Q[-2]; rj45(c, Q[-1] - u * .3, tuple(u), (0, 1, 0), 1.35)
def destornillador():
    c = Cosa("destornillador"); a, b = V(.300, .118, 1.455), V(-.225, .118, .560); e = (b - a) / np.linalg.norm(b - a); ro, am = col(0xD8291F, 0, .86), col(0xF2B21F, 0, .8); n = 48; L = np.linalg.norm(b - a); x = V(0, 1, 0); z = np.cross(e, x)
    def man(u, w):
        t = w * .355; r = float(np.interp(w, [0, .04, .12, .30, .62, .78, .86, .93, 1.], [.016, .040, .054, .058, .053, .046, .040, .050, .044])); f = 1 - (.13 * max(0, math.cos(8 * TAU * u)) ** 1.5 if .10 < w < .80 else 0); q = TAU * u; return a + e * t + (x * math.cos(q) + z * math.sin(q)) * r * f
    c.mete(*rejilla(n, 40, man, True), lambda p: am if .86 < ((p - a) @ e) / .355 < .97 or ((p - a) @ e) < .020 else ro); c.mete(*torno([(.001, -.003), (.016, 0)], a, e, 20), am)
    c.mete(*torno([(.044, .353), (.022, .362), (.0165, .372), (.0165, L - .10), (.0195, L - .085), (.0195, L - .040), (.0095, L - .004), (.0070, L), (.001, L)], a, e, 20), ACERO)
    for k in range(2): R = np.stack([x * math.cos(k * PI / 2) + z * math.sin(k * PI / 2), e, -x * math.sin(k * PI / 2) + z * math.cos(k * PI / 2)], 1); c.mete(*caja(a + e * (L - .032), (.040, .060, .006), .002, R), ACERO)
LISTA = [gorra, casco, navidad, corona, cascos, pato, helice, chistera, orejas, carton, sol, pixel, visor, bigote, careta, capa, torre, cohete, alas, destornillador]
import os; exec(compile(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "mochilas_tienda.py"), encoding="utf-8").read(), "mochilas_tienda.py", "exec")); LISTA += MOCHILAS      # las que van a juego con los trajes
# ------------------------------------------------------------------ a malla de Blender, con sombra de rincones
def montar(c, rayos=20):
    me = bpy.data.meshes.new(c.n); me.from_pydata([Vector(p) for p in c.v], [], c.f); at = me.attributes.new("mat", "INT", "FACE"); vu = me.attributes.new("vuelo", "FLOAT", "POINT"); vu.data.foreach_set("value", c.w); T = {}; idx = [T.setdefault(m, len(T)) for m, _ in c.m]; at.data.foreach_set("value", idx); me.polygons.foreach_set("use_smooth", [l for _, l in c.m]); T = list(T)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-6); bm.normal_update()
    # aristas vivas donde el ángulo es fuerte
    for e in bm.edges: e.smooth = not (len(e.link_faces) == 2 and e.calc_face_angle(0) > .72)
    arbol = BVHTree.FromBMesh(bm); r = np.random.RandomState(1); D = r.normal(size=(rayos, 3)); D /= np.linalg.norm(D, axis=1)[:, None]; D = [Vector(d) for d in D]; ao = []
    for v in bm.verts:
        n = v.normal; p = v.co + n * .002; h = 0; k = 0
        for d in D:
            if d.dot(n) < 0: d = -d
            w = d.dot(n); k += w; q = arbol.ray_cast(p, d, .16)
            if q[0] is not None: h += w * (1 - q[3] / .16) ** .7
        ao.append(1 - .62 * min(1, 1.25 * h / max(k, 1e-6)))
    bm.to_mesh(me); bm.free(); ca = me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER"); U = [me.uv_layers.new(name=n) for n in ("UVMap", "UV2", "UV3")]; L = len(me.loops); lv = np.zeros(L, int); me.loops.foreach_get("vertex_index", lv); lp = np.zeros(L, int); mi = [d.value for d in me.attributes["mat"].data]; w = [d.value for d in me.attributes["vuelo"].data]
    for p in me.polygons: lp[p.loop_start:p.loop_start + p.loop_total] = mi[p.index]
    M = np.array(T)[lp]; s = np.array(ao)[lv]; s = s + (1 - s) * np.clip(M[:, 5], 0, 1); C = np.concatenate([M[:, :3] * s[:, None], np.ones((L, 1))], 1); ca.data.foreach_set("color", C.ravel().astype(np.float32)); U[0].data.foreach_set("uv", M[:, 3:5].ravel().astype(np.float32)); U[1].data.foreach_set("uv", np.stack([M[:, 5], M[:, 6] / 2], 1).ravel().astype(np.float32)); U[2].data.foreach_set("uv", np.stack([np.array(w)[lv], np.zeros(L)], 1).ravel().astype(np.float32))
    me.attributes.remove(me.attributes["mat"]); me.attributes.remove(me.attributes["vuelo"]); o = bpy.data.objects.new(c.n, me); o.location = Vector(c.c); bpy.context.scene.collection.objects.link(o); return o
if __name__ == "__main__":
    sal = sys.argv[sys.argv.index("--") + 1]; bpy.ops.wm.read_factory_settings(use_empty=True)
    for f in LISTA: f()
    O = {n: montar(c) for n, c in COSAS.items()}
    for n, o in O.items():
        if "_giro" in n: p = O[n.split("_")[0]]; o.parent = p
    for n, o in O.items(): o.data.calc_loop_triangles(); b = np.array([o.matrix_world @ v.co for v in o.data.vertices]); print("ACC", n, len(o.data.loop_triangles), b.min(0).round(3), b.max(0).round(3))
    bpy.ops.wm.save_as_mainfile(filepath=sal.replace(".fbx", ".blend"), compress=True)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=sal, use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', use_mesh_modifiers=True, mesh_smooth_type='EDGE', colors_type='LINEAR', bake_anim=False)
