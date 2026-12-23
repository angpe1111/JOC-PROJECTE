"""Equipos de la sala de servidores: tres racks distintos, armario de red, SAI y climatizador.

X = ancho, -Y de Blender = lado del jugador, Z = altura; origen en el suelo, al centro. Miden lo mismo que sus
colisiones en el juego. Cada FBX trae varias piezas sueltas que mueve o enciende Scripts/Estaciones/EquipoSala.cs:
  Cuerpo         todo lo fijo
  Estado         la tira de luz que cambia de color con las averías
  Act_A, Act_B   lucecitas que parpadean mientras funciona
  Nivel_0..4     indicador de cinco barras (carga del SAI, temperatura del climatizador)
  Giro_*         ventiladores (con el origen en su eje)
El cuerpo y los ventiladores llevan los colores en los vértices (un solo material para todos: Shaders/ColorVertices);
las luces usan los materiales Eq_led y Eq_led2 de Scripts/Nucleo/Paleta.cs (ColoresProps).

Uso: blender --background --python equipos.py [-- carpeta_para_vista_previa]
"""
import math, os, random, sys
import bpy, bmesh
from mathutils import Matrix, Vector

AQUI = os.path.dirname(os.path.abspath(__file__))
SALIDA = os.path.normpath(os.path.join(AQUI, "..", "..", "TallerInformatico", "Assets", "_Juego", "Resources", "ModelosEscenario"))
COLORES = {
    "Eq_carcasa": (0.3, 0.34, 0.41), "Eq_marco": (0.6, 0.64, 0.7), "Eq_fondo": (0.07, 0.08, 0.1), "Eq_oscuro": (0.16, 0.18, 0.22),
    "Eq_claro": (0.8, 0.83, 0.86), "Eq_azul": (0.13, 0.42, 0.85), "Eq_verde": (0.06, 0.6, 0.5), "Eq_ambar": (0.98, 0.66, 0.1),
    "Eq_cian": (0.3, 0.72, 0.95), "Eq_cable_r": (0.88, 0.2, 0.18), "Eq_led": (0.25, 1.0, 0.45), "Eq_led2": (0.3, 0.65, 1.0),
    "Eq_madera": (0.52, 0.35, 0.2), "Eq_pared": (0.62, 0.58, 0.5), "Eq_moqueta": (0.42, 0.1, 0.12), "Eq_azul_o": (0.07, 0.14, 0.27),
    "Eq_pintura": (1, 1, 1),
}
partes = {}      # nombre -> (bmesh, origen, [materiales])
actual = "Cuerpo"


def en(nombre, origen=(0, 0, 0)):
    global actual
    actual = nombre
    if nombre not in partes:
        partes[nombre] = (bmesh.new(), Vector(origen), [])


def _mat(caras, mat):
    ms = partes[actual][2]
    if mat not in ms:
        ms.append(mat)
    for f in caras:
        f.material_index = ms.index(mat)


def caja(x, y, z, ax, ay, az, mat, bisel=0.0, rx=0.0):
    bm = partes[actual][0]
    vs = bmesh.ops.create_cube(bm, size=1)["verts"]
    for v in vs:
        v.co = Vector((v.co.x * ax, v.co.y * ay, v.co.z * az))
    _mat({f for v in vs for f in v.link_faces}, mat)
    if bisel:
        r = bmesh.ops.bevel(bm, geom=list({e for v in vs for e in v.link_edges}), offset=min(bisel, ax * .4, ay * .4, az * .4),
                            segments=1, profile=.5, affect="EDGES", material=-1)
        vs = list({v for v in vs if v.is_valid} | set(r["verts"]))
    bmesh.ops.transform(bm, verts=vs, matrix=Matrix.Translation((x, y, z)) @ Matrix.Rotation(rx, 4, "X"))


def cil(x, y, z, r, largo, mat, eje="Z", lados=16, r2=None):
    bm = partes[actual][0]
    rot = {"X": Matrix.Rotation(math.pi / 2, 4, "Y"), "Y": Matrix.Rotation(math.pi / 2, 4, "X"), "Z": Matrix()}[eje]
    vs = bmesh.ops.create_cone(bm, cap_ends=True, segments=lados, radius1=r, radius2=r if r2 is None else r2, depth=largo,
                               matrix=Matrix.Translation((x, y, z)) @ rot)["verts"]
    _mat({f for v in vs for f in v.link_faces}, mat)


def tubo(puntos, r, mat, lados=5, cerrado=False):
    """Barre un círculo por los puntos (cables, aros y rejillas)."""
    bm = partes[actual][0]
    ps = [Vector(p) for p in puntos]
    n = len(ps)
    aros, caras = [], []
    for i, p in enumerate(ps):
        a, b = (ps[i - 1], ps[(i + 1) % n]) if cerrado else (ps[max(0, i - 1)], ps[min(n - 1, i + 1)])
        t = (b - a).normalized()
        u = t.cross(Vector((0, 0, 1)) if abs(t.z) < .9 else Vector((0, 1, 0))).normalized()
        w = t.cross(u)
        aros.append([bm.verts.new(p + (u * math.cos(k * math.tau / lados) + w * math.sin(k * math.tau / lados)) * r) for k in range(lados)])
    for i in range(n if cerrado else n - 1):
        A, B = aros[i], aros[(i + 1) % n]
        for k in range(lados):
            caras.append(bm.faces.new((A[k], A[(k + 1) % lados], B[(k + 1) % lados], B[k])))
    if not cerrado:
        caras += [bm.faces.new(aros[0][::-1]), bm.faces.new(aros[-1])]
    _mat(caras, mat)


def aro(x, y, z, r, grosor, mat, eje="Z", n=20):
    f = (lambda c, s: (x + r * c, y + r * s, z)) if eje == "Z" else (lambda c, s: (x + r * c, y, z + r * s))
    tubo([f(math.cos(i * math.tau / n), math.sin(i * math.tau / n)) for i in range(n)], grosor, mat, 4, True)


def arco(a, b, cae, r, mat, saca=.05, n=7):
    """Latiguillo que cuelga entre dos bocas del frontal."""
    a, b = Vector(a), Vector(b)
    ps = [a]
    for i in range(1, n):
        t = i / n
        p = a.lerp(b, t)
        ps.append(p + Vector((0, -saca * math.sin(math.pi * t) ** .5, -cae * math.sin(math.pi * t))))
    tubo(ps + [b], r, mat)


giros = 0


def ventilador(x, y, z, r, eje, mat="Eq_cian", aspas=7, hueco="Eq_fondo", marco="Eq_marco"):
    """Hueco redondo con aspas que giran y rejilla por delante."""
    global giros
    d = Vector((0, 0, 1)) if eje == "Z" else Vector((0, -1, 0))
    p = Vector((x, y, z))
    en("Cuerpo")
    cil(*(p + d * .002), r * 1.02, .008, hueco, eje, 20)
    aro(*(p + d * .022), r * 1.02, .013, marco, eje)
    aro(*(p + d * .026), r * .55, .005, marco, eje, 14)
    for k in range(2):
        a = math.pi / 4 + k * math.pi / 2
        q = Vector((math.cos(a), math.sin(a), 0)) if eje == "Z" else Vector((math.cos(a), 0, math.sin(a)))
        tubo([p + d * .026 - q * r, p + d * .026 + q * r], .005, marco, 4)
    en(f"Giro_{eje}{giros}", p)
    giros += 1
    bm = partes[actual][0]
    caras = []
    for k in range(aspas):
        a = k * math.tau / aspas
        w = .62 * math.tau / aspas
        vs = []
        for rr, aa, h in ((.2, a, .006), (.93, a, .006), (.93, a + w, .018), (.2, a + w * .8, .018)):
            c, s = r * rr * math.cos(aa), r * rr * math.sin(aa)
            vs.append(bm.verts.new(p + d * h + (Vector((c, s, 0)) if eje == "Z" else Vector((c, 0, s)))))
        f = bm.faces.new(vs)
        f.normal_update()
        if f.normal.dot(d) < 0:
            f.normal_flip()
        caras.append(f)
    _mat(caras, mat)
    cil(*(p + d * .012), r * .24, .02, "Eq_claro", eje, 12)
    en("Cuerpo")


# ------------------------------------------------------------------ armario común
F = -.43      # plano del frontal


def armario(alto, acento, cuerpo="Eq_carcasa"):
    en("Cuerpo")
    caja(0, .005, .035, .84, .82, .07, "Eq_fondo")
    for s in (-1, 1):
        caja(s * .425, .01, alto / 2 + .02, .03, .85, alto - .06, cuerpo, .008)           # costados
        caja(s * .443, .02, alto * .5, .008, .62, alto - .3, "Eq_marco" if cuerpo == "Eq_carcasa" else "Eq_carcasa", .003)
        for i in range(5):                                                                   # ranuras
            caja(s * .4475, .02, alto * .5 + (i - 2) * .05, .004, .4, .016, "Eq_fondo")
        caja(s * .4475, -.24, alto * .5, .005, .05, alto - .34, acento)
        caja(s * .398, F + .025, alto / 2 + .02, .056, .045, alto - .08, "Eq_marco", .008)   # montantes
    caja(0, .42, alto / 2 + .02, .84, .02, alto - .06, cuerpo)
    caja(0, .06, alto / 2 + .02, .8, .7, alto - .08, "Eq_fondo")                          # interior
    caja(0, .005, alto - .025, .88, .86, .05, cuerpo, .012)                                # techo
    caja(0, F + .022, .085, .74, .04, .03, "Eq_marco", .005)
    # por detrás: puerta con rejillas, tomas de corriente y mazos de cable (en las filas del centro también se ve)
    caja(0, .432, alto / 2 + .02, .76, .012, alto - .16, "Eq_marco", .004)
    filas = int((alto - .5) / .055)
    for i in range(filas):
        if i % 9 != 8:
            caja(.06, .439, .32 + i * .055, .5, .006, .026, "Eq_fondo")
    caja(-.29, .441, alto / 2 + .02, .09, .008, alto - .34, "Eq_oscuro", .003)
    for i in range(int((alto - .5) / .16)):
        caja(-.29, .446, .3 + i * .16, .05, .005, .05, "Eq_claro" if i % 3 else acento)
    caja(.345, .446, alto * .55, .02, .012, .2, "Eq_oscuro", .003)
    caja(0, .441, .15, .6, .006, .07, acento)
    en("Estado")
    caja(0, .44, alto - .026, .8, .012, .026, "Eq_led", .003)
    en("Cuerpo")
    en("Estado")
    for s in (-1, 1):
        caja(s * .398, F - .002, alto / 2 + .02, .02, .012, alto - .22, "Eq_led", .003)
    caja(0, F + .038, alto + .006, .8, .05, .022, "Eq_led", .005)                       # se ve desde arriba
    caja(0, F - .002, alto - .026, .8, .012, .026, "Eq_led", .003)
    en("Cuerpo")


def luces(x, z, n, paso=.018, y=F - .001, t=.009):
    """Fila de lucecitas repartidas entre los dos grupos que parpadean."""
    for i in range(n):
        en(random.choice(("Act_A", "Act_B")))
        caja(x + i * paso, y, z, t, .006, t, random.choice(("Eq_led", "Eq_led", "Eq_led2")))
    en("Cuerpo")


def bandeja(z, h, mat):
    caja(0, F + .035, z, .73, .06, h - .012, mat, .005)
    for s in (-1, 1):                                                                        # tiradores
        caja(s * .345, F - .004, z, .014, .026, h * .62, "Eq_marco", .003)


def srv1(z, h, claro=False):
    bandeja(z, h, "Eq_claro" if claro else "Eq_oscuro")
    for i in range(4):
        caja(-.255 + i * .088, F + .003, z, .08, .008, h * .5, "Eq_fondo")
    for i in range(5):
        caja(.11 + i * .016, F + .003, z, .008, .008, h * .5, "Eq_fondo")
    caja(.215, F + .002, z, .03, .008, h * .42, "Eq_azul")
    luces(.25, z + h * .14, 3); luces(.25, z - h * .14, 3)


def srv2(z, h, claro=False):
    bandeja(z, h, "Eq_claro" if claro else "Eq_oscuro")
    for i in range(6):
        caja(-.275 + i * .066, F + .002, z, .058, .01, h * .74, "Eq_fondo" if claro else "Eq_carcasa", .002)
        caja(-.275 + i * .066, F - .004, z - h * .26, .03, .006, .012, "Eq_azul")
    caja(.21, F + .002, z + h * .14, .15, .01, h * .34, "Eq_fondo", .002)
    luces(.15, z - h * .2, 7)


def discos(z, h):
    bandeja(z, h, "Eq_oscuro")
    for f in range(3):
        for i in range(8):
            x, zz = -.287 + i * .082, z + (f - 1) * h * .3
            caja(x, F + .002, zz, .074, .012, h * .26, "Eq_marco" if (i + f) % 5 else "Eq_azul", .003)
            caja(x - .008, F - .006, zz, .04, .006, h * .09, "Eq_fondo")
            en("Act_A" if (i * 3 + f) % 2 else "Act_B")
            caja(x + .026, F - .006, zz, .009, .006, .009, "Eq_led")
            en("Cuerpo")


def gpu(z, h):
    bandeja(z, h, "Eq_claro")
    for s in (-1, 1):
        ventilador(s * .19, F + .003, z, h * .4, "Y", "Eq_azul")
    caja(0, F + .002, z, .05, .01, h * .72, "Eq_fondo", .002)
    for i in range(5):
        en("Act_A" if i % 2 else "Act_B")
        caja(0, F - .005, z + (i - 2) * h * .13, .026, .006, .012, "Eq_led2")
    en("Cuerpo")


def ciego(z, h):
    caja(0, F + .045, z, .73, .03, h - .012, "Eq_carcasa", .004)
    for i in range(9):
        caja(-.26 + i * .065, F + .029, z, .045, .006, h * .3, "Eq_fondo")


def kvm(z, h):
    bandeja(z, h, "Eq_oscuro")
    caja(-.08, F + .002, z, .4, .01, h * .78, "Eq_fondo", .003)
    for i in range(5):                                                                       # líneas de consola
        en("Act_A" if i == 4 else "Cuerpo")
        caja(-.17 + (i * 37 % 5) * .008, F - .005, z + h * (.26 - i * .13), .14 + (i * 53 % 7) * .014, .005, h * .05, "Eq_led" if i == 4 else "Eq_verde")
    en("Cuerpo")
    for i in range(3):
        cil(.2 + i * .045, F - .002, z, .013, .014, ("Eq_azul", "Eq_claro", "Eq_ambar")[i], "Y", 10)


def rack(variante):
    random.seed(variante + 5)
    armario(2.0, "Eq_azul")
    planes = {
        0: [(srv2, .19), (srv2, .19, True), (ciego, .07), (srv1, .1), (srv1, .1, True), (srv1, .1), (srv1, .1, True), (ciego, .07), (kvm, .2), (srv2, .19), (srv2, .19, True), (srv1, .1), (srv1, .1)],
        1: [(discos, .3), (discos, .3), (ciego, .07), (srv1, .1, True), (srv1, .1, True), (discos, .3), (ciego, .07), (srv2, .19, True), (srv1, .1), (srv1, .1)],
        2: [(gpu, .32), (gpu, .32), (ciego, .07), (srv1, .1), (srv1, .1, True), (ciego, .07), (gpu, .32), (srv2, .19), (srv1, .1), (srv1, .1, True)],
    }[variante]
    total = sum(p[1] for p in planes)
    k = 1.8 / total
    z = .11
    for f, h, *a in planes:
        f(z + h * k / 2, h * k, *a)
        z += h * k
    techo_cables(2.0, ("Eq_azul", "Eq_azul", "Eq_ambar", "Eq_cable_r"))
    for s in (-1, 1):
        ventilador(s * .19, .13, 2.0, .15, "Z", "Eq_marco", marco="Eq_carcasa")
    placa(2.0, "Eq_azul")


def techo_cables(alto, cs):
    """Canaleta trasera por la que entran los cables."""
    en("Cuerpo")
    caja(0, .375, alto + .015, .7, .09, .03, "Eq_oscuro", .004)
    for i, c in enumerate(cs):
        y, z = .352 + i % 3 * .02, alto + .042
        tubo([(-.44, y, z), (-.2, y + .008, z + .004), (.05, y - .006, z), (.25, y + .006, z + .004), (.44, y, z)], .012, c, 6)


def placa(alto, acento):
    """Chapa del techo donde el juego escribe el número del equipo."""
    en("Cuerpo")
    caja(0, -.2, alto + .006, .5, .26, .014, "Eq_claro", .004)
    caja(-.235, -.2, alto + .0145, .03, .26, .006, acento)


# ------------------------------------------------------------------ red
def bocas(z, n, filas, mat, x0=-.3, paso=.05, alto=.034):
    sitios = []
    for f in range(filas):
        for i in range(n):
            x, zz = x0 + i * paso, z + (f - (filas - 1) / 2) * alto * 1.25
            caja(x, F - .001, zz, paso * .74, .012, alto * .9, mat)
            caja(x, F - .006, zz - .003, paso * .46, .006, alto * .5, "Eq_fondo")
            sitios.append((x, F - .008, zz))
    return sitios


def red():
    random.seed(11)
    A = 1.3
    armario(A, "Eq_verde")
    def conmutador(z, h, mat):
        bandeja(z, h, mat)
        b = bocas(z - .008, 11, 2, "Eq_marco" if mat != "Eq_claro" else "Eq_oscuro")
        luces(-.3, z + h * .4 - .006, 11, .05)
        caja(.285, F + .001, z, .05, .012, h * .5, "Eq_verde", .003)
        return b
    p1 = 1.14
    bandeja(p1, .12, "Eq_claro"); a1 = bocas(p1, 12, 1, "Eq_oscuro", -.3, .054, .05)
    s1 = conmutador(.95, .15, "Eq_oscuro")
    ciego(.835, .07)
    bandeja(.735, .12, "Eq_claro"); a2 = bocas(.735, 12, 1, "Eq_oscuro", -.3, .054, .05)
    s2 = conmutador(.545, .15, "Eq_oscuro")
    ciego(.43, .07)
    bandeja(.25, .26, "Eq_oscuro")                                                          # cortafuegos
    caja(-.1, F + .001, .25, .42, .012, .17, "Eq_verde", .004)
    for i in range(4):
        for j in range(3):
            caja(-.25 + i * .1 + (j % 2) * .03 - .01, F - .006, .2 + j * .05, .085, .006, .04, "Eq_claro", .002)
    luces(.17, .29, 6, .024); luces(.17, .25, 6, .024); luces(.17, .21, 6, .024)
    cs = ("Eq_ambar", "Eq_azul", "Eq_cable_r", "Eq_verde", "Eq_claro")
    for panel, sw, sem in ((a1, s1, 0), (a2, s2, 2)):
        for i in range(0, 11):
            if (i + sem) % 6 == 5:
                continue
            c = cs[(i // 2 + sem) % 5]
            q = sw[11 + (i * 4 + sem) % 11 if i % 2 else (i * 4 + sem) % 11]
            for p in (panel[i], q):
                caja(p[0], p[1] - .008, p[2], .022, .022, .02, c)
            arco((panel[i][0], panel[i][1] - .018, panel[i][2]), (q[0], q[1] - .018, q[2]), .05 + .03 * (i % 3), .0065, c, .035 + .012 * (i % 3))
    # techo: router con antenas y mazo de cables
    techo_cables(A, ("Eq_ambar", "Eq_azul", "Eq_cable_r", "Eq_verde", "Eq_claro"))
    placa(A, "Eq_verde")
    caja(0, .14, A + .03, .46, .24, .05, "Eq_oscuro", .012)
    caja(0, .14, A + .057, .3, .1, .004, "Eq_verde")
    for i in range(3):
        x = (i - 1) * .17
        cil(x, .25, A + .06, .016, .03, "Eq_fondo", "Z", 8)
        tubo([(x, .25, A + .06), (x + (i - 1) * .035, .25, A + .25)], .011, "Eq_claro", 6)
    for i in range(6):
        en("Act_A" if i % 2 else "Act_B")
        caja(-.125 + i * .05, .045, A + .057, .022, .016, .006, "Eq_led")
    en("Cuerpo")


# ------------------------------------------------------------------ SAI
RAYO = [(.05, .5), (-.26, -.06), (-.03, -.06), (-.09, -.5), (.26, .1), (.03, .1), (.16, .5)]


def rayo(x, y, z, t, mat, eje):
    bm = partes[actual][0]
    pone = (lambda a, b, h: (x + a * t, y + b * t, z + h)) if eje == "Z" else (lambda a, b, h: (x + a * t, y - h, z + b * t))
    ab, ar = [bm.verts.new(pone(a, b, 0)) for a, b in RAYO], [bm.verts.new(pone(a, b, .012)) for a, b in RAYO]
    cs = [bm.faces.new(ar)] + [bm.faces.new((ab[i], ab[(i + 1) % 7], ar[(i + 1) % 7], ar[i])) for i in range(7)]
    bmesh.ops.recalc_face_normals(bm, faces=cs)
    _mat(cs, mat)


def nivel(x, z, ancho, alto, y=F - .006, techo=None):
    """Cinco barras; con techo, las repite tumbadas encima para verlas desde arriba."""
    for i in range(5):
        en(f"Nivel_{i}")
        caja(x + (i - 2) * ancho / 5, y, z, ancho / 5 * .78, .012, alto, "Eq_led", .003)
        if techo:
            tx, ty, tz, ta, tf = techo
            caja(tx + (i - 2) * ta / 5, ty, tz, ta / 5 * .78, tf, .012, "Eq_led", .003)
    en("Cuerpo")


def sai():
    random.seed(3)
    A = 1.5
    armario(A, "Eq_ambar", "Eq_claro")
    caja(0, F + .03, 1.235, .73, .06, .34, "Eq_oscuro", .008)                           # consola
    caja(.06, F - .001, 1.27, .5, .014, .18, "Eq_fondo", .004)
    rayo(-.28, F, 1.27, .17, "Eq_ambar", "Y")
    caja(.316, F - .004, 1.27, .014, .012, .06, "Eq_marco")                             # borne de la pila
    nivel(.06, 1.27, .46, .13, F - .011, (.03, .14, A + .022, .5, .15))
    for i in range(4):
        cil(-.12 + i * .08, F - .003, 1.115, .016, .016, ("Eq_led2", "Eq_claro", "Eq_claro", "Eq_cable_r")[i], "Y", 10)
    for i in range(4):                                                                       # módulos de batería
        z = .21 + i * .235
        caja(0, F + .03, z, .73, .06, .215, "Eq_carcasa", .01)
        caja(-.05, F - .002, z + .02, .44, .012, .11, "Eq_oscuro", .004)
        for k in range(7):
            caja(-.23 + k * .06, F - .008, z + .02, .03, .006, .08, "Eq_fondo")
        for s in (-1, 1):
            caja(-.05 + s * .15, F - .016, z - .07, .02, .034, .02, "Eq_marco")
        caja(-.05, F - .032, z - .07, .34, .016, .024, "Eq_marco", .005)
        rayo(.275, F + .001, z + .03, .085, "Eq_ambar", "Y")
        luces(.25, z - .06, 3, .024, F - .003, .012)
    placa(A, "Eq_ambar")
    caja(.02, .14, A + .008, .62, .2, .018, "Eq_oscuro", .005)
    caja(.34, .14, A + .008, .02, .08, .018, "Eq_marco")
    techo_cables(A, ("Eq_cable_r", "Eq_fondo", "Eq_ambar"))


# ------------------------------------------------------------------ climatizador
def clima():
    random.seed(8)
    A, W = 2.2, 1.56
    en("Cuerpo")
    caja(0, .01, .04, W - .06, .8, .08, "Eq_fondo")
    caja(0, .015, A / 2 + .03, W, .85, A - .08, "Eq_claro", .03)
    for s in (-1, 1):
        caja(s * (W / 2 + .003), .02, .55, .01, .6, .5, "Eq_marco", .003)
        for i in range(6):
            caja(s * (W / 2 + .008), .02, .37 + i * .07, .006, .5, .03, "Eq_fondo")
    caja(0, F + .01, 1.42, W - .1, .03, .84, "Eq_carcasa", .02)                         # panel de ventiladores
    for s in (-1, 1):
        ventilador(s * .355, F - .006, 1.42, .3, "Y", "Eq_cian", 8)
    caja(0, F + .008, .5, W - .1, .03, .62, "Eq_marco", .015)                          # lamas
    for i in range(8):
        caja(0, F - .008, .25 + i * .072, W - .2, .012, .05, "Eq_claro", .003, rx=math.radians(-28))
    caja(0, F + .006, .91, W - .1, .03, .12, "Eq_oscuro", .01)                         # mandos
    nivel(-.38, .91, .5, .06, F - .013, (.42, -.18, A + .014, .46, .2))
    for i in range(3):
        cil(.12 + i * .08, F - .012, .91, .02, .016, ("Eq_led2", "Eq_claro", "Eq_cable_r")[i], "Y", 12)
    luces(.42, .91, 8, .03, F - .012, .013)
    caja(0, F + .004, 1.94, W - .1, .02, .05, "Eq_cian", .005)
    en("Estado")
    caja(0, F - .002, 2.02, W - .1, .014, .035, "Eq_led", .004)
    caja(0, F + .038, A - .004, W - .1, .05, .022, "Eq_led", .005)
    for s in (-1, 1):
        caja(s * (W / 2 - .025), F - .002, 1.05, .022, .012, 1.8, "Eq_led", .003)
    en("Cuerpo")
    caja(.42, -.18, A - .004, .54, .26, .014, "Eq_oscuro", .004)
    caja(-.38, -.18, A - .004, .5, .26, .014, "Eq_claro", .004); caja(-.615, -.18, A + .005, .03, .26, .006, "Eq_cian")
    for s in (-1, 1):
        ventilador(s * .38, .19, A - .008, .2, "Z", "Eq_cian", 7, marco="Eq_carcasa")


# ------------------------------------------------------------------ puerta de Recursos Rumanos
def puerta():
    """Hueco de 1,5 x 2,96 m de la pared este, con el despacho detrás. La Hoja tiene el origen en las bisagras."""
    random.seed(4)
    en("Cuerpo")
    for s in (-1, 1):
        caja(s * .715, .02, 1.48, .09, .2, 2.96, "Eq_marco", .012)
    caja(0, .02, 2.13, 1.36, .2, .09, "Eq_marco", .012)
    caja(0, .03, 2.56, 1.36, .14, .8, "Eq_azul_o")
    caja(0, .02, 2.93, 1.5, .2, .07, "Eq_marco", .01)
    caja(0, -.055, 2.57, 1.26, .03, .6, "Eq_claro", .01)                                # rótulo (el texto lo pone el juego)
    for i, m in enumerate(("Eq_azul", "Eq_ambar", "Eq_cable_r")):
        caja((i - 1) * .4, -.073, 2.31, .4, .008, .05, m)
    caja(0, -.62, .008, 1.15, .7, .012, "Eq_fondo", .003); caja(0, -.62, .012, 1.0, .55, .012, "Eq_azul_o", .003)
    # despacho
    caja(0, 1.5, .012, 2.8, 2.7, .02, "Eq_pared"); caja(0, 1.2, .024, 1.1, 2.0, .012, "Eq_moqueta")
    caja(0, 2.86, 1.48, 2.9, .08, 2.96, "Eq_pared"); caja(-1.42, 1.5, 1.48, .08, 2.7, 2.96, "Eq_pared"); caja(1.42, 1.5, .45, .08, 2.7, .9, "Eq_pared")
    caja(0, 2.8, .06, 2.8, .03, .12, "Eq_azul_o"); caja(-1.36, 1.5, .06, .03, 2.6, .12, "Eq_azul_o")
    caja(.35, 2.1, .73, 1.3, .6, .05, "Eq_madera", .01)
    for s in (-1, 1):
        caja(.35 + s * .6, 2.1, .36, .05, .54, .7, "Eq_oscuro")
    caja(.35, 1.84, .5, 1.14, .02, .4, "Eq_oscuro")
    caja(.55, 2.2, 1.0, .44, .03, .28, "Eq_fondo", .008); caja(.55, 2.2, .82, .06, .06, .12, "Eq_fondo")
    for i in range(7):                                                                       # montaña de finiquitos
        caja(.0 + random.uniform(-.02, .02), 2.05 + random.uniform(-.02, .02), .77 + i * .022, .24, .32, .02, ("Eq_claro", "Eq_ambar", "Eq_claro")[i % 3])
    for k, h in ((-1.12, 1.3), (-.66, 1.3)):                                                # archivadores
        caja(k, 2.55, h / 2, .42, .5, h, "Eq_carcasa", .01)
        for i in range(4):
            caja(k, 2.295, .19 + i * .3, .36, .012, .26, "Eq_marco", .004); caja(k, 2.28, .24 + i * .3, .14, .02, .02, "Eq_fondo")
    caja(-.9, 2.5, 1.39, .5, .3, .17, "Eq_madera", .01)
    for i in range(3):                                                                       # gráfica en caída libre
        caja(.1 + i * .3, 2.81, 1.85 - i * .13, .2, .01, .5 - i * .26 + .02, ("Eq_verde", "Eq_ambar", "Eq_cable_r")[i])
    caja(.4, 2.815, 1.8, 1.1, .01, .8, "Eq_claro")
    en("Hoja", (-.665, .0, 0))
    caja(0, 0, 1.045, 1.32, .05, 2.05, "Eq_madera", .008)
    caja(0, -.028, .17, 1.2, .012, .24, "Eq_marco", .003)
    for z, h in ((.68, .56), (1.62, .74)):
        caja(0, -.027, z, 1.02, .012, h, "Eq_oscuro", .004)
    caja(0, -.036, 1.62, .9, .008, .62, "Eq_cian")
    caja(-.2, -.042, 1.62, .06, .006, .6, "Eq_claro")
    caja(.56, -.04, 1.04, .08, .02, .2, "Eq_marco", .004); caja(.5, -.075, 1.06, .2, .03, .03, "Eq_ambar", .006)
    en("Cuerpo")


# ------------------------------------------------------------------ exportar
def exportar(nombre, f, *a):
    global giros
    giros = 0
    partes.clear()
    f(*a)
    objs, tris = [], 0
    vuelta = Matrix.Rotation(math.pi, 4, "Z")   # el exportador deja -Y mirando a +Z de Unity
    for n, (bm, o, ms) in partes.items():
        if not bm.verts:
            continue
        bmesh.ops.transform(bm, verts=bm.verts, matrix=vuelta @ Matrix.Translation(-o))
        me = bpy.data.meshes.new(n)
        tris += sum(len(p.verts) - 2 for p in bm.faces)
        bm.to_mesh(me); bm.free()
        if n in ("Cuerpo", "Hoja") or n.startswith("Giro"):
            ca = me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER")
            for p in me.polygons:
                for li in p.loop_indices:
                    ca.data[li].color = (*COLORES[ms[p.material_index]], 1)
                p.material_index = 0
            ms = ["Eq_pintura"]
        for m in ms:
            me.materials.append(material(m))
        ob = bpy.data.objects.new(n, me)
        ob.location = vuelta @ o
        bpy.context.scene.collection.objects.link(ob)
        objs.append(ob)
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    for ob in objs:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=os.path.join(SALIDA, nombre + ".fbx"), use_selection=True, object_types={"MESH"},
                             apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
                             use_mesh_modifiers=True, mesh_smooth_type="FACE", colors_type="LINEAR", bake_anim=False)
    print(f"[equipos] {nombre}: {tris} triángulos, {len(objs)} piezas")
    for ob in objs:
        ob.name = nombre + " " + ob.name
    return objs


def material(n):
    m = bpy.data.materials.get(n)
    if not m:
        m = bpy.data.materials.new(n)
        m.diffuse_color = (*COLORES[n], 1)
        m.use_nodes = True
        b = next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*COLORES[n], 1)
    return m


bpy.ops.wm.read_factory_settings(use_empty=True)
x = 0
for nombre, f, *a in (("Eq_Rack0", rack, 0), ("Eq_Rack1", rack, 1), ("Eq_Rack2", rack, 2), ("Eq_Red", red), ("Eq_SAI", sai), ("Eq_Clima", clima), ("Rrhh_Puerta", puerta)):
    objs = exportar(nombre, f, *a)
    raiz = bpy.data.objects.new(nombre, None); bpy.context.scene.collection.objects.link(raiz)
    for ob in objs:
        ob.parent = raiz
    if nombre in ("Eq_Clima", "Rrhh_Puerta"):
        x += .4 if nombre == "Eq_Clima" else .8
    raiz.location.x = x; raiz.rotation_euler.z = math.pi
    x += 1.08
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(AQUI, "..", "Escenario", "equipos.blend"))

if "--" in sys.argv:   # vista previa
    sc = bpy.context.scene
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"; sc.display.shading.color_type = "VERTEX"
    sc.display.shading.show_cavity = True; sc.display.shading.show_shadows = True
    sc.view_settings.view_transform = "Standard"
    d = sys.argv[sys.argv.index("--") + 1]
    for n, pos, mira, lente, res in (("frente", (2.4, -7, 2.6), (2.85, 0, .95), 34, (1800, 800)), ("arriba", (2.8, -4.5, 7), (2.85, 0, 1), 36, (1800, 800)),
                                     ("red", (3.0, -2.3, 1.4), (3.7, 0, .85), 34, (1300, 900)),
                                     ("puerta", (7.2, -3.6, 2.2), (7.7, .4, 1.3), 30, (1300, 900))):
        cam.location = pos; cam.data.lens = lente
        cam.rotation_euler = (Vector(mira) - cam.location).to_track_quat("-Z", "Y").to_euler()
        sc.render.resolution_x, sc.render.resolution_y = res
        sc.render.filepath = os.path.join(d, f"eq_{n}.png")
        bpy.ops.render.render(write_still=True)
