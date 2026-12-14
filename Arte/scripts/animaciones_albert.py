"""Animaciones procedurales de Albert: Andar (chulito, tipo chad), Correr (goofy), Reparar (a puñetazos) y Quieto.
Se ejecuta dentro de Blender con Albert.blend abierto; usa el rig Albert_Rig (nombres mixamorig:)."""
import bpy, math
from mathutils import Vector, Matrix, Quaternion

rig = bpy.data.objects["Albert_Rig"]
P = "mixamorig:"
TAU = 2 * math.pi
PI = math.pi
BASE = math.atan2(0.08, 0.19)       # inclinación del pie en reposo
HEEL = Vector((0, 0.08, -0.12))     # talón respecto al tobillo, en reposo


def H(n): return rig.pose.bones[P + n]
def upd(): bpy.context.view_layer.update()


def reset():
    for pb in rig.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); pb.scale = (1, 1, 1)
    upd()


def apuntar(n, d):
    pb = H(n); dest = Vector(d).normalized(); cur = pb.matrix.to_3x3() @ Vector((0, 1, 0))
    g = cur.rotation_difference(dest).to_matrix().to_4x4(); c = pb.matrix.translation.copy()
    pb.matrix = Matrix.Translation(c) @ g @ Matrix.Translation(-c) @ pb.matrix; upd()


def girar(n, axis, ang):
    pb = H(n); c = pb.matrix.translation.copy()
    pb.matrix = Matrix.Translation(c) @ Matrix.Rotation(ang, 4, Vector(axis)) @ Matrix.Translation(-c) @ pb.matrix; upd()


def mover(n, d):
    pb = H(n); m = pb.matrix.copy(); m.translation += Vector(d); pb.matrix = m; upd()


DEDOS = ("Index", "Middle", "Ring", "Pinky")


def dedos(lado, cierre, pulgar=None, abanico=0.0, onda=0.0):
    """cierre: 0 = como está modelado (puño), >0 aprieta, <0 abre (hasta -0.7).
    abanico separa los dedos; onda hace que cada dedo vaya un poco a destiempo."""
    s = 1 if lado == "Left" else -1
    for i, f in enumerate(DEDOS):
        c = cierre + onda * math.sin(i * 1.3)
        for j, k in ((1, 0.9), (2, 1.0), (3, 0.8)):
            pb = H(f"{lado}Hand{f}{j}")
            pb.rotation_quaternion = pb.rotation_quaternion @ Quaternion((1, 0, 0), -c * k)
            if j == 1 and abanico:
                pb.rotation_quaternion = pb.rotation_quaternion @ Quaternion((0, 0, 1), s * abanico * (i - 1.5) * 0.25)
    pc = cierre * 0.6 if pulgar is None else pulgar
    for j in (1, 2, 3):
        pb = H(f"{lado}HandThumb{j}"); pb.rotation_quaternion = pb.rotation_quaternion @ Quaternion((1, 0, 0), -pc * 0.6)
    upd()


def curl(lado, ang, thumb=None):
    """compatibilidad: grados de antes -> cierre de los dedos nuevos"""
    dedos(lado, (ang - 40) / 120.0)


def lowest():
    zs = []
    for L in ("Left", "Right"):
        f = H(L + "Foot"); t = H(L + "ToeBase")
        Rd = f.matrix.to_3x3() @ f.bone.matrix_local.to_3x3().inverted()
        zs += [(f.head + Rd @ HEEL).z, t.tail.z, t.head.z - 0.035]
    return min(zs)


def ss(a, b, x):
    t = max(0, min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t)


def sag(ang, x=0.0):
    """dirección en el plano sagital: ang>0 hacia delante desde la vertical hacia abajo"""
    return (x, -math.sin(ang), -math.cos(ang))


def nueva(nombre):
    a = bpy.data.actions.get(nombre)
    if a: bpy.data.actions.remove(a)
    a = bpy.data.actions.new(nombre); a.use_fake_user = True
    rig.animation_data_create(); rig.animation_data.action = a
    return a


def key_all(f):
    for pb in rig.pose.bones:
        pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)


reset(); GROUND = lowest()


def piernas(phL, phR, legf, footf, abrir=0.05):
    for L, s, ph in (("Left", 1, phL), ("Right", -1, phR)):
        th, k = legf(ph)
        apuntar(L + "UpLeg", sag(th, s * abrir))
        a = th - k
        apuntar(L + "Leg", sag(a, s * abrir * 0.2))
        fa, toe = footf(ph, a)
        apuntar(L + "Foot", (s * 0.12 * abrir / 0.05 * 0.3, -math.cos(fa), -math.sin(fa)))
        if toe > 0.01:
            apuntar(L + "ToeBase", (0, -math.cos(fa - toe), -math.sin(fa - toe)))


def suelo(extra=0.0):
    mover("Hips", (0, 0, GROUND - lowest() + extra))


# ------------------------------------------------------------------ QUIETO (pecho fuera, respira)
def quieto_pose(f, N=60):
    reset(); b = math.sin(TAU * f / N)
    apuntar("Spine", (0, 0.03, 1)); apuntar("Spine1", (0, 0.04 + 0.01 * b, 1)); apuntar("Spine2", (0, 0.05 + 0.015 * b, 1))
    apuntar("Neck", (0, 0.02, 1)); apuntar("Head", (0.01 * math.sin(TAU * f / N * 0.5), 0.10, 1))
    for L, s in (("Left", 1), ("Right", -1)):
        apuntar(L + "UpLeg", (s * 0.10, 0, -1)); apuntar(L + "Leg", (s * 0.06, 0.01, -1)); apuntar(L + "Foot", (s * 0.25, -1, -0.42))
        apuntar(L + "Shoulder", (s, 0.10, 0.10 + 0.02 * b))
        apuntar(L + "Arm", (s * 0.30, 0.06, -1)); apuntar(L + "ForeArm", (s * 0.18, -0.10, -1)); apuntar(L + "Hand", (s * 0.10, -0.08, -1))
        dedos(L, -0.25 + 0.03 * b, pulgar=-0.15)
    suelo()


# ------------------------------------------------------------------ ANDAR (chad: pecho fuera, barbilla arriba, brazos abiertos, balanceo chulo)
W = dict(N=52, thigh=0.40, knee_swing=0.95, knee_load=0.10, sway=0.05, hip_twist=0.18, chest_twist=0.30)


def andar_leg(phi):
    phi %= TAU
    th = W["thigh"] * math.cos(phi) + 0.02
    k = 0.04
    if phi < PI: k += W["knee_load"] * max(0, math.sin(phi * 2))
    if phi > 0.85 * PI:
        u = (phi - 0.85 * PI) / (1.15 * PI); k += W["knee_swing"] * math.sin(u * PI) ** 1.4
    return th, k


def andar_foot(phi, shin):
    phi %= TAU
    if phi < 0.12 * PI:   fa = BASE - 0.32 * (1 - ss(0, 0.12 * PI, phi))
    elif phi < 0.62 * PI: fa = BASE
    elif phi < 1.0 * PI:  fa = BASE + 0.70 * ss(0.62 * PI, 1.0 * PI, phi)
    else:
        rel = BASE - shin + 0.15; t = ss(1.0 * PI, 1.25 * PI, phi)
        fa = (BASE + 0.70) * (1 - t) + rel * t
        t2 = ss(1.65 * PI, 2.0 * PI, phi); fa = fa * (1 - t2) + (BASE - 0.32) * t2
    toe = 0.55 * ss(0.72 * PI, 0.95 * PI, phi) * (1 - ss(1.0 * PI, 1.15 * PI, phi))
    return fa, toe


def andar_pose(fr):
    N = W["N"]; reset()
    phL = TAU * fr / N; phR = phL + PI
    c2 = math.cos(2 * phL)
    mover("Hips", (W["sway"] * math.sin(phL), 0, 0))
    girar("Hips", (0, 0, 1), W["hip_twist"] * math.cos(phL))
    girar("Hips", (0, 1, 0), -0.07 * math.sin(phL))
    # echado hacia atrás, pecho hinchado
    apuntar("Spine", (0, 0.04, 1))
    apuntar("Spine1", (0.03 * math.sin(phL), 0.09 + 0.01 * c2, 1))
    apuntar("Spine2", (0.05 * math.sin(phL - 0.3), 0.13, 1))
    girar("Spine2", (0, 0, 1), -W["chest_twist"] * math.cos(phL))
    apuntar("Neck", (-0.02 * math.sin(phL), 0.02, 1))
    # barbilla arriba y la cabeza que asiente un poco a cada paso
    apuntar("Head", (-0.03 * math.sin(phL - 0.4), 0.24 + 0.04 * math.cos(2 * phL - 0.7), 1))
    girar("Head", (0, 0, 1), 0.10 * math.cos(phL))
    piernas(phL, phR, andar_leg, andar_foot, abrir=0.07)
    for L, s, ph in (("Left", 1, phL), ("Right", -1, phR)):
        a = -0.55 * math.cos(ph - 0.3)          # balanceo amplio de brazos
        apuntar(L + "Shoulder", (s, 0.16 + 0.10 * math.cos(ph), 0.22 + 0.06 * math.cos(ph)))   # hombros atrás que ruedan
        apuntar(L + "Arm", sag(a * 0.8, s * 0.85))     # brazos muy separados del cuerpo (como si no cupieran)
        apuntar(L + "ForeArm", sag(a * 0.8 - 0.30 - 0.2 * max(0, -math.cos(ph - 0.9)), s * 0.45))
        apuntar(L + "Hand", sag(a * 0.8 - 0.35, s * 0.25))
        dedos(L, -0.20 + 0.05 * math.sin(ph - 1.0), pulgar=-0.1)   # manos relajadas
    suelo()


# ------------------------------------------------------------------ CORRER (goofy: brazos en molinillo, rodillas al pecho, echado atrás, cabeza bamboleando)
R = dict(N=18, thigh=0.85, lean=-0.18, flight=0.13)


def correr_leg(phi):
    phi %= TAU
    th = R["thigh"] * math.cos(phi) + 0.25 + 0.45 * max(0, math.sin(phi - 0.9 * PI)) ** 2 * (phi > 0.9 * PI)
    if phi < 0.4 * PI: k = 0.25 + 0.25 * math.sin(phi / (0.4 * PI) * PI)
    else:
        u = (phi - 0.4 * PI) / (1.6 * PI); k = 0.25 + 1.75 * math.sin(u * PI) ** 1.1
    return th, k


def correr_foot(phi, shin):
    phi %= TAU
    if phi < 0.22 * PI: fa = BASE
    elif phi < 0.42 * PI: fa = BASE + 0.8 * ss(0.22 * PI, 0.42 * PI, phi)
    else:
        rel = BASE - shin + 0.6; t = ss(0.42 * PI, 0.62 * PI, phi); fa = (BASE + 0.8) * (1 - t) + rel * t   # punta colgando
        t2 = ss(1.6 * PI, 1.95 * PI, phi); fa = fa * (1 - t2) + BASE * t2
    return fa, 0.0


def correr_pose(fr):
    N = R["N"]; reset()
    phL = TAU * fr / N; phR = phL + PI
    mover("Hips", (0.05 * math.sin(phL), 0, 0))
    girar("Hips", (0, 0, 1), 0.20 * math.cos(phL)); girar("Hips", (0, 1, 0), -0.12 * math.sin(phL))
    apuntar("Spine", (0.04 * math.sin(phL), -R["lean"], 1))
    apuntar("Spine1", (0.08 * math.sin(phL - 0.4), -R["lean"], 1))
    apuntar("Spine2", (0.10 * math.sin(phL - 0.8), -R["lean"] * 0.6, 1))
    girar("Spine2", (0, 0, 1), 0.18 * math.cos(phL))
    apuntar("Neck", (-0.15 * math.sin(phL - 1.0), 0.0, 1))
    # cabeza floja que va de lado a lado con retraso
    apuntar("Head", (-0.30 * math.sin(phL - 1.6), 0.10 + 0.08 * math.sin(2 * phL - 1.0), 1))
    piernas(phL, phR, correr_leg, correr_foot, abrir=0.16)   # rodillas hacia fuera
    for L, s, ph in (("Left", 1, phL), ("Right", -1, phR)):
        # molinillo: el brazo da la vuelta entera, cada uno a destiempo
        a = 2 * phL + (0 if s > 0 else PI)
        apuntar(L + "Shoulder", (s, 0.0, 0.35 + 0.15 * math.sin(a)))
        apuntar(L + "Arm", (s * 0.55, -math.sin(a), math.cos(a)))
        apuntar(L + "ForeArm", (s * 0.6, -math.sin(a - 0.9), math.cos(a - 0.9)))   # el antebrazo va arrastrado, flojo
        apuntar(L + "Hand", (s * 0.6, -math.sin(a - 1.6), math.cos(a - 1.6)))
        dedos(L, -0.55 + 0.15 * math.sin(3 * ph), pulgar=-0.5, abanico=0.8, onda=0.2)   # manos abiertas y bailando
    m = phL % PI
    fl = R["flight"] * math.sin((m - 0.42 * PI) / (0.58 * PI) * PI) if m > 0.42 * PI else 0
    suelo(fl)


# ------------------------------------------------------------------ REPARAR (combo: directo, cruzado, gancho y uppercut)
G = dict(N=48)
V = Vector


def guardia(s):
    return V((s * 0.30, -0.55, -0.80)), V((-s * 0.30, -0.85, 0.55)), V((-s * 0.05, -0.95, 0.30))


def cargar(s):   # el puño se echa atrás antes de soltarlo
    return V((s * 0.40, -0.15, -0.90)), V((-s * 0.15, -0.55, 0.80)), V((-s * 0.05, -0.80, 0.55))


def impacto(tipo, s):
    if tipo == "recto":    return V((-s * 0.15, -1, -0.06)), V((-s * 0.12, -1, -0.06)), V((-s * 0.05, -1, -0.04))
    if tipo == "gancho":   return V((s * 0.75, -0.65, 0.05)), V((-s * 0.95, -0.35, 0.0)), V((-s * 0.9, -0.4, 0.0))
    if tipo == "uppercut": return V((s * 0.10, -0.55, -0.80)), V((-s * 0.10, -0.40, 1.0)), V((-s * 0.05, -0.30, 1.0))


GOLPES = [("Left", "recto"), ("Right", "recto"), ("Left", "gancho"), ("Right", "uppercut")]


def fase(t):
    """(cuánto carga, cuánto golpea, aprieta el puño) a lo largo de un golpe (t de 0 a 1)"""
    carga = ss(0.0, 0.18, t) * (1 - ss(0.18, 0.30, t))
    golpe = ss(0.18, 0.32, t) * (1 - ss(0.45, 0.95, t))
    return carga, golpe, ss(0.25, 0.32, t) * (1 - ss(0.45, 0.7, t))


def reparar_pose(f):
    N = G["N"]; reset()
    seg = N / len(GOLPES); k = int(f // seg) % len(GOLPES); t = (f % seg) / seg
    lado_g, tipo = GOLPES[k]
    carga, golpe, aprieta = fase(t)
    sg = 1 if lado_g == "Left" else -1
    giro = -sg * (0.45 * golpe - 0.15 * carga) * (1.4 if tipo == "gancho" else 1.0)
    agacha = 0.06 * carga * (2.0 if tipo == "uppercut" else 0.6) - 0.03 * golpe * (tipo == "uppercut")
    for L, s in (("Left", 1), ("Right", -1)):
        apuntar(L + "UpLeg", (s * 0.38, -0.30 if s > 0 else 0.10, -1))
        apuntar(L + "Leg", (s * 0.10, 0.30 + 0.2 * agacha / 0.06 if s > 0 else 0.15 + 0.2 * agacha / 0.06, -1))
        apuntar(L + "Foot", (s * 0.3, -1, -0.42))
    girar("Hips", (0, 0, 1), giro * 0.5)
    apuntar("Spine", (0, -0.15 - 0.10 * golpe, 1)); apuntar("Spine1", (0, -0.15 - 0.05 * golpe, 1)); apuntar("Spine2", (0, -0.10, 1))
    girar("Spine2", (0, 0, 1), giro)
    if tipo == "uppercut": girar("Spine1", (1, 0, 0), -0.15 * golpe)   # se levanta con el golpe
    apuntar("Neck", (0, -0.05, 1)); apuntar("Head", (0, -0.12, 1))
    girar("Head", (0, 0, 1), -giro * 0.7)
    rebote = math.sin(math.pi * ss(0.32, 0.5, t)) * golpe     # el aparato devuelve el golpe un poco
    girar("Head", (1, 0, 0), 0.06 * rebote)
    for L, s in (("Left", 1), ("Right", -1)):
        ga, gf, gh = guardia(s)
        if L == lado_g:
            ca, cf, ch = cargar(s); ia, if_, ih = impacto(tipo, s)
            pa = ga.lerp(ca, carga).lerp(ia, golpe); pf = gf.lerp(cf, carga).lerp(if_, golpe); ph = gh.lerp(ch, carga).lerp(ih, golpe)
            hombro = -0.15 - 0.70 * golpe + 0.2 * carga
            cierre = 0.3 + 0.3 * aprieta
        else:   # el otro brazo protege la cara y se mueve un poco
            pa, pf, ph = ga + V((0, 0.08 * golpe, 0.05 * golpe)), gf, gh
            hombro = -0.15 + 0.1 * golpe
            cierre = 0.3
        apuntar(L + "Shoulder", (s, hombro, 0.05))
        apuntar(L + "Arm", pa); apuntar(L + "ForeArm", pf); apuntar(L + "Hand", ph)
        dedos(L, cierre)
    mover("Hips", (0, -0.06 * golpe, 0))
    suelo(-0.03 - agacha)


def hornear(nombre, posef, N, paso=1, bucle=True):
    bpy.context.view_layer.objects.active = rig
    if rig.mode != 'POSE': bpy.ops.object.mode_set(mode='POSE')
    nueva(nombre)
    for f in range(0, N, paso):
        posef(f); key_all(f)
    posef(0 if bucle else N); key_all(N)
    reset(); rig.animation_data.action = bpy.data.actions[nombre]


if __name__ == "__main__":
    hornear("Quieto", quieto_pose, 60, 4)
    hornear("Andar", andar_pose, W["N"], 2)
    hornear("Correr", correr_pose, R["N"], 1)
    hornear("Reparar", reparar_pose, G["N"], 1)
    rig.animation_data.action = None
    if rig.mode != 'OBJECT': bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.wm.save_mainfile()
    print("HORNEADAS", [a.name for a in bpy.data.actions])
