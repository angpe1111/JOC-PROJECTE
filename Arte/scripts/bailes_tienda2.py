"""Los quince bailes de la segunda tanda de la tienda. Los lee bailes_tienda.py, que pone las ayudas (cadera, torso, pie, mano...) y los hornea.
Cada uno se repite sin costura: lo que vale en t = 0 vale también al acabar. Si cambia una duración hay que rehacer su canción (Arte/Musica)."""


def onda01(x): return .5 - .5 * math.cos(TAU * x)            # 0 en los enteros, 1 en los medios
def turno(b, cada, pasa=.35):
    """1 y 0 por turnos de «cada» pulsos, cambiando deprisa"""
    u = (b / cada) % 2.0; p = pasa / cada
    return ss(0, p, u) * (1 - ss(1, 1 + p, u))
def entre(b, a, z, m=.35): return ss(a, a + m, b) * (1 - ss(z - m, z, b))
def mez(a, b, k): return V(a).lerp(V(b), k)


def zombi(t):
    """brazos por delante, un paso arrastrado a cada lado y la cabeza colgando"""
    b = t / .75; w = seno(b / 2); k = onda01(b); q = seno(b / 4)
    cadera(x=.10 * w, z=-.09 - .035 * k, roll=.09 * w, yaw=.12 * w, pitch=.05); torso(pitch=.15, roll=-.15 * w, yaw=-.24 * w); cabeza(roll=.30 * q, pitch=.10 + .10 * k, yaw=.12 * w)
    for L, s in LADOS: lib = max(0, -s * w); pie(L, x=.05, y=-.10 * s * seno(b / 2 + .25), alto=.07 * lib, yaw=.10, talon=.40 * lib)
    for L, s in LADOS: encoge(L, .10); mano(L, (-.02 + .05 * s * q, -.84 + .06 * s * w, .02 + .15 * s * w), (.55, .2, -1), mano=(.02, -.75, -.55 - .25 * k), palma=(0, .3, -1), cierre=.40)
    coleta(-.22 * w, .10)


def nadar(t):
    """cuatro brazadas de crol y, tapándose la nariz, a bucear"""
    b = t / .5; buz = entre(b, 4, 8, .5); w = seno(b); hondo = arco(4.4, 7.8, b)
    cadera(x=.05 * seno(b / 2), z=-.10 - .26 * hondo, yaw=.10 * w * (1 - buz), roll=.06 * w * buz); torso(pitch=.36 * (1 - buz) + .04, yaw=-.30 * w * (1 - buz), roll=-.10 * w * buz); cabeza(pitch=.10 - .10 * buz, yaw=.40 * w * (1 - buz), roll=.08 * w * buz)
    for L, s in LADOS: pie(L, x=.06 + .05 * hondo, y=.08 * s, yaw=.18 + .12 * hondo, talon=.26 * onda01(b + (0 if s > 0 else .5)) * (1 - hondo) + .22 * hondo)
    for L, s in LADOS:
        a = TAU * (b / 2 + (0 if s > 0 else .5)); T = V((.16 + .10 * max(0, math.cos(a)), -.62 * math.sin(a) - .22, .66 * math.cos(a) - .02)); P = V((1, .35 * math.sin(a), -.1)); d = V((-.05, -math.sin(a) - .25, math.cos(a) * .9 - .1)); pal = V((-.2, -math.cos(a), -math.sin(a) - .3))
        if s < 0: nar = de_cabeza((-.012, r0("Head").y - .27 * ESCAB, ALTO_OREJA - .13)); S = cab("RightArm"); Q = dif("Spine2").inverted() @ (nar - S) / BRAZO; T2 = V((-Q.x, Q.y, Q.z)); P2, d2, p2, c2 = V((.9, .1, -.7)), V((-.55, .15, .8)), V((-.4, 1, 0)), .55
        else: T2 = V((.34, -.24, .72 - .10 * onda01(b))); P2, d2, p2, c2 = V((1, .1, -.1)), V((-.15 + .3 * w, -.1, 1)), V((-1, -.3, 0)), .08
        c = math.sin(math.pi * buz); mano(L, T.lerp(T2, buz) + V((.20, -.18, 0)) * c, P.lerp(P2, buz), mano=d.lerp(d2, buz) + V((.02, -.2, .02)) * c, palma=pal.lerp(p2, buz) + V((-.1, .02, .1)) * c, cierre=.10 + (c2 - .10) * buz)
    coleta(.12 * w, -.15 * hondo)


def batidora(t):
    """los antebrazos dan vueltas uno sobre otro, abajo y luego arriba, y la cadera va marcando"""
    b = t / .5; w = seno(b / 2); k = onda01(b); alto = entre(b, 3.6, 8, .7); a = TAU * b * 1.5
    cadera(x=.10 * w, z=-.10 - .05 * k + .05 * alto, roll=.12 * w, yaw=.10 * w); torso(roll=-.10 * w, yaw=-.16 * w, pitch=.12 - .16 * alto); cabeza(roll=.10 * w, pitch=.12 * (1 - alto) - .10 * alto + .06 * k, yaw=.10 * w)
    for L, s in LADOS: pie(L, x=.10, yaw=.22, talon=.34 * max(0, -s * w))
    for L, s in LADOS:
        g = a + (0 if s > 0 else math.pi); mano(L, (-.17, -.55 - .14 * math.cos(g), -.38 + .14 * math.sin(g) + .46 * alto), (1, -.1, -.55), mano=(-1, -.15, .05), palma=(-.1, 1, .1), cierre=.90)
    coleta(.16 * w, .10 * k)


def guitarra(t):
    """rasguea a la altura de la cadera, sube por el mástil y remata con molinetes"""
    b = t / .4; k = onda01(b); w = seno(b / 4); mol = entre(b, 5, 8, .45); sol = entre(b, 2, 5, .5)
    cadera(x=.05 * w, z=-.15 - .05 * k, yaw=.20, roll=-.05, pitch=-.03 - .10 * sol); torso(pitch=-.05 + .10 * k * (1 - sol) - .12 * sol, yaw=-.12, roll=.10 + .05 * w); cabeza(pitch=.02 + .30 * k * (1 - sol) - .24 * sol, roll=.12 * w, yaw=.10)
    pie("Left", x=.16, y=-.12, yaw=.34, talon=0); pie("Right", x=.16, y=.10, yaw=.30, talon=.30 * k)
    mano("Left", (.34 - .22 * sol, -.52, -.20 - .10 * sol + .03 * math.sin(TAU * 2 * b)), (.7, .25, -1), mano=(-.15, -.55, .85), palma=(-.55, .65, .3), cierre=.60)
    ras = math.sin(TAU * 2 * b); R = V((-.16, -.36, -.62 + .10 * ras)); a = -TAU * b * 1.0; M = V((.30 + .34 * math.cos(a), -.46, .10 + .62 * math.sin(a)))
    mano("Right", R.lerp(M, mol), mez((1, .5, -.2), (1, .2, -.2), mol), mano=mez((-.75, -.35, -.45 + .25 * ras), (.7 * math.cos(a), -.6, .7 * math.sin(a)), mol), palma=mez((-.2, 1, -.1), (-.6, .3, -.3), mol), cierre=.80)
    coleta(.12 * w, .45 * k - .12)


def egipcio(t):
    """de perfil, un brazo arriba y otro abajo en ángulo recto, y cambia de lado"""
    b = t / .5; m = turno(b, 2.0) * 2 - 1; k = onda01(b); des = seno(b)
    cadera(x=.10 * m + .03 * des, z=-.08 - .03 * k, yaw=.35 * m); torso(yaw=-.30 * m, roll=.04 * m); cabeza(yaw=.85 * m, pitch=-.02 + .06 * k)
    for L, s in LADOS: pie(L, x=.12, y=-.12 * s * m, yaw=.30 + .55 * s * m, talon=.30 * max(0, -s * m) * k)
    for L, s in LADOS:
        u = .5 + .5 * s * m; med = math.sin(math.pi * u)
        brazo_dir(L, (1, -.12, .02 + .05 * k), mez((.10, -.12, 1), (.10, -.12, -1), 1 - u) + V((.9, -.5, 0)) * med, mano=mez((1, -.05, .10), (1, -.05, -.10), 1 - u) + V((0, -.9, 0)) * med, palma=mez((0, -.1, 1), (0, -.1, -1), 1 - u) + V((0, .1, .4)) * med, cierre=.02)
    coleta(-.18 * m, 0)


def boxeo(t):
    """guardia, dos directos, un gancho y otro directo, saltando sobre las puntas"""
    b = t / .4; k = abs(math.sin(math.pi * b)); iz = max(arco(0, .8, b), arco(1, 1.8, b), arco(5, 5.8, b)); de = max(arco(2, 2.9, b), arco(6, 6.9, b)); gan = arco(3, 4.1, b); esq = arco(4.1, 5.0, b) - arco(7, 8, b)
    giro_ = .35 * iz - .50 * de - .45 * gan
    cadera(x=.10 * esq, z=-.12 + .035 * k - .12 * abs(esq), yaw=-.25 - .35 * giro_ * -1 * .6, roll=.10 * esq); torso(pitch=.16, yaw=-.75 * giro_, roll=.12 * esq); cabeza(pitch=.10, yaw=-.05, roll=.10 * esq)
    pie("Left", x=.07, y=-.20, yaw=.10, talon=.12 + .16 * k); pie("Right", x=.08, y=.18, yaw=.40, talon=.28 + .18 * k + .15 * de)
    guar = {1: V((-.06, -.46, .02)), -1: V((-.10, -.36, .00))}
    for L, s in LADOS:
        g = iz if s > 0 else de; T = guar[s].lerp(V((-.20, -.97, .10)), g ** .7); P = mez((.55, .1, -1), (.8, .3, -.6), g); H = mez((-.12, -.40, 1), (-.05, -1, 0), g); pa = mez((-.6, .8, .2), (0, 0, -1), g)
        if s < 0 and gan > 0: T = T.lerp(V((-.22, -.62, .10)), gan); P = P.lerp(V((1, .1, .1)), gan); H = H.lerp(V((-1, -.35, .05)), gan); pa = pa.lerp(V((0, .5, -1)), gan)
        encoge(L, .12); mano(L, T, P, mano=H, palma=pa, cierre=1.0)
    coleta(.20 * giro_, .15 * k)


def marioneta(t):
    """le cuelgan los antebrazos de unos hilos; le tiran de un brazo, del otro, le sueltan y vuelve a subir"""
    b = t / .5; w = seno(b / 2); cae = entre(b, 5.0, 7.7, .45); k = onda01(b); q = 1 - cae
    cadera(x=.07 * w * q, z=-.03 - .34 * cae - .02 * k, roll=.10 * w * q, yaw=.10 * w * q); torso(pitch=.06 + .62 * cae, roll=-.12 * w * q); cabeza(pitch=.05 + .75 * cae, roll=.24 * w * q)
    for L, s in LADOS: u = max(0, s * w) * q; pie(L, x=.05 + .08 * cae, y=-.10 * u, alto=.20 * u, yaw=.10 - .30 * cae, talon=.30 * u + .12 * cae)
    for L, s in LADOS:
        sube_ = .22 * s * w; col = .55 * math.sin(TAU * b + (0 if s > 0 else 1.4)); encoge(L, .26 * q)
        brazo_dir(L, mez((1, -.10, .12 + sube_), (.16, -.42, -1), cae), mez((.50 * col, -.20, -1), (.10, -.42, -1), cae), mano=mez((.75 * col, -.25, -1), (.10, -.30, -1), cae), palma=mez((-.3, 1, 0), (-1, .3, 0), cae), cierre=.24)
    coleta(-.20 * w, .30 * cae)


def bateria(t):
    """caja, timbales y un platillazo a cada lado"""
    b = t / .4; k = onda01(b); lad = claves(b, [(0, 0), (3.5, 0), (4.2, -.7), (5, 0), (5.8, .8), (6.6, .2), (7.2, 0), (8, 0)]); pl = arco(6.7, 8.0, b)
    cadera(z=-.17 - .03 * k, yaw=.10 * lad, x=.03 * lad); torso(pitch=.14 - .10 * pl, yaw=.36 * lad, roll=.06 * lad); cabeza(pitch=.06 + .24 * k * (1 - pl) - .10 * pl, yaw=.25 * lad, roll=.08 * seno(b / 4))
    for L, s in LADOS: pie(L, x=.18, y=-.04, yaw=.34, talon=.36 * k if s < 0 else .20 * onda01(b + .5))
    for L, s in LADOS:
        h = abs(math.sin(math.pi * (b + (0 if s > 0 else .5)))) ** .8; T = V((-.04 + .06 * s * lad, -.56, -.50 + .30 * h)); C = V((.36, -.50, .28 + .34 * abs(math.cos(math.pi * b))))
        mano(L, T.lerp(C, pl), mez((.8, .4, -.8), (1, .2, -.6), pl), mano=mez((-.12, -1, -.25 + .75 * h), (.15, -.8, .5), pl), palma=mez((-.45, 0, -1), (-.3, -.3, -1), pl), cierre=.92)
    coleta(.12 * lad, .32 * k - .05)


def molino(t):
    """los brazos en línea dan la vuelta entera como unas aspas"""
    b = t / .5; a = TAU * b / 4; w = seno(b / 2); k = onda01(b)
    cadera(x=.08 * math.sin(a), z=-.10 - .05 * k, roll=.07 * math.sin(a)); torso(roll=-.20 * math.sin(a), pitch=.02); cabeza(roll=.16 * math.sin(a), pitch=.02 + .06 * k, yaw=.10 * w)
    for L, s in LADOS: pie(L, x=.16, yaw=.28, talon=.30 * max(0, -s * w))
    for L, s in LADOS:
        g = a if s > 0 else a + math.pi; x, z = math.cos(g), math.sin(g); cruza = max(0, -x)
        T = V((.90 * x if x > 0 else .46 * x, -.10 - .62 * cruza, .88 * z)); mano(L, T, (.55 + cruza, .5 - .3 * cruza, -.35 * abs(z) - .5 * cruza), mano=(x, -.10 - .7 * cruza, z), palma=(-.25 * abs(z), -1 + .9 * cruza, -.15 - .6 * cruza), cierre=.04)
    coleta(.18 * math.sin(a), .10 * k)


def comba(t):
    """salta a la comba: a dos pies, a la pata coja y cruzando los brazos"""
    b = t / .45; h = salto(b) ** .8; coja = entre(b, 3.6, 6.0, .4); cru = entre(b, 6.0, 8.0, .4); par = 1 if int(b) % 2 == 0 else -1; a = TAU * b
    cadera(z=-.09 + .22 * h, pitch=.03); torso(pitch=.07 + .05 * (1 - h) + .06 * cru); cabeza(pitch=.03 + .08 * (1 - h), roll=.05 * seno(b / 4))
    for L, s in LADOS: u = coja * (1 if s == par else 0) * h; pie(L, x=-.03, y=.16 * u, alto=.17 * h + .16 * u, yaw=.12, talon=.12 + .55 * h + .30 * u)
    for L, s in LADOS:
        lado = V((.30, -.24, -.62)); X = V((-.42, -.40 - (.10 if s > 0 else 0), -.58)); c = V((0, .07 * math.cos(a), .07 * math.sin(a)))
        mano(L, lado.lerp(X, cru) + c, mez((.35, 1, -.2), (1, .3, -.2), cru), mano=mez((.80, -.60, -.15), (-.75, -.65, -.10), cru) + V((0, .25 * math.cos(a), .25 * math.sin(a))), palma=mez((-.3, -.3, -1), (-.3, .6, -.8), cru), cierre=.92)
    coleta(.04, .45 * (1 - h) - .20)


def vals(t):
    """baila agarrado a alguien que no está: un, dos, tres y se mece"""
    b = t / .5; w = seno(b / 6); u = b % 3.0; m = 1 if b < 3 else -1; sub = arco(.4, 3.0, u); q = seno(b / 6 + .25)
    cadera(x=.17 * w, y=.05 * q, z=-.06 + .055 * sub, yaw=.30 * q, roll=.05 * w); torso(roll=-.10 * w, yaw=.12 * q, pitch=-.06); cabeza(yaw=.45 + .15 * q, roll=.12 * w, pitch=-.05)
    for L, s in LADOS: v_ = .17 * w * s; lib = arco(.1, 1.1, u) if s == m else arco(1.0, 2.0, u) * .8; pie(L, x=v_ * .85 + .02, y=-.10 * s * q, alto=.06 * lib, yaw=.20, talon=.24 * sub + .20 * lib)
    encoge("Left", .16); mano("Left", (.62, -.42, .16 + .05 * sub), (.6, .4, -1), mano=(.35, -.75, .45), palma=(-.35, -.6, -.6), cierre=.30)
    mano("Right", (-.12, -.58, -.10), (1, .1, -.25), mano=(-.85, -.45, .10), palma=(.35, 1, -.1), cierre=.16)
    coleta(-.16 * w, -.05)


def country(t):
    """los pulgares en el cinturón: tacón delante, tacón delante, patada y palmada"""
    b = t / .45; k = onda01(b); m = 1 if b < 4 else -1; u = b % 4.0; ta = max(arco(0, 1, u), arco(1, 2, u)); pat = arco(2, 3, u); pal = arco(2.7, 4.0, u); w = m * (1 - ss(3.2, 4.0, u)) * ss(0, .5, u)
    cadera(x=-.07 * w, z=-.09 - .035 * k, roll=-.06 * w, yaw=.10 * w); torso(pitch=-.03 + .06 * pat, roll=.05 * w, yaw=-.08 * w); cabeza(pitch=.10 + .08 * k, roll=.06 * w)
    for L, s in LADOS:
        if s == m: pie(L, x=.05 + .06 * ta, y=-.30 * ta - .52 * pat, alto=.035 * ta + .30 * pat, yaw=.22, talon=-.48 * ta - .15 * pat)
        else: pie(L, x=.03, yaw=.22, talon=.16 * k * (ta + pat))
    for L, s in LADOS:
        cin = V((.10, -.20, -.80)); P = V((-.27, -.62, -.14)) + V((.16, 0, 0)) * (1 - ss(.35, .5, pal))
        mano(L, cin.lerp(P, ss(0, .7, pal)), mez((1, .35, -.1), (.8, .2, -.8), pal), mano=mez((-.55, -.25, -.80), (-.10, -.85, .55), pal), palma=mez((-.35, .9, -.1), (-1, -.05, .05), pal), cierre=.55 - .50 * pal)
    coleta(.12 * w, .16 * k)


def wifi(t):
    """busca cobertura con el móvil en alto por un lado, por el otro y, cuando la pilla, lo celebra"""
    b = t / .5; m = claves(b, [(0, 0), (1.2, 1), (2.4, 1), (3.8, -1), (5.0, -1), (5.8, 0), (8, 0)]); si = entre(b, 5.6, 8, .4); h = salto(b) ** .8 * si; tie = .03 * math.sin(TAU * b) * (1 - si)
    cadera(x=.17 * m, z=-.07 - .05 * abs(m) + .10 * h - .06 * si * (1 - h), roll=.08 * m); torso(roll=.16 * m, pitch=-.06, yaw=.20 * m); cabeza(yaw=-.18 + .20 * m * (1 - si), pitch=-.30 * (1 - si) + .02, roll=.10 * m)
    for L, s in LADOS: u = max(0, -s * m); pie(L, x=.10, alto=.07 * h + .05 * u * abs(m), yaw=.22, talon=.45 * u + .40 * h)
    encoge("Right", .30 * (1 - si)); movil = V((.14 - .24 * m, -.30, .86 + tie)); mira = V((-.10, -.52, -.05))
    mano("Right", movil.lerp(mira, si) + V((.12, -.10, 0)) * math.sin(math.pi * si), mez((1, 0, -.4), (.8, .2, -1), si), mano=mez((-.10, -.15, 1), (-.25, -.55, .8), si), palma=mez((-.15, -1, -.1), (-.3, .8, .5), si), cierre=.55)
    pu = V((.30, -.30, .52 + .30 * h)); mano("Left", V((.14, -.08, -.93)).lerp(pu, si) + V((.35, -.25, 0)) * math.sin(math.pi * si), mez((.5, 1, -.2), (1, .1, -.7), si), mano=mez((.05, -.18, -1), (-.10, -.10, 1), si) + V((.2, -.6, 0)) * math.sin(math.pi * si), palma=(-1, .2, 0), cierre=.30 + .65 * si)
    coleta(-.16 * m, .20 * h)


def cristales(t):
    """dar cera, pulir cera: las palmas hacen círculos en un cristal que no se ve, primero juntas y luego al revés"""
    b = t / .5; w = seno(b / 2); k = onda01(b); par = entre(b, 4, 8, .4); baja = arco(4, 8, b)
    cadera(x=.08 * w, z=-.09 - .15 * baja - .03 * k, roll=.05 * w); torso(roll=-.05 * w, yaw=-.10 * w, pitch=.05); cabeza(yaw=.20 * w, roll=.12 * w, pitch=-.02 + .05 * k)
    for L, s in LADOS: pie(L, x=.14, yaw=.26, talon=.26 * max(0, -s * w))
    for L, s in LADOS:
        a = TAU * b / 2; f = 1 if s > 0 else 1 - 2 * par; T = V((.14 + .20 * s * math.cos(a) * (1 - par) + .20 * math.cos(a) * par, -.66, .04 + .24 * math.sin(a)))
        mano(L, T, (.9, .3, -1), mano=(.05, -.10, 1), palma=(0, -1, -.05), cierre=.03)
    coleta(-.14 * w, .05)


def foco(t):
    """una mano en la cintura y la otra señala al techo y al suelo; luego cambia de mano"""
    b = t / .5; m = -1 if b < 4 else 1; u = b % 4.0; ar = 1 - turno(u, 1.0, .40) if u > 0 else 1; ent = ss(0, .35, u) * (1 - ss(3.65, 4, u)); k = onda01(b); w = m * (ar * 2 - 1) * ent
    cadera(x=.10 * w, z=-.09 - .03 * k, roll=.13 * w, yaw=.10 * w); torso(roll=-.10 * w, yaw=-.10 * w, pitch=-.04); cabeza(yaw=.32 * w, pitch=-.12 * ar * ent + .08, roll=.06 * w)
    for L, s in LADOS: pie(L, x=.14, yaw=.28, talon=.36 * max(0, -s * w))
    for L, s in LADOS:
        cin = V((.20, -.08, -.66))
        if s == m:
            c = math.sin(math.pi * ar); T = mez((-.42, -.52, -.52), (.56, -.26, .76), ar) + V((.10, -.30, 0)) * c; act = ent
            mano(L, cin.lerp(T, act) + V((.20, -.25, 0)) * math.sin(math.pi * act), mez((1, .28, -.1), (1, .1, -.5), act), mano=mez((-.62, -.55, -.35), mez((-.55, -.45, -.70), (.55, -.20, .85), ar) + V((0, -.8, 0)) * c, act), palma=mez((-.55, .75, .1), (-.3, -.75, -.3), act), cierre=.55 + .35 * act)
            if act > .3: dedo(L, "Index", .02)
        else: mano(L, cin, (1, .28, -.1), mano=(-.62, -.55, -.35), palma=(-.55, .75, .1), cierre=.55)
    coleta(-.16 * w, 0)


TIENDA2 = {"Baile_Zombi": (zombi, 3.0), "Baile_Nadar": (nadar, 4.0), "Baile_Batidora": (batidora, 4.0), "Baile_Guitarra": (guitarra, 3.2), "Baile_Egipcio": (egipcio, 4.0), "Baile_Boxeo": (boxeo, 3.2),
           "Baile_Marioneta": (marioneta, 4.0), "Baile_Bateria": (bateria, 3.2), "Baile_Molino": (molino, 4.0), "Baile_Comba": (comba, 3.6), "Baile_Vals": (vals, 3.0), "Baile_Country": (country, 3.6),
           "Baile_Wifi": (wifi, 4.0), "Baile_Cristales": (cristales, 4.0), "Baile_Foco": (foco, 4.0)}
