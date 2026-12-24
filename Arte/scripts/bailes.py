"""Los once bailes de la ruleta, para Poxe y Albert (Lisboa los hereda de Albert).
Las poses no se dan con ángulos sino con sitios: dónde pisa cada pie y a dónde va cada mano, en proporción al cuerpo.
Así quedan igual en un cuerpo de brazos cortos que en uno de brazos largos, y los pies no patinan ni atraviesan el suelo.
Uso: blender --background Personaje.blend --python bailes.py -- <blend de salida> [fbx de salida ...]"""
import bpy, math, sys
import numpy as np
from mathutils import Vector, Matrix, Quaternion

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); PRE = "mixamorig:"; TAU = 2 * math.pi
FPS = bpy.context.scene.render.fps
HUESOS = [b for b in rig.data.bones]                     # los padres van antes que los hijos
REST = {b.name.replace(PRE, ""): b.matrix_local.copy() for b in HUESOS}
PADRE = {b.name.replace(PRE, ""): (b.parent.name.replace(PRE, "") if b.parent else None) for b in HUESOS}
REL = {n: (REST[p].inverted() @ REST[n] if p else REST[n].copy()) for n, p in PADRE.items()}
ORDEN = list(PADRE); TOON = bool(rig.get("toon")); POXE = TOON or "Coleta1" in PADRE and "Raul" not in bpy.data.filepath   # el cuerpo del Raúl antiguo: brazos cortos y cabezón
r0 = lambda n: REST[n].translation.copy()
V = Vector; LADOS = (("Left", 1), ("Right", -1))

# medidas del cuerpo
BR = (r0("LeftForeArm") - r0("LeftArm")).length; AN = (r0("LeftHand") - r0("LeftForeArm")).length; BRAZO = BR + AN
MU = (r0("LeftLeg") - r0("LeftUpLeg")).length; PA = (r0("LeftFoot") - r0("LeftLeg")).length; PIERNA = MU + PA
HOMBRO = r0("LeftArm").x
ESCAB, _MENTON, _PY, _PZ = [float(x) for x in rig["cabeza"]] if "cabeza" in rig else (1.0, 0.0, 0.0, 0.0)      # los muñecos nuevos: la cabeza va a escala desde la barbilla
def de_taller(p):
    """un punto de la cabeza dado en las medidas de taller, en las de verdad"""
    return V((p[0] * ESCAB, _PY + (p[1] - _PY) * ESCAB, _MENTON + (p[2] - _PZ) * ESCAB)) if ESCAB != 1 else V(p)


class Pose:
    def __init__(s): s.q = {n: Quaternion() for n in ORDEN}; s.loc = V((0, 0, 0)); s.g = {}
POS = Pose()


def limpia(): POS.__init__()
def glob(n):
    if n in POS.g: return POS.g[n]
    p = PADRE[n]; m = (glob(p) @ REL[n]) if p else REL[n].copy()
    if not p: m = m @ Matrix.Translation(POS.loc)
    POS.g[n] = m @ POS.q[n].to_matrix().to_4x4(); return POS.g[n]
def pon_rot(n, R):
    """rotación global del hueso n (Quaternion)"""
    p = PADRE[n]; base = (glob(p) @ REL[n]) if p else REL[n]
    POS.q[n] = (base.to_quaternion().inverted() @ R).normalized(); POS.g = {}
def gira(n, eje, ang): pon_rot(n, Quaternion(V(eje), ang) @ glob(n).to_quaternion())
def cab(n): return glob(n).translation.copy()
def dif(n): return glob(n).to_quaternion() @ REST[n].to_quaternion().inverted()      # giro respecto al reposo
def euler(yaw, pitch, roll): return Quaternion((0, 0, 1), yaw) @ Quaternion((1, 0, 0), pitch) @ Quaternion((0, 1, 0), roll)
def marco(y, z):
    y = y.normalized(); z = (z - y * z.dot(y)).normalized(); return Matrix((y.cross(z), y, z)).transposed().to_quaternion()


# tiempos
def ss(a, b, x): t = max(0.0, min(1.0, (x - a) / (b - a))); return t * t * (3 - 2 * t)
def seno(x): return math.sin(TAU * x)
def salto(x): return math.sin(math.pi * (x % 1.0))
def seco(x):
    """0 a 1 con golpe seco, se pasa un poco y se asienta"""
    return 0.0 if x <= 0 else 1 - math.exp(-7 * x) * math.cos(9 * x)
def claves(t, lista):
    """interpola suave entre (tiempo, valor)"""
    if t <= lista[0][0]: return lista[0][1]
    for (a, x), (b, y) in zip(lista, lista[1:]):
        if t <= b: return x + (y - x) * ss(a, b, t)
    return lista[-1][1]


# ---------------------------------------------------------------- partes del cuerpo (yaw +: a su izquierda; pitch +: adelante; roll +: a su izquierda)
def cadera(x=0, y=0, z=0, yaw=0, pitch=0, roll=0):
    """desplazamiento en largos de pierna"""
    POS.loc = REST["Hips"].to_quaternion().inverted() @ (V((x, y, z - .045)) * PIERNA); POS.g = {}
    pon_rot("Hips", euler(yaw, pitch, roll) @ REST["Hips"].to_quaternion())
def torso(yaw=0, pitch=0, roll=0):
    for n, k in (("Spine", .30), ("Spine1", .35), ("Spine2", .35)):
        B = dif("Hips")
        for eje, a in (((0, 0, 1), yaw), ((1, 0, 0), pitch), ((0, 1, 0), roll)): gira(n, B @ V(eje), a * k)
def cabeza(yaw=0, pitch=0, roll=0):
    """orientación de la cabeza respecto al mundo; el cuello hace la mitad del camino"""
    R = euler(yaw, pitch, roll); medio = dif("Spine2").slerp(R, .5)
    pon_rot("Neck", medio @ REST["Neck"].to_quaternion()); pon_rot("Head", R @ REST["Head"].to_quaternion())
def dos_huesos(S, T, a, b, polo):
    d = T - S; L = max(abs(a - b) * 1.02 + 1e-4, min((a + b) * .996, d.length)); u = d.normalized()
    v = polo - u * polo.dot(u); v = v.normalized() if v.length > 1e-5 else V((0, 0, 1)); c = (a * a + L * L - b * b) / (2 * a * L)
    return S + u * a * c + v * a * math.sqrt(max(0, 1 - c * c)), S + u * L
def alinea(n, hijo, d):
    """gira n lo mínimo para que su hijo quede en la dirección d"""
    act = glob(n).to_quaternion() @ (REST[n].to_quaternion().inverted() @ (r0(hijo) - r0(n)))
    pon_rot(n, act.rotation_difference(d) @ glob(n).to_quaternion())


SUELA = {}
def suela(L):
    """puntos del contorno de la planta (los del pie y los de la puntera), respecto a la articulación de los dedos"""
    if L not in SUELA:
        q = [i for i in range(len(MP)) if ORDEN[MI[i, 0]] in (L + "Foot", L + "ToeBase") and MP[i, 2] < .055]; P = MP[q][:, :3]; de = np.array([ORDEN[MI[i, 0]] == L + "ToeBase" for i in q]); b = np.array(r0(L + "ToeBase")); R = []
        for m in (~de, de): Q = P[m] - b; R.append(Q[sorted({int(np.argmax(Q[:, 0] * math.cos(a) + Q[:, 1] * math.sin(a) - .5 * Q[:, 2])) for a in np.linspace(0, TAU, 40)})])
        SUELA[L] = R
    return SUELA[L]
def pie(L, x=0, y=0, alto=0, yaw=.18, talon=0, rodilla=None, junto=None):
    """x, y, alto: dónde está la planta respecto al reposo, en largos de pierna (x: hacia fuera). talon: cuánto lo levanta (rad)"""
    s = 1 if L == "Left" else -1; b0 = r0(L + "ToeBase"); suelo = V((b0.x + s * x * PIERNA, b0.y + y * PIERNA, b0.z + alto * PIERNA))
    if junto is not None: suelo = junto
    R = Quaternion((0, 0, 1), s * yaw) @ Quaternion((1, 0, 0), talon); plana = talon > 0 and alto <= .001
    if TOON:      # zapatones: si al girar el pie alguna esquina de la suela baja del suelo, sube lo justo
        A, D = suela(L); Rf, Rd = np.array(R.to_matrix()), np.array((Quaternion((0, 0, 1), s * yaw) if plana else R).to_matrix()); suelo = V((suelo.x, suelo.y, max(suelo.z, -min((A @ Rf.T)[:, 2].min(), (D @ Rd.T)[:, 2].min()))))
    tob = suelo - R @ (b0 - r0(L + "Foot"))
    polo = V(rodilla) if rodilla else V((s * (.12 + yaw), -1, .1)); S = cab(L + "UpLeg"); E, F = dos_huesos(S, tob, MU, PA, polo)
    alinea(L + "UpLeg", L + "Leg", E - S); alinea(L + "Leg", L + "Foot", F - cab(L + "Leg"))
    pon_rot(L + "Foot", R @ REST[L + "Foot"].to_quaternion())
    if plana: pon_rot(L + "ToeBase", Quaternion((0, 0, 1), s * yaw) @ REST[L + "ToeBase"].to_quaternion())


H0 = {}
for L, s in LADOS:
    h = (r0(L + "HandMiddle1") - r0(L + "Hand")).normalized(); H0[L] = (h, -s * h.cross(r0(L + "HandPinky1") - r0(L + "HandIndex1")).normalized())
def brazo(L, codo, muneca, mano=None, palma=None, cierre=.3):
    """coloca hombro-codo-muñeca y la mano (dirección de los dedos y hacia dónde mira la palma)"""
    s = 1 if L == "Left" else -1; S = cab(L + "Arm"); d = (codo - S).normalized(); B = dif("Spine2"); lat = B @ V((s, 0, 0))
    d0 = B @ (r0(L + "ForeArm") - r0(L + "Arm")).normalized(); q0 = B @ REST[L + "Arm"].to_quaternion()
    # el brazo sube por el lado, como el de verdad: así no se retuerce al pasar de abajo a arriba
    G = lat.rotation_difference(d) @ d0.rotation_difference(lat); fl = G @ (B @ V((0, -1, 0))); f = (muneca - codo); f = f - d * f.dot(d); fl = fl - d * fl.dot(d)
    if f.length > 1e-4: a = math.atan2(d.dot(fl.cross(f)), fl.dot(f)); G = Quaternion(d, .5 * a) @ G
    pon_rot(L + "Arm", G @ q0); alinea(L + "ForeArm", L + "Hand", muneca - cab(L + "ForeArm"))
    if mano is not None:
        h0, p0 = H0[L]; h = V(mano).normalized()
        if palma is None: R = (glob(L + "Hand").to_quaternion() @ REST[L + "Hand"].to_quaternion().inverted()); R = (R @ h0).rotation_difference(h) @ R
        else: R = marco(h, V(palma)) @ marco(h0, p0).inverted()
        eje = (muneca - cab(L + "ForeArm")).normalized(); rel = R @ dif(L + "ForeArm").inverted(); tw = 2 * math.atan2(V((rel.x, rel.y, rel.z)).dot(eje), rel.w); tw = (tw + math.pi) % TAU - math.pi
        gira(L + "ForeArm", eje, .55 * tw); pon_rot(L + "Hand", R @ REST[L + "Hand"].to_quaternion())
    dedos(L, cierre)
def mano(L, t, polo, mano=None, palma=None, cierre=.3, mundo=False):
    """t: muñeca respecto al hombro en largos de brazo (x hacia fuera), con los ejes del pecho; o un punto del mundo"""
    s = 1 if L == "Left" else -1; B = dif("Spine2"); S = cab(L + "Arm"); e = lambda v: B @ V((s * v[0], v[1], v[2]))
    T = V(t) if mundo else S + e(t) * BRAZO; E, W = dos_huesos(S, T, BR, AN, e(polo)); brazo(L, E, W, e(mano) if mano else None, e(palma) if palma else None, cierre)
def brazo_dir(L, arriba, ante, mano=None, palma=None, cierre=.3):
    """las direcciones del brazo y del antebrazo, con los ejes del pecho"""
    s = 1 if L == "Left" else -1; B = dif("Spine2"); e = lambda v: (B @ V((s * v[0], v[1], v[2]))).normalized(); S = cab(L + "Arm"); E = S + e(arriba) * BR
    brazo(L, E, E + e(ante) * AN, e(mano or ante), e(palma) if palma else None, cierre)
def encoge(L, k): s = 1 if L == "Left" else -1; gira(L + "Shoulder", dif("Spine2") @ V((0, 1, 0)), -s * k)
DEDOS = bool(rig.get("dedos"))      # los muñecos nuevos: cada dedo con sus tres falanges; girar en positivo lo cierra
def dedo(L, f, c):
    """un dedo suelto: 0 estirado, .3 en reposo, 1 cerrado del todo"""
    for j, (a, b) in enumerate(((4, 12), (8, 30), (6, 36)) if f == "Thumb" else ((8, 60), (20, 80), (14, 50)), 1): POS.q[f"{L}Hand{f}{j}"] = Quaternion((1, 0, 0), math.radians(a * (c - .3) / .3 if c < .3 else b * (c - .3) / .7))
    POS.g = {}
def dedos(L, c):
    s = 1 if L == "Left" else -1
    if DEDOS:
        for f, k in (("Index", .94), ("Middle", 1), ("Ring", 1.03), ("Pinky", 1.06), ("Thumb", 1)): dedo(L, f, c * k)
    elif POXE:
        for n, a in ((L + "HandMiddle1", 20 + 70 * c), (L + "HandThumb2", 10 + 35 * c)): POS.q[n] = Quaternion((1, 0, 0), math.radians(a * s))
    else:
        for f in ("Index", "Middle", "Ring", "Pinky"):
            for j, k in ((1, .9), (2, 1.0), (3, .8)): POS.q[f"{L}Hand{f}{j}"] = Quaternion((1, 0, 0), (.25 - .75 * c) * k)
        for j in (1, 2, 3): POS.q[f"{L}HandThumb{j}"] = Quaternion((1, 0, 0), (.06 - .3 * c))
    POS.g = {}
def pulgar_plano(L, k=1):
    """con la palma en el suelo, el pulgar se abre a un lado en vez de clavarse"""
    if not DEDOS: return
    s = 1 if L == "Left" else -1; n = L + "HandThumb1"; q = glob(n).to_quaternion(); alinea(n, L + "HandThumb3", V((-s * .80, -.60, .10)).normalized()); pon_rot(n, q.slerp(glob(n).to_quaternion(), k))
def coleta(lado, atras):
    if "Coleta1" in PADRE:
        for i in range(3): k = .5 + .35 * i; gira(f"Coleta{i+1}", (0, 1, 0), lado * k); gira(f"Coleta{i+1}", (1, 0, 0), atras * k)


# ---------------------------------------------------------------- apoyar el cuerpo tumbado: se mira la piel de verdad
def muestra():
    P, I, W = [], [], []; idx = {n: i for i, n in enumerate(ORDEN)}
    for o in bpy.data.objects:
        if o.type != 'MESH' or not any(m.type == 'ARMATURE' for m in o.modifiers): continue
        gn = {g.index: idx.get(g.name.replace(PRE, "")) for g in o.vertex_groups}; paso = max(1, len(o.data.vertices) // 700); Mw = rig.matrix_world.inverted() @ o.matrix_world
        for v in list(o.data.vertices)[::paso]:
            w = sorted(((g.weight, gn[g.group]) for g in v.groups if gn[g.group] is not None and g.weight > .02), reverse=True)[:4]
            if not w or ORDEN[w[0][1]].startswith("Coleta") : continue
            t = sum(x for x, _ in w); w += [(0, 0)] * (4 - len(w)); P.append((*(Mw @ v.co), 1)); I.append([i for _, i in w]); W.append([x / t for x, _ in w])
    return np.array(P), np.array(I), np.array(W)
MP, MI, MW = muestra(); INV = {n: REST[n].inverted() for n in ORDEN}
def piel(solo=None):
    M = np.array([np.array(glob(n) @ INV[n]) for n in ORDEN]); q = np.einsum('ij,ijkl,il->ik', MW, M[MI], MP); return q
def apoya(extra=0.0):
    sube(-piel()[:, 2].min() + extra)
def sube(dz): POS.loc = POS.loc + REST["Hips"].to_quaternion().inverted() @ V((0, 0, dz)); POS.g = {}
def ang_tumbado():
    """tumbado boca arriba, cuánto le falta para los 90 grados: la cabeza y los talones tocan el suelo a la vez"""
    if not hasattr(ang_tumbado, "a"):
        guarda = (dict(POS.q), POS.loc.copy()); en = lambda *n: np.isin(MI[:, 0], [ORDEN.index(x) for x in n]); C, T = en("Head"), en("LeftFoot", "RightFoot"); mejor = (9, .17)
        for a in np.arange(0, .34, .02):
            limpia(); tumba(-(math.pi / 2 - a), y=r0("LeftFoot").y + .06); q = piel()[:, 2]; mejor = min(mejor, (abs(q[C].min() - q[T].min()), float(a)))
        ang_tumbado.a = mejor[1]; POS.q, POS.loc, POS.g = guarda[0], guarda[1], {}; print("TUMBADO", round(mejor[1], 2), "diferencia", round(mejor[0], 3))
    return ang_tumbado.a
def tumba(ang, y=0.0):
    """gira todo el cuerpo como una tabla sobre los talones (ang < 0: hacia atrás)"""
    m = Matrix.Translation(V((0, y, 0))) @ Matrix.Rotation(ang, 4, 'X') @ Matrix.Translation(V((0, -y, 0))) @ glob("Hips")
    POS.loc = REL["Hips"].inverted() @ m.translation; POS.g = {}; pon_rot("Hips", m.to_quaternion())


# ================================================================ LOS BAILES (t en segundos)
def pantallazo(t):
    """se cuelga temblando, cae de espaldas tieso, le dan dos calambres y se levanta de golpe"""
    tiembla = (1 - ss(.75, .85, t)) * ss(0, .1, t); vib = tiembla * math.sin(t * 95) * .05
    a = 0 if t < .8 else min(1.0, ((t - .8) / .62) ** 2.4); bote = .07 * abs(math.sin((t - 1.42) * 11)) * math.exp(-(t - 1.42) * 5) if t > 1.42 else 0
    sube_ = ss(3.35, 3.75, t); a = (a - bote) * (1 - sube_); despierta = salto(min(1, max(0, (t - 3.75) / .75))) if t > 3.75 else 0
    chispa = max(0, math.sin((t - 2.0) * 40)) * (ss(2.0, 2.05, t) * (1 - ss(2.35, 2.4, t)) + ss(2.75, 2.8, t) * (1 - ss(3.0, 3.05, t)))
    cadera(z=.03 + (-.10 * despierta), yaw=vib); torso(yaw=vib * 2, pitch=.10 * despierta); cabeza(yaw=vib * 3 + .45 * math.sin((t - 3.75) * 17) * despierta)
    for L, s in LADOS:
        pie(L, x=.02)
        abre = .10 + .45 * a + .25 * despierta; mano(L, (abre, -.12 * despierta - .05, -.99 + .25 * a + .10 * despierta), (1, .4, 0), cierre=.1)
    if a > 0:
        for L, s in LADOS:
            # tumbado: piernas rectas siguiendo el cuerpo y brazos en cruz
            if chispa: gira(L + "ForeArm", (0, 1, 0), -s * .9 * chispa); gira(L + "UpLeg", (1, 0, 0), -.22 * chispa * (1 if s > 0 else .5))
        tumba(-(math.pi / 2 - (ang_tumbado() if DEDOS else .17 if POXE else .03)) * a, y=r0("LeftFoot").y + .06); apoya()
    coleta(vib + 1.0 * a, .1 * despierta)


def reiniciar(t):
    """se lleva la mano a la oreja, pega dos tirones, se desenchufa, se apaga y arranca a tirones"""
    va = ss(.05, .45, t); tir = .5 * salto((t - .6) / .25) * (.6 < t < .85) + .8 * salto((t - .9) / .25) * (.9 < t < 1.15); sale = ss(1.2, 1.32, t); baja = ss(1.45, 1.9, t)
    apaga = claves(t, [(1.3, 0), (2.0, 1.06), (2.25, .97), (2.5, 1.0)])
    if t > 2.9:
        i = min(4, int((t - 2.9) / .28)); apaga = 1 - (i + seco((t - 2.9 - i * .28) / .28 * 1.2 + .001) if i < 4 else 4 ) / 4 * 1.0
    listo = ss(4.05, 4.2, t) * (1 - ss(4.75, 5.05, t)); mece = math.sin((t - 2.0) * 4.5) * .10 * ss(1.9, 2.2, t) * (1 - ss(2.8, 2.9, t))
    cadera(y=.10 * apaga, z=-.20 * apaga + .02 * listo - .05 * tir, pitch=.18 * apaga); torso(pitch=.95 * apaga - .12 * listo, roll=-.10 * tir - .06 * sale * (1 - baja), yaw=mece * .5)
    cabeza(pitch=1.25 * apaga - .18 * listo, roll=-.10 * va * (1 - baja) - .30 * tir + mece, yaw=.12 * va * (1 - baja))
    for L, s in LADOS: pie(L, x=.03 * apaga)
    cuelga = lambda L: V((.10, 0, -.97)).lerp(dif("Spine2").inverted() @ V((0, -.10 + mece, -.97)), min(1, max(0, apaga)))
    for L, s in LADOS:
        reposo = cuelga(L); reposo = reposo.lerp(V((.62, -.35, .20)), listo)
        if s < 0:
            Hd = glob("Head") @ REST["Head"].inverted(); oreja = Hd @ (V((-ANCHO_CABEZA - .03, r0("Head").y + (.03 if not POXE else 0), ALTO_OREJA - (.15 if not POXE else .10))))
            fuera = cab(L + "Arm") + dif("Spine2") @ V((-.72, -.25, .62)) * BRAZO; codo = V((1, .05, -.35))
            T = (cab(L + "Arm") + dif("Spine2") @ V((-reposo.x, reposo.y, reposo.z)) * BRAZO); k = va * (1 - baja); O = oreja + V((-.10, 0, .02)) * tir; O = O.lerp(fuera, sale)
            mano(L, T.lerp(O, k), V((.3, 1, -.2)).lerp(codo, k), mano=V((.05, -.05, -1)).lerp(V((-.22, .16, 1)), max(k, 0)).lerp(V((.7, -.3, .6)), listo), cierre=.2 + .7 * k, mundo=True)
        else: mano(L, reposo, V((.3, 1, -.2)).lerp(V((.6, .3, -1)), listo), mano=V((.05, -.05, -1)).lerp(V((.7, -.3, .6)), listo), palma=None, cierre=.2 * (1 - listo))
    coleta(mece, -.5 * apaga)


def pollo(t):
    """manos en los sobacos, aleteo, picotazos y pasitos con el culo fuera"""
    p = .42; b = t / p; i = int(b) % 8; x = b % 1.0; mira = claves(t % (8 * p), [(0, .0), (.5 * p, .42), (3.5 * p, .42), (4.5 * p, -.42), (7.5 * p, -.42), (8 * p, 0)])
    pico = ss(0, .22, x) * (1 - ss(.30, .62, x)); al = .5 - .5 * math.cos(TAU * 2 * b); bote = salto(b)
    cadera(x=.05 * (1 if i % 2 else -1) * salto(x), y=.10, z=-.20 + .04 * bote, pitch=.38, yaw=mira * .5); torso(pitch=.12 + .10 * pico, yaw=mira * .3)
    cabeza(yaw=mira, pitch=-.10 + .42 * pico); gira("Neck", dif("Spine2") @ V((1, 0, 0)), .30 * pico)
    for L, s in LADOS:
        toca = (i % 2 == 0) == (s > 0); h = salto(x) if toca else 0; pie(L, x=.08, y=-.02, alto=.17 * h, yaw=.45, talon=-.08 * h)
        encoge(L, .10 + .22 * al); mano(L, (.12, -.24, -.36 + .06 * al), (1.0, .10, -.75 + 1.35 * al), mano=(-.75, -.1, -.45), palma=(-.3, .9, -.2), cierre=.7)
    coleta(-.2 * mira, .25 * pico)


def gusano(t):
    """tumbado boca abajo: la ola entra por el pecho y sale por los pies"""
    D = 1.5; ph = TAU * t / D; LARGO = r0("Head").z; A = .50
    pend = lambda z: A * (.75 + .25 * z / LARGO) * math.sin(ph + TAU * .82 * (z / LARGO)) - .02       # inclinación del cuerpo a esa altura
    cadera(); eje = lambda n, inc: pon_rot(n, Quaternion((1, 0, 0), math.pi / 2 - inc) @ REST[n].to_quaternion())
    eje("Hips", pend(r0("Hips").z)); 
    for n in ("Spine", "Spine1", "Spine2"): eje(n, pend(r0(n).z + .05) + (.10 if n == "Spine2" else 0))
    eje("Neck", pend(r0("Neck").z) * .4 + .45); eje("Head", 1.25 + .18 * math.sin(ph + 1.0))
    for L, s in LADOS:
        a = pend(MU * .6 + PA); b = max(-1.3, min(a + .02, pend(PA * .3) - .10)); eje(L + "UpLeg", a); eje(L + "Leg", min(a, b)); 
        pon_rot(L + "Foot", Quaternion((1, 0, 0), math.pi / 2 - min(a, b) + .95) @ REST[L + "Foot"].to_quaternion())
    # el pecho, siempre sobre el mismo sitio del suelo
    POS.loc = REST["Hips"].to_quaternion().inverted() @ V((0, 0, 0)); POS.g = {}; c = cab("Spine2"); 
    brazos = [n for n in ORDEN if "Arm" in n or "Hand" in n]; m = ~np.isin(MI[:, 0], [ORDEN.index(n) for n in brazos]); q = piel()[m]
    POS.loc = POS.loc + REST["Hips"].to_quaternion().inverted() @ V((0, -c.y - .30 * LARGO - .04 * math.sin(ph), -q[:, 2].min())); POS.g = {}
    for L, s in LADOS:
        T = V((s * (HOMBRO + .16 * BRAZO), -.30 * LARGO - .28 * LARGO - .10 * BRAZO, GROSOR_MANO)); mano(L, T, (.9, .75, .1), mano=None, cierre=0, mundo=True)
        h0, p0 = H0[L]; pon_rot(L + "Hand", marco(V((s * -.12, -1, 0)), V((0, 0, -1))) @ marco(h0, p0).inverted() @ REST[L + "Hand"].to_quaternion()); pulgar_plano(L)
    coleta(0, .3 + .2 * math.sin(ph))


def robot(t):
    """posturas en ángulo recto con parón seco; el antebrazo colgando se balancea"""
    D = .5; P = [  # izq (brazo, antebrazo), der (brazo, antebrazo), giro cabeza, giro torso, inclinación, cadera x, pie que se mueve
        ((1, 0, 0), (0, 0, -1), (.12, 0, -1), (0, -1, 0), .55, .15, 0, .06), ((1, 0, 0), (0, 0, 1), (.12, 0, -1), (0, -1, .0), .55, .15, 0, .06),
        ((1, 0, 0), (0, 0, 1), (1, 0, 0), (0, 0, -1), 0, 0, 0, 0), ((1, 0, 0), (0, 0, -1), (1, 0, 0), (0, 0, 1), 0, 0, .0, 0),
        ((.12, 0, -1), (0, -1, 0), (1, 0, 0), (0, 0, 1), -.55, -.15, 0, -.06), ((.12, 0, -1), (0, -1, 0), (1, 0, 0), (0, 0, -1), -.55, -.15, 0, -.06),
        ((.12, 0, -1), (0, -1, 0), (.12, 0, -1), (0, -1, 0), 0, 0, .55, 0), ((.12, 0, -1), (0, -1, 0), (.12, 0, -1), (0, -1, .0), 0, .0, .0, 0)]
    i = int(t / D) % 8; x = (t % D) / D; k = seco(x * 1.5); a, b = P[i - 1], P[i]
    def arco(u, v, eje):   # en arco, no por el camino recto
        u, v = V(u).normalized(), V(v).normalized()
        if u.dot(v) < -.98: return Quaternion(V(eje), math.pi * k) @ u
        return Quaternion().slerp(u.rotation_difference(v), min(1.15, k)) @ u if k <= 1 else (u.rotation_difference(v) @ u).lerp(v, 1)
    n = lambda j: a[j] + (b[j] - a[j]) * k
    cadera(x=n(7), yaw=n(5) * .5, z=-.04 - .03 * salto(min(1, x * 2.5)), pitch=n(6) * .5); torso(yaw=n(5), pitch=n(6)); cabeza(yaw=n(4), pitch=n(6) * .4)
    for L, s in LADOS:
        j = 0 if s > 0 else 2; w = math.sin(x * TAU * 1.5) * math.exp(-3 * x) * .25 if b[j + 1][2] < -.5 else 0; fo = arco(a[j + 1], b[j + 1], (0, 1, 0)); fo = fo + V((w, 0, 0))
        mueve = (i in (0, 4)) and ((s > 0) == (i == 0)); pie(L, x=.05, alto=.10 * salto(min(1, x * 2)) if mueve else 0, yaw=.12)
        brazo_dir(L, arco(a[j], b[j], (0, 1, 0)), fo, cierre=.05)
    coleta(-.25 * (b[4] - a[4]) * math.exp(-4 * x) * math.cos(12 * x), 0)


def giro(t):
    """coge impulso, dos vueltas recogido sobre un pie y remata con los brazos abiertos"""
    carga = ss(.1, .55, t) * (1 - ss(.6, .75, t)); g = ss(.62, 1.75, t); vuelta = -.55 * carga + 2 * TAU * g; rec = ss(.70, .92, t) * (1 - ss(1.5, 1.72, t)); fin = ss(1.62, 1.9, t) * (1 - ss(2.6, 3.0, t))
    cae = salto((t - 1.68) / .35) if 1.68 < t < 2.03 else 0; Z = Quaternion((0, 0, 1), vuelta)
    cadera(z=-.20 * carga + .05 * rec - .16 * cae, yaw=vuelta); torso(yaw=-.35 * carga, pitch=.12 * carga - .12 * fin); mira = vuelta - (.0 if rec < .01 else .0)
    cabeza(yaw=mira + .4 * carga, pitch=-.16 * fin, roll=.12 * fin)
    eje = V((r0("Hips").x, r0("Hips").y, 0))
    for L, s in LADOS:
        b0 = r0(L + "ToeBase"); q = eje + Z @ (V((b0.x + s * .06 * PIERNA * (1 - rec), b0.y, 0)) - eje)
        if s > 0: q = q.lerp(eje + Z @ V((0, -.06, 0)), rec); q.z = b0.z
        else: q = q.lerp(cab("LeftLeg") + Z @ V((-.10 * PIERNA, -.10 * PIERNA, -.10 * PIERNA)), rec); q.z = q.z if rec > .5 else b0.z + (q.z - 0) * rec * 1.0 + (0 - b0.z) * 0
        suelta = .0
        if abs(vuelta) > 1e-4 or rec > 0:
            tal = (.45 if s > 0 else .9) * rec; R = Quaternion((0, 0, 1), vuelta + s * .18 * (1 - rec)) @ Quaternion((1, 0, 0), tal); tob = q - R @ (b0 - r0(L + "Foot")); S = cab(L + "UpLeg")
            E, F = dos_huesos(S, tob, MU, PA, Z @ V((s * (.2 + (1.1 * rec if s < 0 else 0)), -1, .1))); alinea(L + "UpLeg", L + "Leg", E - S); alinea(L + "Leg", L + "Foot", F - cab(L + "Leg")); pon_rot(L + "Foot", R @ REST[L + "Foot"].to_quaternion())
            if s > 0 and tal > 0: pon_rot(L + "ToeBase", Quaternion((0, 0, 1), vuelta) @ REST[L + "ToeBase"].to_quaternion())
        else: pie(L, x=.06)
        base = V((.22, -.12, -.93)); base = base.lerp(V((.35, -.55, -.35)) if s < 0 else V((.75, .15, -.25)), carga); base = base.lerp(V((-.18, -.52, -.22 + .05 * s)), rec); base = base.lerp(V((.72, -.20, .52)), fin)
        mano(L, base, V((.6, .7, -.4)).lerp(V((.7, .2, -1)), max(rec, fin)), mano=V((.25, -.2, -1)).lerp(V((-1, -.2, .5)), rec).lerp(V((.7, -.15, .8)), fin), cierre=.35 * (1 - fin) + .4 * rec)
    coleta(-.9 * rec * (1 - ss(1.4, 1.6, t)) + .5 * cae, 0)


def saludar(t):
    """mano en alto con la palma al frente, de puntillas y con meneo"""
    D = 2.4; w = seno(t / .6); m = seno(t / D); bote = .5 - .5 * math.cos(TAU * t / .6)
    cadera(x=.05 * m, z=-.03 + .035 * bote, roll=.05 * m); torso(roll=.10 + .05 * m, yaw=.10); cabeza(roll=-.12 - .07 * m, yaw=-.05 + .12 * m, pitch=-.08)
    for L, s in LADOS: pie(L, x=.03, talon=.16 * bote)
    encoge("Right", .28); B = V((.86, -.22, .42)); c, a = (.40, .38) if TOON else (.10, .52)      # los cabezones saludan más abiertos, sin darse en la sien
    f = V((c + a * w, -.18, 1)); brazo_dir("Right", B, f, mano=(c + .85 * a / .52 * w, -.12, 1), palma=(0, -1, -.1), cierre=0)
    mano("Left", (.36, -.10 + .02 * m, -.62), (1, .55, .1), mano=(-.7, -.55, -.5), palma=(-.6, .7, 0), cierre=.35)
    coleta(.12 * m, .10 * bote)


def celebrar(t):
    """dos saltos con los puños arriba y dos veces bíceps, a un lado y al otro"""
    D = .45; b = t / D; i = int(b) % 8; x = b % 1.0; salta = 1 - ss(3.75, 4.1, b) + ss(7.75, 8, b); v = 1 if b < 6 else -1
    h = max(0, math.sin(TAU * (b / 2) - .6)) * salta; agacha = max(0, -math.sin(TAU * (b / 2) - .6)) * salta; bic = 1 - salta; pul = salto(b); lado = claves(b, [(3.9, 0), (4.4, 1), (5.8, 1), (6.3, -1), (7.7, -1), (8, 0)])
    cadera(x=.10 * lado, z=.30 * h - .16 * agacha - .07 * bic * (.5 + .5 * pul), yaw=.25 * lado, roll=.08 * lado); torso(yaw=.30 * lado, pitch=.18 * agacha - .16 * h - .10 * bic, roll=-.12 * lado); cabeza(yaw=.75 * lado, pitch=-.28 * h + .12 * agacha - .08 * bic, roll=.10 * lado)
    for L, s in LADOS: pie(L, x=.10 + .05 * bic, alto=.27 * h, talon=.55 * min(1, h * 3) + .10 * pul * bic * (1 if s * lado < 0 else 0), yaw=.25)
    for L, s in LADOS:
        encoge(L, .15 + .25 * h + .12 * bic * pul); A = V((.45, -.45, -.55)).lerp(V((.45, -.10, 1)), ss(-.4, .5, h - agacha)); F = V((-.05, -.65, .75)).lerp(V((.12, -.12, 1)), ss(-.4, .5, h - agacha))
        A = A.lerp(V((1, -.12, .10 + .14 * pul)), bic); F = F.lerp(V((-.12 - .50 * pul, -.12, 1)), bic); M = F.lerp(V((-.8, -.1, .55)), bic * .8); brazo_dir(L, A, F, mano=M, cierre=1)
    coleta(-.3 * lado, .5 * (agacha - h))


def seis_siete(t):
    """palmas hacia arriba, una sube y la otra baja como una balanza"""
    C = .84; w = seno(t / C); w = math.copysign(abs(w) ** .7, w); m = seno(t / (2 * C)); bote = .5 - .5 * math.cos(2 * TAU * t / C)
    cadera(x=.05 * w, z=-.05 - .07 * bote, roll=.05 * w); torso(roll=-.09 * w, yaw=.05 * w, pitch=-.05); cabeza(roll=.16 * w, yaw=.18 * m, pitch=-.04 + .10 * bote)
    for L, s in LADOS:
        pie(L, x=.05, talon=.18 * max(0, -s * w)); h = s * w; encoge(L, .10 + .14 * h)
        mano(L, (.06 + .03 * h, -.58, -.42 + .27 * h), (.35, .55, -1), mano=(.10, -1, .12 + .25 * h), palma=(-.10, .12, 1), cierre=.02)
    coleta(.15 * w, .12 * bote)


def caballito(t):
    """galope con las riendas (muñecas cruzadas) y, en la segunda mitad, el lazo por encima de la cabeza"""
    D = .44; b = t / D; i = int(b) % 8; x = b % 1.0; pat = (-1, 1, -1, -1, 1, -1, 1, 1); s0 = pat[i]; h = salto(x) ** .8
    lazo = ss(3.8, 4.4, b) * (1 - ss(7.5, 8.0, b)); bote = abs(math.sin(math.pi * b)); lado = claves(b, [(0, .3), (1, .5), (2, -.2), (3, -1), (4, -.3), (5, -.5), (6, .2), (7, 1), (8, .3)])
    cadera(x=.10 * lado, y=.04, z=-.17 + .10 * bote, pitch=.10, roll=.06 * lado); torso(pitch=-.06 + .10 * (1 - bote), roll=-.06 * lado, yaw=-.15 * lazo); cabeza(pitch=.02 + .12 * (1 - bote), roll=.06 * lado, yaw=.12 * lado)
    for L, s in LADOS: pie(L, x=.16, y=-.10 * h * (s == s0), alto=.24 * h * (s == s0), yaw=.38, talon=.15 * h * (s == s0))
    centro = -HOMBRO / BRAZO
    for L, s in LADOS:
        rie = V((centro + (.06 if POXE else -.02), -.62 - (.05 if s > 0 else 0), -.34 + .12 * bote + (.05 if s > 0 else 0)))
        if s < 0 and lazo > 0:
            an = TAU * b * 1.0; T = rie.lerp(V((.12 + .20 * math.cos(an), -.06 + .20 * math.sin(an), .93)), lazo); encoge(L, .35 * lazo)
            mano(L, T, V((.8, .2, -.8)).lerp(V((1, -.2, .1)), lazo), mano=V((-.7, -.7, .1)).lerp(V((.55 * math.cos(an), .55 * math.sin(an), .8)), lazo), cierre=.95)
        else: mano(L, rie, (.8, .2, -.8), mano=(-.55, -.8, .05), palma=(-.2, .3, -1), cierre=.95)
    coleta(.12 * lado, .35 * (1 - bote) - .1)


def rebote(t):
    """botes de rodillas con el talón fuera y los brazos de lado a lado"""
    D = .46; b = t / D; w = -math.cos(math.pi * b); bote = .5 - .5 * math.cos(TAU * b)
    cadera(x=.13 * w, z=-.15 + .13 * bote, yaw=.16 * w, roll=.07 * w); torso(yaw=-.38 * w, roll=-.14 * w, pitch=.06); cabeza(yaw=.22 * w, roll=.12 * w, pitch=.10 - .14 * bote)
    for L, s in LADOS:
        libre = max(0, -s * w) ; pie(L, x=.05 + .20 * libre, alto=.05 * salto(b) * (libre > 0) + math.sin(.40 * libre) * (.20 if POXE else .21) / PIERNA, yaw=.18 + .30 * libre, talon=-.40 * libre); k = .5 + .5 * s * w
        mano(L, V((.30, .42, -.78)).lerp(V((.06, -.66, -.16)), k), V((.6, .9, -.2)).lerp(V((1, -.1, -.5)), k), mano=V((.2, .3, -1)).lerp(V((-.35, -.75, .6)), k), cierre=.9)
    coleta(.2 * w, .2 * (1 - bote))


# medidas que salen de la malla
_c = [i for i in range(len(MP)) if ORDEN[MI[i, 0]] == "Head"]; _p = MP[_c][:, :3]; _zm = r0("Head").z + (.17 if not POXE else .20) * ESCAB
ALTO_OREJA = _zm; ANCHO_CABEZA = float(np.percentile(np.abs(_p[np.abs(_p[:, 2] - _zm) < .05][:, 0]), 96)); GROSOR_MANO = .060 if DEDOS else .115 if POXE else .078
print("CABEZA", round(ANCHO_CABEZA, 3), "hombro", round(HOMBRO, 3), "brazo", round(BRAZO, 3), "pierna", round(PIERNA, 3), "fps", FPS)

LISTA = {"Baile_Pantallazo": (pantallazo, 4.7), "Baile_Reiniciar": (reiniciar, 5.1), "Baile_Pollo": (pollo, 3.36), "Baile_Gusano": (gusano, 1.5), "Baile_Robot": (robot, 4.0), "Baile_Giro": (giro, 3.1),
         "Saludar": (saludar, 2.4), "Celebrar": (celebrar, 3.6), "Baile_67": (seis_siete, 1.68), "Baile_Caballito": (caballito, 3.52), "Baile_Rebote": (rebote, 1.84)}


def hornear(nombre, fn, dur):
    a = bpy.data.actions.get(nombre)
    if a: bpy.data.actions.remove(a)
    a = bpy.data.actions.new(nombre); a.use_fake_user = True; rig.animation_data_create(); rig.animation_data.action = a
    N = round(dur * FPS); ant = {}; peor = 0; bajo = 9; prev = None
    for f in range(N + 1):
        limpia(); fn((f % N) / N * dur); q = piel(); bajo = min(bajo, q[:, 2].min())
        if prev is not None: peor = max(peor, np.linalg.norm(q - prev, axis=1).max() * FPS)
        prev = q
        for n in ORDEN:
            pb = rig.pose.bones[PRE + n]; c = POS.q[n]
            if n in ant and ant[n].dot(c) < 0: c = -c
            ant[n] = c.copy(); pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = c; pb.location = POS.loc if n == "Hips" else (0, 0, 0)
            pb.keyframe_insert("rotation_quaternion", frame=f)
            if n == "Hips" or f in (0, N): pb.keyframe_insert("location", frame=f)
    print(f"BAILE {nombre} {N} fotogramas · punto más bajo {bajo:.3f} m · velocidad máxima {peor:.1f} m/s")


if __name__ == "__main__":
    for o in bpy.data.objects:
        if o.type == 'MESH':
            for m in o.modifiers: m.show_viewport = False      # hornear no necesita ver la malla
    for n, (fn, d) in LISTA.items(): hornear(n, fn, d)
    for o in bpy.data.objects:
        if o.type == 'MESH':
            for m in o.modifiers: m.show_viewport = True
    rig.animation_data.action = None
    for pb in rig.pose.bones: pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0)
    if rig.mode != 'OBJECT': bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='OBJECT')
    if args: bpy.ops.wm.save_as_mainfile(filepath=args[0], copy=False)
    if len(args) > 1:
        bpy.ops.object.select_all(action='DESELECT')
        for o in bpy.context.scene.objects:
            usa = o.type == 'MESH' and (o.parent == rig or any(m.type == 'ARMATURE' and m.object == rig for m in o.modifiers)); o.select_set(o == rig or (usa and o.visible_get()))
        bpy.context.view_layer.objects.active = rig; print("EXPORTO", [o.name for o in bpy.context.selected_objects])
        for fbx in args[1:]:
            bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
                bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, path_mode='STRIP', embed_textures=False, mesh_smooth_type='FACE')
