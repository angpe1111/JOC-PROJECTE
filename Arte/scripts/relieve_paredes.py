"""Relieve de las paredes del aula: zócalo, paneles, listón, pilares, remate y detalles de cada sala.

Corta Aula.fbx a varias alturas para saber por dónde van las paredes (así las puertas se respetan solas) y levanta las
piezas encima, en las mismas coordenadas que el juego (X, Y de Blender = X, Z de Unity; el suelo está en 0).
Los colores van en los vértices; lo pinta Shaders/MolduraPared, que se recorta junto al jugador igual que las paredes.
`paredes_ocupado.csv` es la lista de lo que ya hay en la sala (minx;miny;minz;maxx;maxy;maxz;nombre, en ejes de Unity):
los detalles se ponen solo donde no hay nada.

Uso: blender --background --python relieve_paredes.py [-- carpeta_para_vista_previa]
"""
import math, os, sys
import bpy
from mathutils import Vector

AQUI = os.path.dirname(os.path.abspath(__file__))
JUEGO = os.environ.get("JUEGO") or os.path.normpath(os.path.join(AQUI, "..", "..", "TallerInformatico", "Assets", "_Juego"))
SALIDA = os.path.join(JUEGO, "Resources", "ModelosEscenario", "Paredes_Relieve.fbx")
SUELO = .04          # el modelo tiene el suelo a 4 cm
ALTO = 2.96          # lo alto de la pared en el juego

SALAS = {"taller": (.76, .40, .26), "almacen": (.86, .64, .20), "servidores": (.13, .33, .45), "personal": (.13, .33, .45),
         "aseo": (.30, .52, .58), "lab": (.38, .58, .46), "muelle": (.42, .43, .46), "pasillo": (.36, .42, .52)}
CREMA, ZOCALO, REMATE = (.86, .84, .79), (.17, .19, .22), (.13, .15, .18)
METAL, NEGRO, BLANCO, AMAR = (.58, .61, .65), (.07, .08, .09), (.92, .92, .90), (.95, .74, .12)


def tono(c, k): return tuple(min(1, max(0, v * k)) for v in c)


def sala(x, y):
    if not (-14.99 < x < 14.99 and -9.95 < y < 9.97): return None
    # huecos entre las paredes dobles
    if y > 3.25 and -4.38 < x < -3.58 or y > 3.9 and 3.55 < x < 4.24 or y < -2.6 and 3.55 < x < 4.12: return None
    if x < -4.2: return "taller" if y > -.15 else "almacen"
    if x > 4.1: return "servidores" if y > .15 else "aseo" if x < 8.85 and y < -6 else "personal"
    return "lab" if y > 3.25 else "muelle" if y < -2.3 else "pasillo"


# ---------------------------------------------------------------- por dónde van las paredes
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.join(JUEGO, "Escenario", "Aula.fbx"))
pared = bpy.data.objects["paredes"]
VS = [pared.matrix_world @ v.co for v in pared.data.vertices]
PASO = .02


class Cara:
    """Un tramo recto de pared: eje "x" o "y", plano (la otra coordenada), signo hacia donde mira y extremos."""
    def __init__(s, eje, plano, signo, a, b, sala): s.eje, s.plano, s.signo, s.a, s.b, s.sala = eje, plano, signo, a, b, sala
    def punto(s, t, fuera, z):
        q = s.plano + s.signo * fuera
        return Vector((t, q, z)) if s.eje == "x" else Vector((q, t, z))


def caras(h):
    planos = {}
    for p in pared.data.polygons:
        vs = [VS[i] for i in p.vertices]
        n = p.normal
        if abs(n.z) > .3 or min(abs(n.x), abs(n.y)) > .05: continue
        pts = [a.lerp(b, (h + SUELO - a.z) / (b.z - a.z)) for a, b in zip(vs, vs[1:] + vs[:1]) if (a.z - h - SUELO) * (b.z - h - SUELO) < 0]
        if len(pts) < 2: continue
        eje, sg = ("x", 1 if n.y > 0 else -1) if abs(n.y) > abs(n.x) else ("y", 1 if n.x > 0 else -1)
        i, j = (0, 1) if eje == "x" else (1, 0)
        t = sorted(q[i] for q in pts)
        if t[-1] - t[0] > .01: planos.setdefault((eje, sg), []).append((pts[0][j], t[0], t[-1]))
    res = []
    for (eje, sg), ls in planos.items():
        # cada punto de la pared se queda con el plano que más sobresale (el modelo tiene varias capas a unos cm)
        ls.sort(key=lambda s: -s[0] * sg)
        puestos = {}
        for plano, a, b in ls:
            k0, k1 = round(a / PASO), round(b / PASO)
            for k in range(k0, k1):
                t = (k + .5) * PASO
                if any(abs(pp - plano) < .13 for pp in puestos.get(k, ())): continue
                puestos.setdefault(k, []).append(plano)
                q = plano + sg * .22
                s = sala(*((t, q) if eje == "x" else (q, t)))
                if s: res.append((eje, sg, round(plano, 2), k, s, plano))
    res.sort(key=lambda r: r[:4])
    out = []
    for eje, sg, pl, k, s, plano in res:
        u = out[-1] if out else None
        if u and u.eje == eje and u.signo == sg and abs(u.plano - plano) < .015 and u.sala == s and abs(u.b - k * PASO) < .045:
            u.b = (k + 1) * PASO
        else: out.append(Cara(eje, plano, sg, k * PASO, (k + 1) * PASO, s))
    return [c for c in out if c.b - c.a > .08]


# ---------------------------------------------------------------- lo que ya hay
OCUPADO = []
for l in open(os.path.join(AQUI, "paredes_ocupado.csv"), encoding="utf-8"):
    d = l.strip().split(";")
    if len(d) == 7:
        x0, z0, y0, x1, z1, y1 = map(float, d[:6])
        OCUPADO.append((x0, y0, z0, x1, y1, z1))


def choca(c, a, b, z0, z1, d, enterrado=False):
    """enterrado=True: solo cuenta lo que quedaría escondido debajo de la pieza (carteles, enchufes finos)."""
    p, q = c.punto(a, .004, z0), c.punto(b, d, z1)
    lo, hi = [min(p[i], q[i]) for i in range(3)], [max(p[i], q[i]) for i in range(3)]
    for o in OCUPADO:
        if all(o[i] < hi[i] - .004 and o[i + 3] > lo[i] + .004 for i in range(3)):
            if not enterrado: return True
            i = 1 if c.eje == "x" else 0
            sale = (o[i + 3] - c.plano) if c.signo > 0 else (c.plano - o[i])
            if sale <= d + .006: return True
    return False


# ---------------------------------------------------------------- piezas
mallas = {}          # nombre -> (vértices, caras, colores)


def malla(n): return mallas.setdefault(n, ([], [], []))


def bloque(c, a, b, z0, z1, d, col, bisel=.012, base=0., nombre=None):
    """Pieza sobre la pared, con los cantos del frente rebajados. Sin cara trasera."""
    if b - a < .012: return
    v, f, k = malla(nombre or c.sala)
    e = min(bisel, (b - a) * .4, (z1 - z0) * .4, (d - base) * .9)
    i = len(v)
    for fuera, m in ((base - .01, 0), (d - e, 0), (d, e)):
        for t, z in ((a + m, z0 + m), (b - m, z0 + m), (b - m, z1 - m), (a + m, z1 - m)): v.append(c.punto(t, fuera, z))
    q = [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 9, 8), (5, 6, 10, 9), (6, 7, 11, 10), (7, 4, 8, 11), (8, 9, 10, 11)]
    giro = (c.signo > 0) == (c.eje == "x")
    for n, qq in enumerate(q):
        f.append(tuple(i + w for w in (qq[::-1] if giro else qq)))
        k.append(tono(col, 1.12) if n in (6,) else tono(col, .8) if n in (4, 0) else col)


def barra(c, a, b, z, fuera, r, col, nombre=None, vertical=False):
    """Tubo pegado a la pared (seis lados). vertical: a-b son alturas y z la posición a lo largo."""
    v, f, k = malla(nombre or c.sala)
    i = len(v)
    for t in (a, b):
        for n in range(6):
            w = n * math.tau / 6
            v.append(c.punto(z + r * math.cos(w), fuera + r * math.sin(w), t) if vertical else c.punto(t, fuera + r * math.sin(w), z + r * math.cos(w)))
    giro = ((c.signo > 0) == (c.eje == "x")) != vertical
    for n in range(6):
        m = (n + 1) % 6
        qq = (i + n, i + 6 + n, i + 6 + m, i + m)
        f.append(qq[::-1] if giro else qq); k.append(col)
    for t in (0, 6):
        f.append(tuple(i + t + n for n in (range(6) if (t == 0) != giro else range(5, -1, -1)))); k.append(col)


def reparte(a, b, ancho):
    n = max(1, round((b - a) / ancho)); w = (b - a) / n
    return [(a + i * w, a + (i + 1) * w) for i in range(n)]


def panel(c, a, b, z0, z1, d, col, bisel=.012, junta=.025):
    if not choca(c, a, b, z0, z1, d, True): bloque(c, a + junta, b - junta, z0 + junta, z1 - junta, d, col, bisel)


bajas, medias, altas = caras(.08), caras(.6), caras(2.9)
rodapie, liston = .13, 1.06
for c in bajas: bloque(c, c.a, c.b, 0, rodapie, .03, ZOCALO, .014)
for c in medias:
    col = SALAS[c.sala]; s = c.sala
    if s in ("almacen",):                               # chapa grecada
        for a, b in reparte(c.a, c.b, .17):
            if not choca(c, a, b, rodapie, liston, .034, True): bloque(c, a + .035, b - .035, rodapie, liston, .034, col, .022)
    elif s == "muelle":                                 # topes de goma
        for a, b in reparte(c.a, c.b, 1.3):
            m = (a + b) / 2
            if c.b - c.a > .8 and not choca(c, m - .2, m + .2, .3, .85, .12):
                bloque(c, m - .2, m + .2, .3, .85, .12, NEGRO, .035); bloque(c, m - .13, m + .13, .52, .63, .128, AMAR, .004, .11)
    elif s in ("lab", "aseo"):                          # azulejo grande
        for a, b in reparte(c.a, c.b, .47):
            for z0, z1 in ((rodapie, .595), (.595, liston)): panel(c, a, b, z0, z1, .016, tono(col, 1.06 if (round(a / .47) + (z0 > .3)) % 2 else .97), .008, .008)
    elif s == "servidores":                             # panel técnico atornillado
        for a, b in reparte(c.a, c.b, .92):
            panel(c, a, b, rodapie, liston, .022, col, .01, .012)
            if b - a > .5 and not choca(c, a, b, rodapie, liston, .03):
                for t in (a + .07, b - .07):
                    for z in (rodapie + .07, liston - .07): bloque(c, t - .013, t + .013, z - .013, z + .013, .029, METAL, .005, .02)
                for i in range(4): bloque(c, (a + b) / 2 - .16, (a + b) / 2 + .16, .3 + i * .045, .32 + i * .045, .026, tono(col, .45), .002, .02)
    else:                                               # paneles con marco
        for a, b in reparte(c.a, c.b, 1.15):
            panel(c, a, b, rodapie, liston, .02, col, .012)
            if b - a > .5 and not choca(c, a, b, rodapie, liston, .034, True): bloque(c, a + .13, b - .13, rodapie + .13, liston - .13, .034, tono(col, 1.08), .012, .02)
for c in caras(1.1):
    if choca(c, c.a, c.b, liston, liston + .08, .05, True):
        tramos = [(a, b) for a, b in reparte(c.a, c.b, .1) if not choca(c, a, b, liston, liston + .08, .05, True)]
        juntos = []
        for a, b in tramos:
            if juntos and abs(juntos[-1][1] - a) < .005: juntos[-1][1] = b
            else: juntos.append([a, b])
    else: juntos = [[c.a, c.b]]
    for a, b in juntos:
        bloque(c, a, b, liston, liston + .08, .05, tono(SALAS[c.sala], .55), .014)
        bloque(c, a, b, liston + .08, liston + .098, .034, tono(CREMA, 1.05), .006)
        if c.sala == "servidores": bloque(c, a, b, liston - .022, liston, .04, (.25, .85, 1.), .002, nombre="Luz")
for c in altas:                                         # remate: desde arriba dibuja el borde de cada sala con su color
    bloque(c, c.a, c.b, ALTO - .16, ALTO - .03, .03, REMATE, .012)
    bloque(c, c.a, c.b, ALTO - .03, ALTO + .035, .055, tono(SALAS[c.sala], 1.0), .012, -.03)

# ---------------------------------------------------------------- pilares y detalles, donde haya sitio
def ocupa(c, a, b, z0, z1, d):
    p, q = c.punto(a, 0, z0), c.punto(b, d, z1)
    OCUPADO.append((*[min(p[i], q[i]) for i in range(3)], *[max(p[i], q[i]) for i in range(3)]))


cuenta = {}
largas = [c for c in caras(1.7) if c.b - c.a > .5]
for c in largas:
    n = max(1, round((c.b - c.a) / 3.7)); w = (c.b - c.a) / n
    for i in range(n + 1):
        t = min(max(c.a + i * w, c.a + .11), c.b - .11)
        if c.b - c.a > 1.2 and not choca(c, t - .11, t + .11, .2, 2.7, .06):
            col = SALAS[c.sala]
            bloque(c, t - .11, t + .11, 0, liston + .1, .062, tono(col, .78), .016)
            bloque(c, t - .095, t + .095, liston + .1, ALTO - .16, .046, tono(CREMA, .93), .014)
            bloque(c, t - .115, t + .115, ALTO - .26, ALTO - .16, .06, tono(CREMA, .8), .014)
            ocupa(c, t - .12, t + .12, 0, ALTO, .07); cuenta["pilar"] = cuenta.get("pilar", 0) + 1


def huecos(salas, ancho, z0, z1, d, cada, maximo=99):
    """Sitios libres de ese ancho, separados al menos `cada` metros."""
    n = 0
    for c in largas:
        if c.sala not in salas: continue
        t = c.a + .1
        while t + ancho < c.b - .1 and n < maximo:
            if choca(c, t, t + ancho, z0, z1, d): t += .06; continue
            yield c, t, t + ancho
            ocupa(c, t, t + ancho, z0, z1, d); n += 1; t += cada


def suma(n): cuenta[n] = cuenta.get(n, 0) + 1


def disco(c, t, z, r, d0, d1, col, lados=16, nombre=None):
    v, f, k = malla(nombre or c.sala); i = len(v)
    for e in (d0, d1):
        for n in range(lados): v.append(c.punto(t + r * math.cos(n * math.tau / lados), e, z + r * math.sin(n * math.tau / lados)))
    giro = (c.signo > 0) == (c.eje == "x")
    for n in range(lados):
        m = (n + 1) % lados; q = (i + n, i + m, i + lados + m, i + lados + n); f.append(q[::-1] if giro else q); k.append(tono(col, .8))
    q = tuple(i + lados + n for n in range(lados)); f.append(q[::-1] if giro else q); k.append(col)


# servidores: bandeja de cables con latiguillos de colores
for c in largas:
    if c.sala != "servidores": continue
    for a, b in reparte(c.a, c.b, .5):
        if choca(c, a, b, 2.28, 2.5, .2): continue
        bloque(c, a, b, 2.30, 2.32, .19, METAL, .004); bloque(c, a, b, 2.30, 2.38, .2, METAL, .004, .185)
        bloque(c, a, a + .03, 2.2, 2.30, .17, tono(METAL, .7), .004)
        for i, col in enumerate(((.16, .45, .85), (.95, .66, .12), (.15, .62, .42), (.85, .22, .2))): barra(c, a, b, 2.342, .045 + i * .036, .015, col)
        ocupa(c, a, b, 2.2, 2.4, .2); suma("bandeja")

# taller: tablero de herramientas
for c, a, b in huecos(("taller",), 1.9, 1.3, 2.4, .1, 4.5, 2):
    bloque(c, a, b, 1.3, 2.3, .03, (.30, .34, .38), .008); bloque(c, a, b, 2.3, 2.34, .05, METAL, .008); bloque(c, a, b, 1.27, 1.3, .13, METAL, .006)
    for i in range(12):
        for j in range(6): disco(c, a + .1 + i * (1.7 / 11), 1.42 + j * .155, .009, .028, .0315, NEGRO, 6)
    mango = ((.82, .2, .16), (.95, .66, .12), (.16, .45, .85), (.15, .55, .4))
    for i in range(4):                                  # destornilladores
        t = a + .17 + i * .12; bloque(c, t - .02, t + .02, 1.98, 2.14, .075, mango[i], .012, .035); bloque(c, t - .006, t + .006, 1.78, 1.98, .06, METAL, .003, .048)
    for i, l in enumerate((.42, .36, .3)):              # llaves fijas
        t = a + .78 + i * .13; bloque(c, t - .018, t + .018, 2.14 - l, 2.12, .055, METAL, .006, .035); disco(c, t, 2.14, .038, .035, .058, METAL, 8); disco(c, t, 2.14 - l, .034, .035, .058, METAL, 8)
    t = a + 1.3; bloque(c, t - .018, t + .018, 1.68, 2.1, .07, (.52, .33, .18), .008, .035); bloque(c, t - .1, t + .08, 2.06, 2.14, .085, (.25, .27, .3), .012, .035)   # martillo
    t = a + 1.62; disco(c, t, 2.0, .11, .035, .07, (.95, .66, .12)); disco(c, t, 2.0, .05, .07, .074, NEGRO, 12)     # rollo de cable
    for i in range(5): bloque(c, a + .12 + i * .3, a + .36 + i * .3, 1.3, 1.44, .125, mango[(i + 1) % 4], .012, .03)  # gavetas
    suma("tablero")

# rejillas de ventilación arriba
for c, a, b in huecos(("taller", "almacen", "servidores", "personal", "lab", "aseo", "pasillo"), .62, 2.42, 2.74, .05, 5.5, 14):
    bloque(c, a, b, 2.42, 2.74, .03, METAL, .01); bloque(c, a + .04, b - .04, 2.46, 2.70, .032, NEGRO, .001, .02)
    for i in range(6): bloque(c, a + .04, b - .04, 2.468 + i * .039, 2.49 + i * .039, .04, tono(METAL, .85), .006, .025)
    suma("rejilla")

# tubo eléctrico con su caja
for c, a, b in huecos(("almacen", "muelle", "taller"), .2, 1.2, 2.78, .1, 4.5, 9):
    t = (a + b) / 2
    barra(c, 1.42, 2.8, t, .035, .017, METAL, vertical=True); bloque(c, t - .09, t + .09, 1.24, 1.44, .075, tono(METAL, .82), .012); bloque(c, t - .03, t + .03, 1.31, 1.37, .085, (.85, .22, .2) if c.sala == "muelle" else NEGRO, .008, .07)
    for z in (1.8, 2.3): bloque(c, t - .035, t + .035, z, z + .03, .058, tono(METAL, .7), .004)
    suma("tubo")

# enchufes y tomas de red
for c, a, b in huecos(("taller", "lab", "servidores", "personal", "pasillo"), .3, 1.2, 1.32, .02, 2.6, 26):
    bloque(c, a, b, 1.2, 1.32, .014, BLANCO, .005)
    for i in range(2): disco(c, a + .055 + i * .09, 1.26, .032, .012, .0155, (.75, .76, .77), 12); disco(c, a + .055 + i * .09, 1.26, .009, .014, .0165, NEGRO, 6)
    for i in range(2): bloque(c, a + .2 + i * .047, a + .235 + i * .047, 1.24, 1.275, .016, NEGRO, .001, .01); bloque(c, a + .21 + i * .047, a + .225 + i * .047, 1.283, 1.291, .017, (.2, .95, .45), .001, .01, "Luz")
    suma("enchufe")

# pulsador de alarma, uno por sala
for s in ("taller", "almacen", "servidores", "personal", "lab", "pasillo"):
    for c, a, b in huecos((s,), .16, 1.42, 1.58, .06, 9, 1):
        bloque(c, a, b, 1.42, 1.58, .045, (.82, .12, .1), .01); bloque(c, a + .035, b - .035, 1.455, 1.545, .049, BLANCO, .003, .04); suma("alarma")

# ---------------------------------------------------------------- a Unity
bpy.ops.wm.read_factory_settings(use_empty=True)
objs, tris = [], 0
for n, (v, f, k) in mallas.items():
    me = bpy.data.meshes.new(n)
    me.from_pydata([(-p.x, -p.y, p.z) for p in v], [], f)      # media vuelta: Unity lo importa girado
    cap = me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER")
    for p, c in zip(me.polygons, k):
        for l in p.loop_indices: cap.data[l].color = (*c, 1)
    m = bpy.data.materials.new("Pared_" + n); me.materials.append(m)
    me.update(); tris += sum(len(p.vertices) - 2 for p in me.polygons)
    o = bpy.data.objects.new(n, me); bpy.context.scene.collection.objects.link(o); objs.append(o); o.select_set(True)
bpy.context.view_layer.objects.active = objs[0]
os.makedirs(os.path.dirname(SALIDA), exist_ok=True)
bpy.ops.export_scene.fbx(filepath=SALIDA, use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
                         mesh_smooth_type="FACE", colors_type="LINEAR", bake_anim=False)
print("[relieve]", tris, "triángulos,", len(objs), "mallas,", cuenta, {s: round(sum(c.b - c.a for c in medias if c.sala == s), 1) for s in SALAS})

if "--" in sys.argv:
    from math import radians
    sc = bpy.context.scene; cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
    sc.render.engine = "BLENDER_WORKBENCH"; sh = sc.display.shading; sh.light = "STUDIO"; sh.color_type = "VERTEX"; sh.show_cavity = True; sh.show_shadows = False; sh.show_backface_culling = True
    sc.view_settings.view_transform = "Standard"; sc.render.resolution_x, sc.render.resolution_y = 1200, 700
    d = sys.argv[sys.argv.index("--") + 1]
    for n, pos, mira, l in (("todo", (0, -22, 26), (0, -1, 0), 35), ("taller", (-7, 2, 1.6), (-12, 10, 1.4), 24), ("servidores", (11, 2, 1.6), (5, 9, 1.4), 24), ("almacen", (-6, -2, 1.6), (-13, -9, 1.2), 24)):
        cam.location = (-pos[0], -pos[1], pos[2]); cam.data.lens = l
        m = Vector((-mira[0], -mira[1], mira[2])); cam.rotation_euler = (m - cam.location).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = os.path.join(d, f"rel_{n}.png"); bpy.ops.render.render(write_still=True)
