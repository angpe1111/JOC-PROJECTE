"""Animaciones procedurales de Poxe: Andar, Correr, Saludar (y Quieto).
Se ejecuta dentro de Blender con exec(); usa el rig Poxe_Rig (nombres mixamorig:)."""
import bpy, math
from mathutils import Vector, Matrix, Quaternion

rig = bpy.data.objects["Poxe_Rig"]
P = "mixamorig:"
TAU = 2 * math.pi
PI = math.pi
BASE = math.atan2(0.42, 1)          # inclinación del pie en reposo
HEEL = Vector((0, 0.11, -0.11))     # talón respecto al tobillo, en reposo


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


def curl(lado, ang, thumb=None):
    s = 1 if lado == "Left" else -1
    for n, a in ((lado + "HandMiddle1", ang), (lado + "HandThumb2", thumb if thumb is not None else ang * 0.5)):
        pb = H(n); pb.rotation_quaternion = pb.rotation_quaternion @ Quaternion((1, 0, 0), math.radians(a * s))
    upd()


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


def coleta(sw, bo, tw=0.0):
    for i, n in enumerate(("Coleta1", "Coleta2", "Coleta3")):
        k = 0.5 + 0.4 * i
        girar(n, (0, 1, 0), sw * k); girar(n, (1, 0, 0), bo * k); girar(n, (0, 0, 1), tw * k)


def piernas(phL, phR, legf, footf):
    for L, s, ph in (("Left", 1, phL), ("Right", -1, phR)):
        th, k = legf(ph)
        apuntar(L + "UpLeg", sag(th, s * 0.05))
        a = th - k
        apuntar(L + "Leg", sag(a, s * 0.01))
        fa, toe = footf(ph, a)
        apuntar(L + "Foot", (0, -math.cos(fa), -math.sin(fa)))
        if toe > 0.01:
            apuntar(L + "ToeBase", (0, -math.cos(fa - toe), -math.sin(fa - toe)))


# ------------------------------------------------------------------ ANDAR
W = dict(N=40, thigh=0.42, knee_swing=1.0, knee_load=0.14, bob=0.022, lean=0.07,
         arm=0.42, elbow=0.30, hip_twist=0.09, chest_twist=0.13, sway=0.014)


def andar_leg(phi):
    phi %= TAU
    th = W["thigh"] * math.cos(phi) + 0.03
    k = 0.05
    if phi < PI: k += W["knee_load"] * max(0, math.sin(phi * 2))
    if phi > 0.85 * PI:
        u = (phi - 0.85 * PI) / (1.15 * PI); k += W["knee_swing"] * math.sin(u * PI) ** 1.4
    return th, k


def andar_foot(phi, shin):
    phi %= TAU
    if phi < 0.12 * PI:   fa = BASE - 0.32 * (1 - ss(0, 0.12 * PI, phi))      # talón, punta arriba
    elif phi < 0.62 * PI: fa = BASE                                          # pie plano
    elif phi < 1.0 * PI:  fa = BASE + 0.70 * ss(0.62 * PI, 1.0 * PI, phi)      # despega el talón
    else:
        rel = BASE - shin + 0.15; t = ss(1.0 * PI, 1.25 * PI, phi)
        fa = (BASE + 0.70) * (1 - t) + rel * t
        t2 = ss(1.65 * PI, 2.0 * PI, phi); fa = fa * (1 - t2) + (BASE - 0.32) * t2
    toe = 0.55 * ss(0.72 * PI, 0.95 * PI, phi) * (1 - ss(1.0 * PI, 1.15 * PI, phi))
    return fa, toe


def andar_pose(fr):
    N = W["N"]; reset()
    phL = TAU * fr / N; phR = phL + PI
    mover("Hips", (W["sway"] * math.sin(phL), 0, 0))
    girar("Hips", (0, 0, 1), W["hip_twist"] * math.cos(phL))
    girar("Hips", (0, 1, 0), -0.04 * math.sin(phL))
    c2 = math.cos(2 * phL)                 # 1 en contacto, -1 en paso
    apuntar("Spine", (0, -W["lean"] - 0.02 * c2, 1))
    apuntar("Spine1", (0.015 * math.sin(phL), -W["lean"] - 0.02 * c2, 1))
    apuntar("Spine2", (0.02 * math.sin(phL - 0.3), -0.02, 1))
    girar("Spine2", (0, 0, 1), -W["chest_twist"] * math.cos(phL))
    apuntar("Neck", (-0.015 * math.sin(phL), -0.06, 1))
    apuntar("Head", (-0.02 * math.sin(phL - 0.4), 0.02 + 0.025 * math.cos(2 * phL - 0.7), 1))
    piernas(phL, phR, andar_leg, andar_foot)
    for L, s, ph in (("Left", 1, phL), ("Right", -1, phR)):
        a = -W["arm"] * math.cos(ph - 0.3)
        af = a - W["elbow"] - 0.18 * max(0, -math.cos(ph - 0.9))
        ah = af - 0.06 - 0.08 * math.sin(ph - 1.5)
        apuntar(L + "Shoulder", (s, 0.06 * math.cos(ph), 0.12 + 0.03 * math.cos(2 * phL)))
        apuntar(L + "Arm", sag(a, s * 0.2))
        apuntar(L + "ForeArm", sag(af, s * 0.13))
        apuntar(L + "Hand", sag(ah, s * 0.07))
        curl(L, 22)
    coleta(0.12 * math.sin(phL - 1.2), 0.07 * math.sin(2 * phL - 1.5), 0.05 * math.sin(phL - 1.4))
    mover("Hips", (0, 0, GROUND - lowest() + W["bob"] * 0.0))


# ------------------------------------------------------------------ CORRER
R = dict(N=20, thigh=0.62, drive=0.35, lean=0.32, flight=0.07)


def correr_leg(phi):
    phi %= TAU
    th = R["thigh"] * math.cos(phi) + 0.10 + R["drive"] * max(0, math.sin(phi - 0.9 * PI)) ** 2 * (phi > 0.9 * PI)
    if phi < 0.4 * PI: k = 0.22 + 0.25 * math.sin(phi / (0.4 * PI) * PI)
    else:
        u = (phi - 0.4 * PI) / (1.6 * PI); k = 0.22 + 1.45 * math.sin(u * PI) ** 1.1
    return th, k


def correr_foot(phi, shin):
    phi %= TAU
    if phi < 0.06 * PI:   fa = BASE - 0.10
    elif phi < 0.22 * PI: fa = BASE - 0.10 + 0.10 * ss(0.06 * PI, 0.22 * PI, phi)
    elif phi < 0.42 * PI: fa = BASE + 0.80 * ss(0.22 * PI, 0.42 * PI, phi)
    else:
        rel = BASE - shin + 0.25; t = ss(0.42 * PI, 0.62 * PI, phi); fa = (BASE + 0.80) * (1 - t) + rel * t
        t2 = ss(1.6 * PI, 1.95 * PI, phi); fa = fa * (1 - t2) + (BASE - 0.10) * t2
    toe = 0.65 * ss(0.24 * PI, 0.40 * PI, phi) * (1 - ss(0.42 * PI, 0.55 * PI, phi))
    return fa, toe


def correr_pose(fr):
    N = R["N"]; reset()
    phL = TAU * fr / N; phR = phL + PI
    mover("Hips", (0.02 * math.sin(phL), 0, 0))
    girar("Hips", (0, 0, 1), 0.12 * math.cos(phL)); girar("Hips", (0, 1, 0), -0.05 * math.sin(phL))
    c2 = math.cos(2 * phL)
    apuntar("Spine", (0.02 * math.sin(phL), -R["lean"] - 0.03 * c2, 1))
    apuntar("Spine1", (0.05 * math.sin(phL - 0.4), -R["lean"] * 0.8, 1))
    apuntar("Spine2", (0.07 * math.sin(phL - 0.8), -R["lean"] * 0.6, 1))
    girar("Spine2", (0, 0, 1), -0.10 * math.cos(phL))
    apuntar("Neck", (-0.05 * math.sin(phL - 1.0), -0.05, 1))
    apuntar("Head", (-0.07 * math.sin(phL - 1.2), 0.06 + 0.04 * math.sin(2 * phL - 1.0), 1))
    piernas(phL, phR, correr_leg, correr_foot)
    for L, s, ph in (("Left", 1, phL), ("Right", -1, phR)):
        # brazos arriba y abiertos, agitándose (estilo Gang Beasts) sin tapar la cara
        w = math.sin(ph + 0.4); w2 = math.sin(2 * phL + 0.8 * s)
        apuntar(L + "Shoulder", (s, 0.02, 0.45 + 0.10 * w))
        apuntar(L + "Arm", (s * (0.85 + 0.10 * w), -0.12 - 0.12 * w, 0.62 + 0.10 * w2))
        apuntar(L + "ForeArm", (s * (0.45 + 0.15 * math.sin(ph - 0.6)), -0.10 - 0.18 * math.sin(ph - 0.5), 1))
        apuntar(L + "Hand", (s * (0.55 + 0.35 * math.sin(ph - 1.3)), -0.05 - 0.25 * math.sin(ph - 1.2), 1))
        curl(L, 4 + 10 * max(0, math.sin(ph - 1.0)))
    coleta(0.16 * math.sin(phL - 1.2), -0.20 * math.sin(2 * phL - 1.4), 0.06 * math.sin(phL - 1.6))
    m = phL % PI
    fl = R["flight"] * math.sin((m - 0.42 * PI) / (0.58 * PI) * PI) if m > 0.42 * PI else 0
    mover("Hips", (0, 0, GROUND - lowest() + fl))


# ------------------------------------------------------------------ SALUDAR
def lerp(a, b, t): return Vector(a).lerp(Vector(b), t)
S = dict(N=76)


def raise_(f): return ss(9, 22, f) * (1 - ss(56, 70, f))
def env(f): return ss(22, 28, f) * (1 - ss(52, 58, f))
def wave(f, lag=0): return math.sin(2 * math.pi * (f - 24 - lag) / 11) * env(f - lag)


def saludar_pose(f):
    reset()
    r = raise_(f); ru = raise_(f); rf = raise_(f - 3); rh = raise_(f - 5)
    w = wave(f); wh = wave(f, 2.0)
    br = math.sin(2 * math.pi * f / S["N"])
    dip = 0.012 * math.sin(math.pi * ss(6, 16, f))
    mover("Hips", (0.014 * r, 0, -dip))
    girar("Hips", (0, 1, 0), 0.035 * r)
    apuntar("Spine", (-0.01 * r, -0.03, 1)); apuntar("Spine1", (-0.02 * r, -0.02 + 0.01 * br, 1))
    apuntar("Spine2", (-0.04 * r, 0.03 * r + 0.015 * br, 1))
    girar("Spine2", (0, 0, 1), 0.10 * r)
    apuntar("Neck", (0.02 * r, -0.07, 1))
    apuntar("Head", (0.10 * r - 0.02 * w, -0.05 - 0.03 * r + 0.02 * wave(f, 1), 1))
    apuntar("LeftUpLeg", (0.02, 0, -1)); apuntar("LeftLeg", (0.0, 0.02, -1)); apuntar("LeftFoot", (0, -1, -0.42))
    apuntar("RightUpLeg", (-0.10 * r - 0.05 * (1 - r), -0.08 * r, -1)); apuntar("RightLeg", (-0.04 * r, 0.16 * r + 0.02, -1))
    apuntar("RightFoot", (0.05 * r, -1, -0.5))
    settle = 0.18 * math.sin(math.pi * ss(64, 76, f)) * ss(60, 66, f)   # el brazo cae, rebota y se asienta
    apuntar("RightShoulder", (-1, 0.0, 0.10 + 0.25 * ru))
    apuntar("RightArm", lerp((-0.17 - settle, 0.02 - settle * 0.6, -1), (-0.9, -0.18, 0.38), ru))
    apuntar("RightForeArm", lerp((-0.1, -0.15, -1), (-0.18 + 0.42 * w, -0.16, 1), rf))
    apuntar("RightHand", lerp((-0.05, -0.1, -1), (-0.18 + 0.62 * wh, -0.12, 1), rh))
    curl("Right", 18 * (1 - rh) - 6 * rh, thumb=9 * (1 - rh))
    apuntar("LeftShoulder", (1, 0.0, 0.08))
    apuntar("LeftArm", (0.2 + 0.04 * r, 0.03 + 0.02 * br, -1)); apuntar("LeftForeArm", (0.12, -0.12 - 0.05 * r, -1))
    apuntar("LeftHand", (0.06, -0.1, -1))
    curl("Left", 22)
    lag = raise_(f - 7)
    coleta(0.10 * lag + 0.035 * wave(f, 3), 0.04 * math.sin(math.pi * ss(8, 20, f)) * (1 - ss(56, 70, f)))
    mover("Hips", (0, 0, GROUND - lowest()))


def hornear(nombre, posef, N, paso=1, bucle=True):
    bpy.context.view_layer.objects.active = rig
    if rig.mode != 'POSE': bpy.ops.object.mode_set(mode='POSE')
    nueva(nombre)
    for f in range(0, N, paso):
        posef(f); key_all(f)
    posef(0 if bucle else N); key_all(N)
    reset(); rig.animation_data.action = bpy.data.actions[nombre]


if __name__ == "__main__":
    hornear("Andar", andar_pose, W["N"], 2)
    hornear("Correr", correr_pose, R["N"], 1)
    hornear("Saludar", saludar_pose, S["N"], 2, bucle=False)
    rig.animation_data.action = None
    bpy.ops.wm.save_mainfile()
