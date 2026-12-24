"""Animaciones propias de cada compañero (Raúl, Albert, Artem, Clement y Joan Ramon) sobre el esqueleto de Albert.
Usa las herramientas de bailes.py: poses por sitios (dónde pisa cada pie y a dónde va cada mano).
Uso: blender --background X.blend --python animaciones_equipo.py -- <nombre> <blend de salida> [fbx]"""
import bpy, sys, os, math
_aqui = os.path.dirname(os.path.abspath(__file__)); _s = open(os.path.join(_aqui, "bailes.py"), encoding="utf-8").read()
exec(compile(_s[:_s.index('if __name__ == "__main__":')], "bailes.py", "exec"))
ARG = sys.argv[sys.argv.index("--") + 1:]; QUIEN = ARG[0].rstrip("2"); TIENE_COLETA = "Coleta1" in PADRE; POXE = TOON
_S = V((-.220, -.200, 1.560)); MONTURA = de_taller(_S) + V((-.250, -.315, 1.505)) - _S if TOON else V((-.050, -.262, 1.690))   # dónde va la muñeca al tocarse las gafas (con la cabeza grande, por la patilla)
def mezcla(a, b, k): return V(a).lerp(V(b), max(0, min(1, k)))
def suelta_mano(L, y=0.0, x=.14, z=-.95, c=.3): mano(L, (x, y - .05, z), (.45, 1, -.2), mano=(.05, -.18, -1), cierre=c)

# ---------------------------------------------------------------- andar y correr
ESTILO = {   # zancada, altura del pie, bote, braceo, codo, contoneo, echado adelante, cabeceo, piernas abiertas
    "Raul": (.36, .13, .030, .34, .10, .05, .02, .05, .03), "Albert": (.38, .13, .030, .36, .12, .07, -.03, .04, .06), "Lisboa": (.33, .11, .022, .26, .10, .03, .03, .02, .02),
    "Clement": (.32, .10, .018, .24, .16, .025, .01, .015, .00), "JoanRamon": (.35, .15, .050, .32, .22, .06, .00, .11, .03)}
def ciclo(L, p, A, alto, apoyo, abre, tal=.55, sube_=0.0):
    f = (p + (0 if L == "Left" else .5)) % 1.0
    if f < apoyo: k = f / apoyo; pie(L, x=abre, y=-A + 2 * A * k, alto=0, yaw=.14, talon=-.30 * (1 - ss(0, .18, k)) + tal * ss(.62, 1.0, k))
    else: k = (f - apoyo) / (1 - apoyo); pie(L, x=abre, y=A - 2 * A * ss(0, 1, k), alto=alto * math.sin(math.pi * k) ** .8 + sube_ * math.sin(math.pi * k), yaw=.14, talon=tal * (1 - ss(0, .55, k)) + .45 * sube_ * math.sin(math.pi * k) - .30 * ss(.7, 1, k))
def andar(t, D=.70, lleva=False, e=None):
    A, h, bo, br, co, con, ad, cab_, ab = e or ESTILO[QUIEN]; p = t / D; w = math.cos(TAU * p); bote = math.cos(2 * TAU * (p - .06))
    cadera(z=-.045 - bo * bote * .6, x=.025 * math.sin(TAU * p) * -1, yaw=-.16 * w, roll=con * math.sin(TAU * p), pitch=.02 + ad)
    torso(yaw=.26 * w * (.4 if lleva else 1), pitch=ad + (-.06 if lleva else 0), roll=-con * .9 * math.sin(TAU * p)); cabeza(pitch=ad * .4 + cab_ * bote * .5, yaw=.03 * w)
    for L, s in LADOS:
        ciclo(L, p, A, h, .56, ab); v = s * w          # la pierna izquierda va delante cuando w = 1
        if lleva: mano(L, (-.06, -.62, -.40 + .02 * bote), (.7, .4, -1), mano=(-.25, -1, .1), palma=(-1, 0, .2), cierre=.4)
        else: mano(L, (.15 + .03 * abs(v), br * v * 1.05 - .06, -.90 + co * (.35 + .65 * max(0, -v))), (.35, 1, -.2), mano=(.02, -.25 - .3 * max(0, -v), -1), cierre=.45)
    coleta(-.16 * math.sin(TAU * p - .5), .10 * bote)
def correr(t, D=.5, e=None):
    A, h, bo, br, co, con, ad, cab_, ab = e or ESTILO[QUIEN]; p = t / D; w = math.cos(TAU * p); bote = math.cos(2 * TAU * (p - .10))
    cadera(z=-.075 - .040 * bote, yaw=-.22 * w, pitch=.14, roll=con * .6 * math.sin(TAU * p)); torso(yaw=.42 * w, pitch=.12, roll=-con * .5 * math.sin(TAU * p)); cabeza(pitch=.03 + cab_ * bote * .5, yaw=.04 * w)
    for L, s in LADOS:
        ciclo(L, p, .52, .16, .40, .01, tal=.75, sube_=.24); v = s * w; k = .5 + .5 * v
        A_ = mezcla((.16, -.60, -.55), (.30, .62, -.72), k); F_ = mezcla((-.18, -.62, .78), (-.02, -.85, -.35), k); encoge(L, .05); brazo_dir(L, A_, F_, cierre=.95)
    coleta(-.3 * math.sin(TAU * p - .6), -.45 + .22 * bote)

# ---------------------------------------------------------------- parados
def base_quieto(t, D, x=0.0):
    r = seno(t / D * 2); cadera(x=x, z=-.018 + .006 * r, roll=x * .5); torso(pitch=.01 - .012 * r, roll=-x * .4)
    for L, s in LADOS: pie(L, x=.03, yaw=.22); encoge(L, .02 + .02 * r)
    return r
def quieto_raul(t, D=5.0):
    """manos en la cintura, cambia el peso y se recoloca la coleta con un meneo"""
    x = claves(t, [(0, .05), (1.9, .05), (2.6, -.05), (4.3, -.05), (5.0, .05)]); r = base_quieto(t, D, x); m = ss(2.9, 3.1, t) * (1 - ss(3.5, 3.8, t)) * math.sin((t - 2.9) * 14)
    cabeza(yaw=claves(t, [(0, .16), (1.7, .20), (2.6, -.22), (4.2, -.18), (5, .16)]) + .16 * m, roll=.5 * x, pitch=.02 * r)
    for L, s in LADOS: mano(L, (.12, -.10, -.63), (1, .28, -.1), mano=(-.62, -.55, -.35), palma=(-.55, .75, .1), cierre=.55)
    coleta(-.5 * m + .8 * x, .05 * r)
def quieto_clement(t, D=5.0):
    """tranquilo; de vez en cuando se sube las gafas con un dedo"""
    r = base_quieto(t, D, .02); g = ss(2.0, 2.45, t) * (1 - ss(3.2, 3.7, t)); emp = salto((t - 2.6) / .4) if 2.6 < t < 3.0 else 0
    cabeza(yaw=.10 * seno(t / D) * (1 - g), pitch=.03 * r + .10 * g - .10 * emp, roll=.03); suelta_mano("Left", .01 * r, .15)
    Hd = glob("Head") @ REST["Head"].inverted(); puente = Hd @ MONTURA; S = cab("RightArm"); rep = S + dif("Spine2") @ V((-.15, -.06, -.95)) * BRAZO; T = rep.lerp(puente + V((0, .012, .010)) * emp, g)
    mano("Right", T, mezcla((.45, 1, -.2), (.75, -.1, -1), g), mano=mezcla((.05, -.18, -1), (-.30, .10, 1), g), palma=None, cierre=.3 + .4 * g, mundo=True)
def quieto_joanramon(t, D=4.8):
    """escucha música: cabecea, marca con el pie y con los dedos"""
    b = t / .6; k = .5 - .5 * math.cos(TAU * b); x = .035 * seno(t / 2.4); cadera(x=x, z=-.03 - .012 * k, roll=x * .8); torso(roll=-x * .8, yaw=.05 * seno(t / 2.4), pitch=.02 * k); cabeza(pitch=-.02 + .15 * k, roll=.07 * seno(t / 2.4), yaw=.10 * seno(t / 4.8))
    pie("Left", x=.03, yaw=.2); pie("Right", x=.05, y=-.03, yaw=.32, talon=-.24 * k)
    mano("Right", (.10, -.22, -.74 + .03 * k), (.7, .7, -.4), mano=(-.15, -.9, -.45), palma=(-.4, .1, -1), cierre=.2 + .35 * k); suelta_mano("Left", .03 * k, .15, -.94)

# ---------------------------------------------------------------- reparar, cada uno a su manera
def base_reparar(p=.16, z=-.07):
    cadera(z=z, y=.02, pitch=p * .4)
    for L, s in LADOS: pie(L, x=.07, y=-.05 if s > 0 else .05, yaw=.25)
def reparar_raul(t, D=2.4):
    """teclea a toda pastilla y remata con un «intro» de mano alta"""
    fin = ss(1.62, 1.85, t) * (1 - ss(1.95, 2.05, t)); golpe = ss(1.93, 2.02, t) * (1 - ss(2.12, 2.36, t)); tec = 1 - ss(1.5, 1.66, t) + ss(2.25, 2.4, t); m = seno(t / 1.2)
    base_reparar(); torso(pitch=.20 - .10 * fin + .10 * golpe, yaw=.05 * m); cabeza(pitch=.22 - .22 * fin + .12 * golpe, yaw=.10 * m * tec, roll=.05 * fin)
    for L, s in LADOS:
        q = math.sin(TAU * 5 * t / 1.2 * 1.0 + (0 if s > 0 else 2.2)); d = math.sin(TAU * 2.5 * t + s); T = V((-.10 + .035 * d * tec, -.60, -.30 + .035 * q * tec))
        if s < 0: T = T.lerp(V((.16, -.42, .34)), fin); T = T.lerp(V((-.10, -.66, -.36)), golpe)
        mano(L, T, (.75, .35, -1), mano=mezcla((-.18, -1, -.22 + .25 * q * tec), (.1, -.3, 1), fin if s < 0 else 0), palma=(0, -.1, -1) if s > 0 or fin < .5 else (0, -1, 0), cierre=.35)
    coleta(.10 * m, .35 * fin - .30 * golpe)
def reparar_artem(t, D=2.0):
    """destornillador: una mano sujeta y la otra gira en golpes cortos de muñeca, sin perder un segundo"""
    c = t / .5; x = c % 1.0; g = ss(.05, .45, x) * (1 - ss(.55, .95, x)); sitio = claves(t, [(0, 0), (.95, 0), (1.05, 1), (1.95, 1), (2.0, 0)])
    base_reparar(.12); torso(pitch=.16, yaw=.10 * (sitio - .5)); cabeza(pitch=.20, yaw=.14 * (sitio - .5) - .08, roll=.05)
    mano("Left", (-.02, -.60, -.10 - .06 * sitio), (.7, .3, -1), mano=(-.4, -1, .1), palma=(-1, .3, 0), cierre=.35)
    gg = -.9 + 1.8 * g; mano("Right", (-.05 + .10 * sitio, -.58 - .03 * g, -.20 + .10 * sitio), (.9, .3, -.7 + .15 * g), mano=(.05, -1, .05), palma=(-math.cos(gg), 0, -math.sin(gg)), cierre=.85)
def reparar_clement(t, D=3.2):
    """metódico: mira de cerca, prueba un cable, comprueba, asiente"""
    mira = ss(.0, .35, t) * (1 - ss(1.0, 1.3, t)); si = ss(2.25, 2.4, t) * (1 - ss(2.95, 3.15, t)); ti = ss(1.25, 1.4, t) * (1 - ss(2.1, 2.25, t)); tw = math.sin(t * 21) * ti
    base_reparar(.12 + .10 * mira, -.07 - .03 * mira); torso(pitch=.16 + .22 * mira - .06 * si, yaw=-.06 * ti); cabeza(pitch=.14 + .10 * mira + .16 * si * math.sin((t - 2.3) * 15), roll=.14 * mira, yaw=-.08 * ti)
    mano("Left", mezcla((-.02, -.56, -.22), (.02, -.50, -.42), si), (.8, .3, -1), mano=(-.35, -1, .05), palma=(-.9, 0, -.3), cierre=.45)
    mano("Right", mezcla((-.06, -.62, .02), (-.08 + .02 * tw, -.60 + .02 * tw, -.16), ti).lerp(V((.05, -.42, -.30)), si), (.8, .3, -.9), mano=mezcla((-.12, -1, .1), (-.1, -1, -.1 + .3 * tw), ti), palma=(-.9 + .1 * tw, 0, -.4 + .7 * tw), cierre=.30 + .45 * ti)
def reparar_joanramon(t, D=2.4):
    """a ritmo: marca el compás con todo el cuerpo y encaja una pieza en cada golpe"""
    b = t / .6; i = int(b) % 4; x = b % 1.0; h = salto(x); lad = 1 if i % 2 == 0 else -1; gol = 1 - ss(0, .28, x) + ss(.72, 1.0, x); w = seno(t / 1.2)
    cadera(z=-.09 + .035 * h, x=.04 * w, y=.02, roll=.05 * w, pitch=.06); torso(pitch=.14, roll=-.06 * w, yaw=.16 * w); cabeza(pitch=.10 + .14 * (1 - h), roll=.08 * w)
    for L, s in LADOS:
        pie(L, x=.09, yaw=.28, talon=.20 * h * (s == lad)); act = s == lad
        T = V((-.06, -.62, -.14)) if not act else mezcla((.10, -.38, .12), (-.06, -.66, -.14), gol); mano(L, T, (.9, .4, -.8), mano=(-.15, -1, .05), palma=(-.9, 0, -.3), cierre=.75)

# ---------------------------------------------------------------- celebrar / posar
def celebrar_raul(t, D=3.6):
    """guitarra al aire y coletazos; acaba con los cuernos en alto"""
    b = t / .45; k = .5 - .5 * math.cos(TAU * b); alto = ss(1.95, 2.15, t) * (1 - ss(3.3, 3.55, t)); w = seno(t / .9)
    cadera(z=-.11 - .03 * k, y=.02, pitch=.08 - .12 * alto, roll=.05 * w); torso(pitch=.10 + .16 * k * (1 - alto) - .22 * alto, yaw=.18 * (1 - alto)); cabeza(pitch=.05 + .42 * k * (1 - alto) - .10 * alto, roll=.08 * w)
    for L, s in LADOS: pie(L, x=.16, y=-.10 if s > 0 else .06, yaw=.35, talon=.16 * k * (s < 0))
    mano("Left", (.36, -.46 - .03 * w, .02), (1, .1, -1), mano=(-.35, -.35, .9), palma=(-.6, .8, .1), cierre=.55 + .2 * math.sin(t * 19))
    ras = math.sin(TAU * t / .225); mano("Right", mezcla((-.02, -.40, -.62 + .09 * ras), (.30, -.12, .94), alto), mezcla((1, .5, -.2), (1, -.1, .3), alto), mano=mezcla((-.9, -.4, -.35 + .25 * ras), (.1, -.1, 1), alto), palma=mezcla((.2, .9, 0), (0, -1, 0), alto), cierre=.6)
    if alto > .4:
        for f in ("Index", "Pinky"):
            for j in (1, 2, 3): POS.q[f"RightHand{f}{j}"] = Quaternion((1, 0, 0), .10)
        POS.g = {}
    coleta(.35 * w, 1.0 * k * (1 - alto) - .35 * alto)
def celebrar_artem(t, D=3.6):
    """contenido: asiente, puño cerrado y un «sí» seco; luego se sacude las manos"""
    a = ss(.45, .62, t) * (1 - ss(1.5, 1.8, t)); p = salto((t - .55) / .35) if .55 < t < .9 else 0; q = salto((t - 1.0) / .35) if 1.0 < t < 1.35 else 0; sac = ss(1.9, 2.15, t) * (1 - ss(3.1, 3.4, t)); w = math.sin(t * 17) * sac
    cadera(z=-.02 - .07 * (p + q)); torso(pitch=.03 + .10 * (p + q), yaw=.10 * a); cabeza(pitch=-.05 + .16 * (p + q) + .08 * sac, yaw=.06 * seno(t / D))
    for L, s in LADOS: pie(L, x=.06, yaw=.24)
    mano("Right", mezcla((.15, -.05, -.95), (.10, -.44, .02 - .16 * (p + q)), a).lerp(V((-.12, -.46, -.36 + .05 * w)), sac), mezcla((.45, 1, -.2), (.7, .5, -1), a + sac), mano=mezcla((.05, -.18, -1), (-.1, -.35, 1), a).lerp(V((-.8, -.6, .1)), sac), palma=None, cierre=.3 + .65 * a)
    mano("Left", V((.15, -.05, -.95)).lerp(V((-.12, -.50, -.36 - .05 * w)), sac), mezcla((.45, 1, -.2), (.7, .5, -1), sac), mano=mezcla((.05, -.18, -1), (-.8, -.6, .1), sac), palma=None, cierre=.3)
def celebrar_clement(t, D=3.6):
    """salto con los brazos abiertos, se coloca las gafas y pulgares arriba"""
    h = max(0, math.sin(math.pi * (t - .25) / .55)) if .25 < t < .80 else 0; ag = salto(t / .3) if t < .3 else salto((t - .8) / .3) if .8 < t < 1.1 else 0; ab = ss(.15, .35, t) * (1 - ss(.95, 1.25, t)); g = ss(1.25, 1.5, t) * (1 - ss(1.85, 2.1, t)); pu = ss(2.05, 2.3, t) * (1 - ss(3.25, 3.55, t)); b = salto((t - 2.3) / .4) if 2.3 < t < 3.1 else 0
    cadera(z=.34 * h - .15 * ag - .02 * b, yaw=.10 * pu); torso(pitch=-.10 * h + .12 * ag, yaw=.08 * pu); cabeza(pitch=-.12 * h + .10 * g, roll=.10 * pu, yaw=-.08 * pu)
    for L, s in LADOS: pie(L, x=.05 + .12 * h, alto=.30 * h, talon=.6 * min(1, 3 * h), yaw=.25)
    Hd = glob("Head") @ REST["Head"].inverted(); pte = Hd @ MONTURA; 
    for L, s in LADOS:
        T = V((.15, -.05, -.95)).lerp(V((.78, -.10, .50)), ab).lerp(V((.10, -.58, -.12 + .04 * b)), pu); po = mezcla((.45, 1, -.2), (.7, .4, -.8), max(ab, pu)); M = mezcla((.05, -.18, -1), (.7, -.1, .75), ab).lerp(V((-.35, -1, .25)), pu); W = cab(L + "Arm") + dif("Spine2") @ V((s * T.x, T.y, T.z)) * BRAZO
        if s < 0 and g > 0: W = W.lerp(pte, g); M = M.lerp(V((-.30, .10, 1)), g); po = po.lerp(V((.75, -.1, -1)), g)
        mano(L, W, po, mano=M, palma=(-1, .15, 0) if pu > .3 else None, cierre=.3 - .3 * ab + .7 * pu, mundo=True)
        if pu > .3:
            if DEDOS: dedo(L, "Thumb", .3 - .7 * pu)
            else:
                for j in (1, 2, 3): POS.q[f"{L}HandThumb{j}"] = Quaternion((1, 0, 0), .35 * pu)
            POS.g = {}
def celebrar_joanramon(t, D=3.6):
    """baila: una mano en el auricular y la otra señalando arriba y abajo, cambiando de lado"""
    b = t / .45; k = .5 - .5 * math.cos(TAU * b); w = claves(b % 8, [(0, 1), (1, -1), (2, 1), (3, -1), (4, 1), (5, -1), (6, 1), (7, -1), (8, 1)]); arr = .5 + .5 * w
    cadera(x=.09 * w, z=-.07 - .04 * k, roll=.10 * w, yaw=.12 * w); torso(roll=-.12 * w, yaw=.16 * w); cabeza(pitch=.02 + .12 * k, roll=.12 * w, yaw=.20 * w)
    for L, s in LADOS: pie(L, x=.12, yaw=.32, talon=.35 * max(0, -s * w))
    Hd = glob("Head") @ REST["Head"].inverted(); mano("Left", Hd @ V((ANCHO_CABEZA + .075, r0("Head").y + .155 * ESCAB, ALTO_OREJA - .15)), (1, .1, -.35), mano=(-.25, .10, 1), palma=(-1, 0, 0), cierre=.25, mundo=True)
    mano("Right", mezcla((-.25, -.40, -.62), (.42, -.10, .86), arr), mezcla((.9, .3, -.6), (1, -.1, .1), arr), mano=mezcla((-.6, -.45, -.8), (.4, -.1, 1), arr), cierre=.8)
    if DEDOS: dedo("Right", "Index", 0)
    else:
        for j in (1, 2, 3): POS.q[f"RightHandIndex{j}"] = Quaternion((1, 0, 0), .10)
    POS.g = {}

# ---------------------------------------------------------------- Albert y Artem
def quieto_albert(t, D=5.0):
    """chulito: brazos separados, saca pecho y hace crujir el cuello a cada lado"""
    x = .035 * seno(t / D); r = base_quieto(t, D, x); n = claves(t, [(0, 0), (1.6, 0), (2.0, 1), (2.35, 1), (2.75, -1), (3.1, -1), (3.5, 0), (5, 0)])
    torso(pitch=-.07 - .02 * r, roll=-x * .4); cabeza(yaw=.10 * seno(t / D), roll=.24 * n, pitch=-.03)
    for L, s in LADOS: encoge(L, .04 + .05 * abs(n)); mano(L, (.36, -.10 + .01 * r, -.86), (.9, .8, -.1), mano=(-.12, -.25, -1), cierre=.75)
def quieto_artem(t, D=5.0):
    """con prisa: brazos en jarras no, mira el reloj y vuelve a lo suyo"""
    r = base_quieto(t, D, -.02); g = ss(2.0, 2.4, t) * (1 - ss(3.4, 3.8, t)); b = max(0, math.sin((t - 2.4) * TAU / .5)) * ss(2.3, 2.5, t) * (1 - ss(3.3, 3.5, t))
    torso(yaw=.10 * g, pitch=.03 * g); cabeza(yaw=.14 * seno(t / D) * (1 - g) + .22 * g, pitch=.02 * r + .24 * g); suelta_mano("Right", .01 * r, .15)
    mano("Left", mezcla((.15, -.05, -.95), (-.20, -.62, -.20), g), mezcla((.45, 1, -.2), (.9, .2, -.8), g), mano=mezcla((.05, -.18, -1), (-1, -.15, .05), g), palma=None if g < .3 else (0, .2, -1), cierre=.3 + .3 * g); pie("Right", x=.05, yaw=.30, talon=-.22 * b)
def reparar_albert(t, D=2.0):
    """a puñetazos: derecha, izquierda, derecha y mazazo; los golpes caen en .075, .325, .575 y .825"""
    p = t / D; i = int(((p + .175) % 1.0) * 4) % 4; x = (((p + .175) % 1.0) * 4) % 1.0      # el impacto cae en x = 0 del golpe siguiente
    lado = -1 if i % 2 == 0 else 1; car = ss(.05, .62, x) * (1 - ss(.80, 1.0, x)); gol = ss(.80, 1.0, x); vue = 1 - ss(0, .30, x); w = lado * (car - gol) + lado * vue
    base_reparar(.12, -.09 + .02 * car - .03 * gol); torso(pitch=.10 - .06 * car + .10 * max(gol, vue), yaw=.42 * w * (1 if lado < 0 else 1) * -1 * -1); cabeza(pitch=.12, yaw=.05 * w)
    for L, s in LADOS:
        guar = V((-.02, -.44, -.08)); T = guar.copy()
        if s == lado: T = guar.lerp(V((.22, -.10, .06)), car).lerp(V((-.22, -.93, -.10)), gol)
        else: T = guar.lerp(V((-.22, -.93, -.10)), vue)
        mano(L, T, (.9, .25, -.6), mano=(-.15, -1, .0), palma=(-.4, 0, -1), cierre=1.0)
def celebrar_albert(t, D=3.6):
    """posa de culturista: doble bíceps, se gira, pectoral y vuelve"""
    a = ss(.10, .45, t) * (1 - ss(1.55, 1.85, t)); b = ss(1.70, 2.05, t) * (1 - ss(3.05, 3.45, t)); ap = .5 + .5 * math.sin(t * 13); w = claves(t, [(0, 0), (.5, .22), (1.0, -.22), (1.5, 0), (3.6, 0)])
    cadera(z=-.06 - .02 * ap * (a + b), yaw=.30 * b, x=.02 * w); torso(pitch=-.10 * a + .10 * b, yaw=w + .12 * b); cabeza(yaw=1.6 * w * a - .10 * b, pitch=-.05 * a + .05 * b, roll=.05 * b)
    for L, s in LADOS:
        pie(L, x=.13, yaw=.32); encoge(L, .10 * (a + b)); rep = V((.36, -.10, -.86))
        T = rep.lerp(V((.60, -.12, .46 - .03 * ap)), a).lerp(V((-.12 - .02 * ap, -.55, -.52)), b); mano(L, T, mezcla((.9, .8, -.1), (1, .05, -.35), a).lerp(V((1, .2, .1)), b), mano=mezcla((-.12, -.25, -1), (-.8, 0, .6), a).lerp(V((-1, -.35, .0)), b), cierre=.75 + .25 * (a + b))
def saltar(t, D=.8):
    h = math.sin(math.pi * ss(.15, .85, t / D)); ag = 1 - ss(.0, .22, abs(((t / D + .5) % 1) - .5)); cadera(z=.34 * h - .13 * ag); torso(pitch=.10 * ag - .05 * h); cabeza(pitch=-.05 * h)
    for L, s in LADOS: pie(L, x=.05, alto=.32 * h, y=.05 * s * h, talon=.6 * h); mano(L, (.40 + .25 * h, -.20, -.80 + .75 * h), (.8, .7, -.4), cierre=.4)
    coleta(0, .6 * h - .4 * ag)

# ---------------------------------------------------------------- patinar en un charco y caerse
def patinar(t, D=.8):
    """resbala: brazos de molino, rodillas flojas y el cuerpo buscando el equilibrio"""
    w = seno(t / D); c = math.cos(TAU * t / D); cadera(x=.05 * w, y=.05 * c, z=-.13, pitch=-.10 + .12 * c, roll=.08 * w); torso(pitch=.12 - .22 * c, roll=-.18 * w); cabeza(pitch=.05, roll=.10 * w)
    for L, s in LADOS: pie(L, x=.10 + .03 * s * w, y=-.14 * s * c, yaw=.10 + .12 * s * w, talon=0)
    for L, s in LADOS: a = TAU * t / D + (0 if s > 0 else math.pi * .8); encoge(L, .12); mano(L, (.70, -.15 + .42 * math.cos(a), .12 + .45 * math.sin(a)), (.4, .6, -.6), mano=(.9, -.2, .3 * math.sin(a)), cierre=0)
    coleta(-.5 * w, .4 * c)
def pies_caida(c, g):
    pie("Left", x=.16 * c, y=-.06 * c, alto=0, yaw=.2 + .35 * c, talon=.30 * c, rodilla=(.55 * c, -1, .1)); pie("Right", x=.08 * c, y=.34 * c + .10 * g, alto=.10 * g, yaw=.10, talon=1.05 * c, rodilla=(-.10, -1, -.6))
def caida():
    """cómo se queda a cuatro patas: lo que baja la cadera (largos de pierna) y lo que se tumba el tronco para que lleguen al suelo las manos y una rodilla, sin atravesarlo"""
    if not hasattr(caida, "r"):
        caida.r = (.44, .62)
        if DEDOS:
            for p in np.arange(.62, .92, .02):
                for z in np.arange(.70, .28, -.01):
                    limpia(); cadera(y=-.10, z=-.02 - float(z), pitch=float(p)); torso(pitch=float(p)); pies_caida(1, 0)
                    if min(cab("LeftLeg").z, cab("RightLeg").z) >= .078: break
                if min(cab("LeftArm").z, cab("RightArm").z) < .93 * BRAZO + GROSOR_MANO: break
            caida.r = (float(z), float(p)); print("CAIDA baja %.2f tumba %.2f rodilla %.3f hombro %.3f" % (z, p, min(cab("LeftLeg").z, cab("RightLeg").z), cab("LeftArm").z)); limpia()
    return caida.r
def tropezar(t, D=1.25):
    """el pie se engancha, cae a cuatro patas, sacude la cabeza y se levanta"""
    BAJA, TUMBA = caida()
    c = claves(t, [(0, 0), (.14, .22), (.36, 1), (.44, .92), (.50, 1), (.66, 1), (1.12, 0), (1.25, 0)]); s_ = math.sin((t - .5) * 34) * ss(.50, .54, t) * (1 - ss(.68, .78, t)); g = ss(.02, .12, t) * (1 - ss(.20, .34, t))
    cadera(y=-.10 * c, z=-.02 - BAJA * c, pitch=TUMBA * c); torso(pitch=TUMBA * c, yaw=.10 * g); cabeza(pitch=.50 * c, yaw=.40 * s_, roll=.15 * s_)
    pies_caida(c, g)
    B_ = dif("Spine2").inverted()
    for L, s in LADOS:
        md = lambda v: (lambda q: V((s * q.x, q.y, q.z)))(B_ @ V((s * v[0], v[1], v[2])))      # una dirección del mundo en los ejes del pecho
        S = cab(L + "Arm"); suelo = V((S.x + s * .10 * BRAZO, S.y - .20 * BRAZO, GROSOR_MANO + .02)); rep = S + dif("Spine2") @ V((s * .15, -.05, -.95)) * BRAZO; vue = S + V((s * .55, -.45, .10)) * BRAZO
        mano(L, rep.lerp(vue, g).lerp(suelo, ss(.45, .95, c)), mezcla((.45, 1, -.2), (.9, .7, .1), c), mano=mezcla((.05, -.18, -1), md((.15, -1, .02)) if TOON else (.15, -1, 0), c), palma=(md((0, 0, -1)) if TOON else (0, 0, -1)) if c > .5 else None, cierre=.3 * (1 - c), mundo=True)
        if TOON: pulgar_plano(L, ss(.5, .9, c))
    coleta(.4 * s_, -.7 * c + .5 * g)

# ---------------------------------------------------------------- la escena de Recursos Rumanos (el extintor va de la mano izquierda, abajo, a la derecha, arriba)
def esc_hombro(t, D=1.05):
    """andar de película con el extintor al hombro derecho"""
    andar(t, D, e=(.34, .10, .030, .30, .10, .09, -.05, .02, .05)); mano("Right", (-.02, -.42, -.06), (.9, .1, -1), mano=(-.15, -.35, .9), palma=(-.3, .8, .2), cierre=.8)
def esc_decidido(t, D=1.05): andar(t, D, e=(.34, .10, .030, .34, .16, .08, -.04, .02, .05))
def esc_ariete(t, D=1.2):
    """toma impulso y clava el extintor de frente, como un ariete"""
    a = ss(0, .40, t) * (1 - ss(.44, .56, t)); g = ss(.44, .56, t) * (1 - ss(.80, 1.15, t)); cadera(y=.13 * a - .22 * g, z=-.10 - .04 * g, yaw=-.45 * a + .25 * g, pitch=.12 * g); torso(yaw=-.35 * a + .30 * g, pitch=.05 + .10 * g); cabeza(pitch=.05, yaw=.1 * a)
    pie("Left", x=.06, y=-.10 - .26 * g, yaw=.15, alto=.06 * salto((t - .40) / .16) if .40 < t < .56 else 0); pie("Right", x=.08, y=.20, yaw=.5, talon=.35 * g)
    ade = -.18 * a + .34 * g; c = cab("Spine2") + dif("Spine2") @ V((0, 0, 0)); c = V((c.x - .02, c.y - .30 - ade, r0("Spine2").z - .20 - .05 * g))
    mano("Left", c + V((.05, -.15, -.01)), (.9, .3, -.8), mano=(-.6, -.8, .1), palma=(-.2, .1, 1), cierre=.6, mundo=True); mano("Right", c + V((-.06, .15, .03)), (1, .5, -.2), mano=(-.4, -1, 0), palma=(-.5, .1, -.8), cierre=.9, mundo=True); coleta(0, .4 * a - .8 * g)
def esc_golpe(t, D=1.6):
    """lo levanta por encima de la cabeza y lo deja caer con todo el cuerpo"""
    a = ss(0, .55, t) * (1 - ss(.66, .80, t)); g = ss(.66, .80, t) * (1 - ss(1.20, 1.55, t)); cadera(z=-.05 + .05 * a - .13 * g, y=.05 * a - .10 * g, pitch=-.08 * a + .16 * g); torso(pitch=-.20 * a + .46 * g); cabeza(pitch=-.05 * a + .20 * g)
    pie("Left", x=.08, y=-.18, yaw=.2, talon=.0); pie("Right", x=.10, y=.16, yaw=.4, talon=.30 * a + .25 * g)
    k = a; T = lambda z0, y0: V((0, y0, z0)); m = V((-HOMBRO / BRAZO + .06, -.46, -.42)).lerp(V((-HOMBRO / BRAZO + .10, -.52 if TOON else .02, .78 if TOON else .86)), a).lerp(V((-HOMBRO / BRAZO + .06, -.80, -.10)), g)
    d = V((0, .10, .20)).lerp(V((0, .26, .10)), a).lerp(V((0, .24, .10)), g)      # de la izquierda (abajo) a la derecha (arriba), en largos de brazo
    I, D_ = m - d, m + d
    if TOON:      # brazos cortos y cabezón: lo carga sobre el hombro derecho, sin taparse la cara
        I = V((-HOMBRO / BRAZO + .06, -.56, -.62)).lerp(V((-.66, -.72, .14)), a).lerp(V((-HOMBRO / BRAZO + .06, -1.04, -.20)), g); D_ = V((-HOMBRO / BRAZO + .06, -.36, -.22)).lerp(V((.26, -.42, .66)), a).lerp(V((-HOMBRO / BRAZO + .06, -.56, 0)), g)
    # en alto y al caer, el extintor apunta hacia delante
    mano("Left", I, (.9, -.2, -.3), mano=mezcla((-.4, -.9, .2), (-.3, -.2, 1), a), palma=(-.8, 0, .5), cierre=.6); mano("Right", D_, (1, -.2, -.3), mano=mezcla((-.4, -.9, .2), (-.3, -.2, 1), a), palma=(-.8, 0, -.4), cierre=.9); coleta(0, .5 * a - .9 * g)
def esc_espuma(t, D=1.2):
    """rocía de lado a lado con la manguera"""
    w = seno(t / D); v = math.sin(t * 60) * .006; cadera(z=-.09 + v, yaw=.10 * w, y=.03); torso(yaw=.30 * w, pitch=-.04); cabeza(yaw=.20 * w, pitch=.02)
    pie("Left", x=.12, y=-.12, yaw=.25); pie("Right", x=.12, y=.12, yaw=.45)
    mano("Right", (-.12, -.72 + v * 2, -.22), (.9, .3, -.9), mano=(-.15, -1, .05), palma=(-.9, 0, -.3), cierre=.9); mano("Left", (.10, -.26, -.60), (.8, .8, -.4), mano=(-.5, -.8, -.2), palma=(-.6, .1, .8), cierre=.8); coleta(-.2 * w, .05)

COMUN = {"Caminar_Llevando": (lambda t: andar(t, .70, True), .70), "Patinar": (patinar, .8), "Tropezar": (tropezar, 1.25), "Esc_Hombro": (esc_hombro, 1.05), "Esc_Decidido": (esc_decidido, 1.05), "Esc_Ariete": (esc_ariete, 1.2), "Esc_Golpe": (esc_golpe, 1.6), "Esc_Espuma": (esc_espuma, 1.2)}
if TOON: COMUN.update({"Saltar": (saltar, .8), **{n: LISTA[n] for n in LISTA if n != "Celebrar"}})      # con el cuerpo nuevo todo se hornea desde cero
PROPIAS = {"Raul": {"Andar": (andar, .70), "Correr": (correr, .5), "Quieto": (quieto_raul, 5.0), "Reparar": (reparar_raul, 2.4), "Celebrar": (celebrar_raul, 3.6)}, "Albert": {"Andar": (andar, .70), "Correr": (correr, .5), "Quieto": (quieto_albert, 5.0), "Reparar": (reparar_albert, 2.0), "Celebrar": (celebrar_albert, 3.6)} if TOON else {},
    "Lisboa": {**({"Andar": (andar, .70), "Correr": (correr, .5), "Quieto": (quieto_artem, 5.0)} if TOON else {}), "Reparar": (reparar_artem, 2.0), "Celebrar": (celebrar_artem, 3.6)},
    "Clement": {"Andar": (andar, .70), "Correr": (correr, .5), "Quieto": (quieto_clement, 5.0), "Reparar": (reparar_clement, 3.2), "Celebrar": (celebrar_clement, 3.6)},
    "JoanRamon": {"Andar": (andar, .70), "Correr": (correr, .5), "Quieto": (quieto_joanramon, 4.8), "Reparar": (reparar_joanramon, 2.4), "Celebrar": (celebrar_joanramon, 3.6)}}
for o in bpy.data.objects:
    if o.type == 'MESH':
        for m in o.modifiers: m.show_viewport = False
for n, (fn, d) in {**COMUN, **PROPIAS[QUIEN]}.items():
    if os.environ.get("SOLO", n) == n: hornear(n, fn, d)      # SOLO=Tropezar: una sola, para probarla
if TIENE_COLETA:   # los bailes son los de todos: se rehacen para que la coleta también se mueva
    pass
for o in bpy.data.objects:
    if o.type == 'MESH':
        for m in o.modifiers: m.show_viewport = True
rig.animation_data.action = None
for pb in rig.pose.bones: pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0)
bpy.ops.wm.save_as_mainfile(filepath=ARG[1], copy=False)
if len(ARG) > 2:
    bpy.ops.object.select_all(action='DESELECT')
    for o in bpy.context.scene.objects: o.select_set(o == rig or (o.type == 'MESH' and o.parent == rig))
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(filepath=ARG[2], use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, path_mode='STRIP', embed_textures=False, mesh_smooth_type='FACE')
print("LISTO", QUIEN)
