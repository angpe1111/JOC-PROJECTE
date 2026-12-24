"""Tercer personaje (nombre interno: Lisboa, por la camiseta). Aprovecha el esqueleto, las animaciones y el cuerpo de
Albert; la cabeza, el pelo, las mangas y el dibujo de la camiseta se esculpen aquí, y la textura se pinta entera.
Uso: blender --background Arte/Personajes/Albert/Albert.blend --python crear_lisboa.py -- <carpeta de salida> <estampa.png> [fbx]"""
import bpy, bmesh, sys, os, math
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

args = sys.argv[sys.argv.index("--") + 1:]
SALIDA, ESTAMPA = args[0], args[1]
P = "Lisboa"; HUESO = "mixamorig:"
rng = np.random.default_rng(7)
T = 2048
rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
rig.data.pose_position = 'REST'
B = {b.name.replace(HUESO, ""): (np.array(b.head_local), np.array(b.tail_local)) for b in rig.data.bones}
paso = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
norma = lambda v: v / np.maximum(1e-9, np.linalg.norm(v, axis=-1, keepdims=True))

# zonas del atlas (u0, v0, ancho, alto)
Z_CUERPO = (0, 0, .62, .62); Z_CARA = (.63, 0, .37, .5); Z_ESTAMPA = (.635, .515, .165, .235); Z_OJO = (.81, .515, .18, .18)
Z_PELO = (0, .64, .3, .36); Z_MANGA = (.31, .64, .3, .17); Z_CAMI = (.31, .82, .3, .18); Z_PARPADO = (.82, .72, .17, .08); Z_OREJA = (.82, .82, .17, .16); Z_CUELLO = (.635, .77, .165, .2)
atlas = np.zeros((T, T, 3), np.float32)
def zona(z): return (slice(int(z[1] * T), int((z[1] + z[3]) * T)), slice(int(z[0] * T), int((z[0] + z[2]) * T)))
def tam(z): s = zona(z); return s[0].stop - s[0].start, s[1].stop - s[1].start
def en(z, u, v): m = .004; return np.stack([z[0] + m + np.clip(u, 0, 1) * (z[2] - 2 * m), z[1] + m + np.clip(v, 0, 1) * (z[3] - 2 * m)], -1)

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
def base(p):
    q = p.copy(); q[..., 0] = np.abs(q[..., 0])
    d = elip(q, (0, .035, 1.800), (.158, .192, .160))
    d = une(d, elip(q, (0, -.005, 1.668), (.130, .158, .152)), .05)
    d = une(d, elip(q, (.052, .005, 1.617), (.056, .095, .064)), .06)      # mandíbula ancha
    d = une(d, elip(q, (0, -.112, 1.548), (.050, .044, .038)), .055)        # barbilla
    d = une(d, elip(q, (.072, -.094, 1.676), (.052, .050, .046)), .045)     # mofletes
    return d
def frente(f, x, z):
    lo, hi = -.4, .02
    for _ in range(40):
        m = (lo + hi) / 2
        if f(np.array([[x, m, z]]))[0] > 0: lo = m
        else: hi = m
    return hi
OX, OZ, OR = .064, 1.752, .0345
yo = frente(base, OX, OZ); yb = frente(base, 0, 1.63); yn = frente(base, 0, 1.70); yc = frente(base, .048, 1.80)
OJO = np.array([OX, yo + OR + .004, OZ])
def boca_z(x): return 1.6285 + 2.9 * np.minimum(np.abs(x), .06) ** 2
def cabeza(p):
    q = p.copy(); q[..., 0] = np.abs(q[..., 0])
    d = base(p)
    d = une(d, elip(q, (.048, yc + .004, 1.796), (.036, .012, .012)), .030)                # arco de las cejas
    d = resta(d, elip(q, OJO + np.array([0, -.026, 0]), (.047, .035, .036)), .030)          # cuencas
    d = une(d, capsula(q, (0, yn + .012, 1.765), (0, yn - .026, 1.692), .013, .0225), .022) # nariz
    d = une(d, elip(q, (.020, yn - .010, 1.684), (.014, .018, .012)), .012)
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
    t = np.abs(np.arctan2(p[..., 0], -(p[..., 1] - CENTRO[1]))); return np.interp(t, _an, _al) + .005 * ruido(p, 55, 3)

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

PIEL = np.array([.865, .655, .555])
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
    barba = paso(-z, -1.66, -1.60) * paso(x + np.maximum(0, 1.6 - z), .03, .08) * de_frente + .7 * g(0, 1.55, .05, .03)
    mezcla((.68, .52, .46), .22 * barba)
    mezcla((.36, .25, .20), .42 * np.exp(-((z - 1.6525 + .10 * x) / .0065) ** 2) * paso(.046 - x, 0, .02) * paso(x, 0, .010) * de_frente * (.8 + .2 * ruido(p, 700, 9)))   # bigotillo
    zb = boca_z(x); lab = np.sqrt((x / .043) ** 2 + np.where(z > zb, (z - zb) / .0125, (zb - z) / .0150) ** 2)
    mezcla((.79, .47, .43), .85 * paso(1.05 - lab, 0, .22) * de_frente)
    mezcla((.33, .13, .12), .9 * np.exp(-((z - zb) / .0020) ** 2) * paso(.049 - x, 0, .010) * de_frente)
    mezcla((.40, .17, .14), .75 * np.exp(-((x - .0115) / .0055) ** 2 - ((z - 1.672) / .0045) ** 2) * de_frente)
    c *= (1 - .42 * (1 - ao))[..., None] * np.array([1, 1, 1]) ; c[..., 1:] *= (1 - .10 * (1 - ao))[..., None]
    c *= (1 + .018 * ruido(p, 160, 5))[..., None]
    zh = linea_pelo(p); mezcla((.17, .115, .09), .93 * paso(z - zh + .006 * ruido(p, 420, 8), -.010, .008))   # cuero cabelludo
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
        borde = np.radians(23 - 8 * ext) if sup else np.radians(-33 + 5 * ext)             # algo caído por fuera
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
disco((.14, .18, .20), paso(IR - R, -.012, .025))
fib = .5 + .5 * np.sin(an * 38 + 3 * np.sin(an * 7)); ir = np.array([.36, .47, .50]) + fib[..., None] * np.array([.12, .12, .09])
ir = ir + np.exp(-((R - .27) / .07) ** 2)[..., None] * np.array([.10, .06, -.04]); ir = ir * (1 - .35 * paso(Y, -.1, .5))[..., None]
k = paso(IR - .055 - R, 0, .05)[..., None]; c = c * (1 - k) + ir * k
disco((.03, .03, .035), paso(.225 - R, -.01, .02)); disco((1, 1, 1), paso(.085 - np.hypot(X + .17, Y - .20), -.01, .02)); disco((1, 1, 1), .5 * paso(.045 - np.hypot(X - .17, Y + .17), -.01, .02))
atlas[zona(Z_OJO)] = c

# cejas
cejas = []
for s in (-1, 1):
    k, a = np.meshgrid(np.linspace(0, 1, 15), np.linspace(0, 2 * math.pi, 9), indexing='ij')
    x = .021 + .078 * k; zc = 1.7885 + .0075 * np.sin(k * 2.6) - .004 * k
    alto = .0100 * (1 - .62 * paso(k, .40, 1)) * paso(k, -.15, .15) + .0006; yy = np.array([frente(cabeza, float(X0), float(Z0)) for X0, Z0 in zip(x[:, 0], zc[:, 0])])[:, None]
    q = np.stack([x, yy + .0020 - .0045 * k - .0060 * np.cos(a) * (alto / .0100) ** .5, zc + alto * np.sin(a)], -1);
    q[..., 0] *= s; o = malla("ceja", q.reshape(-1, 3), rejilla(15, 9), en(Z_PELO, .05 + .1 * k, a / 6.3).reshape(-1, 2), {"Head": 1.0}); hacia_fuera(o); cejas.append(o)

# ------------------------------------------------------------------ pelo corto y revuelto
def grosor(p):
    z = p[..., 2]; k = z - linea_pelo(p); arriba = paso(z, 1.84, 1.93)
    return -.004 + paso(k, -.004, .030) * (.0125 + .024 * arriba + (.0035 + .006 * arriba) * ruido(p * np.array([1, .55, 1]), 62, 4))
g = grosor(pc); ph = pc + nc * g[..., None] * np.array([1, 1, 1]); hay = (pc[..., 2] - linea_pelo(pc)) > -.012
fp = f[hay.reshape(-1)[f].all(1)]
o_casco = malla("casco", ph.reshape(-1, 3), fp, en(Z_PELO, u * 4 % 1, .15 + .8 * v).reshape(-1, 2), {"Head": 1.0})
bm = bmesh.new(); bm.from_mesh(o_casco.data); bmesh.ops.delete(bm, geom=[x for x in bm.verts if not x.link_faces], context='VERTS'); bm.to_mesh(o_casco.data); bm.free()
vm, cm, um = [], [], []
cand = norma(rng.normal(size=(9000, 3))); cand = cand[cand[:, 2] > .30]; pp = rayo(cabeza, cand, 40); nn = normal(cabeza, pp); kk = pp[:, 2] - linea_pelo(pp); gg = grosor(pp)
sitios = []
for i in np.nonzero((kk > .004) & (pp[:, 2] > 1.862))[0]:
    if all(np.linalg.norm(pp[i] - pp[j]) > .0128 for j in sitios): sitios.append(i)
print("MECHONES", len(sitios))
for i in sitios:
    p, n = pp[i], nn[i]; giro = abs(math.atan2(p[0], -(p[1] - CENTRO[1])))
    fleq = float(paso(-kk[i], -.055, -.020)) * float(paso(-giro, -1.15, -.75)); arriba = float(paso(p[2], 1.86, 1.94))
    peina = np.array([rng.normal() * .45 + .25 * np.sign(p[0]) * (1 - arriba), -.9 * arriba - .15, -.55 * (1 - arriba)]) * (1 - fleq) + fleq * np.array([rng.normal() * .45 + .15, 0, 1.0])
    peina = norma(peina - n * (peina @ n)); alza = .16 + .22 * arriba * rng.random() + .75 * fleq
    largo = (.032 + .016 * arriba) * rng.uniform(.85, 1.2) * (1 - .15 * fleq); ancho = .0102 * rng.uniform(.85, 1.2)
    lado = norma(np.cross(peina, n)); o0 = p + n * (max(.004, float(gg[i])) - .0075) - peina * .006; i0 = len(vm); tono = rng.uniform(.05, .95); ladeo = lado * rng.normal() * .004
    for t, an_ in ((0, .8), (.45, 1.0), (.8, .55)):
        c0 = o0 + peina * largo * t + n * largo * alza * t ** .8 + ladeo * t * t
        for q in (c0 - lado * ancho * an_, c0 + n * ancho * .62 * an_, c0 + lado * ancho * an_, c0 - n * ancho * .5 * an_): vm.append(q); um.append((tono, .30 + .4 * t))
    vm.append(o0 + peina * largo * 1.08 + n * largo * alza * 1.0 + ladeo * 1.4); um.append((tono, .80))
    for r_ in (0, 4):
        for q in range(4): cm.append((i0 + r_ + q, i0 + r_ + (q + 1) % 4, i0 + r_ + 4 + (q + 1) % 4, i0 + r_ + 4 + q))
    for q in range(4): cm.append((i0 + 8 + q, i0 + 8 + (q + 1) % 4, i0 + 12))
um = np.array(um); o_mech = malla("mechones", vm, cm, en(Z_PELO, um[:, 0], um[:, 1]), {"Head": 1.0}); hacia_fuera(o_mech)
h, w = tam(Z_PELO); X, Y = np.meshgrid(np.linspace(0, 1, w), np.linspace(0, 1, h)); q = np.stack([X, Y * .06], -1)
atlas[zona(Z_PELO)] = np.array([.185, .125, .095]) * (1 + .20 * ruido(q, 90, 11) + .16 * ruido(q, 260, 12) + .30 * (Y - .5))[..., None]

# ------------------------------------------------------------------ cuerpo de Albert: manos, camiseta, pantalón y zapatillas
alb = {n: bpy.data.objects["Albert_" + n] for n in ("Cuerpo", "Pelo", "Camiseta", "Pantalon", "Zapatos")}
cuerpo = alb["Cuerpo"]; co = np.array([x.co for x in cuerpo.data.vertices])
# grosor real del antebrazo, para que la manga lo cubra
def radio(p0, p1, t):
    d = p1 - p0; L = np.linalg.norm(d); d = d / L; q = co - p0; s = q @ d; r = np.linalg.norm(q - s[:, None] * d, axis=1); m = (abs(s - t * L) < .02) & (r < .11)
    return np.percentile(r[m], 92) if m.sum() > 4 else .05
mangas = []
for lado, s in (("Left", 1), ("Right", -1)):
    A0, A1, A2 = B[lado + "Arm"][0], B[lado + "ForeArm"][0], B[lado + "Hand"][0]
    ej, rad, w_ = [], [], []
    for t in np.linspace(.80, 1, 4)[:-1]: ej.append(A0 + (A1 - A0) * t); rad.append(radio(A0, A1, t) * (.72 + 1.2 * (t - .8))); w_.append(paso(t, .80, 1.12))
    for t in np.linspace(0, 1.0, 10): ej.append(A1 + (A2 - A1) * t); rad.append(radio(A1, A2, t)); w_.append(paso(t, -.30, .22))
    ej, rad = np.array(ej), np.array(rad); rad = np.convolve(np.pad(rad, 1, mode='edge'), [.25, .5, .25], 'valid') + .010
    ej = np.vstack([ej, ej[-1], ej[-1] - (A2 - A1) * .06]); rad = np.append(rad, [rad[-1] - .006, rad[-1] - .010]); w_ += [1, 1]; rad[-3] += .003; rad[-4] += .003
    n = len(ej); ta = norma(np.gradient(ej, axis=0)); ta[-1] = ta[-2] = ta[-3]; seg = 17; V = np.zeros((seg, n, 3)); aa = np.linspace(0, 2 * math.pi, seg)
    for i in range(n):
        e1 = norma(np.cross(ta[i], (0, 1, 0))); e2 = np.cross(ta[i], e1); arr = .0035 * np.sin(i * 2.1 + 2 * aa) * (i < n - 5)
        V[:, i] = ej[i] + (rad[i] + arr)[:, None] * (np.cos(aa)[:, None] * e1 + np.sin(aa)[:, None] * e2)
    wf = np.broadcast_to(np.array(w_), (seg, n)); U, W = np.meshgrid(np.linspace(0, 1, seg), np.linspace(0, 1, n), indexing='ij')
    o = malla("manga", V.reshape(-1, 3), rejilla(seg, n), en(Z_MANGA, U, W).reshape(-1, 2), {lado + "ForeArm": wf.ravel(), lado + "Arm": (1 - wf).ravel()}); hacia_fuera(o); mangas.append(o)
h, w = tam(Z_MANGA); X, Y = np.meshgrid(np.linspace(0, 1, w), np.linspace(0, 1, h)); q = np.stack([X * .5, Y], -1)
atlas[zona(Z_MANGA)] = np.array([.115, .165, .30]) * (1 + .16 * ruido(q, 34, 21) + .05 * ruido(q, 900, 22) - .30 * paso(Y, .86, .885) * (1 - paso(Y, .885, .91)))[..., None]

# manos: lo que queda del cuerpo por debajo de la muñeca
bm = bmesh.new(); bm.from_mesh(cuerpo.data)
lim = {1: B["LeftHand"][0][2] + .035, -1: B["RightHand"][0][2] + .035}
bmesh.ops.delete(bm, geom=[x for x in bm.faces if not (abs(x.calc_center_median().x) > .235 and x.calc_center_median().z < lim[1 if x.calc_center_median().x > 0 else -1] and x.calc_center_median().z > .45 and x.material_index == 0)], context='FACES')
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
NZ, EXP = 30, 2.4; _z = np.linspace(_an[0, 0], _an[-1, 0], NZ); AR = np.stack([np.interp(_z, _an[:, 0], _an[:, k]) for k in (1, 2, 3)], -1)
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
    ft = [(-.024 * math.cos(f_), .062 * math.sin(f_)) for f_ in np.linspace(.12, math.pi / 2, 7)] + [(t_ * L_, .062 + .018 * paso(t_, 0, .32) + .034 * paso(t_, -.05, .60)) for t_ in np.linspace(.10, .97, 9)] + [(.985 * L_, .112), (.96 * L_, .104), (.86 * L_, .098)]
    aa, ii = np.meshgrid(np.linspace(0, 2 * math.pi, 25), np.arange(len(ft)), indexing='ij'); d_, r_ = np.array(ft)[ii][..., 0], np.array(ft)[ii][..., 1]
    r_ = r_ + .0035 * np.sin(3 * aa + 26 * d_) * paso(d_, .06, .15) * (ii < 15); d_ = d_ + .006 * np.sin(2 * aa + s) * (ii >= 13)
    q = A0 + d_[..., None] * e + r_[..., None] * (np.cos(aa)[..., None] * e1 + np.sin(aa)[..., None] * e2)
    telas.append(malla("mangacorta", q.reshape(-1, 3), rejilla(25, len(ft)), en(Z_CAMI, aa / 6.2832, .2 + .6 * ii / len(ft)).reshape(-1, 2), {lado + "Arm": 1.0})); hacia_fuera(telas[-1])
h, w = tam(Z_CAMI); X, Y = np.meshgrid(np.linspace(0, 1, w), np.linspace(0, 1, h)); q = np.stack([X, Y], -1)
atlas[zona(Z_CAMI)] = np.array([.082, .082, .088]) * (1 + .09 * ruido(q, 16, 31) + .05 * ruido(q, 900, 32))[..., None]

# pantalón ancho y largo
pan = alb["Pantalon"]; alisa_bordes(pan, 30); p = verts(pan)
for s in (1, -1):
    m = p[:, 0] * s > 0; c0 = np.array([.128 * s, .055, 0]); q = p - c0; q[:, 2] = 0; k = m * paso(-p[:, 2], -.70, -.42) * .024; p = p + k[:, None] * norma(q)
z = p[:, 2]; p[:, 2] = np.where(z < .45, .045 + (z - .17) * (.405 / .28), z); pon(pan, p * .6 + suaviza(pan, p, 1) * .4)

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
zc = atlas[zona(Z_CUERPO)]; zc = zc[:N, :N]; zc[:] = (.082, .082, .088)
def crece(col, m, veces=5):
    col, m = col.copy(), m.copy()
    for _ in range(veces):
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            m2 = np.roll(m, (dy, dx), (0, 1)) & ~m; col[m2] = np.roll(col, (dy, dx), (0, 1))[m2]; m |= m2
    libre = m & ~ocupado; zc[libre] = col[libre]
ocupado = np.zeros((N, N), bool); capas = []
def rel(m, lo, hi, e): l = lum / max(1e-3, np.median(lum[m])); return np.clip(l, lo, hi) ** e
r = raster(cuerpo); m = ~np.isnan(r[..., 0]); med = np.median(alb_px[m], 0); capas.append((np.clip(alb_px * (PIEL * np.array([.98, .95, .94]) / med), 0, 1) * m[..., None], m))
r = raster(pan); m = ~np.isnan(r[..., 0]); q = np.nan_to_num(r); c = np.array([.135, .137, .150]) * rel(m, .55, 1.7, 1.2)[..., None] * (1 + .10 * ruido(q, 500, 33))[..., None]
x, y, z = np.abs(q[..., 0]), q[..., 1], q[..., 2]; hilo = (np.sin(z * 520) > -.35)
cost = (np.minimum(np.abs(y - .035), np.abs(y - .047)) < .0022) & (x > .15) & (z < .8); rod = (np.abs(z - .36 - .02 * np.sin(x * 20)) < .0022) & (y < .05); bol = (np.abs(z - .60 + .5 * (x - .16)) < .0022) & (y > .06) & (x > .06) & (x < .20)
c[(cost | rod | bol) & hilo] = (.42, .42, .43); capas.append((c, m))
zap = alb["Zapatos"]; r = raster(zap); m = ~np.isnan(r[..., 0]); q = np.nan_to_num(r); z = q[..., 2]
c = np.array([.105, .105, .112]) * (1 + .28 * (np.sin(q[..., 1] * 700) * np.sin(z * 700 + q[..., 0] * 300)))[..., None] * rel(m, .7, 1.3, .5)[..., None]
k = paso(-z, -.046, -.038)[..., None]; c = c * (1 - k) + np.array([.88, .87, .85]) * (1 - .10 * paso(-z, -.012, -.004))[..., None] * k; capas.append((c, m))
for c, m in capas: zc[m] = c[m]; ocupado |= m
for c, m in capas: crece(c, m)
atlas[:N, :N] = zc
for o in (cuerpo, pan, zap):
    for l in o.data.uv_layers.active.data: l.uv = (l.uv[0] * .62, l.uv[1] * .62)

# el dibujo: una rejilla pegada al pecho, con los pesos de la tela que tiene debajo
e = bpy.data.images.load(ESTAMPA); we, he = e.size; pe = np.empty(we * he * 4, np.float32); e.pixels.foreach_get(pe); pe = pe.reshape(he, we, 4)[..., :3]
h, w = tam(Z_ESTAMPA); atlas[zona(Z_ESTAMPA)] = pe[(np.arange(h) * he // h)][:, (np.arange(w) * we // w)]
AN, AL, ZC = .150, .212, 1.215; I, J = np.meshgrid(np.linspace(0, 1, 9), np.linspace(0, 1, 13), indexing='ij'); X_, Z_ = (I - .5) * AN, ZC + (J - .5) * AL
a_, yf, yb = anillo(Z_); pts = np.stack([X_, (yf + yb) / 2 - (yb - yf) / 2 * (1 - np.abs(X_ / a_) ** EXP) ** (1 / EXP) - .0035, Z_], -1)
o_est = malla("estampa", pts.reshape(-1, 3), rejilla(9, 13), en(Z_ESTAMPA, I, J).reshape(-1, 2), pesos_tronco(pts))
if sum(f.normal.y for f in o_est.data.polygons) > 0: o_est.data.flip_normals()

# ------------------------------------------------------------------ montar, material y guardar
piezas = {"Piel": [o_cabeza, o_cuello, *orejas, *parpados, cuerpo], "Ojos": ojos, "Pelo": [o_casco, o_mech, *cejas], "Camiseta": telas, "Estampa": [o_est], "Mangas": mangas, "Pantalon": [pan], "Zapatos": [zap]}
bpy.data.objects.remove(alb["Pelo"]); bpy.data.objects.remove(alb["Camiseta"])
im = bpy.data.images.new(P + "_color", T, T); im.pixels.foreach_set(np.dstack([np.clip(atlas, 0, 1), np.ones((T, T), np.float32)]).astype(np.float32).ravel())
os.makedirs(SALIDA, exist_ok=True); im.filepath_raw = os.path.join(SALIDA, P + "_color.png"); im.file_format = 'PNG'; im.save(); im.pack()
BRILLO = {"Piel": .62, "Ojos": .15, "Pelo": .7, "Camiseta": .9, "Estampa": .8, "Mangas": .88, "Pantalon": .78, "Zapatos": .55}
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
