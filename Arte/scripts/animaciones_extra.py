"""Animaciones que comparten Poxe y Albert: Saltar (en el aire, en bucle), Tropezar (una vez) y,
para Albert, Celebrar (bíceps de chad). Se ejecuta en Blender con Poxe.blend o Albert.blend abierto:
reutiliza las funciones del script de animaciones de ese personaje."""
import bpy, math, os

AQUI = os.path.dirname(os.path.abspath(__file__)) if "__file__" in dir() else r"C:\Users\angel\JUEGO\Arte\scripts"
ES_ALBERT = "Albert_Rig" in bpy.data.objects
fuente = os.path.join(AQUI, "animaciones_albert.py" if ES_ALBERT else "animaciones_poxe.py")
codigo = open(fuente, encoding="utf-8").read().split('if __name__ == "__main__":')[0]
exec(codigo, globals())   # H, apuntar, girar, mover, reset, lowest, GROUND, ss, sag, hornear...


def manos(L, cierre):
    """cierre 0 relajada, 1 puño"""
    if ES_ALBERT: dedos(L, -0.25 + 0.75 * cierre, pulgar=-0.1 + 0.5 * cierre)
    else: curl(L, 20 + 70 * cierre)


def colet(*a):
    if not ES_ALBERT: coleta(*a)


def suelo_(extra=0.0):
    mover("Hips", (0, 0, GROUND - lowest() + extra))


# ------------------------------------------------------------------ SALTAR (en el aire: rodillas recogidas, brazos arriba)
def saltar_pose(f, N=20):
    reset(); w = math.sin(2 * math.pi * f / N)
    apuntar("Spine", (0, -0.10, 1)); apuntar("Spine1", (0, -0.06, 1)); apuntar("Spine2", (0, -0.02, 1))
    apuntar("Neck", (0, 0.02, 1)); apuntar("Head", (0, 0.10 + 0.02 * w, 1))
    for L, s, ph in (("Left", 1, 0.0), ("Right", -1, 1.0)):
        th = 0.55 + 0.25 * ph + 0.05 * w          # una pierna más recogida que la otra
        apuntar(L + "UpLeg", sag(th, s * 0.08))
        apuntar(L + "Leg", sag(th - 1.35, s * 0.02))
        apuntar(L + "Foot", (0, -0.45, -1))
        apuntar(L + "Shoulder", (s, 0.0, 0.30))
        apuntar(L + "Arm", (s * 0.85, -0.15, 0.45 + 0.08 * w))
        apuntar(L + "ForeArm", (s * 0.55, -0.35, 0.80))
        apuntar(L + "Hand", (s * 0.45, -0.3, 0.85))
        manos(L, 0.1)
    colet(0.0, -0.25 + 0.05 * w)


# ------------------------------------------------------------------ TROPEZAR (se le engancha el pie: se va hacia delante, agita los brazos y se recupera)
def tropezar_pose(f, N=30):
    reset(); t = f / N
    e = ss(0.0, 0.18, t) * (1 - ss(0.55, 1.0, t))            # cuánto está "tropezando"
    agita = math.sin(t * 2 * math.pi * 2.5) * e
    apuntar("Spine", (0, -0.15 - 0.45 * e, 1)); apuntar("Spine1", (0.05 * agita, -0.10 - 0.35 * e, 1))
    apuntar("Spine2", (0.08 * agita, -0.05 - 0.2 * e, 1))
    apuntar("Neck", (0, 0.05 + 0.2 * e, 1)); apuntar("Head", (0.1 * agita, 0.1 + 0.35 * e, 1))   # mira al frente asustado
    # pierna izquierda se queda enganchada detrás, la derecha da un paso largo para no caerse
    apuntar("LeftUpLeg", sag(-0.55 * e, 0.06)); apuntar("LeftLeg", sag(-0.55 * e - 0.9 * e, 0.01)); apuntar("LeftFoot", (0, -0.2, -1))
    apuntar("RightUpLeg", sag(0.75 * e, -0.06)); apuntar("RightLeg", sag(0.75 * e - 0.25 * e, -0.01)); apuntar("RightFoot", (0, -1, -0.42))
    for L, s, fase in (("Left", 1, 0.0), ("Right", -1, math.pi)):
        a = t * 2 * math.pi * 2.5 + fase
        apuntar(L + "Shoulder", (s, -0.1 * e, 0.10 + 0.25 * e))
        apuntar(L + "Arm", (s * (0.35 + 0.4 * e), -0.2 - 0.7 * e * (0.6 + 0.4 * math.sin(a)), -1 + 1.4 * e * (0.5 + 0.5 * math.cos(a))))
        apuntar(L + "ForeArm", (s * 0.3, -0.5 * e - 0.1, -1 + 1.6 * e))
        apuntar(L + "Hand", (s * 0.2, -0.4 * e, -1 + 1.5 * e))
        manos(L, 0.0)
    colet(0.15 * agita, 0.3 * e)
    suelo_()


# ------------------------------------------------------------------ CELEBRAR (Albert: doble bíceps de chad, con botecito y pecho fuera)
def celebrar_pose(f, N=48):
    reset(); u = f / N
    pulso = 0.5 + 0.5 * math.sin(2 * math.pi * u * 2)          # aprieta los bíceps dos veces por ciclo
    bote = abs(math.sin(2 * math.pi * u * 2))
    apuntar("Spine", (0, 0.04, 1)); apuntar("Spine1", (0, 0.08 + 0.03 * pulso, 1)); apuntar("Spine2", (0, 0.14 + 0.04 * pulso, 1))
    girar("Spine2", (0, 0, 1), 0.12 * math.sin(2 * math.pi * u))
    apuntar("Neck", (0, 0.03, 1)); apuntar("Head", (0.08 * math.sin(2 * math.pi * u), 0.22 + 0.05 * pulso, 1))
    for L, s in (("Left", 1), ("Right", -1)):
        apuntar(L + "UpLeg", (s * 0.18, -0.05, -1)); apuntar(L + "Leg", (s * 0.06, 0.10 + 0.25 * bote, -1)); apuntar(L + "Foot", (s * 0.3, -1, -0.42))
        apuntar(L + "Shoulder", (s, 0.06, 0.30 + 0.06 * pulso))
        apuntar(L + "Arm", (s, -0.15, 0.10 + 0.08 * pulso))                 # brazo en horizontal
        apuntar(L + "ForeArm", (s * (0.10 - 0.15 * pulso), -0.25, 1))         # antebrazo arriba: bíceps
        apuntar(L + "Hand", (-s * 0.25, -0.2, 1))
        manos(L, 1.0)
    suelo_(0.03 * bote)


# ================================================================== BAILES (ruleta de bailes)
def _tramos(f, N, poses):
    """reparte el ciclo entre varias poses con cambios secos (estilo robot)"""
    k = len(poses); u = (f / N) * k; i = int(u) % k; x = u - int(u)
    a = ss(0.0, 0.25, x)                       # llega rápido y se queda quieta
    return poses[(i - 1) % k], poses[i], a


def baile_robot(f, N=48):
    reset()
    P = [  # (brazo izq, antebrazo izq, brazo der, antebrazo der, giro cabeza, giro torso)
        ((1, 0, 0), (0, -1, 0), (-0.2, 0, -1), (0, -1, 0), 0.0, 0.0),
        ((0.2, 0, -1), (0, -1, 0), (-1, 0, 0), (0, 0, 1), 0.5, -0.2),
        ((1, 0, 0), (0, 0, 1), (-1, 0, 0), (0, 0, -1), -0.5, 0.2),
        ((0.3, -1, 0), (0.0, -1, 0.0), (-0.3, -1, 0), (0, -1, 0), 0.0, 0.0),
    ]
    p0, p1, a = _tramos(f, N, P)
    L = lambda i: Vector(p0[i]).lerp(Vector(p1[i]), a) if isinstance(p0[i], tuple) else p0[i] + (p1[i] - p0[i]) * a
    from mathutils import Vector
    vib = 0.01 * math.sin(f * 2.7)   # pequeño temblor de motor
    girar("Spine1", (0, 0, 1), L(5)); apuntar("Neck", (0, 0, 1)); girar("Head", (0, 0, 1), L(4))
    apuntar("LeftShoulder", (1, 0, 0.1)); apuntar("RightShoulder", (-1, 0, 0.1))
    apuntar("LeftArm", L(0)); apuntar("LeftForeArm", L(1)); apuntar("RightArm", L(2)); apuntar("RightForeArm", L(3))
    for Ld, s in (("Left", 1), ("Right", -1)):
        apuntar(Ld + "UpLeg", (s * 0.12, 0, -1)); apuntar(Ld + "Leg", (s * 0.05, 0.15, -1)); apuntar(Ld + "Foot", (s * 0.2, -1, -0.42))
        manos(Ld, 0.0)
    suelo_(-0.02 + vib)


def baile_saltitos(f, N=24):
    reset(); u = f / N; lado = 1 if u < 0.5 else -1
    x = (u * 2) % 1.0; salto = math.sin(math.pi * x)          # un saltito por cada lado
    mover("Hips", (0.10 * math.sin(2 * math.pi * u), 0, 0))
    apuntar("Spine", (-0.08 * lado, -0.05, 1)); apuntar("Spine1", (-0.05 * lado, 0, 1)); apuntar("Head", (0.12 * lado, 0.05, 1))
    for Ld, s in (("Left", 1), ("Right", -1)):
        arriba = (s == lado)
        apuntar(Ld + "UpLeg", sag(0.55 * salto if arriba else 0.0, s * 0.15)); apuntar(Ld + "Leg", sag((0.55 * salto - 1.1 * salto) if arriba else 0.0, s * 0.05))
        apuntar(Ld + "Foot", (0, -1, -0.42))
        bombea = 0.5 + 0.5 * math.sin(2 * math.pi * u * 2 + (0 if s > 0 else math.pi))
        apuntar(Ld + "Shoulder", (s, 0, 0.15)); apuntar(Ld + "Arm", (s * 0.6, -0.4, -0.6 + 0.5 * bombea))
        apuntar(Ld + "ForeArm", (s * 0.1, -0.6, 0.8)); manos(Ld, 0.8)
    suelo_(0.10 * salto)


def baile_ola(f, N=40):
    reset(); u = f / N; w = math.sin(2 * math.pi * u)
    mover("Hips", (0.06 * w, 0, 0)); girar("Hips", (0, 1, 0), -0.08 * w)
    apuntar("Spine", (-0.06 * w, 0, 1)); apuntar("Spine1", (-0.10 * w, 0.03, 1)); apuntar("Spine2", (-0.12 * w, 0.06, 1))
    apuntar("Head", (-0.15 * w, 0.18, 1))
    for Ld, s in (("Left", 1), ("Right", -1)):
        apuntar(Ld + "UpLeg", (s * 0.15 + 0.05 * w, 0, -1)); apuntar(Ld + "Leg", (s * 0.05, 0.12, -1)); apuntar(Ld + "Foot", (s * 0.25, -1, -0.42))
        apuntar(Ld + "Shoulder", (s, 0, 0.6))
        apuntar(Ld + "Arm", (s * 0.35 + 0.45 * w, -0.05, 1))           # brazos arriba que se mecen de lado a lado
        apuntar(Ld + "ForeArm", (s * 0.15 + 0.7 * w, 0, 1)); apuntar(Ld + "Hand", (0.9 * w, 0, 1))
        manos(Ld, 0.0)
    suelo_()


def baile_giro(f, N=36):
    reset(); u = f / N; ang = 2 * math.pi * ss(0.15, 0.85, u)    # pirueta completa, con preparación y final
    girar("Hips", (0, 0, 1), ang)
    apuntar("Spine", (0, -0.04, 1)); apuntar("Head", (0, 0.12, 1))
    abre = math.sin(math.pi * u)
    for Ld, s in (("Left", 1), ("Right", -1)):
        apuntar(Ld + "UpLeg", (s * 0.08, 0, -1)); apuntar(Ld + "Leg", (s * 0.03, 0.05, -1)); apuntar(Ld + "Foot", (s * 0.2, -1, -0.42))
        apuntar(Ld + "Shoulder", (s, 0, 0.2 + 0.3 * abre))
        apuntar(Ld + "Arm", (s, -0.1, -0.3 + 0.9 * abre)); apuntar(Ld + "ForeArm", (s, 0.1, -0.2 + 1.0 * abre)); manos(Ld, 0.0)
    # la pierna derecha recogida mientras gira
    apuntar("RightUpLeg", sag(0.5 * abre, -0.1)); apuntar("RightLeg", sag(0.5 * abre - 1.4 * abre, -0.02))
    suelo_(0.04 * abre)


def baile_saludar(f, N=40):
    reset(); u = f / N; w = math.sin(2 * math.pi * u * 2)
    apuntar("Spine2", (0.04, 0.03, 1)); apuntar("Head", (-0.06, 0.08, 1))
    for Ld, s in (("Left", 1), ("Right", -1)):
        apuntar(Ld + "UpLeg", (s * 0.10, 0, -1)); apuntar(Ld + "Leg", (s * 0.05, 0.02, -1)); apuntar(Ld + "Foot", (s * 0.25, -1, -0.42))
    apuntar("LeftShoulder", (1, 0, 0.1)); apuntar("LeftArm", (0.25, 0.05, -1)); apuntar("LeftForeArm", (0.1, -0.1, -1)); manos("Left", 0.3)
    apuntar("RightShoulder", (-1, 0, 0.35)); apuntar("RightArm", (-0.9, -0.15, 0.4))
    apuntar("RightForeArm", (-0.2 + 0.45 * w, -0.15, 1)); apuntar("RightHand", (-0.2 + 0.6 * w, -0.1, 1)); manos("Right", 0.0)
    suelo_()


# ================================================================== BAILES GRACIOSOS
def minimo_z():
    """punto más bajo del esqueleto (para apoyar en el suelo un cuerpo tumbado)"""
    return min(min(pb.head.z, pb.tail.z) for pb in rig.pose.bones if not pb.name.endswith("HeadTop_End"))


def tumbado_en_suelo(extra=0.0):
    mover("Hips", (0, 0, GROUND - minimo_z() + 0.04 + extra))


def recto(Ld, s):
    """pierna estirada y pie normal"""
    apuntar(Ld + "UpLeg", (s * 0.06, 0, -1)); apuntar(Ld + "Leg", (s * 0.02, 0.0, -1)); apuntar(Ld + "Foot", (0, -1, -0.42))


def baile_pantallazo(f, N=72):
    """PANTALLAZO AZUL: se cuelga temblando, cae de espaldas tieso como una tabla, da un calambre y se levanta de golpe"""
    reset(); u = f / N
    cuelgue = 1 - ss(0.12, 0.16, u)                    # 0..0.14: temblor de "se ha colgado"
    caida = ss(0.14, 0.30, u) * (1 - ss(0.82, 0.92, u))  # tumbado de espaldas
    tiembla = 0.06 * math.sin(f * 7.3) * cuelgue + 0.04 * math.sin(f * 11.1) * cuelgue
    girar("Hips", (1, 0, 0), -math.pi / 2 * caida)       # de espaldas
    apuntar("Neck", tuple(H("Spine2").matrix.to_3x3() @ __import__("mathutils").Vector((0, 1, 0))))
    girar("Head", (0, 0, 1), tiembla * 3)
    for Ld, s in (("Left", 1), ("Right", -1)):
        d_cad = H("Hips").matrix.to_3x3() @ __import__("mathutils").Vector((0, -1, 0))   # "hacia abajo" del cuerpo
        apuntar(Ld + "UpLeg", tuple(d_cad + __import__("mathutils").Vector((s * 0.05, 0, 0))))
        apuntar(Ld + "Leg", tuple(d_cad)); 
        brazo = d_cad + __import__("mathutils").Vector((s * (0.25 + tiembla), 0, 0))
        apuntar(Ld + "Arm", tuple(brazo)); apuntar(Ld + "ForeArm", tuple(brazo))
        manos(Ld, 0.0)
    # calambre tumbado: el brazo derecho da un espasmo
    if 0.45 < u < 0.6: girar("RightForeArm", (1, 0, 0), 0.8 * math.sin((u - 0.45) / 0.15 * math.pi * 4))
    mover("Hips", (tiembla, 0, 0))
    if caida > 0.02: tumbado_en_suelo()
    else: suelo_()


def baile_reiniciar(f, N=84):
    """REINICIAR: se desenchufa de la oreja, se apaga desplomado y arranca otra vez a tirones"""
    reset(); u = f / N
    tira = ss(0.02, 0.12, u) * (1 - ss(0.16, 0.22, u))          # la mano va a la oreja...
    tirón = ss(0.12, 0.15, u) * (1 - ss(0.22, 0.30, u))          # ...y tira del cable
    apagado = ss(0.18, 0.34, u) * (1 - ss(0.58, 0.62, u))
    # arranque por pasos (como una barra de carga): sube a saltos
    arranque = 0.0 if u < 0.58 else math.floor(ss(0.58, 0.9, u) * 5) / 5
    caido = max(apagado, 1 - arranque) if u >= 0.58 else apagado
    apuntar("Spine", (0, -0.2 * caido, 1)); apuntar("Spine1", (0, -0.45 * caido, 1)); apuntar("Spine2", (0, -0.6 * caido, 1))
    apuntar("Neck", (0, -1.2 * caido, 1)); apuntar("Head", (0.05 * caido, -2.0 * caido, 1))   # cabeza colgando
    for Ld, s in (("Left", 1), ("Right", -1)):
        apuntar(Ld + "UpLeg", (s * 0.08, -0.25 * caido, -1)); apuntar(Ld + "Leg", (s * 0.03, 0.45 * caido, -1)); apuntar(Ld + "Foot", (0, -1, -0.42))
        apuntar(Ld + "Shoulder", (s, -0.2 * caido, 0.05 - 0.15 * caido))
        apuntar(Ld + "Arm", (s * 0.15, -0.3 * caido, -1)); apuntar(Ld + "ForeArm", (s * 0.05, -0.2 * caido, -1)); manos(Ld, 0.2)
    # la mano derecha a la oreja y el tirón hacia fuera
    if tira > 0.01 or tirón > 0.01:
        apuntar("RightArm", (-0.6 - 0.5 * tirón, 0.0, 0.25 + 0.4 * tira))
        apuntar("RightForeArm", (0.5 - 1.4 * tirón, 0.05, 1)); manos("Right", 0.9)
    # al terminar de arrancar: "¡listo!", brazos abiertos un momento
    listo = ss(0.9, 0.94, u) * (1 - ss(0.97, 1.0, u))
    if listo > 0.01:
        for Ld, s in (("Left", 1), ("Right", -1)):
            apuntar(Ld + "Arm", (s * (0.2 + 0.8 * listo), -0.2, -1 + 1.2 * listo)); apuntar(Ld + "ForeArm", (s * (0.2 + 0.8 * listo), -0.3, -1 + 1.6 * listo))
    suelo_()


def baile_pollo(f, N=24):
    """EL POLLO: aletea con los codos, picotea con la cabeza y da pasitos con el culo fuera"""
    reset(); u = f / N; al = math.sin(2 * math.pi * u * 2); pico = math.sin(2 * math.pi * u * 2 + 1.2)
    apuntar("Spine", (0, -0.35, 1)); apuntar("Spine1", (0, -0.25, 1)); apuntar("Spine2", (0, -0.1, 1))     # culo fuera
    apuntar("Neck", (0, -0.6 - 0.5 * pico, 1)); apuntar("Head", (0, 0.2 - 0.3 * pico, 1))                   # picotazo
    for Ld, s, fase in (("Left", 1, 0.0), ("Right", -1, math.pi)):
        paso = max(0.0, math.sin(2 * math.pi * u + fase))
        apuntar(Ld + "UpLeg", sag(0.35 + 0.35 * paso, s * 0.25)); apuntar(Ld + "Leg", sag(0.35 + 0.35 * paso - 0.9 - 0.4 * paso, s * 0.1)); apuntar(Ld + "Foot", (s * 0.4, -1, -0.42))
        apuntar(Ld + "Shoulder", (s, 0, 0.2 + 0.25 * al))
        apuntar(Ld + "Arm", (s, 0.25, -0.3 + 0.9 * (0.5 + 0.5 * al)))       # ala: el codo sube y baja
        apuntar(Ld + "ForeArm", (-s * 0.9, -0.2, 0.3))                       # mano en el sobaco
        apuntar(Ld + "Hand", (-s * 0.3, 0, -1)); manos(Ld, 0.6)
    suelo_(0.015 * abs(al))


def baile_gusano(f, N=48):
    """EL GUSANO: tumbado boca abajo, una ola le recorre el cuerpo de los pies al pecho"""
    reset(); u = f / N; ph = 2 * math.pi * u
    girar("Hips", (1, 0, 0), math.pi / 2)                     # boca abajo
    for n, k in (("Spine", 0.0), ("Spine1", 0.9), ("Spine2", 1.8)):
        girar(n, (1, 0, 0), -0.05 - 0.18 * math.sin(ph - k))  # la ola sube por la espalda (pecho algo levantado)
    girar("Neck", (1, 0, 0), -0.5); girar("Head", (1, 0, 0), -0.4 - 0.3 * math.sin(ph - 2.5))   # cabeza levantada
    for Ld, s in (("Left", 1), ("Right", -1)):
        girar(Ld + "UpLeg", (1, 0, 0), 0.18 * math.sin(ph + 0.9))
        girar(Ld + "Leg", (1, 0, 0), -0.7 * max(0.0, math.sin(ph + 1.6)))
        # brazos bajo el pecho, empujando como en una flexión
        apuntar(Ld + "Arm", (s * 0.45, -0.25, -1)); apuntar(Ld + "ForeArm", (s * 0.1, -0.6 + 0.3 * math.sin(ph - 2.2), -1))
        manos(Ld, 0.0)
    levanta = 0.08 * max(0.0, math.sin(ph - 0.9))
    tumbado_en_suelo(levanta)


if __name__ == "__main__":
    hornear("Saltar", saltar_pose, 20, 2)
    hornear("Tropezar", tropezar_pose, 30, 1, bucle=False)
    if ES_ALBERT: hornear("Celebrar", celebrar_pose, 48, 2)
    hornear("Baile_Robot", baile_robot, 48, 1)
    hornear("Baile_Pantallazo", baile_pantallazo, 72, 1)
    hornear("Baile_Reiniciar", baile_reiniciar, 84, 1)
    hornear("Baile_Pollo", baile_pollo, 24, 1)
    hornear("Baile_Gusano", baile_gusano, 48, 1)
    hornear("Baile_Saltitos", baile_saltitos, 24, 1)
    hornear("Baile_Ola", baile_ola, 40, 2)
    hornear("Baile_Giro", baile_giro, 36, 1)
    if ES_ALBERT: hornear("Saludar", baile_saludar, 40, 2)   # Poxe ya tiene el suyo
    rig.animation_data.action = None
    if rig.mode != 'OBJECT': bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.wm.save_mainfile()
    print("HORNEADAS", sorted(a.name for a in bpy.data.actions))
