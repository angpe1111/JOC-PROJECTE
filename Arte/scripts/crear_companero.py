"""Los compañeros (Raúl, Albert, Clement y Joan Ramon) con la misma estética que Artem (crear_lisboa.py): mismo esqueleto,
mismos ojos, manos y materiales; cambian la cara, el pelo, la ropa y los complementos, que salen de la ficha de cada uno.
Uso: blender --background Arte/Personajes/Albert/Albert.blend --python crear_companero.py -- <carpeta de salida> <nombre> [fbx]"""
import bpy, bmesh, sys, os, math
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

args = sys.argv[sys.argv.index("--") + 1:]
SALIDA, P = args[0], args[1]; 
FICHAS = {
 "Clement": dict(fino=.90, ancho=.93, moflete=.5, nariz=1.12, piel=(.86,.665,.555), iris=(.30,.19,.11), parpado=30, sonrisa=4.6, ceja=(1.0,(.13,.095,.08)), linea=.012,
    pelo="rapado", col=((.23,.19,.17),(.40,.37,.35)), barba="corta", colbarba=(.29,.245,.22), gafas=(.07,.11,.25), pendiente=True,
    ropa="sudadera", tela=(.245,.25,.265), cremallera=True, cuello=(.86,.80,.69), tronco=.95, pantalon=(.15,.155,.17), panc=.004, bajo=.085, vuelta=None,
    zapato=((.70,.645,.565),(.60,.54,.46),(.90,.87,.80),(.93,.91,.87)), cinta=True),
 "JoanRamon": dict(fino=.90, ancho=.90, moflete=.45, nariz=1.18, piel=(.835,.635,.52), iris=(.27,.17,.10), parpado=27, sonrisa=3.4, ceja=(1.0,(.11,.085,.075)), linea=.004,
    pelo="corto", col=((.105,.085,.075),(.50,.49,.48)), barba="sombra", colbarba=(.42,.36,.33), cascos=True, reloj=True,
    ropa="camiseta", tela=(.235,.265,.285), estampa=("ciudad",.235,.175,1.235), tronco=.92, pantalon=(.115,.12,.135), panc=.002, bajo=.085, vuelta=None,
    zapato=((.09,.09,.095),(.80,.77,.69),(.90,.88,.82),(.92,.91,.88))),
 "Albert": dict(ancho=1.0, moflete=.9, nariz=1.05, piel=(.865,.655,.545), iris=(.33,.205,.11), parpado=30, sonrisa=4.4, ceja=(1.45,(.10,.075,.065)), linea=-.004,
    pelo="revuelto", col=((.125,.085,.068),(.42,.39,.37)), barba="llena", colbarba=(.135,.10,.085),
    ropa="camiseta", tela=(.085,.150,.128), estampa=("ola",.275,.200,1.235), tronco=1.03, pantalon=None, panc=.010, bajo=.085, vuelta=(.40,.135,.115), zapato=None),
 "Raul": dict(fino=.89, ancho=.92, moflete=.5, nariz=1.12, piel=(.855,.655,.55), iris=(.29,.20,.13), parpado=29, sonrisa=4.4, ceja=(1.05,(.20,.155,.13)), linea=.012,
    pelo="recogido", col=((.30,.215,.165),(.60,.575,.55)), barba="sombra", colbarba=(.50,.43,.39), coleta=True, panuelo=(.86,.25,.07), guantes=True,
    ropa="sudadera", tela=(.075,.076,.082), estampa=("disco",.215,.215,1.225), tronco=1.0, pantalon=(.150,.205,.300), panc=.012, bajo=.085, vuelta=(.36,.43,.52),
    zapato=((.085,.085,.09),(.12,.12,.125),(.07,.07,.075),(.16,.16,.165))),
}
FIC = FICHAS[P.rstrip("2")]; FINO = FIC.get("fino", 1.0)   # menos de 1: más delgado (tronco, brazos, cadera y piernas; la altura no cambia)
HUESO = "mixamorig:"
rng = np.random.default_rng(7)
T = 1000 if os.environ.get('RAPIDO') else 2048   # RAPIDO=1: textura pequeña, para mirar cómo va
rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
rig.data.pose_position = 'REST'
B = {b.name.replace(HUESO, ""): (np.array(b.head_local), np.array(b.tail_local)) for b in rig.data.bones}
paso = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
norma = lambda v: v / np.maximum(1e-9, np.linalg.norm(v, axis=-1, keepdims=True))

# zonas del atlas (u0, v0, ancho, alto)
Z_CUERPO = (0, 0, .62, .62); Z_CARA = (.63, 0, .37, .5); Z_ESTAMPA = (.635, .515, .165, .235); Z_OJO = (.81, .515, .18, .18)
Z_PELO = (0, .64, .3, .36); Z_MANGA = (.31, .64, .3, .17); Z_CAMI = (.31, .82, .3, .18); Z_PARPADO = (.82, .72, .17, .08); Z_OREJA = (.82, .82, .17, .16); Z_CUELLO = (.635, .77, .165, .195); Z_PALETA = (.635, .970, .165, .028)
atlas = np.zeros((T, T, 3), np.float32)
def zona(z): return (slice(int(z[1] * T), int((z[1] + z[3]) * T)), slice(int(z[0] * T), int((z[0] + z[2]) * T)))
def tam(z): s = zona(z); return s[0].stop - s[0].start, s[1].stop - s[1].start
def en(z, u, v): m = .004; return np.stack([z[0] + m + np.clip(u, 0, 1) * (z[2] - 2 * m), z[1] + m + np.clip(v, 0, 1) * (z[3] - 2 * m)], -1)

PALETA = []
def color(c):
    """guarda un color liso en la paleta y devuelve su sitio en el atlas"""
    if tuple(c) not in PALETA: PALETA.append(tuple(c)); assert len(PALETA) <= 10
    return Z_PALETA[0] + Z_PALETA[2] * (PALETA.index(tuple(c)) + .5) / 10, Z_PALETA[1] + Z_PALETA[3] / 2
def ruido(p, f, s=0):
    """Ruido suave barato: suma de senos con fases fijas."""
    r = np.random.default_rng(100 + s); d = r.normal(size=(7, p.shape[-1])); a = r.uniform(0, 6.28, 7)
    return sum(np.sin(f * (p @ d[i]) + a[i]) for i in range(7)) / 7

# ------------------------------------------------------------------ la cabeza, como función de distancia
CENTRO = np.array([0, .02, 1.715])
def elip(p, c, r):
    q = (p - c) / r; k0 = np.linalg.norm(q, axis=-1); k1 = np.linalg.norm(q / np.array(r), axis=-1)
    return k0 * (k0 - 1) / np.maximum(k1, 1e-6)
def capsula(p, a, b, ra, rb):
    a, b = np.array(a), np.array(b); ab = b - a; h = np.clip((p - a) @ ab / (ab @ ab), 0, 1)[..., None]
    return np.linalg.norm(p - a - h * ab, axis=-1) - (ra + (rb - ra) * h[..., 0])
def une(a, b, k): h = np.clip(.5 + .5 * (b - a) / k, 0, 1); return b + (a - b) * h - k * h * (1 - h)
def resta(a, b, k): return -une(-a, b, k)
AC, MO, NA = FIC["ancho"], FIC["moflete"], FIC["nariz"]
def base(p):
    q = p.copy(); q[..., 0] = np.abs(q[..., 0]) / (AC + (1 - AC) * .5 * paso(q[..., 2], 1.72, 1.86))
    d = elip(q, (0, .035, 1.800), (.158, .192, .160))
    d = une(d, elip(q, (0, -.005, 1.668), (.130, .158, .152)), .05)
    d = une(d, elip(q, (.048, .005, 1.617), (.054, .095, .064)), .06)
    d = une(d, elip(q, (0, -.114, 1.546), (.047, .045, .040)), .055)
    d = une(d, elip(q, (.070, -.094, 1.678), (.040 + .012 * MO, .040 + .010 * MO, .046)), .045)
    return d * .95
def frente(f, x, z):
    lo, hi = -.4, .02
    for _ in range(40):
        m = (lo + hi) / 2
        if f(np.array([[x, m, z]]))[0] > 0: lo = m
        else: hi = m
    return hi
OX, OZ, OR = .064, 1.752, .0355
yo = frente(base, OX, OZ); yb = frente(base, 0, 1.63); yn = frente(base, 0, 1.70); yc = frente(base, .048, 1.80)
OJO = np.array([OX, yo + OR + .004, OZ])
def boca_z(x): return 1.6285 + FIC["sonrisa"] * np.minimum(np.abs(x), .06) ** 2
def cabeza(p):
    q = p.copy(); q[..., 0] = np.abs(q[..., 0])
    d = base(p)
    d = une(d, elip(q, (.048, yc + .004, 1.796), (.036, .012, .012)), .030)                # arco de las cejas
    d = resta(d, elip(q, OJO + np.array([0, -.026, 0]), (.047, .035, .036)), .030)          # cuencas
    d = une(d, capsula(q, (0, yn + .012, 1.765), (0, yn - .026 * NA, 1.692 - .006 * (NA - 1) * 10), .0125, .0215), .022) # nariz
    d = une(d, elip(q, (.0195, yn - .010, 1.684), (.014, .018, .012)), .012)
    d = resta(d, elip(q, (.0115, yn - .021, 1.668), (.006, .008, .006)), .006)
    d = une(d, elip(q, (0, yb + .001, 1.6385), (.040, .010, .0085)), .012)                  # labios
    d = une(d, elip(q, (0, yb + .001, 1.6185), (.034, .012, .0095)), .012)
    zb = boca_z(q[..., 0]); surco = np.sqrt(((q[..., 2] - zb) / .0035) ** 2 + (np.maximum(q[..., 0] - .046, 0) / .004) ** 2)
    d = d + .0042 * np.exp(-surco ** 2) * (q[..., 1] < -.05)
    d = d + .0022 * np.exp(-((q[..., 0]) / .006) ** 2 - ((q[..., 2] - 1.655) / .009) ** 2) * (q[..., 1] < -.05)
    return d
def tita(u): s = 2 * u - 1; return math.pi * np.sign(s) * (.52 * np.abs(s) + .48 * np.abs(s) ** 2.4)
def fi(v): return math.pi * (v + .42 * np.sin(2 * math.pi * v) / (2 * math.pi))
def direccion(u, v):
    t, f = tita(u), fi(v)
    return np.stack([np.sin(f) * np.sin(t), -np.sin(f) * np.cos(t), -np.cos(f)], -1)
def rayo(f, d, n=60, rmax=.42):
    """Del centro hacia fuera: el último cruce de la superficie."""
    r = np.zeros(d.shape[:-1]); fin = np.zeros_like(r)
    ant = f(CENTRO + d * .02)
    for i in range(1, n + 1):
        x = .02 + (rmax - .02) * i / n; v = f(CENTRO + d * x); c = (ant < 0) & (v >= 0)
        fin = np.where(c, x, fin); ant = v
    lo, hi = fin - (rmax - .02) / n, fin.copy()
    for _ in range(12):
        m = (lo + hi) / 2; v = f(CENTRO + d * m[..., None]); lo = np.where(v < 0, m, lo); hi = np.where(v < 0, hi, m)
    return CENTRO + d * hi[..., None]
def normal(f, p, e=.002):
    g = np.stack([f(p + np.eye(3)[i] * e) - f(p - np.eye(3)[i] * e) for i in range(3)], -1); return norma(g)

# línea del pelo según el giro alrededor de la cabeza (0 = de frente)
_an = np.radians([0, 22, 40, 52, 62, 72, 82, 100, 112, 126, 150, 180]); _al = [1.897, 1.900, 1.893, 1.868, 1.82, 1.745, 1.75, 1.80, 1.74, 1.640, 1.618, 1.614]
def linea_pelo(p):
    t = np.abs(np.arctan2(p[..., 0], -(p[..., 1] - CENTRO[1]))); return np.interp(t, _an, _al) + FIC["linea"] * paso(-t, -1.0, -.6) + .005 * ruido(p, 55, 3)

# ------------------------------------------------------------------ ayudas de malla
def malla(nombre, v, caras, uvs, pesos):
    """uvs: por vértice (n,2). pesos: {hueso: array}"""
    me = bpy.data.meshes.new(nombre); me.from_pydata([tuple(map(float, x)) for x in v], [], [tuple(map(int, c)) for c in caras]); me.update()
    capa = me.uv_layers.new(name="UVMap"); idx = np.empty(len(me.loops), int); me.loops.foreach_get("vertex_index", idx)
    capa.data.foreach_set("uv", np.asarray(uvs, np.float32)[idx].ravel())
    o = bpy.data.objects.new(nombre, me); bpy.context.scene.collection.objects.link(o)
    for b, w in pesos.items():
        g = o.vertex_groups.new(name=HUESO + b); w = np.broadcast_to(np.asarray(w, float), (len(v),))
        for i in np.nonzero(w > .003)[0]: g.add([int(i)], float(w[i]), 'REPLACE')
    for f in me.polygons: f.use_smooth = True
    return o
def rejilla(nu, nv, cierra=False):
    i, j = np.meshgrid(np.arange(nu if cierra else nu - 1), np.arange(nv - 1), indexing='ij'); s = (i + 1) % nu
    return np.stack([i * nv + j, s * nv + j, s * nv + j + 1, i * nv + j + 1], -1).reshape(-1, 4)
def junta(nombre, objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join(); objs[0].name = objs[0].data.name = nombre; return objs[0]
def hacia_fuera(o):
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()

# ------------------------------------------------------------------ cabeza
NU, NV = 81, 53
u, v = np.meshgrid(np.linspace(0, 1, NU), np.linspace(0, 1, NV), indexing='ij')
pc = rayo(cabeza, direccion(u, v)); f = rejilla(NU, NV)
o_cabeza = malla("cabeza", pc.reshape(-1, 3), f, en(Z_CARA, u, v).reshape(-1, 2), {"Head": 1.0})
nc = normal(cabeza, pc)

PIEL = np.array(FIC["piel"])
_cx, _cz = [0, .030, .055, .090, .125, .150, .20], [1.6635, 1.6615, 1.6555, 1.672, 1.715, 1.762, 1.80]
def zona_barba(p, b=.007):
    """1 dentro de la barba: patillas, mandíbula, bigote y barbilla, sin los labios"""
    x, y, z = np.abs(p[..., 0]), p[..., 1], p[..., 2]; zc = np.interp(x, _cx, _cz) + .003 * ruido(p, 120, 41)
    lab = np.sqrt((x / .0445) ** 2 + ((z - 1.6235 - 1.6 * np.minimum(x, .06) ** 2) / .0135) ** 2)
    return paso(zc - z, -b, b) * paso(lab, 1.0, 1.0 + 28 * b) * paso(-y, -.052, -.030) * paso(z + .16 * y, 1.462, 1.480)
EST = FIC["pelo"]
def canas(p):
    """0 = color de arriba, 1 = canas"""
    if EST == "recogido": return np.clip(.60 + .30 * np.sin(5 * np.arctan2(p[..., 0], p[..., 2] - 1.74)), .02, .98)
    lados = paso(-p[..., 2], -1.87, -1.78) * (1 if EST == "corto" else .75 * paso(-p[..., 1], -.12, .02)); return np.clip(.04 + (.80 if EST == "corto" else .55) * lados , .02, .98)
def pinta_cara():
    h, w = tam(Z_CARA); h2, w2 = h // 2, w // 2
    m = .004; uu, vv = np.meshgrid((np.arange(w2) + .5) / w2, (np.arange(h2) + .5) / h2)
    uu = np.clip((uu * Z_CARA[2] - m) / (Z_CARA[2] - 2 * m), 0, 1); vv = np.clip((vv * Z_CARA[3] - m) / (Z_CARA[3] - 2 * m), 0, 1)
    p = rayo(cabeza, direccion(uu, vv), 40); n = normal(cabeza, p)
    def doble(a):   # al doble de resolución
        a = np.repeat(np.repeat(a, 2, 0), 2, 1); a[1:-1] = (a[:-2] + 2 * a[1:-1] + a[2:]) / 4; a[:, 1:-1] = (a[:, :-2] + 2 * a[:, 1:-1] + a[:, 2:]) / 4; return a
    ao = np.clip(cabeza(p + n * .02) / .02, 0, 1) * .5 + np.clip(cabeza(p + n * .045) / .045, 0, 1) * .5
    p, ao = doble(p), doble(ao); x, y, z = np.abs(p[..., 0]), p[..., 1], p[..., 2]; de_frente = paso(-y, .02, .08)
    c = np.ones(p.shape) * PIEL
    def mezcla(col, k): c[:] = c + (np.array(col) - c) * np.clip(k, 0, 1)[..., None]
    g = lambda cx, cz, sx, sz: np.exp(-((x - cx) / sx) ** 2 - ((z - cz) / sz) ** 2) * de_frente
    mezcla((.86, .49, .43), .55 * g(.088, 1.680, .042, .032)); mezcla((.86, .47, .41), .60 * g(0, 1.690, .024, .022))
    mezcla((.84, .55, .47), .30 * g(0, 1.55, .04, .02)); mezcla((.93, .74, .63), .45 * g(0, 1.85, .07, .035))
    mezcla((.72, .47, .42), .18 * g(.060, 1.717, .032, .010))                                   # ojeras
    if FIC["barba"] != "llena": mezcla(FIC["colbarba"], {"corta": .62, "sombra": .34}[FIC["barba"]] * zona_barba(p, .016) * (.86 + .22 * ruido(p, 900, 9)))
    else: mezcla(FIC["colbarba"], .96 * zona_barba(p, .006))
    zb = boca_z(x); lab = np.sqrt((x / .043) ** 2 + np.where(z > zb, (z - zb) / .0125, (zb - z) / .0150) ** 2)
    mezcla((.79, .47, .43), .85 * paso(1.05 - lab, 0, .22) * de_frente)
    mezcla((.33, .13, .12), .9 * np.exp(-((z - zb) / .0020) ** 2) * paso(.049 - x, 0, .010) * de_frente)
    mezcla((.40, .17, .14), .75 * np.exp(-((x - .0115) / .0055) ** 2 - ((z - 1.672) / .0045) ** 2) * de_frente)
    c *= (1 - .42 * (1 - ao))[..., None] * np.array([1, 1, 1]) ; c[..., 1:] *= (1 - .10 * (1 - ao))[..., None]
    c *= (1 + .018 * ruido(p, 160, 5))[..., None]
    zh = linea_pelo(p); cu = FIC["col"][0] if FIC["pelo"] != "recogido" else (.45, .38, .34); k_ = canas(p)[..., None] * (EST == "corto"); cu = np.array(cu) * (1 - k_) + np.array(FIC["col"][1]) * .8 * k_; mezcla(cu, (.50 if FIC["pelo"] == "rapado" else .93) * paso(z - zh + .006 * ruido(p, 420, 8), -.010, .008))   # cuero cabelludo
    atlas[zona(Z_CARA)] = c
pinta_cara()

# cuello
ang = np.linspace(0, 2 * math.pi, 21); alt = np.linspace(1.42, 1.605, 9); a, z = np.meshgrid(ang, alt, indexing='ij')
rr = .093 - .022 * paso(-z, -1.515, -1.46); vc = np.stack([rr * -np.sin(a), .048 + rr * .98 * np.cos(a), z], -1)
kh = paso(z, 1.53, 1.60); kb = paso(-z, -1.51, -1.45)
o_cuello = malla("cuello", vc.reshape(-1, 3), rejilla(21, 9), en(Z_CUELLO, a / 6.2832, (z - 1.42) / .185).reshape(-1, 2),
                 {"Head": kh.ravel(), "Spine2": kb.ravel(), "Neck": (1 - kh - kb).ravel()})
h, w = tam(Z_CUELLO); vv = np.linspace(0, 1, h)[:, None, None]
atlas[zona(Z_CUELLO)] = PIEL * np.array([.96, .92, .90]) * (1 - .30 * paso(vv, .45, 1.0))

# orejas
orejas = []
for s in (-1, 1):
    U, V = np.meshgrid(np.linspace(0, 2 * math.pi, 23), np.linspace(0, math.pi, 15), indexing='ij')
    fuera, atras, arriba = np.cos(V), np.sin(V) * np.sin(U), np.sin(V) * np.cos(U)
    rad = np.sin(V); hueco = (fuera > 0) * (np.exp(-(((atras + .15) / .50) ** 2 + ((arriba - .08) / .62) ** 2) ** 2) * .95)
    e = np.stack([fuera * .013 - hueco * .0145, atras * .031 * (1 - .25 * paso(-arriba, 0, 1)), arriba * .047], -1)
    gi = math.radians(26); q = np.stack([e[..., 0] * math.cos(gi) + e[..., 1] * math.sin(gi), -e[..., 0] * math.sin(gi) + e[..., 1] * math.cos(gi), e[..., 2]], -1)
    q[..., 1] += .12 * q[..., 2]
    q = q + np.array([.156, .035, 1.722]); q[..., 0] *= s
    orejas.append(malla("oreja", q.reshape(-1, 3), rejilla(23, 15), en(Z_OREJA, .5 + .48 * atras, .5 + .48 * arriba).reshape(-1, 2), {"Head": 1.0})); hacia_fuera(orejas[-1])
h, w = tam(Z_OREJA); X, Y = np.meshgrid(np.linspace(-1, 1, w), np.linspace(-1, 1, h))
k = np.exp(-(((X + .15) / .42) ** 2 + ((Y - .08) / .55) ** 2) ** 2)[..., None]
atlas[zona(Z_OREJA)] = np.array([.87, .58, .50]) * (1 - .38 * k) * np.array([1, 1, 1]) + np.array([.03, -.01, -.01]) * k

# ojos: medias esferas con la imagen de frente, y párpados
ojos, parpados = [], []
for s in (-1, 1):
    co = OJO * np.array([s, 1, 1])
    A, R = np.meshgrid(np.linspace(0, 2 * math.pi, 21), np.linspace(0, math.radians(88), 9), indexing='ij')
    d = np.stack([np.sin(R) * np.sin(A), -np.cos(R), np.sin(R) * np.cos(A)], -1)
    ojos.append(malla("ojo", (co + d * OR).reshape(-1, 3), rejilla(21, 9), en(Z_OJO, .5 + .5 * (d[..., 0]) , .5 + .5 * d[..., 2]).reshape(-1, 2), {"Head": 1.0})); hacia_fuera(ojos[-1])
    for sup in (1, 0):
        b = np.linspace(math.radians(-86), math.radians(86), 17); filas = 7
        BB, F = np.meshgrid(b, np.arange(filas), indexing='ij'); ext = np.sin(BB) * s      # ext: 1 = lado de fuera
        borde = np.radians(FIC["parpado"] - 6 * ext) if sup else np.radians(-33 + 5 * ext)             # algo caído por fuera
        fin = math.radians(100 if sup else -100)
        AA = np.where(F == 0, borde, borde + (fin - borde) * np.maximum(0, F - 1) / (filas - 2)); r = np.where(F == 0, OR - .001, OR + (.0040 if sup else .0026) + .001 * (F == 1))
        d = np.stack([np.sin(BB), -np.cos(BB) * np.cos(AA), np.cos(BB) * np.sin(AA)], -1)
        o = malla("parpado", (co + d * r[..., None]).reshape(-1, 3), rejilla(17, filas), en(Z_PARPADO, (BB / 3.1 + .5) * .5 + (0 if sup else .5), np.where(F == 0, 0, .06 + .94 * np.maximum(0, F - 1) / (filas - 2))).reshape(-1, 2), {"Head": 1.0})
        hacia_fuera(o); c0 = np.array(co); me = o.data
        if sum((np.array(p.center) - c0) @ np.array(p.normal) for p in me.polygons) < 0: me.flip_normals()
        parpados.append(o)
h, w = tam(Z_PARPADO); X, Y = np.meshgrid(np.linspace(0, 1, w), np.linspace(0, 1, h))
c = np.ones((h, w, 3)) * PIEL * np.array([.95, .88, .86]); osc = np.where(X < .5, .97 * paso(-Y, -.16, -.05), .16 * paso(-Y, -.13, -.03))[..., None]
atlas[zona(Z_PARPADO)] = c * (1 - osc) + np.array([.16, .09, .075]) * osc
h, w = tam(Z_OJO); X, Y = np.meshgrid(np.linspace(-1, 1, w), np.linspace(-1, 1, h)); R = np.hypot(X, Y - .02); an = np.arctan2(Y - .02, X)
c = np.ones((h, w, 3)) * np.array([.93, .915, .895]); c *= (1 - .22 * paso(np.hypot(X, Y), .45, 1.0))[..., None]; c *= (1 - .22 * paso(Y, .10, .55))[..., None]
def disco(col, k): c[:] = c + (np.array(col) - c) * k[..., None]
IR = .50
disco(np.array(FIC["iris"]) * .38, paso(IR - R, -.012, .025))
fib = .5 + .5 * np.sin(an * 38 + 3 * np.sin(an * 7)); ir = np.array(FIC["iris"]) + fib[..., None] * np.array([.13, .10, .07])
ir = ir + np.exp(-((R - .27) / .07) ** 2)[..., None] * np.array([.12, .07, .02]); ir = ir * (1 - .35 * paso(Y, -.1, .5))[..., None]
k = paso(IR - .055 - R, 0, .05)[..., None]; c = c * (1 - k) + ir * k
disco((.03, .03, .035), paso(.225 - R, -.01, .02)); disco((1, 1, 1), paso(.085 - np.hypot(X + .17, Y - .20), -.01, .02)); disco((1, 1, 1), .5 * paso(.045 - np.hypot(X - .17, Y + .17), -.01, .02))
atlas[zona(Z_OJO)] = c

# cejas
cejas = []
for s in (-1, 1):
    k, a = np.meshgrid(np.linspace(0, 1, 15), np.linspace(0, 2 * math.pi, 9), indexing='ij')
    x = .021 + .078 * k; zc = 1.7885 + .0075 * np.sin(k * 2.6) - .004 * k
    alto = .0100 * FIC["ceja"][0] * (1 - .62 * paso(k, .40, 1)) * paso(k, -.15, .15) + .0006; yy = np.array([frente(cabeza, float(X0), float(Z0)) for X0, Z0 in zip(x[:, 0], zc[:, 0])])[:, None]
    q = np.stack([x, yy + .0020 - .0045 * k - .0060 * np.cos(a) * (alto / .0100 / FIC["ceja"][0]) ** .5, zc + alto * np.sin(a)], -1);
    q[..., 0] *= s; o = malla("ceja", q.reshape(-1, 3), rejilla(15, 9), np.tile(color(FIC["ceja"][1]), (k.size, 1)), {"Head": 1.0}); hacia_fuera(o); cejas.append(o)

# ------------------------------------------------------------------ pelo corto y revuelto
def grosor(p):
    if EST == "rapado": return -.004 + .0062 * paso(p[..., 2] - linea_pelo(p), -.004, .02)
    if EST == "recogido": k = p[..., 2] - linea_pelo(p); return -.004 + paso(k, -.006, .022) * (.0115 + .0035 * np.sin(np.arctan2(p[..., 0], p[..., 2] - 1.74) * 34 + 2 * ruido(p, 20, 55)) * paso(k, .01, .05) + .004 * paso(p[..., 1], .0, .15))
    z = p[..., 2]; k = z - linea_pelo(p); arriba = paso(z, 1.84, 1.93)
    return -.004 + paso(k, -.004, .030) * (({"corto": .010, "revuelto": .017}[EST]) + ({"corto": .011, "revuelto": .034}[EST]) * arriba + (.0035 + .006 * arriba) * ruido(p * np.array([1, .55, 1]), 62, 4))
g = grosor(pc); ph = pc + nc * g[..., None] * np.array([1, 1, 1]); hay = (pc[..., 2] - linea_pelo(pc)) > -.012
fp = f[hay.reshape(-1)[f].all(1)]
o_casco = malla("casco", ph.reshape(-1, 3), fp, en(Z_PELO, canas(pc), .15 + .8 * v).reshape(-1, 2), {"Head": 1.0})
bm = bmesh.new(); bm.from_mesh(o_casco.data); bmesh.ops.delete(bm, geom=[x for x in bm.verts if not x.link_faces], context='VERTS'); bm.to_mesh(o_casco.data); bm.free()
vm, cm, um = [], [], []
cand = norma(rng.normal(size=(9000, 3))); cand = cand[cand[:, 2] > .30]; pp = rayo(cabeza, cand, 40); nn = normal(cabeza, pp); kk = pp[:, 2] - linea_pelo(pp); gg = grosor(pp)
sitios = []
SEP = {"corto": .0112, "revuelto": .0150}.get(EST, 9)
for i in (np.nonzero((kk > .004) & (pp[:, 2] > (1.845 if EST == "corto" else 1.80)))[0] if SEP < 1 else []):
    if all(np.linalg.norm(pp[i] - pp[j]) > SEP for j in sitios): sitios.append(i)
print("MECHONES", len(sitios))
for i in sitios:
    p, n = pp[i], nn[i]; giro = abs(math.atan2(p[0], -(p[1] - CENTRO[1])))
    fleq = float(paso(-kk[i], -.055, -.020)) * float(paso(-giro, -1.15, -.75)); arriba = float(paso(p[2], 1.86, 1.94))
    peina = np.array([rng.normal() * .45 + .25 * np.sign(p[0]) * (1 - arriba), -.9 * arriba - .15, -.55 * (1 - arriba)]) * (1 - fleq) + fleq * (np.array([rng.normal() * .45 + .15, 0, 1.0]) if EST == "corto" else np.array([rng.normal() * .5 + .55, -.25, .35]))
    peina = norma(peina - n * (peina @ n)); alza = .16 + .22 * arriba * rng.random() + .75 * fleq
    largo = (.032 + .016 * arriba) * {"corto": .72, "revuelto": 1.32}[EST] * rng.uniform(.85, 1.2) * (1 - .15 * fleq); ancho = {"corto": .0086, "revuelto": .0135}[EST] * rng.uniform(.85, 1.2)
    lado = norma(np.cross(peina, n)); o0 = p + n * (max(.004, float(gg[i])) - .0075) - peina * .006; i0 = len(vm); tono = float(np.clip(canas(p) + rng.normal() * .05, .02, .98)); ladeo = lado * rng.normal() * .004
    for t, an_ in ((0, .8), (.45, 1.0), (.8, .55)):
        c0 = o0 + peina * largo * t + n * largo * alza * t ** .8 + ladeo * t * t
        for q in (c0 - lado * ancho * an_, c0 + n * ancho * .62 * an_, c0 + lado * ancho * an_, c0 - n * ancho * .5 * an_): vm.append(q); um.append((tono, .30 + .4 * t))
    vm.append(o0 + peina * largo * 1.08 + n * largo * alza * 1.0 + ladeo * 1.4); um.append((tono, .80))
    for r_ in (0, 4):
        for q in range(4): cm.append((i0 + r_ + q, i0 + r_ + (q + 1) % 4, i0 + r_ + 4 + (q + 1) % 4, i0 + r_ + 4 + q))
    for q in range(4): cm.append((i0 + 8 + q, i0 + 8 + (q + 1) % 4, i0 + 12))
pelos = []
if vm: um = np.array(um); pelos.append(malla("mechones", vm, cm, en(Z_PELO, um[:, 0], um[:, 1]), {"Head": 1.0})); hacia_fuera(pelos[-1])

# ------------------------------------------------------------------ piezas sueltas: tubos, barba, coleta, gafas...
def tubo(nombre, pts, rad, uv, pesos, seg=8, cierra=False, aplasta=1.0, tapas=True):
    """tubo por una línea de puntos; uv: color liso (u, v) o función(i 0..1, a 0..1)"""
    pts = np.array(pts, float); n = len(pts); rad = np.broadcast_to(np.array(rad, float), (n,)).copy(); ta = norma(np.gradient(pts, axis=0))
    if cierra: ta = norma(np.roll(pts, -1, 0) - np.roll(pts, 1, 0))
    ref = np.array([0, 0, 1.0]) if abs(ta[0][2]) < .8 else np.array([0, 1.0, 0]); e1 = norma(np.cross(ta[0], ref)); E = []
    for t in ta: e1 = norma(e1 - t * (e1 @ t)); E.append(e1)
    E = np.array(E); G = np.cross(ta, E); aa = np.linspace(0, 2 * math.pi, seg + 1); V = np.stack([pts + rad[:, None] * (math.cos(a) * E + aplasta * math.sin(a) * G) for a in aa])
    if cierra: V = np.concatenate([V, V[:, :1]], 1); n += 1
    elif tapas: V[:, 0] = pts[0]; V[:, -1] = pts[-1]
    A, I = np.meshgrid(aa / (2 * math.pi), np.linspace(0, 1, n), indexing='ij'); q = V.reshape(-1, 3)
    UV = uv(I, A).reshape(-1, 2) if callable(uv) else np.tile(uv, (len(q), 1)); W = pesos(q) if callable(pesos) else pesos
    o = malla(nombre, q, rejilla(seg + 1, n), UV, W); hacia_fuera(o); return o
def curva(puntos, n):
    """curva suave (Catmull-Rom) por los puntos"""
    p = np.array(puntos, float); p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); out = []
    for t in np.linspace(0, len(p) - 3 - 1e-6, n):
        i = int(t); f = t - i; a, b, c, d = p[i:i + 4]; out.append(.5 * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f ** 3))
    return np.array(out)
def pega(p, f, m):
    p = np.array(p, float)
    for _ in range(14): p += normal(f, p) * (m - f(p))[:, None] * .8
    return p
def fuera_de(p, f, m):
    """empuja los puntos hasta quedar a la distancia m de la superficie"""
    p = np.array(p, float)
    for _ in range(12):
        d = f(p); k = d < m
        if not k.any(): break
        p[k] += normal(f, p[k]) * (m - d[k])[:, None]
    return p
if FIC["barba"] == "llena":
    U2, V2 = np.meshgrid(np.linspace(.16, .84, 101), np.linspace(.02, .72, 81), indexing='ij'); pb = rayo(cabeza, direccion(U2, V2)); nb = normal(cabeza, pb); zo = zona_barba(pb, .008); f2 = rejilla(101, 81)
    baja = paso(-pb[..., 2], -1.63, -1.55); g2 = -.005 + zo * (.0125 + .010 * baja + (.0022 + .0018 * baja) * ruido(pb * np.array([1, 1, .45]), 130, 43)); hb = pb + nb * g2[..., None]
    can = np.clip(.05 + .55 * np.exp(-((np.abs(pb[..., 0]) - .030) / .020) ** 2) * baja, 0, 1)
    fb = f2[(zo > .02).reshape(-1)[f2].any(1)]; o = malla("barba", hb.reshape(-1, 3), fb, en(Z_PELO, can, .2 + .6 * V2).reshape(-1, 2), {"Head": 1.0})
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[x for x in bm.verts if not x.link_faces], context='VERTS'); bm.to_mesh(o.data); bm.free(); pelos.append(o)
    la_ = np.hypot(pb[..., 0] / .0445, (pb[..., 2] - 1.6275) / .0165); cand = np.nonzero(((zo > .75) & (la_ > 1.75) & (pb[..., 2] < 1.70)).reshape(-1))[0]; rng.shuffle(cand); pl, nl, sit = pb.reshape(-1, 3), nb.reshape(-1, 3), []
    for i in cand:
        if all(np.linalg.norm(pl[i] - pl[j]) > .0105 for j in sit): sit.append(i)
    for i in sit:
        p, n = hb.reshape(-1, 3)[i], nl[i]; d = np.array([.35 * np.sign(p[0]) * (p[2] > 1.645) + rng.normal() * .18, -.1, -1.0]); d = norma(d - n * (d @ n)); L = .021 * rng.uniform(.8, 1.3)
        c0 = float(np.clip(can.reshape(-1)[i] + rng.normal() * .06, .02, .98)); pelos.append(tubo("pelillo", [p - n * .004, p + d * L * .5 + n * .0010, p + d * L * 1.05 - n * .0022], [.0045, .0062, .001], lambda I, A, c0=c0: en(Z_PELO, c0 + 0 * I, .3 + .4 * I), {"Head": 1.0}, 5))
if FIC.get("coleta"):
    nudo = np.array([0, float(-frente(lambda p: cabeza(p * np.array([1, -1, 1])), 0, 1.745)) + .012, 1.745])
    # tres huesos propios para que la coleta se mueva (los balancea CuerpoJugador)
    bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='EDIT'); eb = rig.data.edit_bones; padre = eb[HUESO + "Head"]
    eje = curva([nudo, nudo + (0, .045, .004), nudo + (0, .078, -.070), nudo + (0, .080, -.190), nudo + (0, .070, -.330), nudo + (0, .080, -.430)], 40)
    cor = [eje[2], eje[13], eje[25], eje[39]]
    for i in range(3): b = eb.new(f"{HUESO}Coleta{i+1}"); b.head, b.tail = cor[i], cor[i + 1]; b.parent = padre; padre = b
    bpy.ops.object.mode_set(mode='OBJECT')
    def pc_(q):
        t = np.array([np.argmin(np.linalg.norm(eje - x, axis=1)) for x in q]) / 39; h = paso(-t, -.12, -.02); w3 = paso(t, .52, .74); w2 = paso(t, .22, .44) * (1 - w3); return {"Head": h, "Coleta1": (1 - h) * (1 - w2 - w3), "Coleta2": w2 * (1 - h), "Coleta3": w3 * (1 - h)}
    to_ = np.linspace(0, 1, 40); gr = .012 + .046 * paso(to_, .03, .30) * (1 - .80 * paso(to_, .55, 1.0))
    pelos.append(tubo("coleta", eje, gr * .86, lambda I, A: en(Z_PELO, np.clip(.55 - .45 * I + .2 * np.sin(A * 40), .02, .98), .2 + .6 * I), pc_, 12))
    for i in range(30):
        a0 = i * 2.39996; vu = rng.uniform(1.2, 2.4) * rng.choice([-1, 1]); f0 = rng.uniform(0, 6.28); r0_ = rng.uniform(.62, 1.0); t0, t1 = rng.uniform(0, .10), rng.uniform(.82, 1.0); tt = np.linspace(t0, t1, 26); ix = tt * 39; pts = np.stack([np.interp(ix, np.arange(40), eje[:, k]) for k in range(3)], -1); g_ = np.interp(ix, np.arange(40), gr)
        an_ = a0 + .5 * np.sin(vu * 3 * tt + f0); on = .010 * np.sin(tt * 26 + f0) * paso(tt, .15, .4); pts = pts + np.stack([np.cos(an_), np.sin(an_) * .85, 0 * tt], -1) * (g_ * r0_ + on)[:, None] + np.stack([on * .7 * np.cos(f0 + tt * 26), 0 * tt, 0 * tt], -1); c0 = rng.uniform(-.12, .3)
        pelos.append(tubo("rizo", pts, .0125 * paso(tt, t0 - .02, t0 + .15) * (1 - .92 * paso(tt, t1 - .22, t1)) + .0008, lambda I, A, c0=c0: en(Z_PELO, np.clip(.62 + c0 - .5 * I, .02, .98), .15 + .7 * A), pc_, 6))
    ga = np.linspace(0, 2 * math.pi, 15)[:-1]; pelos.append(tubo("goma", [nudo + (.022 * math.cos(x), .034, .002 + .022 * math.sin(x)) for x in ga], .0075, color((.05, .05, .055)), {"Head": 1.0}, 7, True))
extras = []
if FIC.get("gafas"):
    cg = color(FIC["gafas"]); yg = OJO[1] - OR - .013; se = lambda t, e=3.4: (np.sign(np.cos(t)) * abs(np.cos(t)) ** (2 / e), np.sign(np.sin(t)) * abs(np.sin(t)) ** (2 / e))
    for s in (-1, 1):
        ar = []
        for t in np.linspace(0, 2 * math.pi, 41)[:-1]:
            cx, cz = se(t); X0 = .0655 + .0465 * cx * (1 - .05 * (cz < 0)); ar.append((s * X0, yg + 1.5 * max(0, X0 - .06) ** 2 * 4, 1.7485 + .0315 * cz))
        extras.append(tubo("montura", ar, .0040, cg, {"Head": 1.0}, 7, True))
        pa = fuera_de(curva([(s * .112, yg + .016, 1.763), (s * .132, yg + .045, 1.765), (s * .150, -.055, 1.762), (s * .158, .015, 1.758), (s * .157, .055, 1.742), (s * .150, .078, 1.712)], 22), cabeza, .006); extras.append(tubo("patilla", pa, .0038, cg, {"Head": 1.0}, 7))
    extras.append(tubo("puente", curva([(-.021, yg, 1.757), (0, yg - .004, 1.763), (.021, yg, 1.757)], 9), .0040, cg, {"Head": 1.0}, 7))
if FIC.get("pendiente"): extras.append(tubo("aro", [(.1555 * AC + .012 + .008 * 0, .022 + .0085 * math.cos(x), 1.672 + .0085 * math.sin(x)) for x in np.linspace(0, 2 * math.pi, 13)[:-1]], .0020, color((.80, .78, .72)), {"Head": 1.0}, 6, True))
if FIC.get("cascos"):
    cn = color((.045, .045, .05)); pa = curva([(-.150, -.020, 1.724), (-.150, -.004, 1.765), (-.150, .035, 1.790), (-.150, .080, 1.765), (-.120, .150, 1.715), (0, .200, 1.690), (.120, .150, 1.715), (.150, .080, 1.765), (.150, .035, 1.790), (.150, -.004, 1.765), (.150, -.020, 1.724)], 70)
    extras.append(tubo("diadema", pega(pa, cabeza, .024 - .006 * paso(-pa[:, 1], -.02, .0)), .0058, cn, {"Head": 1.0}, 7))
    for s in (-1, 1): q = fuera_de([(s * .150, -.018, 1.722)], cabeza, .010)[0]; extras.append(tubo("auricular", [q + (0, .004, .018), q, q + (0, -.004, -.018)], [.0125, .0150, .0125], cn, {"Head": 1.0}, 9))
h, w = tam(Z_PELO); X, Y = np.meshgrid(np.linspace(0, 1, w), np.linspace(0, 1, h)); q = np.stack([X, Y * .06], -1)
kc = paso(X, .05, .95)[..., None]; atlas[zona(Z_PELO)] = (np.array(FIC["col"][0]) * (1 - kc) + np.array(FIC["col"][1]) * kc) * (1 + .20 * ruido(q, 90, 11) + .16 * ruido(q, 260, 12) + .30 * (Y - .5))[..., None]

# ------------------------------------------------------------------ cuerpo de Albert: manos, camiseta, pantalón y zapatillas
alb = {n: bpy.data.objects["Albert_" + n] for n in ("Cuerpo", "Pelo", "Camiseta", "Pantalon", "Zapatos")}
cuerpo = alb["Cuerpo"]; co = np.array([x.co for x in cuerpo.data.vertices])
# grosor real del antebrazo, para que la manga lo cubra
def radio(p0, p1, t):
    d = p1 - p0; L = np.linalg.norm(d); d = d / L; q = co - p0; s = q @ d; r = np.linalg.norm(q - s[:, None] * d, axis=1); m = (abs(s - t * L) < .02) & (r < .11)
    return np.percentile(r[m], 92) if m.sum() > 4 else .05
mangas = []
SUD = FIC["ropa"] == "sudadera"
for lado, s in (("Left", 1), ("Right", -1)) if SUD else ():
    A0, A1, A2 = B[lado + "Arm"][0], B[lado + "ForeArm"][0], B[lado + "Hand"][0]
    ej, rad, w_ = [], [], []
    for t in np.linspace(.80, 1, 4)[:-1]: ej.append(A0 + (A1 - A0) * t); rad.append(radio(A0, A1, t) * (.72 + 1.2 * (t - .8))); w_.append(paso(t, .80, 1.12))
    for t in np.linspace(0, .46, 10): ej.append(A1 + (A2 - A1) * t); rad.append(radio(A1, A2, t)); w_.append(paso(t, -.30, .22))
    ej, rad = np.array(ej), np.array(rad); rad = np.convolve(np.pad(rad, 1, mode='edge'), [.25, .5, .25], 'valid') + .021 - .07 * (1 - FINO) + .004 * np.sin(np.arange(len(rad)) * 2.4)
    ej = np.vstack([ej, ej[-1], ej[-1] - (A2 - A1) * .06]); rad = np.append(rad, [rad[-1] - .010, rad[-1] - .018]); w_ += [1, 1]; rad[-3] += .003; rad[-4] += .003
    n = len(ej); ta = norma(np.gradient(ej, axis=0)); ta[-1] = ta[-2] = ta[-3]; seg = 17; V = np.zeros((seg, n, 3)); aa = np.linspace(0, 2 * math.pi, seg)
    for i in range(n):
        e1 = norma(np.cross(ta[i], (0, 1, 0))); e2 = np.cross(ta[i], e1); arr = .0035 * np.sin(i * 2.1 + 2 * aa) * (i < n - 5)
        V[:, i] = ej[i] + (rad[i] + arr)[:, None] * (np.cos(aa)[:, None] * e1 + np.sin(aa)[:, None] * e2)
    wf = np.broadcast_to(np.array(w_), (seg, n)); U, W = np.meshgrid(np.linspace(0, 1, seg), np.linspace(0, 1, n), indexing='ij')
    o = malla("manga", V.reshape(-1, 3), rejilla(seg, n), en(Z_MANGA, U, W).reshape(-1, 2), {lado + "ForeArm": wf.ravel(), lado + "Arm": (1 - wf).ravel()}); hacia_fuera(o); mangas.append(o)
h, w = tam(Z_MANGA); X, Y = np.meshgrid(np.linspace(0, 1, w), np.linspace(0, 1, h)); q = np.stack([X * .5, Y], -1)
atlas[zona(Z_MANGA)] = np.array(FIC["tela"]) * (1 + .16 * ruido(q, 34, 21) + .05 * ruido(q, 900, 22) - .30 * paso(Y, .86, .885) * (1 - paso(Y, .885, .91)))[..., None]

# manos: lo que queda del cuerpo por debajo de la muñeca
ids = {cuerpo.vertex_groups[HUESO + n].index for n in [l + x for l in ("Left", "Right") for x in ("Arm", "ForeArm", "Hand")] if HUESO + n in cuerpo.vertex_groups} | {g.index for g in cuerpo.vertex_groups if "Hand" in g.name}
de_brazo = np.array([sum(g.weight for g in x.groups if g.group in ids) for x in cuerpo.data.vertices])
bm = bmesh.new(); bm.from_mesh(cuerpo.data); bm.verts.ensure_lookup_table()
lim = {s: ((B[l + "ForeArm"][0] * .72 + B[l + "Hand"][0] * .28) if SUD else (B[l + "ForeArm"][0] * .67 + B[l + "Hand"][0] * .33))[2] for l, s in (("Left", 1), ("Right", -1))}
bmesh.ops.delete(bm, geom=[x for x in bm.faces if not (min(de_brazo[v.index] for v in x.verts) > .55 and x.calc_center_median().z < lim[1 if x.calc_center_median().x > 0 else -1] and x.material_index == 0)], context='FACES')
visto = set()
for v0 in list(bm.verts):
    if v0 in visto: continue
    isla, pila = [], [v0]; visto.add(v0)
    while pila:
        a_ = pila.pop(); isla.append(a_)
        for e_ in a_.link_edges:
            b_ = e_.other_vert(a_)
            if b_ not in visto: visto.add(b_); pila.append(b_)
    if len(isla) < 60:
        for x in isla: bm.verts.remove(x)
bm.to_mesh(cuerpo.data); bm.free()
def verts(o): return np.array([x.co for x in o.data.vertices])
def pon(o, p): o.data.vertices.foreach_set("co", p.astype(np.float32).ravel()); o.data.update()
def peso(o, nombres):
    ids = {o.vertex_groups[HUESO + n].index for n in nombres if HUESO + n in o.vertex_groups}
    return np.array([sum(g.weight for g in x.groups if g.group in ids) for x in o.data.vertices])
def suaviza(o, a, veces=2):
    e = np.array([x.vertices for x in o.data.edges]); a = a.copy()
    for _ in range(veces):
        s = a.copy() * 1.0; n = np.ones(len(a)); np.add.at(s, e[:, 0], a[e[:, 1]]); np.add.at(s, e[:, 1], a[e[:, 0]]); np.add.at(n, e[:, 0], 1); np.add.at(n, e[:, 1], 1); a = s / (n[:, None] if a.ndim > 1 else n)
    return a

if FINO < 1:   # antebrazos más finos, sin tocar la muñeca ni la mano
    p = verts(cuerpo)
    for lado, s in (("Left", 1), ("Right", -1)):
        a_, b_ = B[lado + "ForeArm"][0], B[lado + "Hand"][0]; L_ = np.linalg.norm(b_ - a_); e = (b_ - a_) / L_; t = (p - a_) @ e; eje_ = a_ + t[:, None] * e
        k = (p[:, 0] * s > 0) * (1 - paso(t / L_, .55, .88)) * .8 * (1 - FINO); p = p - (p - eje_) * k[:, None]
    pon(cuerpo, p)

def alisa_bordes(o, veces):
    """Los cortes de la ropa venían dentados: se alisan siguiendo el propio borde."""
    p = verts(o); n = {}
    for e in o.data.edges: n[tuple(sorted(e.vertices))] = 0
    for f in o.data.polygons:
        for k in f.edge_keys: n[tuple(sorted(k))] += 1
    e = np.array([k for k, x in n.items() if x == 1]); b = np.unique(e)
    for _ in range(veces):
        s = np.zeros_like(p); m = np.zeros(len(p)); np.add.at(s, e[:, 0], p[e[:, 1]]); np.add.at(s, e[:, 1], p[e[:, 0]]); np.add.at(m, e[:, 0], 1); np.add.at(m, e[:, 1], 1)
        p[b] = .4 * p[b] + .6 * s[b] / m[b][:, None]
    q = suaviza(o, p, 3); cerca = np.zeros(len(p)); cerca[b] = 1; cerca = np.clip(suaviza(o, cerca, 4) * 3, 0, 1); cerca[b] = 0
    pon(o, p + (q - p) * cerca[:, None]); return b
# camiseta ancha, hecha entera aquí: un tronco y dos mangas sueltas que giran en el hombro. (La de Albert lleva las
# mangas pegadas al costado: al levantar los brazos se estiraba como un ala de murciélago.)
_an = np.array([[.735, .250, -.172, .222], [.80, .252, -.185, .228], [.95, .248, -.190, .228], [1.10, .248, -.188, .232], [1.22, .250, -.176, .238], [1.32, .252, -.155, .240], [1.39, .250, -.128, .232],
                [1.435, .254, -.104, .220], [1.468, .240, -.088, .206], [1.498, .182, -.077, .192], [1.532, .112, -.066, .172]])
NZ, EXP = 30, 2.4; _z = np.linspace(_an[0, 0], _an[-1, 0], NZ); AR = np.stack([np.interp(_z, _an[:, 0], _an[:, k]) for k in (1, 2, 3)], -1); kt = 1 - (1 - FIC["tronco"] * FINO) * paso(-_z, -1.47, -1.38); AR[:, 0] *= kt; AR[:, 1:] = AR[:, 1:] * (.4 + .6 * kt)[:, None] + (.010 * (FIC["ropa"] == "sudadera") * np.array([-1, 1]))[None]
for _ in range(3): AR[1:-1] = (AR[:-2] + 2 * AR[1:-1] + AR[2:]) / 4
def anillo(z): return [np.interp(z, _z, AR[:, k]) for k in range(3)]
def pesos_tronco(p):
    x, z = np.abs(p[..., 0]), p[..., 2]; s2 = paso(z, 1.02, 1.16); s1 = paso(z, .86, 1.0) * (1 - s2); s0 = paso(z, .76, .88) * (1 - s2 - s1); h = 1 - s2 - s1 - s0
    ho = .5 * paso(x, .10, .22) * paso(z, 1.34, 1.42) * s2; cu = .3 * paso(z, 1.49, 1.53) * s2; s2 = s2 - ho - cu
    return {"Hips": h.ravel(), "Spine": s0.ravel(), "Spine1": s1.ravel(), "Spine2": s2.ravel(), "Neck": cu.ravel(), "LeftShoulder": (ho * (p[..., 0] > 0)).ravel(), "RightShoulder": (ho * (p[..., 0] <= 0)).ravel()}
def tronco(ang, z, mete=0.0):
    a_, yf, yb = anillo(z); pot = lambda t: np.sign(t) * np.abs(t) ** (2 / EXP); pl = 1 + .012 * np.sin(5 * ang + 14 * z) * paso(-z, -1.05, -.80)
    sx, cy = pot(np.sin(ang)), -pot(np.cos(ang)); q = np.stack([(a_ - mete) * pl * sx, (yf + yb) / 2 + ((yb - yf) / 2 - mete) * pl * cy, z + 0 * ang], -1)
    q[..., 2] -= .030 * paso(z, 1.44, 1.532) * paso(-cy, -.2, 1.0) - .010 * np.sin(3 * ang + 1) * paso(-z, -.80, -.735); return q
A_, Z_ = np.meshgrid(np.linspace(0, 2 * math.pi, 41), np.concatenate([[.765, .737], _z]), indexing='ij'); M_ = np.zeros_like(Z_); M_[:, 0], M_[:, 1] = .016, .012
q = tronco(A_, Z_, M_); telas = [malla("tronco", q.reshape(-1, 3), rejilla(41, NZ + 2), en(Z_CAMI, A_ / 6.2832, (Z_ - .73) / .81).reshape(-1, 2), pesos_tronco(q))]; hacia_fuera(telas[0])
# cordón del cuello
aa, bb = np.meshgrid(np.linspace(0, 2 * math.pi, 41), np.linspace(0, 2 * math.pi, 9), indexing='ij'); ce = tronco(aa, np.full_like(aa, 1.532)); ra = np.stack([np.sin(aa), -np.cos(aa), 0 * aa], -1)
q = ce + ra * (.0080 * np.cos(bb) - .006 * np.sin(bb))[..., None] + np.array([0, 0, 1]) * (.0130 * np.sin(bb))[..., None]
telas.append(malla("cuellocam", q.reshape(-1, 3), rejilla(41, 9), en(Z_CAMI, aa / 6.2832, .97 + 0 * aa).reshape(-1, 2), {"Spine2": .7, "Neck": .3})); hacia_fuera(telas[-1])
for lado, s in (("Left", 1), ("Right", -1)):
    A0, A1 = B[lado + "Arm"][0], B[lado + "ForeArm"][0]; L_ = np.linalg.norm(A1 - A0); e = (A1 - A0) / L_; e1 = norma(np.cross(e, (0, 1, 0))); e2 = np.cross(e, e1)
    ft = [(-.024 * math.cos(f_), .062 * math.sin(f_)) for f_ in np.linspace(.12, math.pi / 2, 7)] + ([(t_ * L_, .062 + .018 * paso(t_, 0, .32) + (.010 if SUD else .018) * paso(t_, -.05, .60)) for t_ in np.linspace(.10, .97 if SUD else .72, 9)] + ([(.985 * L_, .086), (.96 * L_, .076), (.86 * L_, .072)] if SUD else [(.735 * L_, .0965), (.72 * L_, .089), (.62 * L_, .083)]))
    aa, ii = np.meshgrid(np.linspace(0, 2 * math.pi, 25), np.arange(len(ft)), indexing='ij'); d_, r_ = np.array(ft)[ii][..., 0], np.array(ft)[ii][..., 1]
    r_ = r_ * (1 - .75 * (1 - FINO) * paso(d_, -.01, .10))
    r_ = r_ + .0035 * np.sin(3 * aa + 26 * d_) * paso(d_, .06, .15) * (ii < 15); d_ = d_ + .006 * np.sin(2 * aa + s) * (ii >= 13)
    q = A0 + d_[..., None] * e + r_[..., None] * (np.cos(aa)[..., None] * e1 + np.sin(aa)[..., None] * e2)
    telas.append(malla("mangacorta", q.reshape(-1, 3), rejilla(25, len(ft)), en(Z_CAMI, aa / 6.2832, .2 + .6 * ii / len(ft)).reshape(-1, 2), {lado + "Arm": 1.0})); hacia_fuera(telas[-1])
    if SUD:   # el codo de la sudadera acompaña al antebrazo
        gf = telas[-1].vertex_groups.new(name=HUESO + lado + "ForeArm"); ga = telas[-1].vertex_groups[HUESO + lado + "Arm"]; wf = (.5 * paso(d_ / L_, .72, 1.0)).ravel()
        for i in np.nonzero(wf > .003)[0]: gf.add([int(i)], float(wf[i]), "REPLACE"); ga.add([int(i)], float(1 - wf[i]), "REPLACE")
h, w = tam(Z_CAMI); X, Y = np.meshgrid(np.linspace(0, 1, w), np.linspace(0, 1, h)); q = np.stack([X, Y], -1)
def frente_tela(X_, Z_, sep=.0035):
    a_, yf, yb = anillo(Z_); return np.stack([X_, (yf + yb) / 2 - (yb - yf) / 2 * (1 - np.abs(X_ / a_) ** EXP) ** (1 / EXP) - sep, Z_], -1)
if SUD:
    # capucha caída: un rollo alrededor del cuello que por detrás cuelga en bolsa
    A1_, A2_ = np.meshgrid(np.linspace(0, 2 * math.pi, 49), np.linspace(0, 2 * math.pi, 17), indexing='ij'); at = .5 - .5 * np.cos(A1_ - math.pi) ; at = np.where(True, .5 - .5 * np.cos(A1_), at); ce = tronco(A1_, np.full_like(A1_, 1.515)); ra = np.stack([np.sin(A1_), -np.cos(A1_), 0 * A1_], -1)
    an1 = .022 + .030 * at ** 1.5; al1 = .026 + .062 * at ** 2; ba = .004 - .052 * at ** 2; q = ce + ra * (.006 + .026 * at + an1 * np.cos(A2_))[..., None] + np.array([0, 0, 1]) * (ba + al1 * np.sin(A2_) + .006 * np.sin(5 * A1_ + 2 * A2_) * at)[..., None]
    q[..., 2] -= .020 * (1 - at) ** 6 * (np.cos(A2_) > -.2); telas.append(malla("capucha", q.reshape(-1, 3), rejilla(49, 17), en(Z_CAMI, A1_ / 6.2832, .5 + .3 * np.sin(A2_)).reshape(-1, 2), {"Spine2": .85, "Neck": .15})); hacia_fuera(telas[-1])
    # bolsillo de canguro
    I, J = np.meshgrid(np.linspace(-1, 1, 21), np.linspace(0, 1, 11), indexing='ij'); an_b = .145 - .045 * paso(J, .35, 1); bor = np.minimum(1, 6 * np.minimum(1 - np.abs(I), np.minimum(J, 1 - J)))
    telas.append(malla("bolsillo", frente_tela(I * an_b, .845 + .165 * J, -.003 + .010 * bor ** .5).reshape(-1, 3), rejilla(21, 11), en(Z_CAMI, .5 + .3 * I, .15 + .2 * J).reshape(-1, 2), pesos_tronco(frente_tela(I * an_b, .845 + .165 * J)))); telas[-1].data.flip_normals() if sum(x.normal.y for x in telas[-1].data.polygons) > 0 else None
    cc = color((.80, .80, .78) if FIC.get("cremallera") else (.12, .12, .125))
    for s in (-1, 1): pts = curva([(s * .050, 0, 1.485), (s * .056, 0, 1.44), (s * .058, 0, 1.37), (s * (.060 + .006 * s), 0, 1.315)], 12); y0 = frente_tela(pts[:, 0], pts[:, 2], .0075); y0[:3, 1] -= [.020, .013, .006]; extras.append(tubo("cordon", y0, [.0036] * 10 + [.0052, .0052], cc, pesos_tronco, 6))
    if FIC.get("cremallera"):
        I, J = np.meshgrid(np.linspace(-1, 1, 3), np.linspace(0, 1, 34), indexing='ij'); q = frente_tela(I * .0065, .745 + .755 * J, .0042); q[..., 1] -= .0030 * (I == 0); q[..., 1] -= .012 * paso(J, .93, 1)
        o = malla("cremallera", q.reshape(-1, 3), rejilla(3, 34), np.tile(color((.60, .61, .63)), (q.size // 3, 1)), pesos_tronco(q)); o.data.flip_normals() if sum(x.normal.y for x in o.data.polygons) > 0 else None; extras.append(o)
        q = frente_tela(np.zeros(3), np.array([1.475, 1.455, 1.432]), .0100); extras.append(tubo("tirador", q, [.004, .0055, .004], color((.60, .61, .63)), pesos_tronco, 6))
def contorno(pv, lado, t, n=25):
    a_, b_ = B[lado + "ForeArm"][0], B[lado + "Hand"][0]; e = norma(b_ - a_); e1 = norma(np.cross(e, (0, 1, 0))); e2 = np.cross(e, e1); L_ = np.linalg.norm(b_ - a_); d = pv - a_; k = (np.abs(d @ e - t * L_) < .016) & (np.linalg.norm(d - (d @ e)[:, None] * e, axis=1) < .09)
    c0 = pv[k].mean(0); d = pv[k] - c0; an_ = np.arctan2(d @ e2, d @ e1); ro = np.hypot(d @ e1, d @ e2); aa = np.linspace(-math.pi, math.pi, n)[:-1]
    rr = np.array([np.max(ro[np.abs((an_ - a + math.pi) % (2 * math.pi) - math.pi) < .4], initial=.02) for a in aa]); return c0, e1, e2, aa, (np.roll(rr, 1) + rr + np.roll(rr, -1)) / 3
codos = []
if not SUD:
    for lado in ("Left", "Right"):
        A0, A1, A2 = B[lado + "Arm"][0], B[lado + "ForeArm"][0], B[lado + "Hand"][0]; pv = verts(cuerpo); an2 = []; w_ = []; u1 = norma(A1 - A0)
        c1, e1, e2, aa, r1 = contorno(pv, lado, .39); c2, _, _, _, r2 = contorno(pv, lado, .47); rm = float(r1.mean()); f1 = norma(np.cross(u1, (0, 1, 0))); f2 = np.cross(u1, f1)
        for t in (.50, .62, .74, .86): an2.append((A0 + (A1 - A0) * t, f1, f2, np.full(24, rm * (1.10 - .12 * t)))); w_.append(paso(t, .80, 1.15))
        for t, k in ((0, 0), (.10, .30), (.22, .7)): an2.append(((A1 + (A2 - A1) * t) * (1 - k) + (c1 + (A1 - A2) * (.39 - t)) * k, e1, e2, rm * 1.04 * (1 - k) + r1 * k)); w_.append(paso(t, -.18, .16))
        an2.append((c1, e1, e2, r1 + .0022)); w_.append(1); an2.append((c2, e1, e2, r2 - .004)); w_.append(1)
        V = np.stack([c + x[:, None] * (np.cos(aa)[:, None] * a + np.sin(aa)[:, None] * b) for c, a, b, x in an2], 1); V = np.concatenate([V, V[:1]]); wf = np.broadcast_to(np.array(w_, float), V.shape[:2])
        o = malla("codo", V.reshape(-1, 3), rejilla(25, len(an2)), np.tile(color(tuple(PIEL * np.array([.98, .95, .94]))), (V.shape[0] * V.shape[1], 1)), {lado + "ForeArm": wf.ravel(), lado + "Arm": (1 - wf).ravel()}); hacia_fuera(o); codos.append(o)
if FIC.get("cuello"):
    aa = np.linspace(0, 2 * math.pi, 33)[:-1]; ce = tronco(aa, np.full_like(aa, 1.532), .012); ce[:, 2] += .016; extras.append(tubo("cuello camiseta", ce, .0105, color(FIC["cuello"]), {"Spine2": .6, "Neck": .4}, 8, True))
if FIC.get("panuelo"):
    cp, cp2 = color(FIC["panuelo"]), color(tuple(x * .72 for x in FIC["panuelo"]))
    for k, (zz, rr, gg) in enumerate(((1.522, .118, .021), (1.545, .108, .018), (1.565, .098, .013))):
        aa = np.linspace(0, 2 * math.pi, 45)[:-1]; ro = rr + .005 * np.sin(5 * aa + k * 2) + .003 * np.sin(11 * aa + k); pts = np.stack([ro * np.sin(aa), .046 - ro * 1.0 * np.cos(aa), zz + .006 * np.sin(3 * aa + k * 1.7) - .014 * (np.cos(aa) > 0) * np.cos(aa)], -1)
        extras.append(tubo("panuelo", pts, gg + .003 * np.sin(7 * aa + k), cp if k != 1 else cp2, {"Spine2": .55 - .15 * k, "Neck": .45 + .15 * k}, 9, True))
    for s in (-1, 1): extras.append(tubo("punta", [(s * .006, -.086, 1.512), (s * .022, -.104, 1.490), (s * .036, -.112, 1.462), (s * .044, -.114, 1.440)], [.010, .017, .015, .003], cp, {"Spine2": .8, "Neck": .2}, 8, aplasta=.5))
    extras.append(tubo("nudo", [(0, -.080, 1.534), (0, -.092, 1.518), (0, -.092, 1.500)], [.012, .019, .012], cp2, {"Spine2": .7, "Neck": .3}, 8))
def pulsera(lado, t, g_, col, alto=2.0, mas=.001):
    """aro ajustado al contorno real de la muñeca"""
    c0, e1, e2, aa, rr = contorno(verts(cuerpo), lado, t); rr = rr + mas
    return tubo("pulsera", [c0 + x * (math.cos(a) * e1 + math.sin(a) * e2) for a, x in zip(aa, rr)], g_, col, {lado + "ForeArm": 1.0}, 8, True, aplasta=alto), c0, e1, float(rr[0 if e1[0] * (1 if lado == "Left" else -1) < 0 else 12])
if FIC.get("reloj"):
    cn = color((.05, .05, .055)); o, c0, e1, r_ = pulsera("Right", .90, .0045, cn, 2.2); extras.append(o); f_ = e1 * (-1 if e1[0] > 0 else 1)
    q = c0 + f_ * (r_ + .004); extras.append(tubo("esfera", [q - f_ * .006, q, q + f_ * .006, q + f_ * .0065], [.017, .0185, .0175, .001], cn, {"RightForeArm": 1.0}, 14)); extras.append(tubo("cristal", [q + f_ * .0060, q + f_ * .0072, q + f_ * .0073], [.0135, .0135, .001], color((.20, .27, .32)), {"RightForeArm": 1.0}, 14))
if FIC.get("guantes"):
    for l in ("Left", "Right"): extras.append(pulsera(l, .93, .0055, color((.06, .06, .065)), 2.6)[0])
h, w = tam(Z_CAMI); X, Y = np.meshgrid(np.linspace(0, 1, w), np.linspace(0, 1, h)); q = np.stack([X, Y], -1)
atlas[zona(Z_CAMI)] = np.array(FIC["tela"]) * (1 - (.28 * paso(-Y, -.075, -.060) * (.6 + .4 * np.sin(X * 700)) * SUD))[..., None] * (1 + .09 * ruido(q, 16, 31) + .05 * ruido(q, 900, 32))[..., None]

# pantalón ancho y largo
pan = alb["Pantalon"]; alisa_bordes(pan, 30); p = verts(pan)
for s in (1, -1):
    m = p[:, 0] * s > 0; c0 = np.array([.128 * s, .055, 0]); q = p - c0; q[:, 2] = 0; k = m * paso(-p[:, 2], -.70, -.42) * FIC["panc"]; k = np.maximum(k, m * paso(-p[:, 2], -.42, -.24) * .013); p = p + k[:, None] * norma(q)
z = p[:, 2]; p[:, 2] = np.where(z < .45, FIC["bajo"] + (z - .17) * ((.45 - FIC["bajo"]) / .28), z); pon(pan, p * .6 + suaviza(pan, p, 1) * .4)
if FINO < 1:   # la cadera se estrecha hacia el centro y cada pierna hacia su eje; el bajo se queda igual para no pisar el zapato
    p = verts(pan); z = p[:, 2]; w = paso(z, .60, .78); f = 1 - (1 - FINO) * paso(z, .22, .45); cx = .128 * np.sign(p[:, 0]) * (1 - w); cy = .055 * (1 - w) + .02 * w
    p[:, 0] = cx + (p[:, 0] - cx) * f; p[:, 1] = cy + (p[:, 1] - cy) * (1 - .8 * (1 - f)); pon(pan, p)
if FIC["vuelta"]:
    p = verts(pan)
    for lado, s in (("Left", 1), ("Right", -1)):
        m = (p[:, 0] * s > 0) & (p[:, 2] < FIC["bajo"] + .06); c0 = p[m].mean(0); an_ = np.arctan2(p[m][:, 0] - c0[0], p[m][:, 1] - c0[1]); ro = np.hypot(p[m][:, 0] - c0[0], p[m][:, 1] - c0[1])
        aa = np.linspace(-math.pi, math.pi, 29)[:-1]; rr = np.array([np.max(ro[np.abs((an_ - a + math.pi) % (2 * math.pi) - math.pi) < .35], initial=.05) for a in aa]); rr = (np.roll(rr, 1) + 2 * rr + np.roll(rr, -1)) / 4 + .004
        extras.append(tubo("vuelta", np.stack([c0[0] + rr * np.sin(aa), c0[1] + rr * np.cos(aa), FIC["bajo"] + .022 + .003 * np.sin(3 * aa)], -1), .0095, color(FIC["vuelta"]), {lado + "Leg": 1.0}, 10, True, aplasta=2.5))

# ------------------------------------------------------------------ colores de lo aprovechado
img = bpy.data.images["Albert_Color"]; W0, H0 = img.size; px = np.empty(W0 * H0 * 4, np.float32); img.pixels.foreach_get(px); px = px.reshape(H0, W0, 4)[..., :3]
N = int(.62 * T); ix = (np.arange(N) + .5) / N; alb_px = px[(ix * H0).astype(int)][:, (ix * W0).astype(int)]
lum = alb_px @ np.array([.2126, .7152, .0722])
def raster(o):
    """Para cada píxel de la zona del cuerpo: posición 3D de la pieza que lo usa (NaN si ninguna)."""
    me = o.data; me.calc_loop_triangles(); uvl = me.uv_layers.active.data; P3 = verts(o); out = np.full((N, N, 3), np.nan, np.float32)
    for t in me.loop_triangles:
        uvt = np.array([uvl[i].uv for i in t.loops]) * N; a, b, c = uvt; x0, y0 = np.floor(uvt.min(0) - 2).astype(int); x1, y1 = np.ceil(uvt.max(0) + 2).astype(int)
        x0, y0 = max(0, x0), max(0, y0); x1, y1 = min(N, x1), min(N, y1); det = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if x1 <= x0 or y1 <= y0 or abs(det) < 1e-9: continue
        X, Y = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5); l1 = ((b[1] - c[1]) * (X - c[0]) + (c[0] - b[0]) * (Y - c[1])) / det; l2 = ((c[1] - a[1]) * (X - c[0]) + (a[0] - c[0]) * (Y - c[1])) / det; l3 = 1 - l1 - l2
        m = np.minimum(np.minimum(l1, l2), l3) > -.6 * 2 / math.sqrt(abs(det) + 1); vs = P3[list(t.vertices)]
        sub = out[y0:y1, x0:x1]; dentro = np.minimum(np.minimum(l1, l2), l3) >= 0; m &= dentro | np.isnan(sub[..., 0]); q = l1[..., None] * vs[0] + l2[..., None] * vs[1] + l3[..., None] * vs[2]; sub[m] = q[m]
    return out
zc = atlas[zona(Z_CUERPO)]; zc = zc[:N, :N]; zc[:] = FIC["tela"]
def crece(col, m, veces=5):
    col, m = col.copy(), m.copy()
    for _ in range(veces):
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            m2 = np.roll(m, (dy, dx), (0, 1)) & ~m; col[m2] = np.roll(col, (dy, dx), (0, 1))[m2]; m |= m2
    libre = m & ~ocupado; zc[libre] = col[libre]
ocupado = np.zeros((N, N), bool); capas = []
def rel(m, lo, hi, e): l = lum / max(1e-3, np.median(lum[m])); return np.clip(l, lo, hi) ** e
r = raster(cuerpo); m = ~np.isnan(r[..., 0]); med = np.median(alb_px[m], 0); cm_ = PIEL * np.array([.98, .95, .94]) * rel(m, .80, 1.2, .5)[..., None]
if FIC.get("guantes"):
    q = np.nan_to_num(r)
    for l, s in (("Left", 1), ("Right", -1)):
        h0 = B[l + "Hand"][0]; k1 = np.mean([B[f"{l}Hand{d}1"][0] for d in ("Index", "Middle", "Ring", "Pinky")], 0); e = norma(k1 - h0); L_ = (k1 - h0) @ e; t_ = (q - h0) @ e / L_; pu = np.linalg.norm(q - B[l + "HandThumb3"][0], axis=-1)
        k = (q[..., 0] * s > 0) * paso(t_, -.32, -.28) * paso(-t_, -1.30, -1.27) * paso(pu, .021, .024); cm_ = cm_ * (1 - k[..., None]) + np.array([.065, .065, .07]) * k[..., None] * (1 + .1 * ruido(q, 500, 61))[..., None]
capas.append((cm_ * m[..., None], m))
r = raster(pan); m = ~np.isnan(r[..., 0]); q = np.nan_to_num(r); c = (alb_px * m[..., None]) if FIC["pantalon"] is None else np.array(FIC["pantalon"]) * rel(m, .55, 1.7, 1.2)[..., None] * (1 + .10 * ruido(q, 500, 33))[..., None]
x, y, z = np.abs(q[..., 0]), q[..., 1], q[..., 2]; hilo = (np.sin(z * 520) > -.35)

if FIC["pantalon"] is not None:   # desgastado en muslos y rodillas, y costura lateral
    des = np.exp(-((z - .58) / .10) ** 2 - ((x - .11) / .06) ** 2) * (y < .04) + .7 * np.exp(-((z - .36) / .05) ** 2 - ((x - .11) / .05) ** 2) * (y < .04); c = c * (1 + .55 * des)[..., None]
    c[(np.abs(y - .040) < .0022) & (x > .15) & (z < .8)] *= .55
capas.append((c, m))
if FIC.get("cinta"):   # la cinta azul que le cuelga del bolsillo
    ci = color((.06, .23, .70)); me = pan.data; bv = BVHTree.FromPolygons([tuple(x) for x in verts(pan)], [tuple(f.vertices) for f in me.polygons])
    for d_ in (0, .022):
        pts = []
        for zz, ang_ in ((.80, .80), (.76, .72), (.70, .70), (.62, .70), (.56, .74)):
            di = Vector((math.sin(ang_ + d_ * 8), -math.cos(ang_ + d_ * 8), 0)); h_ = bv.ray_cast(Vector((.115, .03, zz)) + di * .4, -di); pts.append(np.array(h_[0] or Vector((.115, .03, zz)) + di * .1) + np.array(di) * .007)
        extras.append(tubo("cinta", curva(pts, 18), .0090, ci, {"LeftUpLeg": .7, "Hips": .3}, 6, aplasta=.28))
zap = alb["Zapatos"]; r = raster(zap); m = ~np.isnan(r[..., 0]); q = np.nan_to_num(r); z = q[..., 2]

if FIC["zapato"] is None: c = alb_px * m[..., None]
else:
    z1, z2, z3, z4 = (np.array(k_) for k_ in FIC["zapato"]); xa = np.abs(q[..., 0]); cxp = np.median(xa[m & (z > .05)]); y0, y1 = np.percentile(q[..., 1][m], [1, 99]); t_ = (q[..., 1] - y0) / (y1 - y0)
    c = z1 * rel(m, .75, 1.25, .5)[..., None] * (1 + .10 * ruido(q, 300, 71))[..., None]; k = (np.maximum(paso(-t_, -.20, -.18), paso(t_, .84, .86)) + ((np.abs(t_ - .52 - .9 * (z - .06)) < .035) & (np.abs(xa - cxp) > .028)))[..., None]; k = np.clip(k, 0, 1); c = c * (1 - k) + z2 * k
    cor = ((np.abs(xa - cxp) < .024) & (t_ > .24) & (t_ < .56) & (np.sin(t_ * 150) > .1) & (z > .06)); c[cor] = z3
    k = paso(-z, -.046, -.038)[..., None]; c = c * (1 - k) + z4 * (1 - .10 * paso(-z, -.012, -.004))[..., None] * k
capas.append((c, m))
for c, m in capas: zc[m] = c[m]; ocupado |= m
for c, m in capas: crece(c, m)
atlas[:N, :N] = zc
for o in (cuerpo, pan, zap):
    for l in o.data.uv_layers.active.data: l.uv = (l.uv[0] * .62, l.uv[1] * .62)

# el dibujo: una rejilla pegada al pecho, con los pesos de la tela que tiene debajo
estampas = []
def dibujo(cual, h, w):
    X, Y = np.meshgrid(np.linspace(0, 1, w), np.linspace(0, 1, h)); T_ = np.array(FIC["tela"]); c = np.ones((h, w, 3)) * T_; q = np.stack([X, Y], -1); r_ = np.random.default_rng(3)
    def pon_(col, k): c[:] = c + (np.array(col) - c) * np.clip(k, 0, 1)[..., None]
    if cual == "ola":
        X_ = X * 1.38; dentro = paso(.5 - np.maximum(np.abs(X - .5), np.abs(Y - .46) / .92), .035, .04) * 1.0; marco_ = paso(.5 - np.maximum(np.abs(X - .5), np.abs(Y - .46) / .92), .015, .02) * (1 - dentro); BL, AZ, AZ2 = (.93, .92, .87), (.10, .19, .36), (.22, .36, .55)
        a_, b_ = X_ - .62, Y - .50; rr_ = np.hypot(a_, b_ * 1.05); gr_ = np.arctan2(b_, a_); n_ = .012 * ruido(q, 60, 81) + .008 * ruido(q, 150, 82)
        cresta = (rr_ > .215 + n_) & (rr_ < .40 + .06 * np.sin(gr_ * 2) + n_) & ((gr_ > .55) | (gr_ < -1.9)); suelo_ = Y < .22 + .10 * np.sin(X_ * 5.2 + .6) + .05 * paso(X_, .9, 1.35) * 2 + n_; ola = (cresta | suelo_ | ((X_ < .30) & (Y < .55))) * dentro
        ray = np.sin((rr_ * 95) + 2 * ruido(q, 12, 83)); pon_(AZ, ola); pon_(AZ2, ola * (ray > .55)); pon_(BL, ola * (ray > .93))
        esp = (np.abs(rr_ - .215 - n_) < .022) & (gr_ > .45) & (gr_ < 2.6) | (np.abs(Y - (.22 + .10 * np.sin(X_ * 5.2 + .6) + .05 * paso(X_, .9, 1.35) * 2 + n_)) < .013); pon_(BL, esp * dentro)
        for k in range(46): t_ = r_.uniform(.45, 2.2); ro = .215 - abs(r_.normal()) * .045; pon_(BL, dentro * (np.hypot(X_ - .62 - ro * math.cos(t_), Y - .50 - ro * math.sin(t_)) < r_.uniform(.006, .013)))
        fu = (Y - .30 < .13 - 1.0 * np.abs(X_ - .80)) & (Y > .30); pon_(AZ2, fu * dentro); pon_(BL, fu * dentro * (Y > .375 + .012 * np.sin(X_ * 160))); pon_(BL, marco_)
        for k in range(9): pon_(BL, (np.abs(X - (.56 + k * .035)) < .010) * (np.abs(Y - .955) < (.012 if k % 3 else .004)))
    elif cual == "ciudad":
        c[:] = (.90, .90, .88); al_ = np.zeros(w); x_ = 0
        for capa_, (gris, a0, a1) in enumerate(((.66, .55, .92), (.40, .40, .80), (.09, .22, .62))):
            x_ = 0
            while x_ < w:
                an_ = int(r_.uniform(.05, .14) * w); al = r_.uniform(a0, a1) * (1.15 - .5 * math.exp(-((x_ / w - .5) / .16) ** 2)); c[:int(al * h), x_:x_ + an_] = gris
                ve = (np.sin(np.arange(int(al * h)) * .42)[:, None] > .35) & (np.sin(np.arange(min(an_, w - x_)) * .55)[None] > .2) & (r_.random((int(al * h), min(an_, w - x_))) > .25); c[:int(al * h), x_:x_ + an_][ve] = min(1, gris + .38); x_ += an_ + 1
        calle = np.abs(X - .5) < .05 + .30 * (1 - Y / .30) * (Y < .30); calle &= Y < .30; c[calle] = (.78, .78, .76); c[(np.abs(X - .5) < .008) & (np.sin(Y * 90) > 0) & (Y < .28)] = (.15, .15, .15); c *= (1 + .10 * ruido(q, 300, 84))[..., None]; b_ = (np.minimum(X, 1 - X) < .02) | (np.minimum(Y, 1 - Y) < .025); c[b_] = (.93, .93, .91)
    elif cual == "disco":
        R_ = np.hypot(X - .5, Y - .5); d_ = paso(.47 - R_, 0, .012); pon_((.17, .175, .19), d_)
        for k in range(9): xa_ = .12 + k * .095; an_ = r_.uniform(.008, .020); pon_((.05, .05, .055), d_ * (np.abs(X - xa_ - .03 * np.sin(Y * 7 + k)) < an_) * (Y > .30)); pon_((.05, .05, .055), d_ * (np.abs(Y - .70 - .3 * (X - xa_) * (-1) ** k) < .008) * (np.abs(X - xa_) < .06))
        pon_((.05, .05, .055), d_ * (Y < .20 + .03 * np.sin(X * 22))); pon_((.95, .48, .10), paso(.085 - np.hypot(X - .60, Y - .76), 0, .010))
        for (cx, cy, e_) in ((.30, .34, 1.25), (.52, .28, 1.0)):   # dos figurillas blancas
            fi_ = (np.hypot(X - cx, Y - cy - .155 * e_) < .045 * e_) | ((np.abs(X - cx) < .040 * e_) & (np.abs(Y - cy - .04 * e_) < .075 * e_)) | ((np.abs(np.abs(X - cx) - .022 * e_) < .014 * e_) & (np.abs(Y - cy + .08 * e_) < .06 * e_)); pon_((.93, .92, .89), fi_)
        pon_((.93, .92, .89), ((np.abs(X - .16) < .085) & (np.abs(Y - .40) < .15))); pon_((.08, .08, .085), (np.abs(X - .16) < .065) & (np.abs(Y - .40) < .13) & (np.sin(Y * 95) > .1) & (np.sin(X * 60 + np.floor(Y * 15) * 2) > -.6))
    return c * (1 + .03 * ruido(q, 700, 85))[..., None]
if FIC.get("estampa"):
    cual, AN, AL, ZC = FIC["estampa"]; h, w = tam(Z_ESTAMPA); atlas[zona(Z_ESTAMPA)] = dibujo(cual, h, w)
    I, J = np.meshgrid(np.linspace(0, 1, 13), np.linspace(0, 1, 13), indexing='ij'); X_, Z_ = (I - .5) * AN, ZC + (J - .5) * AL; pts = frente_tela(X_, Z_, .0038)
    o_est = malla("estampa", pts.reshape(-1, 3), rejilla(13, 13), en(Z_ESTAMPA, I, J).reshape(-1, 2), pesos_tronco(pts)); estampas.append(o_est)
    if sum(f.normal.y for f in o_est.data.polygons) > 0: o_est.data.flip_normals()
zp = zona(Z_PALETA); wp = zp[1].stop - zp[1].start
for i, c in enumerate(PALETA): atlas[zp[0], zp[1].start + wp * i // 10: zp[1].start + wp * (i + 1) // 10] = c

# ------------------------------------------------------------------ montar, material y guardar
piezas = {"Piel": [o_cabeza, o_cuello, *orejas, *parpados, cuerpo, *codos], "Ojos": ojos, "Pelo": [o_casco, *pelos, *cejas], "Camiseta": telas + mangas, "Estampa": estampas, "Extras": extras, "Pantalon": [pan], "Zapatos": [zap]}
piezas = {k: v for k, v in piezas.items() if v}
bpy.data.objects.remove(alb["Pelo"]); bpy.data.objects.remove(alb["Camiseta"])
im = bpy.data.images.new(P + "_color", T, T); im.pixels.foreach_set(np.dstack([np.clip(atlas, 0, 1), np.ones((T, T), np.float32)]).astype(np.float32).ravel())
os.makedirs(SALIDA, exist_ok=True); im.filepath_raw = os.path.join(SALIDA, P + "_color.png"); im.file_format = 'PNG'; im.save(); im.pack()
BRILLO = {"Piel": .62, "Ojos": .15, "Pelo": .7, "Camiseta": .9, "Estampa": .8, "Extras": .5, "Pantalon": .78, "Zapatos": .55}
finales = []
for n, objs in piezas.items():
    for o in objs:
        for mo in list(o.modifiers):
            if mo.type == 'ARMATURE': o.modifiers.remove(mo)
        o.data.materials.clear()
    m = objs[0]
    if n in ("Piel",): m = o_cabeza
    act = bpy.context.view_layer
    o = junta(f"{P}_{n}", objs); mt = bpy.data.materials.new(f"{P}_{n}")
    try: mt.use_nodes = True
    except Exception: pass
    b = next(x for x in mt.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'); t = mt.node_tree.nodes.new('ShaderNodeTexImage'); t.image = im
    mt.node_tree.links.new(t.outputs["Color"], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = BRILLO[n]
    o.data.materials.append(mt)
    for f in o.data.polygons: f.material_index = 0; f.use_smooth = True
    for mo in list(o.modifiers): o.modifiers.remove(mo)
    o.parent = rig; o.matrix_parent_inverse = rig.matrix_world.inverted(); mo = o.modifiers.new("Armature", 'ARMATURE'); mo.object = rig
    if n == "Pantalon":
        so = o.modifiers.new("Grosor de tela", 'SOLIDIFY'); so.thickness = .007; so.offset = -1; so.thickness_clamp = 1
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); act.objects.active = o
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4); bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)
    finales.append(o); print("PIEZA", o.name, len(o.data.vertices), "v", sum(len(f.vertices) - 2 for f in o.data.polygons), "tri")
rig.name = rig.data.name = P + "_Rig"
for o in list(bpy.data.objects):
    if o.type == 'MESH' and o not in finales: bpy.data.objects.remove(o)
rig.data.pose_position = 'POSE'; rig.animation_data.action = None
bpy.ops.outliner.orphans_purge(do_recursive=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(SALIDA, P + ".blend"))
if len(args) > 2:
    bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); [o.select_set(True) for o in finales]; bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(filepath=os.path.join(SALIDA, P + ".fbx"), use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, path_mode='STRIP', embed_textures=False, mesh_smooth_type='FACE')
print("LISTO", sorted(a.name for a in bpy.data.actions))
