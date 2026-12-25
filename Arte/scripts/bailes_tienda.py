"""Los bailes que se compran en la tienda del juego. Usa las mismas ayudas que bailes.py (poses por sitios, no por ángulos).
Se exporta solo el esqueleto con los clips: Modelos/<P>/<P>_tienda.fbx.
Uso: blender --background <P>_anim.blend --python bailes_tienda.py -- <fbx de salida>"""
import bpy, sys, os
ARGS = sys.argv[sys.argv.index("--") + 1:]; sys.argv = sys.argv[:sys.argv.index("--")]      # que bailes.py no los tome por suyos
AQUI = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(AQUI, "bailes.py"), encoding="utf-8").read(); g = globals(); nombre = g["__name__"]; g["__name__"] = "ayudas"; exec(compile(src, "bailes.py", "exec"), g); g["__name__"] = nombre


def arco(a, b, x): u = (x - a) / (b - a); return math.sin(math.pi * u) if 0 < u < 1 else 0.0
def de_cabeza(q): return glob("Head") @ REST["Head"].inverted() @ V(q)      # un punto pegado a la cabeza
def a_la_oreja(L, k=1.0, baja=.10, ante=0.0):
    """la mano en el auricular"""
    s = 1 if L == "Left" else -1; h = r0("Head"); return de_cabeza((s * (ANCHO_CABEZA + GROSOR_MANO * .75) * k, h.y - .02 - ante, ALTO_OREJA - baja))


def lunar(t):
    """el pie plano resbala hacia atrás mientras el otro aguanta de puntillas; en la segunda mitad, mano al ala del sombrero"""
    D = 1.05; b = t / D; ala = ss(1.85, 2.15, b) * (1 - ss(3.7, 3.98, b)); w = seno(b)
    cadera(x=.03 * w, y=.02, z=-.075 + .02 * math.cos(2 * TAU * b), yaw=.10 * w, pitch=.05); torso(pitch=.10 + .05 * ala, yaw=-.16 * w * (1 - .6 * ala), roll=.04 * w); cabeza(pitch=.06 + .16 * ala + .05 * math.cos(2 * TAU * b), yaw=.22 * ala, roll=-.05 * w)
    for L, s in LADOS:
        f = (b + (0 if s > 0 else .5)) % 1.0; punta = ss(.44, .54, f) * (1 - ss(.94, 1.0, f)) if f < 1 else 0
        pie(L, x=-.02, y=-.24 * math.cos(TAU * f) + .02, yaw=.06, talon=.78 * punta)
    for L, s in LADOS:
        lib = V((.20, -.10 - .30 * s * w, -.90 + .06 * abs(w)))
        if s < 0 and ala > 0:
            T = (cab("RightArm") + (dif("Spine2") @ V((-lib.x, lib.y, lib.z))) * BRAZO).lerp(de_cabeza((-(ANCHO_CABEZA * .92), r0("Head").y - .24 * ESCAB, ALTO_OREJA + .02 * ESCAB)), ala)
            mano(L, T, V((1, .3, -.3)).lerp(V((1, -.15, -.35)), ala), mano=V((.1, -.5, -1)).lerp(V((-.55, -.45, .75)), ala), palma=V((-1, .2, 0)).lerp(V((-.7, .7, -.1)), ala), cierre=.35, mundo=True)
        else: mano(L, lib, (.8, .8, -.2), mano=(.05, -.45, -1), palma=(-1, .1, 0), cierre=.35)
    coleta(.15 * w, -.12)


def cosaco(t):
    """en cuclillas y a patadas: cuatro con los brazos cruzados y cuatro con los brazos abiertos"""
    D = .42; b = t / D; i = int(b) % 8; x = b % 1.0; s0 = 1 if i % 2 == 0 else -1; h = salto(x); abre = ss(3.7, 4.3, b) * (1 - ss(7.5, 8.0, b))
    cadera(y=.12, z=-.46 + .13 * h, roll=.05 * s0 * h, yaw=.07 * s0 * h); torso(pitch=.20 - .14 * h, roll=-.07 * s0 * h); cabeza(pitch=-.04 + .10 * (1 - h), yaw=.14 * s0 * h, roll=.05 * s0 * h)
    for L, s in LADOS:
        if s == s0: pie(L, x=.05, y=.12 - .92 * h, alto=.17 * h, yaw=.30 - .15 * h, talon=.55 * (1 - h) - .50 * h, rodilla=(s * .35, -.9, .8))
        else: pie(L, x=.05, y=.12, yaw=.30, talon=.55, rodilla=(s * .35, -.9, .8))
    for L, s in LADOS:
        cruz = V((-.36, -.56 - (.10 if s < 0 else 0), -.22 + (.09 if s < 0 else 0) + .03 * h)); libre = V((.88, -.16, .16 + .16 * h))
        mano(L, cruz.lerp(libre, abre) + V((0, -.22 * math.sin(math.pi * abre), 0)), V((1, -.45, -.25)).lerp(V((.3, .7, -.7)), abre), mano=V((-1, -.12, .04)).lerp(V((1, -.25, .30)), abre) + V((0, -1.2, .1)) * math.sin(math.pi * abre), palma=V((0, 1, -.15)).lerp(V((0, -.35, 1)), abre) + V((-.9, 0, 0)) * math.sin(math.pi * abre), cierre=.30 - .25 * abre)
    coleta(.10 * s0 * h, .30 * (1 - h) - .10)


def onda(t):
    """la ola entra por una mano, pasa por los hombros y sale por la otra; y luego vuelve"""
    D = 2.0; ida = t < D; u = (t % D) / D; xc = (-2.35 + 4.7 * ss(-.08, 1.08, u)) * (1 if ida else -1); H = lambda x: .40 * math.exp(-((x - xc) / .52) ** 2); m = max(-1, min(1, xc)); pecho = H(0) / .40; bote = .5 - .5 * math.cos(TAU * t / .5)
    cadera(x=.07 * m, z=-.05 - .03 * bote - .05 * pecho, roll=.05 * m); torso(roll=-.13 * (H(.45) - H(-.45)) / .40, pitch=-.10 * pecho + .03); cabeza(yaw=-.42 * max(-1, min(1, -xc / 1.6)), roll=.08 * m, pitch=.02 + .10 * pecho - .05 * bote)
    for L, s in LADOS: pie(L, x=.09, talon=.14 * max(0, -s * m) * bote)
    for L, s in LADOS:
        h = [H(s * k) for k in (.42, .92, 1.42, 1.72)]; encoge(L, .55 * h[0] / .40 * .5)
        brazo_dir(L, (.50, -.05, h[1] - h[0] - .05), (.50, -.08, h[2] - h[1] - .01), mano=(.30, -.05, (h[3] - h[2]) * 1.35), palma=(0, -.15, -1), cierre=.03)
    coleta(-.20 * m, .10 * pecho)


def tornillo(t):
    """los dos pies giran juntos sobre las puntas, la cadera va a un lado y los hombros al otro; baja y vuelve a subir"""
    D = .44; b = t / D; w = seno(b / 2); baja = .5 - .5 * math.cos(TAU * b / 8); q = seno(b / 8)
    cadera(x=.05 * w, z=-.09 - .27 * baja - .02 * (1 - abs(w)), yaw=.46 * w, pitch=.03); torso(yaw=-.98 * w, pitch=.06 + .12 * baja, roll=.12 * q); cabeza(yaw=-.10 * w, roll=.13 * q, pitch=.04 - .08 * baja + .05 * abs(w))
    for L, s in LADOS: pie(L, x=.05, y=.10 * s * q * baja, yaw=.12 + .60 * s * w, talon=.30 + .12 * baja)
    for L, s in LADOS: mano(L, (.16, -.46 - .20 * s * w, -.44 + .10 * abs(w)), (.8, .75, -.55), mano=(-.10, -1, .35), palma=(-1, .05, .1), cierre=.92)
    coleta(.22 * w, .10)


def flamenco(t):
    """taconeo sin parar, la espalda arqueada y los brazos que suben y bajan por turnos girando las muñecas"""
    D = .42; b = t / D; k = .5 - .5 * math.cos(TAU * b / 8); k = ss(.12, .88, k); golpe = salto(2 * b) ** 2; m = 1 - 2 * k          # k: cuánto manda el brazo izquierdo
    cadera(x=.06 * m, z=-.075 + .012 * golpe, yaw=.20 * m, roll=.07 * m); torso(pitch=-.15, yaw=-.12 * m, roll=-.12 * m); cabeza(yaw=-.42 * m, pitch=-.07 + .07 * golpe, roll=.10 * m)
    for L, s in LADOS: f = (2 * b + (0 if s > 0 else .5)) % 1.0; pie(L, x=-.02, y=-.05 * s * m, yaw=.26, talon=.46 * salto(f) ** 1.3)
    for L, s in LADOS:
        arriba = k if s > 0 else 1 - k; g = TAU * b / 2 * s
        alto = V((.52 + .05 * math.cos(g), -.30, .74)); cad = V((.30, -.04, -.74)); T = cad.lerp(alto, arriba) + V((.42, -.22, 0)) * math.sin(math.pi * arriba)
        encoge(L, .28 * arriba); mano(L, T, V((1, .55, -.1)).lerp(V((1, .15, -.35)), arriba), mano=V((-.85, -.35, -.30)).lerp(V((-.45 + .40 * math.cos(g), -.15 + .40 * math.sin(g), .85)), arriba), palma=V((0, .75, -.6)).lerp(V((-.5 * math.sin(g), .5 * math.cos(g) - .4, .2)), arriba), cierre=.22)
    coleta(-.12 * m, -.18)


def sardana(t):
    """brazos arriba como si se dieran la mano en corro; puntea delante, abre, cruza y recoge, primero un pie y luego el otro"""
    D = .46; b = t / D; m = 1 if b < 4 else -1; u = b % 4.0; salta = salto(b) ** .8; lado = m * (ss(1.0, 1.7, u) - ss(3.1, 3.9, u))
    cadera(x=.10 * lado, z=.015 + .045 * salta, roll=.02 * lado); torso(pitch=-.05, roll=-.03 * lado, yaw=.05 * lado); cabeza(yaw=.20 * m * arco(0, 4, u), pitch=-.03 + .05 * (1 - salta), roll=.04 * lado)
    for L, s in LADOS:
        if s == m: pun = claves(u, [(0, 0), (.5, 1), (1.0, 1), (1.5, 0)]); ab = claves(u, [(1.0, 0), (1.6, 1), (3.2, 1), (3.8, 0)]); pie(L, x=.17 * ab - .04 * pun, y=-.30 * pun, alto=.07 * (arco(0, .5, u) + arco(1.0, 1.6, u) + arco(3.2, 3.8, u)), yaw=.16 + .12 * pun, talon=.26 + .12 * salta + .28 * pun)
        else: cr = claves(u, [(2.0, 0), (2.5, 1), (3.0, 1), (3.6, 0)]); pie(L, x=-.26 * cr, y=-.26 * cr, alto=.08 * (arco(2.0, 2.5, u) + arco(3.0, 3.6, u)), yaw=.16 + .10 * cr, talon=.26 + .12 * salta + .16 * cr)
    for L, s in LADOS: encoge(L, .26); mano(L, (.66, -.14, .58 + .05 * salta), (1, .25, -.45), mano=(.28, -.12, 1), palma=(.1, -1, .1), cierre=.28)
    coleta(.10 * lado, .16 * (1 - salta))


def dj(t):
    """una mano en el auricular y la otra rascando el plato; en los dos últimos compases, la mano arriba"""
    D = .47; b = t / D; nod = .5 - .5 * math.cos(TAU * b); arriba = ss(5.6, 6.1, b) * (1 - ss(7.45, 7.95, b)); w = seno(b / 2)
    cadera(x=.05 * w, z=-.055 - .05 * nod, roll=.04 * w, yaw=.06); torso(pitch=.17 + .06 * nod - .16 * arriba, yaw=.10 - .05 * w, roll=-.09); cabeza(pitch=.13 + .17 * nod - .16 * arriba, roll=-.15 + .04 * w, yaw=.12)
    for L, s in LADOS: pie(L, x=.10, y=.06 * s, yaw=.24, talon=.24 * nod if s < 0 else 0)
    encoge("Right", .22); mano("Right", a_la_oreja("Right"), (1, -.05, -.55), mano=(.12, -.08, 1), palma=(.9, .1, 0) if False else (-1, .1, 0), cierre=.22, mundo=True)
    r = b % 4.0; ras = math.sin(TAU * 4 * b) * (ss(1.0, 1.1, r) * (1 - ss(1.9, 2.0, r)) + ss(3.0, 3.1, r) * (1 - ss(3.9, 4.0, r))); g = TAU * b / 2
    plato = V((.06 + .05 * math.cos(g) + .09 * ras, -.62 + .05 * math.sin(g) - .04 * ras, -.36)); cielo = V((.34, -.30, .72 + .16 * nod))
    mano("Left", plato.lerp(cielo, arriba) + V((.18, -.12, 0)) * math.sin(math.pi * arriba), V((.9, .5, -.7)).lerp(V((1, .1, -.4)), arriba), mano=V((-.15 + .25 * ras, -1, -.12)).lerp(V((-.05, -.25, 1)), arriba), palma=V((-.05, -.1, -1)).lerp(V((-.2, -1, 0)), arriba), cierre=.06)
    coleta(.08 * w, .22 * nod)


TIENDA = {"Baile_Lunar": (lunar, 4.2), "Baile_Cosaco": (cosaco, 3.36), "Baile_Onda": (onda, 4.0), "Baile_Tornillo": (tornillo, 3.52), "Baile_Flamenco": (flamenco, 3.36), "Baile_Sardana": (sardana, 3.68), "Baile_DJ": (dj, 3.76)}
exec(compile(open(os.path.join(AQUI, "bailes_tienda2.py"), encoding="utf-8").read(), "bailes_tienda2.py", "exec"), g); TIENDA.update(TIENDA2)      # la segunda tanda
if os.environ.get("SOLO"): TIENDA = {k: v for k, v in TIENDA.items() if k[6:] in os.environ["SOLO"].split(",")}      # para probar unos pocos
for o in bpy.data.objects:
    if o.type == 'MESH':
        for m_ in o.modifiers: m_.show_viewport = False
for a_ in list(bpy.data.actions): bpy.data.actions.remove(a_)      # en este archivo solo van los de la tienda
for n_, (fn_, d_) in TIENDA.items(): hornear(n_, fn_, d_)
rig.animation_data.action = None
for pb in rig.pose.bones: pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0)
if len(ARGS) > 1: bpy.ops.wm.save_as_mainfile(filepath=ARGS[1], copy=True)
bpy.ops.object.select_all(action='DESELECT')
for o in bpy.context.scene.objects: o.select_set(o == rig)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(filepath=ARGS[0], use_selection=True, object_types={'ARMATURE'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, path_mode='STRIP', embed_textures=False)
print("LISTO", ARGS[0])
